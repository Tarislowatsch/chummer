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
			+ "<skill><name>Pistols</name><specs><spec>Holdouts</spec><spec>Revolvers</spec></specs></skill>"
			+ "<skill><name>Exotic Ranged Weapon</name><exotic>Yes</exotic><specs><spec>Holdouts</spec></specs></skill>"
			+ "</skills><knowledgeskills>"
			+ "<skill><name>Guns</name><specs><spec>Holdouts</spec></specs></skill>"
			+ "</knowledgeskills></chummer>";

		private const string Weapons = "<chummer><categories><category>Holdouts</category></categories></chummer>";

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
			Dictionary<string, XmlDocument> english = new Dictionary<string, XmlDocument>
			{
				{ "skills.xml", Xml.Parse(Skills) },
				{ "weapons.xml", Xml.Parse(Weapons) },
			};
			IReadOnlyList<TranslationReferences.Entry> entries =
				TranslationReferences.EntriesIn("xx", Xml.Parse("<chummer>" + blocks + "</chummer>"), file => english[file]);

			return SpecCategories.Mismatches(entries, english["skills.xml"], english["weapons.xml"]).Keys.ToArray();
		}
	}
}
