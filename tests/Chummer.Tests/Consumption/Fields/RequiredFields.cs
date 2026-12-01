using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml;
using Chummer.Tests.Domain;
using Chummer.Tests.Kernel;

namespace Chummer.Tests.Consumption.Fields
{
	// - a field a Create dereferences unguarded is a crash on the click that adds its entry
	public static class RequiredFields
	{
		// - per entity type, the elements its Create dereferences unguarded, cited to the exact lines
		// - the empty catch is the only optionality marker the code has
		// - hand-derived, not parsed from C#: telling real guards from guard-shaped reads takes judgement
		private static readonly Lazy<IReadOnlyList<RequiredFieldRule>> DeclaredRules =
			new Lazy<IReadOnlyList<RequiredFieldRule>>(() => new[]
		{
			// clsUnique.cs:1036-1051
			Rule("Quality",
				"name", "bp", "category", "source", "page"),
			// clsUnique.cs:3565-3576
			Rule("Spell",
				"name", "descriptor", "category", "type", "range", "damage", "duration", "dv",
				"source", "page"),
			// clsUnique.cs:4732-4734
			Rule("Metamagic",
				"name", "source", "page"),
			Rule("Echo",
				"name", "source", "page"),
			// - clsUnique.cs:5582-5589, with <maxrating> present-but-empty allowed (:5589 tests for "")
			Rule("TechProgram",
				"name", "category", "source", "page", "capacity", "skill", "maxrating"),
			// clsUnique.cs:6172-6176, same empty-but-present <maxrating> as above
			Rule("TechProgramOption",
				"name", "source", "page", "maxrating"),
			// clsUnique.cs:6535-6537
			Rule("MartialArt",
				"name", "source", "page"),
			// clsUnique.cs:6781
			Rule("MartialArtAdvantage",
				"name"),
			// clsUnique.cs:6932-6934
			Rule("MartialArtManeuver",
				"name", "source", "page"),
			// clsUnique.cs:7539-7546
			Rule("CritterPower",
				"name", "category", "type", "action", "range", "duration", "source", "page"),
			// clsEquipment.cs:82-92
			Rule("ArmorMod",
				"name", "category", "armorcapacity", "b", "i", "maxrating", "avail", "cost",
				"source", "page"),
			// - clsEquipment.cs:946-953, plus :977 reading <cost> unguarded to test it for a variable price
			Rule("Armor",
				"name", "category", "b", "i", "armorcapacity", "avail", "cost", "source", "page"),
			// clsEquipment.cs:2364-2375, plus :2450 reading <cost> unguarded
			Rule("Cyberware",
				"name", "category", "ess", "capacity", "avail", "cost", "source", "page"),
			Rule("Bioware",
				"name", "category", "ess", "capacity", "avail", "cost", "source", "page"),
			// clsEquipment.cs:4235-4261
			Rule("Weapon",
				"name", "category", "type", "reach", "damage", "ap", "mode", "ammo", "rc",
				"avail", "cost", "source", "page"),
			// clsEquipment.cs:7246-7257
			Rule("WeaponAccessory",
				"name", "avail", "cost", "source", "page"),
			// clsEquipment.cs:7927-7938
			Rule("WeaponMod",
				"name", "slots", "avail", "cost", "source", "page"),
			// clsEquipment.cs:8863-8868
			Rule("Lifestyle",
				"name", "cost", "dice", "multiplier", "source", "page"),
			// clsEquipment.cs:9552-9665
			Rule("Gear",
				"name", "category", "avail", "rating", "source", "page"),
			// - clsEquipment.cs:11952-11996, the Gear fields plus <response>/<signal>
			// - the base class reads those two in a try, this override reads them unguarded
			Rule("Commlink",
				"name", "category", "avail", "rating", "source", "page", "response", "signal"),
			// - clsEquipment.cs:12819-12856, likewise with <firewall>/<system> as the unguarded pair
			Rule("OperatingSystem",
				"name", "category", "avail", "rating", "source", "page", "firewall", "system"),
			// clsEquipment.cs:13336-13437
			Rule("VehicleMod",
				"name", "category", "slots", "avail", "source", "page"),
			// clsEquipment.cs:14406-14425
			Rule("Vehicle",
				"name", "category", "handling", "accel", "speed", "pilot", "body", "armor",
				"sensor", "avail", "cost", "source", "page"),

			// - nested reference nodes a Create walks, held to the fields it reads off them
			// - clsEquipment.cs:9935 resolves a child by name AND category, then recurses (:9968)
			// - descendant axis: one anchored depth would leave deeper <usegear> nodes unchecked
			Reference("Gear child <usegear> reference", "gear.xml",
				"/chummer/gears/gear//gears/usegear",
				"name", "category"),
			// - clsEquipment.cs:9827-9828, a second child shape read in place rather than resolved
			Reference("Gear child <gear> reference", "gear.xml",
				"/chummer/gears/gear/gears/gear",
				"name", "category"),
			// clsEquipment.cs:14540
			Reference("Vehicle built-in weapon reference", "vehicles.xml",
				"/chummer/vehicles/vehicle/weapons/weapon",
				"name"),
			// - clsEquipment.cs:14595 and :14617 guard the wrapper but not the <name> inside
			// - no vehicle uses either today, so both rules match nothing
			// - declared anyway: the first entry to reach the live path must not arrive unchecked
			Reference("Vehicle built-in weapon accessory reference", "vehicles.xml",
				"/chummer/vehicles/vehicle/weapons/weapon/accessories/accessory",
				"name"),
			Reference("Vehicle built-in weapon mod reference", "vehicles.xml",
				"/chummer/vehicles/vehicle/weapons/weapon/mods/mod",
				"name"),

			// - clsEquipment.cs:4346 reads <mount> only while a weapon builds the accessory in
			// - required of a referenced accessory and of no other
			// - the node-set comparison is true when any weapon's reference matches the <name>
			Reference("WeaponAccessory built into a weapon", "weapons.xml",
				"/chummer/accessories/accessory[name = /chummer/weapons/weapon/accessories/accessory]",
				"mount"),
		});

