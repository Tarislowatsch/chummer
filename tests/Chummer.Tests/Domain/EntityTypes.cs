using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Chummer.Tests.Kernel;

namespace Chummer.Tests.Domain
{
	// One kind of entry the application builds through a Create(XmlNode ...).
	public sealed class EntityType
	{
		public EntityType(string name, string className, string fileName, string itemXPath)
		{
			Name = name;
			ClassName = className;
			FileName = fileName;
			ItemXPath = itemXPath;
		}

		// - the theory case id across the contracts: unique, or xUnit drops a case
		public string Name { get; }

		// - the class whose Create builds it: differs where one Create serves a second file
		public string ClassName { get; }

		public string FileName { get; }

		public string ItemXPath { get; }
	}

	// - the entity types every per-type contract checks: required fields, numeric fields, expressions
	public static class EntityTypes
	{
		// - every gear adder in frmCreate picks the class from these categories
		// - each class has its own Create: one type over all of gear.xml would mix three
		// - Gear is "not the other two": a new category cannot fall out of every type
		private const string CommlinkCategories =
			"category = 'Commlink' or category = 'Commlink Upgrade'";

		private const string OperatingSystemCategories =
			"category = 'Commlink Operating System' or category = 'Commlink Operating System Upgrade'";

		private static readonly IReadOnlyList<EntityType> DeclaredTypes = new[]
		{
			Type("Quality", "qualities.xml", "/chummer/qualities/quality"),
			Type("Spell", "spells.xml", "/chummer/spells/spell"),
			Type("Metamagic", "metamagic.xml", "/chummer/metamagics/metamagic"),
			// - frmCreate.cmdAddMetamagic_Click hands an echoes.xml node to the same Create
			Type("Echo", "Metamagic", "echoes.xml", "/chummer/echoes/echo"),
			Type("TechProgram", "programs.xml", "/chummer/programs/program"),
			Type("TechProgramOption", "programs.xml", "/chummer/options/option"),
			Type("MartialArt", "martialarts.xml", "/chummer/martialarts/martialart"),
			// - nested under its art: frmCreate.tsMartialArtsAddAdvantage_Click selects it through the art
			Type("MartialArtAdvantage", "martialarts.xml", "/chummer/martialarts/martialart/advantages/advantage"),
			Type("MartialArtManeuver", "martialarts.xml", "/chummer/maneuvers/maneuver"),
			Type("CritterPower", "critterpowers.xml", "/chummer/powers/power"),
			Type("ArmorMod", "armor.xml", "/chummer/mods/mod"),
			Type("Armor", "armor.xml", "/chummer/armors/armor"),
			Type("Cyberware", "cyberware.xml", "/chummer/cyberwares/cyberware"),
			// - Cyberware.Create also takes a bioware.xml node: it picks its XPath by source
			Type("Bioware", "Cyberware", "bioware.xml", "/chummer/biowares/bioware"),
			Type("Weapon", "weapons.xml", "/chummer/weapons/weapon"),
			Type("WeaponAccessory", "weapons.xml", "/chummer/accessories/accessory"),
			Type("WeaponMod", "weapons.xml", "/chummer/mods/mod"),
			Type("Lifestyle", "lifestyles.xml", "/chummer/lifestyles/lifestyle"),
			Type("Gear", "gear.xml",
				"/chummer/gears/gear[not(" + CommlinkCategories + " or " + OperatingSystemCategories + ")]"),
			Type("Commlink", "gear.xml", "/chummer/gears/gear[" + CommlinkCategories + "]"),
			Type("OperatingSystem", "gear.xml", "/chummer/gears/gear[" + OperatingSystemCategories + "]"),
			Type("VehicleMod", "vehicles.xml", "/chummer/mods/mod"),
			Type("Vehicle", "vehicles.xml", "/chummer/vehicles/vehicle"),
		};

		private static EntityType Type(string name, string fileName, string itemXPath)
		{
			return new EntityType(name, name, fileName, itemXPath);
		}

		private static EntityType Type(string name, string className, string fileName, string itemXPath)
		{
			return new EntityType(name, className, fileName, itemXPath);
		}

		public static IReadOnlyList<EntityType> All => DeclaredTypes;

		// - throws on an unknown name: a contract naming a type the registry lacks must not run empty
		public static EntityType Named(string name)
		{
			EntityType type;
			if (CachedTypesByName.Value.TryGetValue(name, out type))
				return type;

			throw new KeyNotFoundException("No entity type named '" + name + "' in " + nameof(EntityTypes) + ".");
		}

