using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml;
using Chummer.Tests.Kernel;
using Xunit;

namespace Chummer.Tests.Localization
{
	public class SpecCategoryTests
	{
		// - a listed spec never earns the +2 in that language
		// - exact: a fixed translation must leave this list in the same change
		private static readonly IReadOnlyDictionary<string, string> KnownMismatches =
			new Dictionary<string, string>(StringComparer.Ordinal)
			{
				{ "de Heavy Weapons: Assault Cannons", "spec shows Sturmkanone, category shows Sturmkanonen" },
				{ "fr Automatics: Assault Rifles", "spec shows Fusils d’assaut, category shows Fusils d'assaut" },
				{ "fr Pistols: Holdouts", "spec shows Armes de poche, category shows Pistolets de poche" },
				{ "jp Heavy Weapons: Grenade Launchers", "spec shows グレネードランチャー, category shows グレネード・ランチャー" },
				{ "jp Pistols: Holdouts", "spec shows ホールドアウト, category shows ホールドアウト･ピストル" },
			};

		// - exact: a new literal needs its spec checked by hand first
		private static readonly string[] PinnedLiteralSpecs =
		{
			"Exotic Ranged Weapon: Flamethrowers",
			"Exotic Ranged Weapon: Laser Weapons",
		};

		// Exact, like the lists above.
		private static readonly IReadOnlyDictionary<string, string> KnownLiteralMismatches =
			new Dictionary<string, string>(StringComparer.Ordinal)
			{
				{ "de Exotic Ranged Weapon: Flamethrowers", "spec shows Flammenwerfer, weapon looks for Flamethrowers" },
				{ "de Exotic Ranged Weapon: Laser Weapons", "spec shows Laser, weapon looks for Laser Weapons" },
			};

		[Fact]
		public void EveryWeaponSpecShowsLikeItsCategory()
		{
			IReadOnlyDictionary<string, string> actual = SpecCategories.Mismatches(TranslationReferences.AllEntries,
				Xml.Load(Path.Combine(DataPaths.ChummerDataDir, "weapons.xml")));

			PinReport.AssertEqual("Spec and category translations", KnownMismatches, actual);
		}

		[Fact]
		public void LiteralSpecsArePinned()
		{
			Assert.Equal(PinnedLiteralSpecs, LiteralSpecs());
		}

		[Fact]
		public void EverySpecLiteralNamesItsSkill()
		{
			Assert.Equal(0, SpecCategories.UnpairedLiteralSpecs(Code()));
		}

		// A literal its skill does not offer would miss in English too.
		[Fact]
		public void EveryLiteralSpecIsOfferedByItsSkill()
		{
			HashSet<string> offered = new HashSet<string>(Xml.Load(Path.Combine(DataPaths.ChummerDataDir, "skills.xml"))
				.SelectNodes("/chummer/skills/skill/specs/spec").Cast<XmlNode>()
				.Select(spec => spec.ParentNode.ParentNode["name"].InnerText + ": " + spec.InnerText), StringComparer.Ordinal);
			string[] missing = LiteralSpecs().Where(spec => !offered.Contains(spec)).ToArray();

			FailureReport.AssertNone("These skills do not offer their literal spec", missing, spec => spec);
		}

		// Updating a hash is only correct after re-reading both rules against the member.
		private static readonly IReadOnlyDictionary<string, string> PinnedFingerprints =
			new Dictionary<string, string>(StringComparer.Ordinal)
			{
				{ "Weapon.DicePool", "CB033CD9368DB7AA" },
				{ "Weapon.DicePoolTooltip", "647DF6F86B72C67A" },
			};

		[Fact]
		public void DicePoolUnchangedSinceTheRulesWereWritten()
		{
			PinReport.AssertEqual("Weapon dice pool fingerprints", PinnedFingerprints,
				SourceMembers.Fingerprints(PinnedFingerprints.Keys.ToArray()));
		}

		[Fact]
		public void EveryLiteralSpecShowsInEnglish()
		{
			IReadOnlyDictionary<string, string> actual =
				SpecCategories.LiteralMismatches(TranslationReferences.AllEntries, LiteralSpecs());

			PinReport.AssertEqual("Literal spec translations", KnownLiteralMismatches, actual);
		}

		private static IReadOnlyList<string> LiteralSpecs()
		{
			return SpecCategories.LiteralSpecs(Code());
		}

		private static string Code()
		{
			return SourceCorpus.File("clsEquipment.cs").Source.JoinedCode;
		}
	}
}
