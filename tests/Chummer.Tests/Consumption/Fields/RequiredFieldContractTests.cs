using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Chummer.Tests.Domain;
using Chummer.Tests.Kernel;
using Chummer.Tests.Rulebook;
using Xunit;

namespace Chummer.Tests.Consumption.Fields
{
	// - Gear.Create reads <avail> unguarded: a missing field closes the app
	// - nothing on the way out catches the throw (XmlManager.Load rethrows unfiltered)
	// - the .xsd files were aligned with the data, never with what a Create dereferences
	public class RequiredFieldContractTests : ContractTests<RequiredFields.Contract>
	{
		// - PackEntities: one case per pack file and rule that reaches an entry there
		protected override IReadOnlyDictionary<string, int> PinnedCases { get; } =
			new Dictionary<string, int>(StringComparer.Ordinal)
			{
				{ nameof(RequiredFields.Entities), 29 },
				{ nameof(RequiredFields.PackEntities), 18 },
			};

		[Theory]
		[MemberData(nameof(RequiredFields.Entities), MemberType = typeof(RequiredFields))]
		public void EveryEntryCarriesTheFieldsItsCreateReadsUnguarded(string entity)
		{
			AssertComplete(RequiredFields.ContractFor(entity));
		}

		// - a missing field crashes Create once a user copies the pack into data/
		[Theory]
		[MemberData(nameof(RequiredFields.PackEntities), MemberType = typeof(RequiredFields))]
		public void EveryPackEntryCarriesTheFieldsItsCreateReadsUnguarded(string packPath, string entity)
		{
			AssertComplete(RequiredFields.PackContractFor(packPath, entity));
		}

		private static void AssertComplete(RequiredFields.RequiredFieldContract contract)
		{
			string entity = contract.Rule.Entity;

			// - a missing field usually vanishes from a whole batch of entries at once
			// - grouping by field shows how many distinct fields broke
			var absent = contract.MissingFields
				.GroupBy(missing => missing.Field, StringComparer.Ordinal)
				.OrderBy(group => group.Key, StringComparer.Ordinal)
				.ToArray();

			FailureReport.AssertNone(
				Path.GetFileName(contract.FilePath) + " has " + entity + " entries missing "
					+ absent.Length + " field(s) that " + entity + ".Create reads unguarded",
				absent,
				group => "<" + group.Key + "> absent from " + group.Count()
					+ " entries, e.g. '" + group.First().ItemName + "'");
		}

		// - a Create changing underneath its rule is drift no check over the table or the data can see
		// - blind spot: a field deleted from the rule table by hand while the method stays put
		// - updating a hash is only correct after re-reading the method and fixing its rule
		private static readonly IReadOnlyDictionary<string, string> CreateMethodFingerprints =
			new Dictionary<string, string>(StringComparer.Ordinal)
			{
				{ "Armor", "2F3AFB5E5AECFF27" },
				{ "ArmorMod", "E3DDE9B7F47171C7" },
				{ "Commlink", "0EFE74C7646EDAEA" },
				{ "CritterPower", "6843119E61C45999" },
				{ "Cyberware", "6822557BE36876FD" },
				{ "Gear", "683ED3D31245810A" },
				{ "Lifestyle", "90F0A62C8144D083" },
				{ "MartialArt", "E7ED6B22668C57DB" },
				{ "MartialArtAdvantage", "5DA2504AC9DA519C" },
				{ "MartialArtManeuver", "0D12F627CC8677C6" },
				{ "Metamagic", "C497C025E6E45F02" },
				{ "OperatingSystem", "440470AB030489A4" },
				{ "Quality", "18F0E9CB032D134A" },
				{ "Spell", "13587537E7E1BBB5" },
				{ "TechProgram", "403741E186DF69B3" },
				{ "TechProgramOption", "619D0A76CD9435C4" },
				{ "Vehicle", "88BC90FFA72735DB" },
				{ "VehicleMod", "830783DD317B44F9" },
				{ "Weapon", "C31BFCC2AD60E0F3" },
				{ "WeaponAccessory", "541319BA6EB9C829" },
				{ "WeaponMod", "8D931EA02BF33626" },
			};

		[Fact]
		public void NoCreateMethodChangedSinceItsRuleWasRead()
		{
			IReadOnlyDictionary<string, string> actual = RequiredFields.EntityCreateFingerprints();

			string[] drifted = CreateMethodFingerprints
				.Where(pinned => !actual.ContainsKey(pinned.Key)
					|| !string.Equals(actual[pinned.Key], pinned.Value, StringComparison.Ordinal))
				.Select(pinned => actual.ContainsKey(pinned.Key)
					? pinned.Key + ".Create now reads " + actual[pinned.Key]
						+ ", pinned as " + pinned.Value
					: pinned.Key + ".Create is gone")
				.OrderBy(entry => entry, StringComparer.Ordinal)
				.ToArray();

			FailureReport.AssertNoneInFull("These Create methods changed the elements they read, so the rules derived from "
				+ "them in " + nameof(RequiredFields) + "." + nameof(RequiredFields.Rules)
				+ " and the diverted values in " + nameof(NumericFields)
				+ " may no longer describe them. Re-read each one, fix "
				+ "its rule and diversions, then update the hash", drifted);
		}

