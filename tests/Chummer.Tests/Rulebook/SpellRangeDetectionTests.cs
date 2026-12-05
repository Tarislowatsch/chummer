using System.Collections.Generic;
using System.Linq;
using Chummer.Tests.Kernel;
using Xunit;

namespace Chummer.Tests.Rulebook
{
	public class SpellRangeDetectionTests
	{
		[Theory]
		[InlineData("<range>T</range>", false)]
		[InlineData("<range>T (A)</range>", false)]
		[InlineData("<range>LOS</range>", false)]
		[InlineData("<range>LOS (A)</range>", false)]
		[InlineData("<range>LOI</range>", false)]
		[InlineData("<range>LOS(A)</range>", true)]
		[InlineData("<range>los</range>", true)]
		[InlineData("<range>LOS </range>", true)]
		// - DisplayRange knows Self and MAG, but no spell uses them: a new one should be a decision
		[InlineData("<range>Self</range>", true)]
		[InlineData("<range>MAG</range>", true)]
		[InlineData("", true)]
		public void OnlyAKnownFormPasses(string range, bool unknown)
		{
			IReadOnlyDictionary<string, string> found = SpellRanges.UnknownIn(new[] { File(Spell(range)) });

			Assert.Equal(unknown ? new[] { "test.xml: Bolt" } : new string[0], found.Keys.ToArray());
		}

		[Fact]
		public void AnUnknownRangeIsReportedAsWritten()
		{
			Assert.Equal("LOS(A)",
				SpellRanges.UnknownIn(new[] { File(Spell("<range>LOS(A)</range>")) })["test.xml: Bolt"]);
		}

		[Fact]
		public void ANameTwiceInOneFileReportsBothRanges()
		{
			SpellData.SpellFile file = File(Spell("<range>LOS(A)</range>") + Spell("<range>los</range>"));

			Assert.Equal("LOS(A), los", SpellRanges.UnknownIn(new[] { file })["test.xml: Bolt"]);
		}

		[Fact]
		public void AMissingRangeIsReportedAsNone()
		{
			Assert.Equal(new[] { "(none)" }, SpellRanges.RangesIn(File(Spell("")).Document).ToArray());
		}

		private static string Spell(string range)
		{
			return "<spell><name>Bolt</name>" + range + "</spell>";
		}

		private static SpellData.SpellFile File(string spells)
		{
			return new SpellData.SpellFile("test.xml",
				Xml.Parse("<chummer><spells>" + spells + "</spells></chummer>"));
		}
	}
}
