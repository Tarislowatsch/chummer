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
		private static readonly string[] PinnedLiteralSpecs = { "Flamethrowers", "Laser Weapons" };

		// - a listed spec finds no skill in that language: the dice pool loses the whole skill
		// - exact, like the list above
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

		// A literal no skill offers would miss in English too.
		[Fact]
		public void EveryLiteralSpecIsOffered()
		{
			XmlDocument skills = Xml.Load(Path.Combine(DataPaths.ChummerDataDir, "skills.xml"));
			string[] missing = LiteralSpecs()
				.Where(spec => skills.SelectSingleNode("/chummer/skills/skill/specs/spec[. = '" + spec + "']") == null)
				.ToArray();

			FailureReport.AssertNone("No skill offers these literal specs", missing, spec => spec);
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
			return SpecCategories.LiteralSpecs(SourceCorpus.File("clsEquipment.cs").Source.JoinedCode);
		}
	}
}
