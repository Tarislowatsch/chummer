using Chummer.Tests.Kernel;
using Xunit;

namespace Chummer.Tests.Consumption.Fields
{
	public class CatchAllTests
	{
		[Fact]
		public void CatchAllsMatchTheKnownCounts()
		{
			PinReport.AssertEqual("Catch-all blocks per file", CatchAlls.KnownCatchAlls, CatchAlls.All);
		}
	}
}
