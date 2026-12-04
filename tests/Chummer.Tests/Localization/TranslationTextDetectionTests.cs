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

		// - XmlDocument drops a whitespace-only text node: such a translation reads as empty
		[Fact]
		public void WhitespaceOnlyElementReadsAsEmpty()
		{
			Assert.Equal(new[] { "de spells.xml spells/spell: Fireball -> []" },
				Displays("<spells><spell><name>Fireball</name><translate>\n\t</translate></spell></spells>"));
		}

		private static string[] Displays(string block)
		{
			return TranslationReferences.TextsIn("de", Xml.Parse("<chummer><chummer file=\"spells.xml\">" + block + "</chummer></chummer>"))
				.Select(text => text.Display).ToArray();
		}
	}
}