		private static RequiredFieldRule Rule(string entity, params string[] requiredFields)
		{
			EntityType type = EntityTypes.Named(entity);
			return new RequiredFieldRule(type.Name, type.FileName, type.ItemXPath, requiredFields);
		}

		// - a node a Create walks, not an entity type: it has no Create of its own
		private static RequiredFieldRule Reference(string name, string fileName, string itemXPath,
			params string[] requiredFields)
		{
			EnsureNotAnEntityType(name);
			return new RequiredFieldRule(name, fileName, itemXPath, requiredFields);
		}

		// - a type declared as a reference would drift from the registry's file and XPath unseen
		// - public: no real declaration reaches the throw, only a test can
		public static void EnsureNotAnEntityType(string name)
		{
			if (EntityTypes.All.Any(type => string.Equals(type.Name, name, StringComparison.Ordinal)))
				throw new InvalidOperationException("'" + name + "' is an entity type: declare it with Rule, not Reference.");
		}

		// One entity type's required-field rule, as read off its Create method.
		public sealed class RequiredFieldRule
		{
			public RequiredFieldRule(string entity, string fileName, string itemXPath,
				IReadOnlyList<string> requiredFields)
			{
				Entity = entity;
				FileName = fileName;
				ItemXPath = itemXPath;
				RequiredFields = requiredFields;
			}

			// - the theory's case id, so a failure names the class whose Create is the reason
			// - unique on purpose: file-sharing entities would collide and xUnit would drop a case
			public string Entity { get; }

			public string FileName { get; }

			public string ItemXPath { get; }

			public IReadOnlyList<string> RequiredFields { get; }
		}

		// One entry that is missing a field its Create would dereference.
		public sealed class MissingField
		{
			public MissingField(string itemName, string field)
			{
				ItemName = itemName;
				Field = field;
			}

			public string ItemName { get; }

			public string Field { get; }
		}

		public sealed class RequiredFieldContract
		{
			public RequiredFieldContract(RequiredFieldRule rule, string filePath, int itemCount,
				IReadOnlyList<MissingField> missingFields)
			{
				Rule = rule;
				FilePath = filePath;
				ItemCount = itemCount;
				MissingFields = missingFields;
			}

