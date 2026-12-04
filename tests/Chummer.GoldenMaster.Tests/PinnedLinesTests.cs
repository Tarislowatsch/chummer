using Xunit;
using Xunit.Sdk;

namespace Chummer.GoldenMaster.Tests
{
	[Collection(AppHost.Collection)]
	public class PinnedLinesTests
	{
		[Fact]
		public void EqualLinesPass()
		{
			PinnedLines.AssertEqual("Lines", new[] { "a", "b" }, new[] { "a", "b" });
		}

		// - order and case count: a pin is exact
		[Theory]
		[InlineData("b", "a")]
		[InlineData("a", "B")]
		public void DifferentLinesFailWithTheActualLinesAsLiterals(string first, string second)
		{
			TrueException failure = Assert.Throws<TrueException>(
				() => PinnedLines.AssertEqual("Lines", new[] { "a", "b" }, new[] { first, second }));

			Assert.StartsWith("Lines:\n\"" + first + "\",\n\"" + second + "\",", failure.Message);
		}
	}
}
