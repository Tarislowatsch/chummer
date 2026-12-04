using System.Collections.Generic;
using System.Linq;
using System.Xml;
using Chummer.Tests.Kernel;
using Xunit;

namespace Chummer.Tests.Localization
{
	public class SpecCategoryDetectionTests
	{
		private const string Skills =
			"<chummer><skills>"
			+ "<skill><name>Pistols</name><specs><spec>Holdouts</spec><spec>Revolvers</spec><spec>Laser Weapons</spec></specs></skill>"
			+ "<skill><name>Exotic Ranged Weapon</name><exotic>Yes</exotic>"
			+ "<specs><spec>Holdouts</spec><spec>Laser Weapons</spec></specs></skill>"
			+ "</skills><knowledgeskills>"
			+ "<skill><name>Guns</name><specs><spec>Holdouts</spec></specs></skill>"
			+ "</knowledgeskills></chummer>";

		private const string Switch =
			"string strSkill = \"\";\nstring strSpec = \"\";\ncase \"Flamethrowers\":\n"
			+ "strSkill = \"Exotic Ranged Weapon\";\n\tstrSpec = \"Flamethrowers\";\nbreak;\n"
			+ "strSkill = \"Exotic Ranged Weapon\";\nstrSpec = \"Laser Weapons\";\n"
			+ "strSkill = _strUseSkill;\nstrSpec = DisplayNameShort;\n_strSpec = \"Revolvers\";";

		private const string Weapons =
			"<chummer><categories><category>Holdouts</category></categories><ranges><range>Holdouts</range></ranges></chummer>";

		[Fact]
		public void SpecTranslatedOtherThanItsCategoryIsReported()
		{
			Assert.Equal(new[] { "xx Pistols: Holdouts" },
				Mismatches(Spec("skills", "Pistols", "Holdouts", "Taschen") + Category("Holdouts", "Holdouts-Pistolen")));
		}

		[Fact]
		public void SpecTranslatedLikeItsCategoryPasses()
		{
			Assert.Empty(Mismatches(Spec("skills", "Pistols", "Holdouts", "Holdouts-Pistolen")
				+ Category("Holdouts", "Holdouts-Pistolen")));
		}

		// Weapon also compares with the English category.
		[Fact]
		public void SpecShowingTheEnglishCategoryPasses()
		{
			Assert.Empty(Mismatches(Spec("skills", "Pistols", "Holdouts", "Holdouts")
				+ Category("Holdouts", "Holdouts-Pistolen")));
		}

		[Fact]
		public void TranslatedSpecOfAnUntranslatedCategoryIsReported()
		{
			Assert.Equal(new[] { "xx Pistols: Holdouts" }, Mismatches(Spec("skills", "Pistols", "Holdouts", "Taschen")));
		}

		[Fact]
		public void ExoticSkillIsNotChecked()
		{
			Assert.Empty(Mismatches(Spec("skills", "Exotic Ranged Weapon", "Holdouts", "Taschen")));
		}

		[Fact]
		public void KnowledgeSkillIsNotChecked()
		{
			Assert.Empty(Mismatches(Spec("knowledgeskills", "Guns", "Holdouts", "Taschen")));
		}

		[Fact]
		public void SpecThatIsNoWeaponCategoryIsNotChecked()
		{
			Assert.Empty(Mismatches(Spec("skills", "Pistols", "Revolvers", "Trommelrevolver")));
		}

		// A spec Load drops has no English node to compare.
		[Fact]
		public void DroppedSpecIsNotChecked()
		{
			Assert.Empty(Mismatches(Spec("skills", "Pistols", "Shotguns", "Flinten")));
			Assert.Empty(LiteralMismatches(Spec("skills", "Pistols", "Shotguns", "Flinten")));
		}

		// Only the category's translation is what DisplayCategory shows.
		[Fact]
		public void SameTextInAnotherWeaponCollectionIsNoCategory()
		{
			Assert.Empty(Mismatches(Spec("skills", "Pistols", "Holdouts", "Holdouts-Pistolen")
				+ Category("Holdouts", "Holdouts-Pistolen")
				+ "<chummer file=\"weapons.xml\"><ranges><range translate=\"Taschen\">Holdouts</range></ranges></chummer>"));
		}

		[Fact]
		public void LiteralsAreReadFromTheSpecAssignments()
		{
			Assert.Equal(new[] { "Exotic Ranged Weapon: Flamethrowers", "Exotic Ranged Weapon: Laser Weapons" },
				SpecCategories.LiteralSpecs(Switch));
		}

		[Fact]
		public void SpecLiteralWithoutItsSkillIsCounted()
		{
			Assert.Equal(0, SpecCategories.UnpairedLiteralSpecs(Switch));
			Assert.Equal(1, SpecCategories.UnpairedLiteralSpecs(Switch + "\nstrSpec = \"Rockets\";"));
		}

		// Weapon looks for the literal on one skill only.
		[Fact]
		public void LiteralSpecOnAnotherSkillIsNotChecked()
		{
			Assert.Empty(LiteralMismatches(Spec("skills", "Pistols", "Laser Weapons", "Laser")));
		}

		[Fact]
		public void TranslatedLiteralSpecIsReported()
		{
			Assert.Equal(new[] { "xx Exotic Ranged Weapon: Laser Weapons" },
				LiteralMismatches(Spec("skills", "Exotic Ranged Weapon", "Laser Weapons", "Laser")));
		}

		[Fact]
		public void LiteralSpecShowingEnglishPasses()
		{
			Assert.Empty(LiteralMismatches(Spec("skills", "Exotic Ranged Weapon", "Laser Weapons", "Laser Weapons")));
		}

		[Fact]
		public void TranslatedSpecThatIsNoLiteralIsNotChecked()
		{
			Assert.Empty(LiteralMismatches(Spec("skills", "Exotic Ranged Weapon", "Holdouts", "Taschen")));
		}

		private static string Spec(string type, string skill, string spec, string translation)
		{
			return "<chummer file=\"skills.xml\"><" + type + "><skill><name>" + skill + "</name><specs><spec translate=\""
				+ translation + "\">" + spec + "</spec></specs></skill></" + type + "></chummer>";
		}

		private static string Category(string category, string translation)
		{
			return "<chummer file=\"weapons.xml\"><categories><category translate=\"" + translation + "\">" + category
				+ "</category></categories></chummer>";
		}

		private static string[] Mismatches(string blocks)
		{
			return SpecCategories.Mismatches(Entries(blocks), Xml.Parse(Weapons)).Keys.ToArray();
		}

		private static string[] LiteralMismatches(string blocks)
		{
			return SpecCategories.LiteralMismatches(Entries(blocks), new[] { "Exotic Ranged Weapon: Flamethrowers", "Exotic Ranged Weapon: Laser Weapons" }).Keys.ToArray();
		}

		private static IReadOnlyList<TranslationReferences.Entry> Entries(string blocks)
		{
			Dictionary<string, XmlDocument> english = new Dictionary<string, XmlDocument>
			{
				{ "skills.xml", Xml.Parse(Skills) },
				{ "weapons.xml", Xml.Parse(Weapons) },
			};
			return TranslationReferences.EntriesIn("xx", Xml.Parse("<chummer>" + blocks + "</chummer>"), file => english[file]);
		}
	}
}