			public RequiredFieldRule Rule { get; }

			public string FilePath { get; }

			// - kept so a rule that stops matching anything is visible without reparsing
			public int ItemCount { get; }

			public IReadOnlyList<MissingField> MissingFields { get; }
		}

		public static IEnumerable<object[]> Entities()
		{
			return CachedContracts.Value
				.Select(contract => new object[] { contract.Rule.Entity });
		}

		public static RequiredFieldContract ContractFor(string entity)
		{
			return CachedContractsByEntity.Value[entity];
		}

		public static IEnumerable<object[]> PackEntities()
		{
			return PackFiles.Paired()
				.SelectMany(file => PackContractsIn(file.FilePath))
				.Select(contract => new object[] { contract.FilePath, contract.Rule.Entity });
		}

		public static RequiredFieldContract PackContractFor(string packPath, string entity)
		{
			return PackContractsIn(packPath)
				.Single(contract => string.Equals(contract.Rule.Entity, entity, StringComparison.Ordinal));
		}

		// - only rules that reach an entry: the rest would be always-green cases
		private static IEnumerable<RequiredFieldContract> PackContractsIn(string packPath)
		{
			return ContractsIn(PackFiles.For(packPath).BaseFileName, packPath,
					Xml.Load(packPath))
				.Where(contract => contract.ItemCount > 0);
		}

		// - every declared rule, matched or not, for the guards that watch the table itself
		public static IReadOnlyList<RequiredFieldRule> Rules => DeclaredRules.Value;

		// - the rule table drifts permissive only: a dropped field stays green, nobody checks it
		// - so this hashes, per class, every read of the Create parameter plus the try/catch around it
		// - a changed hash means the rule wants re-deriving against the changed method
		public static IReadOnlyDictionary<string, string> EntityCreateFingerprints()
		{
			Dictionary<string, string> fingerprints = new Dictionary<string, string>(StringComparer.Ordinal);

			foreach (SourceCorpus.SourceFile file in SourceCorpus.Files)
			{
				foreach (KeyValuePair<string, string> entry in FingerprintsIn(file.Source))
					AddFingerprint(fingerprints, entry.Key, entry.Value);
			}

			return fingerprints;
		}

		// - public so the detection tests can drive it with hand-built source
		// - the real methods only show today's hashes, never that a deleted read would change one
		public static IReadOnlyDictionary<string, string> FingerprintsIn(SourceLines source)
		{
			Dictionary<string, string> fingerprints = new Dictionary<string, string>(StringComparer.Ordinal);

			foreach (EntityTypes.CreateMethod method in EntityTypes.CreateMethodsIn(source))
			{
				AddFingerprint(fingerprints, method.ClassName,
					SourceLines.Fingerprint(NodeReadsIn(source, method.LineIndex, method.Parameter)));
			}

			return fingerprints;
		}

		// - the class name is the pinned table's key, so a second Create would silently shadow the first
		private static void AddFingerprint(Dictionary<string, string> fingerprints, string className,
			string fingerprint)
		{
			if (fingerprints.ContainsKey(className))
			{
				throw new InvalidOperationException(
					className + " declares more than one Create(XmlNode ...). The "
					+ "fingerprint is keyed by class, so one of them would go unwatched.");
			}

			fingerprints.Add(className, fingerprint);
		}

		// - the lines inside one Create that its required-field rule was read off
		// - extent by brace depth: a nested type or lambda cannot end the method early
		private static IEnumerable<string> NodeReadsIn(SourceLines source, int signatureLine, string parameter)
		{
			Regex read = new Regex(@"\b" + Regex.Escape(parameter) + @"\s*\[");

			return source.BlockFrom(signatureLine).Code
				.Select(line => line.Trim())
				.Where(line => read.IsMatch(line) || line == "try" || line.StartsWith("catch", StringComparison.Ordinal))
				.Select(line => Regex.Replace(line, @"\s+", " "));
		}

		public static IReadOnlyList<RequiredFieldContract> Contracts =>
			CachedContracts.Value;

