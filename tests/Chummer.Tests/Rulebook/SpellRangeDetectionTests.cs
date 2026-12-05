using System.Collections.Generic;
using System.Linq;
using System.Xml;
using Chummer.Tests.Kernel;
using Xunit;

namespace Chummer.Tests.Rulebook
{
	public class SpellRangeDetectionTests
	{
		[Theory]
		[InlineData("<range>LOS (A)</range>", false)]
		[InlineData("<range>T</range>", false)]
		[InlineData("<range>LOS(A)</range>", true)]
		[InlineData("<range>los</range>", true)]
		[InlineData("<range>LOS </range>", true)]
		[InlineData("", true)]
		public void OnlyAKnownFormPasses(string range, bool unknown)
		{
			IReadOnlyDictionary<string, string> found = SpellRanges.UnknownIn(new[] { Spells(range) });

			Assert.Equal(unknown ? new[] { "Bolt" } : new string[0], found.Keys.ToArray());
		}

		[Fact]
		public void AnUnknownRangeIsReportedAsWritten()
		{
			Assert.Equal("LOS(A)", SpellRanges.UnknownIn(new[] { Spells("<range>LOS(A)</range>") })["Bolt"]);
		}

		[Fact]
		public void AMissingRangeIsReportedAsNone()
		{
			Assert.Equal(new[] { "(none)" }, SpellRanges.RangesIn(Spells("")).ToArray());
		}

		private static XmlDocument Spells(string range)
		{
			return Xml.Parse("<chummer><spells><spell><name>Bolt</name>" + range
				+ "</spell></spells></chummer>");
		}
	}
}
