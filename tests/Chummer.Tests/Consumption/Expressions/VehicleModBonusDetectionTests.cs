using System;
using Xunit;

namespace Chummer.Tests.Consumption.Expressions
{
	public class VehicleModBonusDetectionTests
	{
		[Theory]
		[InlineData("accel", "-.5")]
		[InlineData("accel", "+-5/+-5")]
		[InlineData("accel", "+(Rating * 5)/+(Rating * 10)")]
		[InlineData("speed", "-.5")]
		[InlineData("speed", "+-15")]
		public void AFactorOrAMarkedAmountEvaluates(string field, string value)
		{
			VehicleModBonuses.Evaluate(field, value, 2);
		}

		[Theory]
		[InlineData("accel", "-5/-5", typeof(FormatException))]
		[InlineData("speed", "-15/-15", typeof(FormatException))]
		[InlineData("accel", "+5", typeof(IndexOutOfRangeException))]
		public void AnUnmarkedPairOrAHalfPairThrows(string field, string value, Type exception)
		{
			Assert.Throws(exception, () => VehicleModBonuses.Evaluate(field, value, 2));
		}
	}
}
