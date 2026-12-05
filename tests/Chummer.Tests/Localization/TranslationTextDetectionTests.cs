using System;
using System.Linq;
using Chummer.Tests.Kernel;
using Xunit;

namespace Chummer.Tests.Localization
{
	public class TranslationTextDetectionTests
	{
		[Fact]
		public void AttributeIsReadWithItsLeadingSpace()
		{
			Assert.Equal(new[] { "de spells.xml spells/spell: Fireball -> [ Feuerball]" },
				Displays("<spells><spell translate=\" Feuerball\">Fireball</spell></spells>"));
		}

		[Fact]
		public void ElementIsReadUnderItsItemWithTheTabSpelledOut()
		{
			Assert.Equal(new[] { "de spells.xml spells/spell: Fireball -> [Feuerball\\t]" },
				Displays("<spells><spell><name>Fireball</name><translate>Feuerball\t</translate></spell></spells>"));
		}

		[Fact]
		public void AdvantageIsKeyedWithItsArt()
		{
			Assert.Equal(new[]
				{
					"de martialarts.xml martialarts/martialart/advantages/advantage: Feint (in Aikido) -> [ Finte]",
					"de martialarts.xml martialarts/martialart/advantages/advantage: Feint (in Judo) -> [ Finte]",
				},
				Displays("<martialarts><martialart><name>Aikido</name><advantages><advantage translate=\" Finte\">Feint</advantage>"
					+ "</advantages></martialart><martialart><name>Judo</name><advantages><advantage translate=\" Finte\">Feint</advantage>"
					+ "</advantages></martialart></martialarts>", "martialarts.xml"));
		}

		// - XmlDocument drops a whitespace-only text node: such a translation reads as empty
		[Fact]
		public void WhitespaceOnlyElementReadsAsEmpty()
		{
			Assert.Equal(new[] { "de spells.xml spells/spell: Fireball -> []" },
				Displays("<spells><spell><name>Fireball</name><translate>\n\t</translate></spell></spells>"));
		}

		// - the real files hold no defect: only these cases show that each rule still fires
		private const string RuleCases = "<spells><spell translate=\"\">Empty</spell>"
			+ "<spell><name>Blank</name><translate>\n\t</translate></spell>"
			+ "<spell translate=\" \">Space</spell>"
			+ "<spell translate=\" x\">Leading</spell>"
			+ "<spell><name>Trailing</name><translate>x\t</translate></spell>"
			+ "<spell translate=\"x\">Clean</spell></spells>";

		[Fact]
		public void EdgeWhitespaceRuleFlagsOnlyTheTextsWithSpaceAtAnEdge()
		{
			Assert.Equal(new[]
				{
					"de spells.xml spells/spell: Space -> [ ]",
					"de spells.xml spells/spell: Leading -> [ x]",
					"de spells.xml spells/spell: Trailing -> [x\\t]",
				},
				Displays(RuleCases, rule: TranslationTextTests.HasEdgeWhitespace));
		}

		[Fact]
		public void EmptyRuleFlagsOnlyTheEmptyTexts()
		{
			Assert.Equal(new[]
				{
					"de spells.xml spells/spell: Empty -> []",
					"de spells.xml spells/spell: Blank -> []",
				},
				Displays(RuleCases, rule: TranslationTextTests.IsEmpty));
		}

		private static string[] Displays(string block, string fileName = "spells.xml",
			Func<TranslationReferences.TranslatedText, bool> rule = null)
		{
			return TranslationReferences.TextsIn("de", Xml.Parse("<chummer><chummer file=\"" + fileName + "\">" + block + "</chummer></chummer>"))
				.Where(rule ?? (text => true)).Select(text => text.Display).ToArray();
		}
	}
}
