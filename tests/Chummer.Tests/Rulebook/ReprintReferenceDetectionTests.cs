using System.Collections.Generic;
using System.Linq;
using Chummer.Tests.Kernel;
using Xunit;

namespace Chummer.Tests.Rulebook
{
	public class ReprintReferenceDetectionTests
	{
		private const string Powers = "<chummer><powers>"
			+ "<power><name>Engulf</name><source>SR4</source></power>"
			+ "<power><name>Engulf (RW)</name><source>RW</source></power>"
			+ "<power><name>Mist (RW)</name><source>RW</source></power>"
			+ "<power><name>Fear (SM)</name><source>RW</source></power>"
			+ "<power><name>Fear</name><source>SR4</source></power>"
			+ "</powers></chummer>";

		[Fact]
		public void AReprintNeedsItsOwnSourceAndItsBase()
		{
			Assert.Equal(new[] { "Engulf / Engulf (RW) / RW" }, ReprintsIn(Powers));
		}

		[Theory]
		[InlineData("RW", "Engulf (RW)", true)]
		[InlineData("RW", "Engulf", false)]
		[InlineData("SM", "Engulf", true)]
		[InlineData("SM", "Engulf (RW)", false)]
		public void AnOwnerTakesTheVersionOfItsOwnBook(string ownerSource, string name, bool matches)
		{
			Assert.Equal(new[] { matches }, Findings("<chummer><metatypes><metatype><name>Imp</name><powers>"
				+ "<power>" + name + "</power></powers><source>" + ownerSource + "</source></metatype>"
				+ "</metatypes></chummer>").Select(finding => finding.Matches));
		}

		[Fact]
		public void AMetavariantSourceComesBeforeItsMetatype()
		{
			ReprintReferences.Finding finding = Findings("<chummer><metatypes><metatype><name>Imp</name>"
				+ "<metavariants><metavariant><name>Wild Imp</name><powers><power>Engulf</power></powers>"
				+ "<source>RW</source></metavariant></metavariants><source>SR4</source></metatype>"
				+ "</metatypes></chummer>").Single();

			Assert.Equal("Wild Imp", finding.Owner);
			Assert.Equal("Engulf (RW)", finding.Expected);
		}

		[Fact]
		public void APowerWithoutReprintIsNotReported()
		{
			Assert.Empty(Findings("<chummer><metatypes><metatype><name>Imp</name><powers>"
				+ "<power>Fear</power><power>Mist (RW)</power></powers><source>RW</source></metatype>"
				+ "</metatypes></chummer>"));
		}

		[Theory]
		[InlineData("Engulf", "SR4", "critter powers: base")]
		[InlineData("Engulf (RW)", "RW", "critter powers: reprint")]
		[InlineData("Engulf", "RW", "critter powers: wrong")]
		public void TheSideNamesTheVersionTaken(string name, string ownerSource, string side)
		{
			Assert.Equal(side, Findings("<chummer><metatypes><metatype><name>Imp</name><powers>"
				+ "<power>" + name + "</power></powers><source>" + ownerSource + "</source></metatype>"
				+ "</metatypes></chummer>").Single().Side);
		}

		private static IEnumerable<string> ReprintsIn(string powers)
		{
			return ReprintReferences.ReprintsIn(Xml.Parse(powers), "/chummer/powers/power")
				.Select(reprint => reprint.BaseName + " / " + reprint.Name + " / " + reprint.Source);
		}

		private static IEnumerable<ReprintReferences.Finding> Findings(string critters)
		{
			return ReprintReferences.FindingsIn("critter powers", Xml.Parse(critters), "//powers/power",
				ReprintReferences.ReprintsIn(Xml.Parse(Powers), "/chummer/powers/power")).ToArray();
		}
	}
}