		private static readonly Lazy<IReadOnlyList<RequiredFieldContract>> CachedContracts =
			new Lazy<IReadOnlyList<RequiredFieldContract>>(BuildContracts);

		private static readonly Lazy<IReadOnlyDictionary<string, RequiredFieldContract>>
			CachedContractsByEntity =
				new Lazy<IReadOnlyDictionary<string, RequiredFieldContract>>(
					() => CachedContracts.Value.ToDictionary(
						contract => contract.Rule.Entity, StringComparer.Ordinal));

		private static IReadOnlyList<RequiredFieldContract> BuildContracts()
		{
			EnsureEntityNamesAreUnique(DeclaredRules.Value);

			RequiredFieldContract[] contracts = RuleCorpus.Files
				.SelectMany(file => file.Slice<IReadOnlyList<RequiredFieldContract>>())
				.ToArray();

			EnsureEveryRuleWasEvaluated(DeclaredRules.Value, contracts);

			return contracts;
		}

		// - a reference name must not collide with a type name either
		public static void EnsureEntityNamesAreUnique(IEnumerable<RequiredFieldRule> declared)
		{
			CaseIds.EnsureUnique(declared.Select(rule => rule.Entity),
				"These required-field rules share a name, so one of them would stop being checked");
		}

		// - a mistyped file name produces no contract, no theory case and no failure
		// - one entity type's whole contract then stops being checked while the run stays green
		// - public: no real run reaches the throw, only a test can
		public static void EnsureEveryRuleWasEvaluated(IEnumerable<RequiredFieldRule> declared,
			IEnumerable<RequiredFieldContract> evaluated)
		{
			HashSet<string> covered = new HashSet<string>(
				evaluated.Select(contract => contract.Rule.Entity), StringComparer.Ordinal);

			string[] orphaned = declared
				.Where(rule => !covered.Contains(rule.Entity))
				.Select(rule => rule.Entity + " -> " + rule.FileName)
				.OrderBy(entry => entry, StringComparer.Ordinal)
				.ToArray();

			if (orphaned.Length > 0)
			{
				throw new InvalidOperationException(
					"These required-field rules name a file that was not scanned, so their entity "
					+ "types are going unchecked:\n  " + string.Join("\n  ", orphaned));
			}
		}

		public sealed class Contract : FileContract<IReadOnlyList<RequiredFieldContract>>
		{
			public override IReadOnlyList<RequiredFieldContract> Extract(ParsedFile file)
			{
				return ContractsIn(file.FileName, file.FilePath, file.Document);
			}
		}

		// - inside the single parse: these rules would otherwise reopen a third of the corpus
		internal static IReadOnlyList<RequiredFieldContract> ContractsIn(string fileName,
			string xmlPath, XmlDocument document)
		{
			return DeclaredRules.Value
				.Where(rule => string.Equals(rule.FileName, fileName, StringComparison.Ordinal))
				.Select(rule => Evaluate(rule, xmlPath, document))
				.ToArray();
		}

		// - public so the detection tests can drive it with hand-built XML
		// - the real files show today's data is complete, never that an absence would be reported
		public static RequiredFieldContract Evaluate(RequiredFieldRule rule,
			string filePath, XmlDocument document)
		{
			List<MissingField> missing = new List<MissingField>();
			XmlNodeList items = document.SelectNodes(rule.ItemXPath);

			foreach (XmlNode item in items)
				missing.AddRange(MissingFieldsIn(item, rule.RequiredFields));

			return new RequiredFieldContract(rule, filePath, items.Count, missing);
		}

		// - presence, not content: an empty element satisfies this, as the code tolerates it
		// - clsUnique.cs:5589 tests <maxrating>'s text for "", so empty is a value the data uses
		// - XmlNode's indexer, the call Create makes: direct children only, exact ordinal match
		public static IEnumerable<MissingField> MissingFieldsIn(XmlNode item,
			IReadOnlyList<string> requiredFields)
		{
			return requiredFields
				.Where(field => item[field] == null)
				.Select(field => new MissingField(RuleCorpus.ItemLabel(item), field));
		}
	}
}
