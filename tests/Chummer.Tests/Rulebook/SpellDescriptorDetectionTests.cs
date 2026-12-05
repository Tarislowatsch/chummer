using System.Linq;
using Chummer.Tests.Kernel;
using Xunit;

namespace Chummer.Tests.Rulebook
{
	public class SpellDescriptorDetectionTests
	{
		[Theory]
		[InlineData("Combat", "", true)]
		[InlineData("Illusion", "Obvious", false)]
		[InlineData("Health", "", false)]
		[InlineData("Geomancy Ritual", "", false)]
		public void OnlyACategoryWithDescriptorsMissesOne(string category, string descriptor,
			bool missing)
		{
			Assert.Equal(missing ? new[] { "Bolt" } : new string[0],
				SpellDescriptors.MissingIn(Spells(category, "<descriptor>" + descriptor + "</descriptor>")));
		}

		[Fact]
		public void AnAbsentDescriptorIsMissing()
		{
			Assert.Equal(new[] { "Bolt" }, SpellDescriptors.MissingIn(Spells("Detection", "")));
		}

		[Fact]
		public void EverySpellCountsOnItsSide()
		{
			Assert.Equal(new[] { "Combat: with", "Health: without" },
				SpellDescriptors.SidesIn(Xml.Parse("<chummer><spells>"
					+ "<spell><name>Bolt</name><category>Combat</category><descriptor>Direct</descriptor></spell>"
					+ "<spell><name>Heal</name><category>Health</category></spell>"
					+ "</spells></chummer>")).ToArray());
		}

		private static System.Xml.XmlDocument Spells(string category, string descriptor)
		{
			return Xml.Parse("<chummer><spells><spell><name>Bolt</name><category>" + category + "</category>"
				+ descriptor + "</spell></spells></chummer>");
		}
	}
}
