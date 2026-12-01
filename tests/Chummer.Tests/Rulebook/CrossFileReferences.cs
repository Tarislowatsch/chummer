using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml;
using Chummer.Tests.Consumption.Bonus;
using Chummer.Tests.Kernel;

namespace Chummer.Tests.Rulebook
{
	// - a name the code looks up and misses is a crash on null or a silent no-op
	// - each rule mirrors its consumer's lookup: key, category filter, fallback file
	// - only paths the data uses: a rule over nothing would pass without checking anything
	public static class CrossFileReferences
	{
		public sealed class KeyField
		{
			public KeyField(string source, string target, bool optional)
			{
				Source = source;
				Target = target;
				Optional = optional;
			}

			// - relative to the reference node, "." for its own text
			public string Source { get; }

			public string Target { get; }

			// - the consumer leaves the field out of its lookup when the reference lacks it
			public bool Optional { get; }
		}

		public sealed class Target
		{
			public Target(string fileName, string itemXPath)
			{
				FileName = fileName;
				ItemXPath = itemXPath;
			}

			public string FileName { get; }

			public string ItemXPath { get; }
		}

		// - bonus targets live in every file that carries a bonus
		// - pack files included: they are scoped by their base file's name
		public const string AnyFile = "*";

		public sealed class ReferenceRule
		{
			public ReferenceRule(string id, SourceAnchor consumer, string sourceFile, string sourceXPath,
				IReadOnlyList<KeyField> keyFields, IReadOnlyList<Target> targets, char? listSeparator = null)
			{
				if (listSeparator != null && keyFields.Count != 1)
					throw new ArgumentException("A list rule splits one value, not a composite key: " + id);

				Id = id;
				Consumer = consumer;
				SourceFile = sourceFile;
				SourceXPath = sourceXPath;
				KeyFields = keyFields;
				Targets = targets;
				ListSeparator = listSeparator;
			}

			public string Id { get; }

			// - the loop or lookup the rule is read off
			// - proves the consumer exists, not that its lookup still matches the rule
			public SourceAnchor Consumer { get; }

			public string SourceFile { get; }

			public string SourceLabel => SourceFile == AnyFile ? "the data" : SourceFile;

			public string SourceXPath { get; }

			public IReadOnlyList<KeyField> KeyFields { get; }

			// - several targets are tried in order, as the consumer falls back
			public IReadOnlyList<Target> Targets { get; }

			// - the consumer splits the value and trims each item: every item is a reference
			public char? ListSeparator { get; }
		}

		public sealed class Reference
		{
			public Reference(string ruleId, string itemName, IReadOnlyList<string> values)
			{
				RuleId = ruleId;
				ItemName = itemName;
				Values = values;
			}

			public string RuleId { get; }

			public string ItemName { get; }

			// - one per key field, null where the reference lacks it
			public IReadOnlyList<string> Values { get; }

			// - the allowlist key and the failure text
			public string Display => string.Join(" / ", Values.Select(value => value ?? "(none)"));
		}

		// The keys one target file offers one rule.
		public sealed class TargetKeys
		{
			public TargetKeys(string ruleId, int targetIndex, IReadOnlyList<IReadOnlyList<string>> keys)
			{
				RuleId = ruleId;
				TargetIndex = targetIndex;
				Keys = keys;
			}

			public string RuleId { get; }

			public int TargetIndex { get; }

			public IReadOnlyList<IReadOnlyList<string>> Keys { get; }
		}

		public sealed class ReferenceCheck
		{
			public ReferenceCheck(ReferenceRule rule, int referenceCount, IReadOnlyList<int> definitionCounts,
				IReadOnlyList<Reference> unresolved)
			{
				Rule = rule;
				ReferenceCount = referenceCount;
				DefinitionCounts = definitionCounts;
				Unresolved = unresolved;
			}

			public ReferenceRule Rule { get; }

			public int ReferenceCount { get; }

			// - per target: a sound fallback file must not hide a mistyped first one
			public IReadOnlyList<int> DefinitionCounts { get; }

			public IReadOnlyList<Reference> Unresolved { get; }
		}

		// - two halves: a rule's references and its definitions usually live in different files
		public sealed class FileReferences
		{
			public FileReferences(IReadOnlyList<Reference> references, IReadOnlyList<TargetKeys> targetKeys)
			{
				References = references;
				TargetKeys = targetKeys;
			}

			public IReadOnlyList<Reference> References { get; }

			public IReadOnlyList<TargetKeys> TargetKeys { get; }
		}

		public sealed class Contract : FileContract<FileReferences>
		{
			public override FileReferences Extract(ParsedFile file)
			{
				return new FileReferences(ReferencesIn(file.FileName, file.Document, Rules),
					TargetKeysIn(file.FileName, file.Document, Rules));
			}
		}

		public static IReadOnlyList<Reference> ReferencesIn(string fileName, XmlDocument document,
			IEnumerable<ReferenceRule> rules)
		{
			List<Reference> references = new List<Reference>();

			foreach (ReferenceRule rule in rules.Where(rule => rule.SourceFile == AnyFile || IsFile(rule.SourceFile, fileName)))
			{
				foreach (XmlNode node in document.SelectNodes(rule.SourceXPath))
				{
					string[] values = rule.KeyFields.Select(field => ValueOf(node, field.Source)).ToArray();
					references.AddRange(ItemsOf(rule, values)
						.Select(item => new Reference(rule.Id, OwnerLabel(node), item)));
				}
			}

			return references;
		}

		private static IEnumerable<string[]> ItemsOf(ReferenceRule rule, string[] values)
		{
			if (rule.ListSeparator == null || values[0] == null)
				return new[] { values };

			return values[0].Split(rule.ListSeparator.Value).Select(item => new[] { item.Trim() });
		}

		public static IReadOnlyList<TargetKeys> TargetKeysIn(string fileName, XmlDocument document,
			IEnumerable<ReferenceRule> rules)
		{
			List<TargetKeys> found = new List<TargetKeys>();

			foreach (ReferenceRule rule in rules)
			{
				for (int index = 0; index < rule.Targets.Count; index++)
				{
					Target target = rule.Targets[index];
					if (!IsFile(target.FileName, fileName))
						continue;

					found.Add(new TargetKeys(rule.Id, index, document.SelectNodes(target.ItemXPath)
						.Cast<XmlNode>()
						.Select(item => (IReadOnlyList<string>)rule.KeyFields
							.Select(field => ValueOf(item, field.Target)).ToArray())
						.ToArray()));
				}
			}

			return found;
		}