		// - a pin deleted by hand leaves its class unwatched by the drift check
		// - the count guard in DataPathsTests cannot see that either: it counts methods, not pins
		[Fact]
		public void EveryCreateMethodHasAPinnedFingerprint()
		{
			string[] unpinned = RequiredFields.EntityCreateFingerprints().Keys
				.Where(className => !CreateMethodFingerprints.ContainsKey(className))
				.OrderBy(className => className, StringComparer.Ordinal)
				.ToArray();

			FailureReport.AssertNoneInFull("These Create methods have no pinned fingerprint, so the drift check does not "
				+ "watch them", unpinned);
		}

		// - the registry guard reaches the types, only this check reaches their rules
		[Fact]
		public void EveryEntityTypeHasARequiredFieldRule()
		{
			HashSet<string> ruled = new HashSet<string>(RequiredFields.Rules.Select(rule => rule.Entity),
				StringComparer.Ordinal);

			FailureReport.AssertNoneInFull("These entity types have no rule in " + nameof(RequiredFields),
				EntityTypes.All.Select(type => type.Name).Where(name => !ruled.Contains(name)).ToArray());
		}

		// - a dropped reference rule takes its nested nodes out of the check: no registry stands behind it
		// - 6 = 5 nested references + the built-in <mount>
		// - bumping the number is only correct for a deliberately added reference
		[Fact]
		public void TheReferenceRulesAreExactlyTheKnownSix()
		{
			HashSet<string> types = new HashSet<string>(EntityTypes.All.Select(type => type.Name),
				StringComparer.Ordinal);

			Assert.Equal(6, RequiredFields.Rules.Count(rule => !types.Contains(rule.Entity)));
		}

		// - an overlap or a gap checks a gear entry against the wrong Create's contract or against none
		// - pins the partition over the real file, not the detection tests' hand-built one
		[Fact]
		public void TheGearRulesBetweenThemCoverEveryGearEntry()
		{
			int partitioned = new[] { "Gear", "Commlink", "OperatingSystem" }
				.Sum(entity => RequiredFields.ContractFor(entity).ItemCount);

			Assert.Equal(
				NameUniqueness.RuleCollectionFor(Path.Combine(DataPaths.ChummerDataDir, "gear.xml"), "gears")
					.ItemKeys.Count,
				partitioned);
		}

		// - a rule matching nothing checks nothing while its theory case stays green
		// - two rules are vacant on purpose: no vehicle's built-in weapon has accessories or mods
		// - fails when a populated rule falls to zero or when a vacant one starts to match
		[Fact]
		public void OnlyTheKnownUnpopulatedRulesMatchNothing()
		{
			string[] vacant = RequiredFields.Contracts
				.Where(contract => contract.ItemCount == 0)
				.Select(contract => contract.Rule.Entity)
				.OrderBy(entity => entity, StringComparer.Ordinal)
				.ToArray();

			Assert.Equal(
				new[]
				{
					"Vehicle built-in weapon accessory reference",
					"Vehicle built-in weapon mod reference",
				},
				vacant);
		}

		// - summed over all packs: the case pin only notices an entity losing its last entry
		private static readonly IReadOnlyDictionary<string, int> PinnedPackEntryCounts =
			new Dictionary<string, int>(StringComparer.Ordinal)
			{
				{ "Armor", 1 },
				{ "ArmorMod", 1 },
				{ "CritterPower", 1 },
				{ "Cyberware", 1 },
				{ "Gear", 13 },
				{ "Metamagic", 1 },
				{ "Vehicle", 21 },
				{ "Vehicle built-in weapon reference", 1 },
				{ "VehicleMod", 4 },
				{ "Weapon", 3 },
			};

		[Fact]
		public void EveryPackEntityReachesItsMeasuredEntryCount()
		{
			Dictionary<string, int> actual = RequiredFields.PackEntities()
				.Select(testCase => RequiredFields.PackContractFor((string)testCase[0], (string)testCase[1]))
				.GroupBy(contract => contract.Rule.Entity, StringComparer.Ordinal)
				.ToDictionary(group => group.Key, group => group.Sum(contract => contract.ItemCount),
					StringComparer.Ordinal);

			PinReport.AssertEqual("Pack entries per entity", PinnedPackEntryCounts, actual);
		}
	}
}