		private static readonly Lazy<IReadOnlyDictionary<string, EntityType>> CachedTypesByName =
			new Lazy<IReadOnlyDictionary<string, EntityType>>(() =>
			{
				EnsureNamesAreUnique(DeclaredTypes);
				return DeclaredTypes.ToDictionary(type => type.Name, StringComparer.Ordinal);
			});

		// - a duplicated name makes xUnit drop a case in every contract keyed by it
		// - net48's ArgumentException from ToDictionary would not even name the key
		public static void EnsureNamesAreUnique(IEnumerable<EntityType> declared)
		{
			string[] duplicated = declared
				.GroupBy(type => type.Name, StringComparer.Ordinal)
				.Where(group => group.Count() > 1)
				.Select(group => "'" + group.Key + "' declared " + group.Count() + " times")
				.OrderBy(entry => entry, StringComparer.Ordinal)
				.ToArray();

			if (duplicated.Length > 0)
			{
				throw new InvalidOperationException(
					"These entity types share a name, so every contract keyed by it would drop one:\n  "
					+ string.Join("\n  ", duplicated));
			}
		}

		// - matches only a declaration: a call site never names the parameter type
		// - tolerates a line break after the paren
		// - captures the parameter name the readers look for inside the body
		private static readonly Regex CreateSignature =
			new Regex(@"public\s+void\s+Create\(\s*XmlNode\s+(\w+)", RegexOptions.Compiled);

		private static readonly Regex ClassDeclaration =
			new Regex(@"^\s*public\s+(?:sealed\s+)?class\s+(\w+)", RegexOptions.Compiled);

		// One Create(XmlNode ...) declaration in a source file.
		public sealed class CreateMethod
		{
			public CreateMethod(string className, int lineIndex, string parameter)
			{
				ClassName = className;
				LineIndex = lineIndex;
				Parameter = parameter;
			}

			public string ClassName { get; }

			// - 0-based, as SourceLines.BlockFrom takes it
			public int LineIndex { get; }

			// - the node parameter's name: its reads are what the contracts were derived from
			public string Parameter { get; }
		}

		// - joined first: a signature broken after the paren must match
		public static IReadOnlyList<CreateMethod> CreateMethodsIn(SourceLines source)
		{
			string joined = source.JoinedCode;

			return CreateSignature.Matches(joined).Cast<Match>()
				.Select(signature =>
				{
					int line = joined.Take(signature.Index).Count(character => character == '\n');
					return new CreateMethod(ClassNameAbove(source.Code, line), line, signature.Groups[1].Value);
				})
				.ToArray();
		}

		private static string ClassNameAbove(string[] lines, int signatureLine)
		{
			for (int i = signatureLine; i >= 0; i--)
			{
				Match declaration = ClassDeclaration.Match(lines[i]);
				if (declaration.Success)
					return declaration.Groups[1].Value;
			}

			return "(unknown)";
		}

		// - the whole source tree: a new entity class in a new file counts too
		public static IReadOnlyList<KeyValuePair<string, string>> CreateSites()
		{
			return SourceCorpus.Files
				.SelectMany(file => CreateMethodsIn(file.Source)
					.Select(method => new KeyValuePair<string, string>(
						method.ClassName, file.Name + ":" + (method.LineIndex + 1))))
				.ToArray();
		}

		// - class -> site pairs against the registry, both ways
		// - a Create without a type drops a whole entity type out of every contract
		// - a type whose class has no Create checks entries against a method that does not exist
		public static IEnumerable<string> RegistryMismatches(IEnumerable<KeyValuePair<string, string>> sites,
			IEnumerable<EntityType> types)
		{
			ILookup<string, string> sitesByClass = sites.ToLookup(site => site.Key, site => site.Value,
				StringComparer.Ordinal);
			HashSet<string> registered = new HashSet<string>(types.Select(type => type.ClassName),
				StringComparer.Ordinal);

			return sitesByClass
				.Where(group => !registered.Contains(group.Key))
				.Select(group => group.Key + ": Create at " + string.Join(", ", group) + " has no entity type")
				.Concat(sitesByClass
					.Where(group => group.Count() > 1)
					.Select(group => group.Key + ": " + group.Count() + " Create methods at " + string.Join(", ", group)))
				.Concat(registered
					.Where(className => !sitesByClass.Contains(className))
					.Select(className => className + ": named by an entity type, but declares no Create(XmlNode ...)"))
				.OrderBy(entry => entry, StringComparer.Ordinal);
		}
	}
}