		public static IEnumerable<object[]> RuleIds()
		{
			return Rules.Select(rule => new object[] { rule.Id });
		}

		public static ReferenceCheck CheckFor(string id)
		{
			return CachedChecksById.Value[id];
		}

		public static IReadOnlyList<ReferenceCheck> Checks => CachedChecks.Value;

		private static readonly Lazy<IReadOnlyList<ReferenceCheck>> CachedChecks =
			new Lazy<IReadOnlyList<ReferenceCheck>>(() => CachedChecksById.Value.Values.ToArray());

		private static readonly Lazy<IReadOnlyDictionary<string, ReferenceCheck>> CachedChecksById =
			new Lazy<IReadOnlyDictionary<string, ReferenceCheck>>(BuildChecks);

		// - joined after the single parse: both halves of a rule are known only once every file is read
		private static IReadOnlyDictionary<string, ReferenceCheck> BuildChecks()
		{
			ILookup<string, Reference> references = RuleCorpus.Files
				.SelectMany(file => file.Slice<FileReferences>().References)
				.ToLookup(reference => reference.RuleId, StringComparer.Ordinal);
			ILookup<string, TargetKeys> targetKeys = RuleCorpus.Files
				.SelectMany(file => file.Slice<FileReferences>().TargetKeys)
				.ToLookup(keys => keys.RuleId, StringComparer.Ordinal);

			Dictionary<string, ReferenceCheck> checks = new Dictionary<string, ReferenceCheck>(StringComparer.Ordinal);

			// - Add, not the indexer: a repeated id would replace the first rule's check
			foreach (ReferenceRule rule in Rules)
				checks.Add(rule.Id, CheckOf(rule, references[rule.Id].ToArray(), targetKeys[rule.Id].ToArray()));

			return checks;
		}

		private static ReferenceCheck CheckOf(ReferenceRule rule, IReadOnlyList<Reference> references,
			IReadOnlyList<TargetKeys> targetKeys)
		{
			IReadOnlyList<IReadOnlyList<string>> definitions = targetKeys.SelectMany(keys => keys.Keys).ToArray();
			int[] definitionCounts = Enumerable.Range(0, rule.Targets.Count)
				.Select(index => targetKeys.Where(keys => keys.TargetIndex == index).Sum(keys => keys.Keys.Count))
				.ToArray();

			return new ReferenceCheck(rule, references.Count, definitionCounts,
				Unresolved(rule, references, definitions));
		}

		public static IEnumerable<object[]> PackRuleIds()
		{
			return PackFiles.Paired()
				.SelectMany(file => PackChecksIn(file.FilePath)
					.Select(check => new object[] { file.FilePath, check.Rule.Id }));
		}

		public static ReferenceCheck PackCheckFor(string packPath, string id)
		{
			return PackChecksIn(packPath).Single(check => string.Equals(check.Rule.Id, id, StringComparison.Ordinal));
		}

		// - targets: the top-level data plus the custom files of the same pack
		// - other packs stay invisible: a user copies in only the packs they want
		// - override files add no name: they rewrite a base entry's content
		private static IEnumerable<ReferenceCheck> PackChecksIn(string packPath)
		{
			PackFiles.PackFile file = PackFiles.For(packPath);
			ILookup<string, Reference> references = ReferencesIn(file.BaseFileName, Xml.Load(packPath), Rules)
				.ToLookup(reference => reference.RuleId, StringComparer.Ordinal);
			ILookup<string, TargetKeys> targetKeys = RuleCorpus.Files
				.SelectMany(top => top.Slice<FileReferences>().TargetKeys)
				.Concat(PackFiles.Paired()
					.Where(other => string.Equals(other.PackName, file.PackName, StringComparison.Ordinal)
						&& !other.IsOverride)
					.SelectMany(other => TargetKeysIn(other.BaseFileName, Xml.Load(other.FilePath), Rules)))
				.ToLookup(keys => keys.RuleId, StringComparer.Ordinal);

			return Rules
				.Where(rule => references[rule.Id].Any())
				.Select(rule => CheckOf(rule, references[rule.Id].ToArray(), targetKeys[rule.Id].ToArray()));
		}

		// - a reference resolves when any target offers a key equal on every field it carries
		public static IReadOnlyList<Reference> Unresolved(ReferenceRule rule,
			IEnumerable<Reference> references, IReadOnlyList<IReadOnlyList<string>> definitions)
		{
			return references
				.Where(reference => !definitions.Any(definition => Matches(rule, reference.Values, definition)))
				.ToArray();
		}

		// - the item the consumer's lookup finds: first target in order, first item in document order
		// - null when it misses: resolving is EveryReferenceResolves' business
		public static XmlNode TargetOf(ReferenceRule rule, XmlNode reference, Func<string, XmlDocument> load)
		{
			if (rule.ListSeparator != null)
				throw new ArgumentException("A list rule has no single target: " + rule.Id);

			string[] values = rule.KeyFields.Select(field => ValueOf(reference, field.Source)).ToArray();
			return rule.Targets
				.SelectMany(target => load(target.FileName).SelectNodes(target.ItemXPath).Cast<XmlNode>())
				.FirstOrDefault(item => Matches(rule, values, rule.KeyFields.Select(field => ValueOf(item, field.Target)).ToArray()));
		}

		private static bool Matches(ReferenceRule rule, IReadOnlyList<string> values, IReadOnlyList<string> definition)
		{
			for (int index = 0; index < rule.KeyFields.Count; index++)
			{
				string value = values[index];
				if (value == null)
				{
					if (!rule.KeyFields[index].Optional)
						return false;

					continue;
				}

				if (!string.Equals(value, definition[index], StringComparison.Ordinal))
					return false;
			}

			return true;
		}

		private static bool IsFile(string expected, string fileName)
		{
			return string.Equals(expected, fileName, StringComparison.OrdinalIgnoreCase);
		}

		// - the nearest named element above the reference, as for book references
		// - in <mods><name>, the parent's own <name> is the reference itself
		// - inside a bonus, the nearest <name> is a target like the reference: name the item instead
		private static string OwnerLabel(XmlNode reference)
		{
			XmlNode bonus = reference.SelectSingleNode("ancestor::bonus[last()]");
			if (bonus != null)
				return RuleCorpus.ItemLabel(bonus.ParentNode);

			return RuleCorpus.ItemLabel(reference.Name == "name" ? reference.ParentNode.ParentNode : reference.ParentNode);
		}

		private static string ValueOf(XmlNode node, string path)
		{
			return path == "." ? node.InnerText : node.SelectSingleNode(path)?.InnerText;
		}

		private static readonly KeyField[] ByText = { new KeyField(".", "name", false) };

		private static readonly KeyField[] ByNameChild = { new KeyField("name", "name", false) };

		// - for targets that are bare text elements: categories, skill groups
		private static readonly KeyField[] ByTextToText = { new KeyField(".", ".", false) };

		private static readonly KeyField[] ByNameChildToText = { new KeyField("name", ".", false) };

		private static Target[] In(string fileName, string itemXPath)
		{
			return new[] { new Target(fileName, itemXPath) };
		}

		private static readonly Target[] Weapons = In("weapons.xml", "/chummer/weapons/weapon");
		private static readonly Target[] Accessories = In("weapons.xml", "/chummer/accessories/accessory");
		private static readonly Target[] WeaponMods = In("weapons.xml", "/chummer/mods/mod");
		private static readonly Target[] Gear = In("gear.xml", "/chummer/gears/gear");
		private static readonly Target[] Armor = In("armor.xml", "/chummer/armors/armor");
		private static readonly Target[] ArmorMods = In("armor.xml", "/chummer/mods/mod");
		private static readonly Target[] Cyberware = In("cyberware.xml", "/chummer/cyberwares/cyberware");
		private static readonly Target[] Bioware = In("bioware.xml", "/chummer/biowares/bioware");
		private static readonly Target[] CyberwareGrades = In("cyberware.xml", "/chummer/grades/grade");
		private static readonly Target[] BiowareGrades = In("bioware.xml", "/chummer/grades/grade");
		private static readonly Target[] Vehicles = In("vehicles.xml", "/chummer/vehicles/vehicle");
		private static readonly Target[] VehicleMods = In("vehicles.xml", "/chummer/mods/mod");
		private static readonly Target[] CritterPowers = In("critterpowers.xml", "/chummer/powers/power");
		private static readonly Target[] Critters = In("critters.xml", "/chummer/metatypes/metatype");
		private static readonly Target[] Qualities = In("qualities.xml", "/chummer/qualities/quality");
		private static readonly Target[] Programs = In("programs.xml", "/chummer/programs/program");
		private static readonly Target[] Skills = In("skills.xml", "/chummer/skills/skill");
		private static readonly Target[] SkillGroups = In("skills.xml", "/chummer/skillgroups/name");
		private static readonly Target[] Powers = In("powers.xml", "/chummer/powers/power");
		private static readonly Target[] Spells = In("spells.xml", "/chummer/spells/spell");
		private static readonly Target[] Metamagics = In("metamagic.xml", "/chummer/metamagics/metamagic");
		private static readonly Target[] Echoes = In("echoes.xml", "/chummer/echoes/echo");
		private static readonly Target[] RangeCategories = In("ranges.xml", "/chummer/ranges/range/category");

		// - the consumers query metatypes.xml first and fall back to critters.xml
		private static readonly Target[] Metatypes =
		{
			new Target("metatypes.xml", "/chummer/metatypes/metatype"),
			new Target("critters.xml", "/chummer/metatypes/metatype"),
		};

		private static readonly Target[] Metavariants =
		{
			new Target("metatypes.xml", "/chummer/metatypes/metatype/metavariants/metavariant"),
			new Target("critters.xml", "/chummer/metatypes/metatype/metavariants/metavariant"),
		};

		private static readonly Target[] MetatypeCategories =
		{
			new Target("metatypes.xml", "/chummer/categories/category"),
			new Target("critters.xml", "/chummer/categories/category"),
		};

		// - the character holds cyberware and bioware in one list and compares by name alone
		private static readonly Target[] AnyImplant = Cyberware.Concat(Bioware).ToArray();

		// - bonus targets are compared with a field of the skill, spell or weapon, not with a name list
		private static readonly Target[] GroupOfSkill = In("skills.xml", "/chummer/skills/skill/skillgroup");
		private static readonly Target[] CategoryOfSkill = In("skills.xml", "/chummer/skills/skill/category");
		private static readonly Target[] AttributeOfSkill = In("skills.xml", "/chummer/skills/skill/attribute");
		private static readonly Target[] CategoryOfSpell = In("spells.xml", "/chummer/spells/spell/category");

		// - a knowledge skill takes its category from the declared list (SkillControl.cs:364)
		private static readonly Target[] CategoryOfAnySkill =
		{
			new Target("skills.xml", "/chummer/skills/skill/category"),
			new Target("skills.xml", "/chummer/categories/category[@type = 'knowledge']"),
		};

		private static readonly Target[] CategoryOrSkillOfWeapon =
		{
			new Target("weapons.xml", "/chummer/weapons/weapon/category"),
			new Target("weapons.xml", "/chummer/weapons/weapon/useskill"),
		};

		private static string Bonus(string path)
		{
			return BonusVocabulary.BonusRootXPath + "/" + path;
		}

		private static SourceAnchor At(string file, string member, string snippet, int occurrence = 0, int of = 0)
		{
			return new SourceAnchor(file, member, snippet, occurrence, of);
		}

		private static ReferenceRule Rule(string id, SourceAnchor consumer, string sourceFile,
			string sourceXPath, Target[] targets, KeyField[] keyFields = null, char? listSeparator = null)
		{
			return new ReferenceRule(id, consumer, sourceFile, sourceXPath, keyFields ?? ByText, targets,
				listSeparator);
		}

		public static readonly IReadOnlyList<ReferenceRule> Rules = new[]
		{
			// - each Create filters by weapon category: a same-named weapon elsewhere does not count
			Rule("armor mod addweapon", At("clsEquipment.cs", "ArmorMod.Create",
				"objXmlArmorNode.SelectNodes(\"addweapon\")"),
				"armor.xml", "/chummer/mods/mod/addweapon",
				In("weapons.xml", "/chummer/weapons/weapon[starts-with(category, 'Cyberware')]")),
			Rule("bioware addweapon", At("clsEquipment.cs", "Cyberware.Create",
				"objXmlCyberware.SelectNodes(\"addweapon\")"),
				"bioware.xml", "/chummer/biowares/bioware/addweapon",
				In("weapons.xml", "/chummer/weapons/weapon[starts-with(category, 'Cyberware')]")),
			Rule("cyberware addweapon", At("clsEquipment.cs", "Cyberware.Create",
				"objXmlCyberware.SelectNodes(\"addweapon\")"),
				"cyberware.xml", "/chummer/cyberwares/cyberware/addweapon",
				In("weapons.xml", "/chummer/weapons/weapon[starts-with(category, 'Cyberware')]")),
			Rule("gear addweapon", At("clsEquipment.cs", "Gear.Create",
				"objXmlGear.SelectNodes(\"addweapon\")"),
				"gear.xml", "/chummer/gears/gear/addweapon",
				In("weapons.xml", "/chummer/weapons/weapon[category = 'Gear']")),
			Rule("quality addweapon", At("clsUnique.cs", "Quality.Create",
				"objXmlQuality.SelectNodes(\"addweapon\")"),
				"qualities.xml", "/chummer/qualities/quality/addweapon",
				In("weapons.xml", "/chummer/weapons/weapon[starts-with(category, 'Quality')]")),

			Rule("armor mods", At("clsEquipment.cs", "Armor.Create",
				"objXmlArmorNode.SelectNodes(\"mods/name\")"),
				"armor.xml", "/chummer/armors/armor/mods/name", ArmorMods),
			Rule("armor usegear", At("clsEquipment.cs", "Armor.Create",
				"objXmlArmorNode.SelectNodes(\"gears/usegear\")"),
				"armor.xml", "/chummer/armors/armor/gears/usegear", Gear),
			// - CreateChildren recurses: nested usegear entries are read too
			Rule("gear usegear", At("clsEquipment.cs", "Gear.CreateChildren",
				"objXmlGear.SelectNodes(\"gears/usegear\")", 2, 2),
				"gear.xml", "/chummer/gears/gear/gears//usegear", Gear,
				new[] { new KeyField("name", "name", false), new KeyField("category", "category", false) }),

			Rule("vehicle mods", At("clsEquipment.cs", "Vehicle.Create",
				"objXmlVehicle.SelectNodes(\"mods/name\")"),
				"vehicles.xml", "/chummer/vehicles/vehicle/mods/name", VehicleMods),
			Rule("vehicle gears", At("clsEquipment.cs", "Vehicle.Create",
				"objXmlVehicle.SelectNodes(\"gears/gear\")"),
				"vehicles.xml", "/chummer/vehicles/vehicle/gears/gear", Gear),
			Rule("vehicle weapons", At("clsEquipment.cs", "Vehicle.Create",
				"objXmlVehicle.SelectNodes(\"weapons/weapon\")"),
				"vehicles.xml", "/chummer/vehicles/vehicle/weapons/weapon", Weapons, ByNameChild),

			Rule("weapon underbarrel", At("clsEquipment.cs", "Weapon.Create",
				"objXmlWeapon.SelectSingleNode(\"underbarrel\")"),
				"weapons.xml", "/chummer/weapons/weapon/underbarrel", Weapons),
			Rule("weapon accessories", At("clsEquipment.cs", "Weapon.Create",
				"objXmlWeapon.SelectNodes(\"accessories/accessory\")"),
				"weapons.xml", "/chummer/weapons/weapon/accessories/accessory", Accessories),
			Rule("weapon mods", At("clsEquipment.cs", "Weapon.Create",
				"objXmlWeapon.SelectNodes(\"mods/mod\")"),
				"weapons.xml", "/chummer/weapons/weapon/mods/mod", WeaponMods),
			Rule("weapon useskill", At("clsEquipment.cs", "Weapon.DicePool",
				"strSkill = _strUseSkill"),
				"weapons.xml", "/chummer/weapons/weapon/useskill", Skills),
			// - a miss returns -1 and the range shows empty (clsEquipment.cs:6581, :6664)
			// - an explicit range is a claim on any weapon, melee included
			Rule("weapon range", At("clsEquipment.cs", "Weapon.Range",
				"strRangeCategory = _strRange"),
				"weapons.xml", "/chummer/weapons/weapon/range[. != '']", RangeCategories, ByTextToText),
			// - an empty range falls back as well: Create copies it verbatim (clsEquipment.cs:4287)
			// - melee weapons have no range by design, the empty display is correct for them
			// - an explicit <range /> on a Gear weapon skips the rule: see GearWeaponsWithoutRange
			Rule("weapon range by category", At("clsEquipment.cs", "Weapon.Range",
				"string strRangeCategory = _strCategory"),
				"weapons.xml",
				"/chummer/weapons/weapon[type != 'Melee' and string(range) = '' and not(category = 'Gear' and range)]/category",
				RangeCategories, ByTextToText),

			// - a missed grade falls back to "Standard" without a word (clsEquipment.cs:2327)
			Rule("bioware forcegrade", At("frmSelectCyberware.cs", "frmSelectCyberware.lstCyberware_SelectedIndexChanged",
				"cboGrade.SelectedValue = objXmlCyberware[\"forcegrade\"]"),
				"bioware.xml", "/chummer/biowares/bioware/forcegrade", BiowareGrades),
			Rule("cyberware suite grade", At("frmCreate.cs", "frmCreate.AddCyberwareSuite",
				"ConvertToCyberwareGrade(objXmlSuite[\"grade\"]"),
				"cyberware.xml", "/chummer/suites/suite/grade", CyberwareGrades),
			// - CreateSuiteCyberware recurses into the children (frmCreate.cs:20272)
			Rule("cyberware suite items", At("frmCreate.cs", "frmCreate.AddCyberwareSuite",
				"\"/chummer/\" + strType + \"s/\" + strType"),
				"cyberware.xml", "/chummer/suites/suite/cyberwares//cyberware", Cyberware, ByNameChild),

			Rule("critter powers", At("frmMetatype.cs", "frmMetatype.cboCategory_SelectedIndexChanged",
				"objXmlCritter.SelectNodes(\"powers/power\")"),
				"critters.xml", "/chummer/metatypes/metatype/powers/power", CritterPowers),
			Rule("critter optional powers", At("frmSelectCritterPower.cs", "frmSelectCritterPower.cboCategory_SelectedIndexChanged",
				"SelectNodes(\"optionalpowers/power\")"),
				"critters.xml", "/chummer/metatypes/metatype/optionalpowers/power", CritterPowers),
			Rule("critter metavariant powers", At("frmMetatype.cs", "frmMetatype.cboCategory_SelectedIndexChanged",
				"objXmlMetavariant.SelectNodes(\"powers/power\")"),
				"critters.xml", "/chummer/metatypes/metatype/metavariants/metavariant/powers/power", CritterPowers),
			Rule("critter positive qualities", At("frmMetatype.cs", "frmMetatype.cboCategory_SelectedIndexChanged",
				"objXmlMetatype.SelectNodes(\"qualities/positive/quality\")"),
				"critters.xml", "/chummer/metatypes/metatype/qualities/positive/quality", Qualities),
			Rule("critter negative qualities", At("frmMetatype.cs", "frmMetatype.cboCategory_SelectedIndexChanged",
				"objXmlMetatype.SelectNodes(\"qualities/negative/quality\")"),
				"critters.xml", "/chummer/metatypes/metatype/qualities/negative/quality", Qualities),
			Rule("critter complex forms", At("frmMetatype.cs", "frmMetatype.cboCategory_SelectedIndexChanged",
				"objXmlCritter.SelectNodes(\"complexforms/complexform\")"),
				"critters.xml", "/chummer/metatypes/metatype/complexforms/complexform", Programs),
			// - an empty entry is allowed by its category attribute alone (frmSelectProgram.cs:105)
			Rule("critter optional complex forms", At("frmSelectProgram.cs", "frmSelectProgram.frmSelectProgram_Load",
				"SelectNodes(\"optionalcomplexforms/complexform\")"),
				"critters.xml", "/chummer/metatypes/metatype/optionalcomplexforms/complexform[. != '']", Programs),
			Rule("critter gears", At("frmMetatype.cs", "frmMetatype.cboCategory_SelectedIndexChanged",
				"objXmlCritter.SelectNodes(\"gears/gear\")"),
				"critters.xml", "/chummer/metatypes/metatype/gears/gear", Gear),
			// - "Exotic" names take their own branch and become a new skill: next rule
			Rule("critter skills", At("frmMetatype.cs", "frmMetatype.cboCategory_SelectedIndexChanged",
				"objXmlCritter.SelectNodes(\"skills/skill\")"),
				"critters.xml", "/chummer/metatypes/metatype/skills/skill[not(contains(., 'Exotic'))]", Skills),
			// - the new skill looks up its category and translation by name
			Rule("critter exotic skills", At("clsUnique.cs", "Skill.Print",
				"objSkillDoc.SelectSingleNode(\"/chummer/skills/skill[name = \\\"\" + _strName"),
				"critters.xml", "/chummer/metatypes/metatype/skills/skill[contains(., 'Exotic')]", Skills),
			Rule("critter skill groups", At("frmMetatype.cs", "frmMetatype.cboCategory_SelectedIndexChanged",
				"objXmlCritter.SelectNodes(\"skills/group\")"),
				"critters.xml", "/chummer/metatypes/metatype/skills/group", SkillGroups, ByTextToText),
			// - stored unchecked, but SkillControl.cs:364 only offers the declared knowledge categories
			// - all three critter loaders read @category unguarded: a missing one fails as unresolved
			Rule("critter knowledge categories", At("frmMetatype.cs", "frmMetatype.cboCategory_SelectedIndexChanged",
				"objXmlSkill.Attributes[\"category\"].InnerText"),
				"critters.xml", "/chummer/metatypes/metatype/skills/knowledge",
				In("skills.xml", "/chummer/categories/category[@type = 'knowledge']"),
				new[] { new KeyField("@category", ".", false) }),

			Rule("metatype powers", At("frmMetatype.cs", "frmMetatype.cboCategory_SelectedIndexChanged",
				"objXmlCritter.SelectNodes(\"powers/power\")"),
				"metatypes.xml", "/chummer/metatypes/metatype/powers/power", CritterPowers),
			Rule("metatype optional powers", At("frmSelectCritterPower.cs", "frmSelectCritterPower.cboCategory_SelectedIndexChanged",
				"SelectNodes(\"optionalpowers/power\")"),
				"metatypes.xml", "/chummer/metatypes/metatype/optionalpowers/power", CritterPowers),
			Rule("metavariant powers", At("frmMetatype.cs", "frmMetatype.cboCategory_SelectedIndexChanged",
				"objXmlMetavariant.SelectNodes(\"powers/power\")"),
				"metatypes.xml", "/chummer/metatypes/metatype/metavariants/metavariant/powers/power", CritterPowers),
			Rule("metatype positive qualities", At("frmMetatype.cs", "frmMetatype.cboCategory_SelectedIndexChanged",
				"objXmlMetatype.SelectNodes(\"qualities/positive/quality\")"),
				"metatypes.xml", "/chummer/metatypes/metatype/qualities/positive/quality", Qualities),
			Rule("metatype negative qualities", At("frmMetatype.cs", "frmMetatype.cboCategory_SelectedIndexChanged",
				"objXmlMetatype.SelectNodes(\"qualities/negative/quality\")"),
				"metatypes.xml", "/chummer/metatypes/metatype/qualities/negative/quality", Qualities),
			Rule("metavariant positive qualities", At("frmMetatype.cs", "frmMetatype.cboCategory_SelectedIndexChanged",
				"objXmlMetavariant.SelectNodes(\"qualities/positive/quality\")"),
				"metatypes.xml", "/chummer/metatypes/metatype/metavariants/metavariant/qualities/positive/quality", Qualities),
			Rule("metavariant negative qualities", At("frmMetatype.cs", "frmMetatype.cboCategory_SelectedIndexChanged",
				"objXmlMetavariant.SelectNodes(\"qualities/negative/quality\")"),
				"metatypes.xml", "/chummer/metatypes/metatype/metavariants/metavariant/qualities/negative/quality", Qualities),
			Rule("metatype positive quality restriction", At("frmSelectQuality.cs", "frmSelectQuality.BuildQualityList",
				"\"qualityrestriction/\""),
				"metatypes.xml", "/chummer/metatypes/metatype/qualityrestriction/positive/quality", Qualities),
			Rule("metatype negative quality restriction", At("frmSelectQuality.cs", "frmSelectQuality.BuildQualityList",
				"\"qualityrestriction/\""),
				"metatypes.xml", "/chummer/metatypes/metatype/qualityrestriction/negative/quality", Qualities),

			Rule("vessel powers", At("frmCareer.cs", "frmCareer.mnuSpecialPossessInanimate_Click",
				"objSelected.SelectNodes(\"powers/power\")"),
				"vessels.xml", "/chummer/metatypes/metatype/powers/power", CritterPowers),
			Rule("tradition spirits", At("SpiritControl.cs", "SpiritControl.RebuildSpiritList",
				"\"\\\"]/spirits/spirit\""),
				"traditions.xml", "/chummer/traditions/tradition/spirits/spirit", Critters),
			Rule("stream sprites", At("SpiritControl.cs", "SpiritControl.RebuildSpiritList",
				"\"\\\"]/spirits/spirit\""),
				"streams.xml", "/chummer/traditions/tradition/spirits/spirit", Critters),

			Rule("quality powers", At("frmCreate.cs", "frmCreate.cmdAddQuality_Click",
				"objXmlQuality.SelectNodes(\"powers/power\")", 2, 2),
				"qualities.xml", "/chummer/qualities/quality/powers/power", CritterPowers),
			Rule("quality addqualities", At("frmCreate.cs", "frmCreate.cmdAddQuality_Click",
				"objXmlQuality.SelectNodes(\"addqualities/addquality\")", 2, 2),
				"qualities.xml", "/chummer/qualities/quality/addqualities/addquality", Qualities),
			Rule("quality latentsource", At("frmCareer.cs", "frmCareer.cmdSwapQuality_Click",
				"objXmlQuality[\"latentsource\"].InnerText == objQuality.Name"),
				"qualities.xml", "/chummer/qualities/quality/latentsource", Qualities),

			// - a requirement naming nothing can never be met
			// - a missed required name or metatype category also crashes the hint text on null
			Rule("quality forbidden quality", At("frmSelectQuality.cs", "frmSelectQuality.RequirementMet",
				"objXmlForbidden.Name == \"quality\""),
				"qualities.xml", "/chummer/qualities/quality/forbidden/oneof/quality", Qualities),
			Rule("quality forbidden metatype", At("frmSelectQuality.cs", "frmSelectQuality.RequirementMet",
				"objXmlForbidden.Name == \"metatype\""),
				"qualities.xml", "/chummer/qualities/quality/forbidden/oneof/metatype", Metatypes),
			Rule("quality forbidden metatype category", At("frmSelectQuality.cs", "frmSelectQuality.RequirementMet",
				"objXmlForbidden.Name == \"metatypecategory\""),
				"qualities.xml", "/chummer/qualities/quality/forbidden/oneof/metatypecategory", MetatypeCategories,
				ByTextToText),
			Rule("quality requires one quality", At("frmSelectQuality.cs", "frmSelectQuality.RequirementMet",
				"objXmlRequired.Name == \"quality\"", 1, 2),
				"qualities.xml", "/chummer/qualities/quality/required/oneof/quality", Qualities),
			Rule("quality requires one metatype", At("frmSelectQuality.cs", "frmSelectQuality.RequirementMet",
				"objXmlRequired.Name == \"metatype\"", 1, 2),
				"qualities.xml", "/chummer/qualities/quality/required/oneof/metatype", Metatypes),
			Rule("quality requires one metatype category", At("frmSelectQuality.cs", "frmSelectQuality.RequirementMet",
				"objXmlRequired.Name == \"metatypecategory\"", 1, 2),
				"qualities.xml", "/chummer/qualities/quality/required/oneof/metatypecategory", MetatypeCategories,
				ByTextToText),
			Rule("quality requires one metavariant", At("frmSelectQuality.cs", "frmSelectQuality.RequirementMet",
				"objXmlRequired.Name == \"metavariant\"", 1, 2),
				"qualities.xml", "/chummer/qualities/quality/required/oneof/metavariant", Metavariants),
			Rule("quality requires all qualities", At("frmSelectQuality.cs", "frmSelectQuality.RequirementMet",
				"objXmlRequired.Name == \"quality\"", 2, 2),
				"qualities.xml", "/chummer/qualities/quality/required/allof/quality", Qualities),
			Rule("quality requires all metatypes", At("frmSelectQuality.cs", "frmSelectQuality.RequirementMet",
				"objXmlRequired.Name == \"metatype\"", 2, 2),
				"qualities.xml", "/chummer/qualities/quality/required/allof/metatype", Metatypes),
			Rule("quality requires all skills", At("frmSelectQuality.cs", "frmSelectQuality.RequirementMet",
				"objXmlRequired.Name == \"skill\"", 2, 2),
				"qualities.xml", "/chummer/qualities/quality/required/allof/skill", Skills, ByNameChild),
			Rule("quality requires all cyberware", At("frmSelectQuality.cs", "frmSelectQuality.RequirementMet",
				"objXmlRequired.SelectNodes(\"cyberware\")", 2, 2),
				"qualities.xml", "/chummer/qualities/quality/required/allof/cyberwares/cyberware", AnyImplant),
			Rule("quality requires all bioware", At("frmSelectQuality.cs", "frmSelectQuality.RequirementMet",
				"objXmlRequired.SelectNodes(\"bioware\")", 2, 2),
				"qualities.xml", "/chummer/qualities/quality/required/allof/cyberwares/bioware", AnyImplant),
			Rule("quality requires all cyberware plugins", At("frmSelectQuality.cs", "frmSelectQuality.RequirementMet",
				"objXmlRequired.SelectNodes(\"cyberwareplugin\")", 2, 2),
				"qualities.xml", "/chummer/qualities/quality/required/allof/cyberwares/cyberwareplugin", AnyImplant),

			Rule("power requires all qualities", At("frmSelectPower.cs", "frmSelectPower.AcceptForm",
				"objXmlPower.SelectNodes(\"required/allof/quality\")"),
				"powers.xml", "/chummer/powers/power/required/allof/quality", Qualities),
			Rule("power requires one quality", At("frmSelectPower.cs", "frmSelectPower.AcceptForm",
				"objXmlPower.SelectNodes(\"required/oneof/quality\")"),
				"powers.xml", "/chummer/powers/power/required/oneof/quality", Qualities),
			Rule("metamagic requires all metamagics", At("frmSelectMetamagic.cs", "frmSelectMetamagic.RequirementMet",
				"SelectNodes(\"required/allof/metamagic\")"),
				"metamagic.xml", "/chummer/metamagics/metamagic/required/allof/metamagic", Metamagics),
			Rule("metamagic requires all metatypes", At("frmSelectMetamagic.cs", "frmSelectMetamagic.RequirementMet",
				"SelectNodes(\"required/allof/metatype\")", 2, 2),
				"metamagic.xml", "/chummer/metamagics/metamagic/required/allof/metatype", Metatypes),
			Rule("metamagic requires all qualities", At("frmSelectMetamagic.cs", "frmSelectMetamagic.RequirementMet",
				"SelectNodes(\"required/allof/quality\")", 2, 2),
				"metamagic.xml", "/chummer/metamagics/metamagic/required/allof/quality", Qualities),
			Rule("echo requires all echoes", At("frmSelectMetamagic.cs", "frmSelectMetamagic.RequirementMet",
				"SelectNodes(\"required/allof/echo\")"),
				"echoes.xml", "/chummer/echoes/echo/required/allof/echo", Echoes),

			Rule("pack positive qualities", At("frmCreate.cs", "frmCreate.AddPACKSKit",
				"objXmlKit.SelectNodes(\"qualities/positive/quality\")"),
				"packs.xml", "/chummer/packs/pack/qualities/positive/quality", Qualities),
			Rule("pack skills", At("frmCreate.cs", "frmCreate.AddPACKSKit",
				"objXmlKit.SelectNodes(\"skills/skill\")"),
				"packs.xml", "/chummer/packs/pack/skills/skill", Skills, ByNameChild),
			Rule("pack skill groups", At("frmCreate.cs", "frmCreate.AddPACKSKit",
				"objXmlKit.SelectNodes(\"skills/skillgroup\")"),
				"packs.xml", "/chummer/packs/pack/skills/skillgroup", SkillGroups,
				new[] { new KeyField("name", ".", false) }),
			Rule("pack powers", At("frmCreate.cs", "frmCreate.AddPACKSKit",
				"objXmlKit.SelectNodes(\"powers/power\")"),
				"packs.xml", "/chummer/packs/pack/powers/power", Powers, ByNameChild),
			Rule("pack programs", At("frmCreate.cs", "frmCreate.AddPACKSKit",
				"objXmlKit.SelectNodes(\"programs/program\")"),
				"packs.xml", "/chummer/packs/pack/programs/program", Programs, ByNameChild),
			Rule("pack spells", At("frmCreate.cs", "frmCreate.AddPACKSKit",
				"objXmlKit.SelectNodes(\"spells/spell\")"),
				"packs.xml", "/chummer/packs/pack/spells/spell", Spells),
			Rule("pack armor", At("frmCreate.cs", "frmCreate.AddPACKSKit",
				"objXmlKit.SelectNodes(\"armors/armor\")"),
				"packs.xml", "/chummer/packs/pack/armors/armor", Armor, ByNameChild),
			Rule("pack armor mods", At("frmCreate.cs", "frmCreate.AddPACKSKit",
				"objXmlArmor.SelectNodes(\"mods/mod\")"),
				"packs.xml", "/chummer/packs/pack/armors/armor/mods/mod", ArmorMods, ByNameChild),
			Rule("pack weapons", At("frmCreate.cs", "frmCreate.AddPACKSKit",
				"objXmlKit.SelectNodes(\"weapons/weapon\")", 2, 2),
				"packs.xml", "/chummer/packs/pack/weapons/weapon", Weapons, ByNameChild),
			Rule("pack weapon accessories", At("frmCreate.cs", "frmCreate.AddPACKSKit",
				"objXmlWeapon.SelectNodes(\"accessories/accessory\")", 1, 2),
				"packs.xml", "/chummer/packs/pack/weapons/weapon/accessories/accessory", Accessories, ByNameChild),
			Rule("pack cyberware", At("frmCreate.cs", "frmCreate.AddPACKSKit",
				"objXmlKit.SelectNodes(\"cyberwares/cyberware\")", 2, 2),
				"packs.xml", "/chummer/packs/pack/cyberwares/cyberware", Cyberware, ByNameChild),
			Rule("pack cyberware children", At("frmCreate.cs", "frmCreate.AddPACKSKit",
				"objXmlCyberware.SelectNodes(\"cyberwares/cyberware\")"),
				"packs.xml", "/chummer/packs/pack/cyberwares/cyberware/cyberwares/cyberware", Cyberware, ByNameChild),
			Rule("pack cyberware grade", At("frmCreate.cs", "frmCreate.AddPACKSKit",
				"ConvertToCyberwareGrade(objXmlCyberware[\"grade\"]"),
				"packs.xml", "/chummer/packs/pack/cyberwares/cyberware/grade", CyberwareGrades),
			Rule("pack bioware", At("frmCreate.cs", "frmCreate.AddPACKSKit",
				"objXmlKit.SelectNodes(\"biowares/bioware\")", 2, 2),
				"packs.xml", "/chummer/packs/pack/biowares/bioware", Bioware, ByNameChild),
			Rule("pack bioware grade", At("frmCreate.cs", "frmCreate.AddPACKSKit",
				"ConvertToCyberwareGrade(objXmlBioware[\"grade\"]"),
				"packs.xml", "/chummer/packs/pack/biowares/bioware/grade", BiowareGrades),
			// - AddPACKSGear narrows by category only when the entry has one
			// - every gear list it is called on, each with its recursion into child gear
			Rule("pack gear", At("frmCreate.cs", "frmCreate.AddPACKSGear",
				"objXmlGear[\"category\"] != null"),
				"packs.xml", "/chummer/packs/pack/gears//gear | /chummer/packs/pack/armors/armor/gears//gear"
					+ " | /chummer/packs/pack/weapons/weapon/accessories/accessory/gears//gear"
					+ " | /chummer/packs/pack/cyberwares/cyberware/gears//gear"
					+ " | /chummer/packs/pack/cyberwares/cyberware/cyberwares/cyberware/gears//gear"
					+ " | /chummer/packs/pack/vehicles/vehicle/gears/gear/gears//gear", Gear,
				new[] { new KeyField("name", "name", false), new KeyField("category", "category", true) }),
			Rule("pack vehicles", At("frmCreate.cs", "frmCreate.AddPACKSKit",
				"objXmlKit.SelectNodes(\"vehicles/vehicle\")", 2, 2),
				"packs.xml", "/chummer/packs/pack/vehicles/vehicle", Vehicles, ByNameChild),
			Rule("pack vehicle mods", At("frmCreate.cs", "frmCreate.AddPACKSKit",
				"objXmlVehicle.SelectNodes(\"mods/mod\")"),
				"packs.xml", "/chummer/packs/pack/vehicles/vehicle/mods/mod", VehicleMods, ByNameChild),
			// - unlike pack gear, the vehicle's own gear is looked up by name alone
			Rule("pack vehicle gear", At("frmCreate.cs", "frmCreate.AddPACKSKit",
				"objXmlVehicle.SelectNodes(\"gears/gear\")"),
				"packs.xml", "/chummer/packs/pack/vehicles/vehicle/gears/gear", Gear, ByNameChild),
			Rule("pack vehicle weapons", At("frmCreate.cs", "frmCreate.AddPACKSKit",
				"objXmlVehicle.SelectNodes(\"weapons/weapon\")"),
				"packs.xml", "/chummer/packs/pack/vehicles/vehicle/weapons/weapon", Weapons, ByNameChild),
			Rule("pack vehicle weapon accessories", At("frmCreate.cs", "frmCreate.AddPACKSKit",
				"objXmlWeapon.SelectNodes(\"accessories/accessory\")", 2, 2),
				"packs.xml", "/chummer/packs/pack/vehicles/vehicle/weapons/weapon/accessories/accessory", Accessories,
				ByNameChild),

			// - the handlers store the name as is: the consumer is where the improvement is summed
			// - a miss there is a bonus or penalty that never applies, without a word
			Rule("bonus specificskill", At("clsUnique.cs", "Skill.RatingModifiers",
				"ImprovementType.Skill && objImprovement.ImprovedName == _strName", 1, 2),
				AnyFile, Bonus("specificskill"), Skills, ByNameChild),
			Rule("bonus skillgroup", At("clsUnique.cs", "Skill.RatingModifiers",
				"ImprovementType.SkillGroup && objImprovement.ImprovedName == _strSkillGroup"),
				AnyFile, Bonus("skillgroup"), GroupOfSkill, ByNameChildToText),
			Rule("bonus skillcategory", At("clsUnique.cs", "Skill.RatingModifiers",
				"ImprovementType.SkillCategory && objImprovement.ImprovedName == _strSkillCategory"),
				AnyFile, Bonus("skillcategory"), CategoryOfAnySkill, ByNameChildToText),
			// - the consumer's substring test also accepts an exact name: the rule is the stricter one
			Rule("bonus skillcategory exclude", At("clsUnique.cs", "Skill.RatingModifiers",
				"!objImprovement.Exclude.Contains(_strName)", 2, 3),
				AnyFile, Bonus("skillcategory/exclude"), Skills),
			Rule("bonus skillattribute", At("clsUnique.cs", "Skill.RatingModifiers",
				"ImprovementType.SkillAttribute && objImprovement.ImprovedName == _strAttribute"),
				AnyFile, Bonus("skillattribute"), AttributeOfSkill, ByNameChildToText),
			Rule("bonus skillattribute exclude", At("clsUnique.cs", "Skill.RatingModifiers",
				"!objImprovement.Exclude.Contains(_strName)", 3, 3),
				AnyFile, Bonus("skillattribute/exclude"), Skills),
			// - the "Cyberware " + name form is left out: no value needs it
			Rule("bonus weaponcategorydv", At("clsEquipment.cs", "Weapon.CalculatedDamage",
				"ImprovementType.WeaponCategoryDV && objImprovement.Enabled && (objImprovement.ImprovedName == _strCategory"),
				AnyFile, Bonus("weaponcategorydv"), CategoryOrSkillOfWeapon, ByNameChildToText),
			Rule("bonus spellcategory", At("clsUnique.cs", "Spell.DicePool",
				"ValueOf(Improvement.ImprovementType.SpellCategory, false, _strCategory)"),
				AnyFile, Bonus("spellcategory"), CategoryOfSpell, ByNameChildToText),

			// - the pickers filter skills.xml and spells.xml: a miss empties the list or filters nothing
			Rule("bonus selectskill skillgroup", At("frmSelectSkill.cs", "frmSelectSkill.frmSelectSkill_Load",
				"+ _strIncludeSkillGroup +"),
				AnyFile, Bonus("selectskill/@skillgroup"), GroupOfSkill, ByTextToText),
			Rule("bonus selectskill skillcategory", At("frmSelectSkill.cs", "frmSelectSkill.frmSelectSkill_Load",
				"+ _strIncludeCategory +"),
				AnyFile, Bonus("selectskill/@skillcategory"), CategoryOfSkill, ByTextToText),
			Rule("bonus selectskill excludecategory", At("frmSelectSkill.cs", "frmSelectSkill.frmSelectSkill_Load",
				"_strExcludeCategory.Split(',')"),
				AnyFile, Bonus("selectskill/@excludecategory"), CategoryOfSkill, ByTextToText, ','),
			Rule("bonus selectskillgroup excludecategory", At("frmSelectSkillGroup.cs", "frmSelectSkillGroup.frmSelectSkillGroup_Load",
				"_strExcludeCategory.Split(',')"),
				AnyFile, Bonus("selectskillgroup/@excludecategory"), CategoryOfSkill, ByTextToText, ','),
			Rule("bonus selectspell category", At("frmSelectSpell.cs", "frmSelectSpell.frmSelectSpell_Load",
				"+ _strLimitCategory +"),
				AnyFile, Bonus("selectspell/@category"), CategoryOfSpell, ByTextToText),
		};
	}
}
