using System;
using Xunit;

namespace Chummer.Tests.Kernel
{
	public class CheckIndexDetectionTests
	{
		// - a repeated id would make the lookup serve one rule's check for both
		[Fact]
		public void TwoChecksSharingAnIdAreRejected()
		{
			CheckIndex<string> index = new CheckIndex<string>(() => new[] { "Armor.cost", "Armor.cost" }, id => id);

			InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => index.For("Armor.cost"));
			Assert.Contains("'Armor.cost' declared 2 times", error.Message);
		}

		// - Checks-only consumers never call For
		[Fact]
		public void TwoChecksSharingAnIdAreRejectedWithoutALookup()
		{
			CheckIndex<string> index = new CheckIndex<string>(() => new[] { "Armor.cost", "Armor.cost" }, id => id);

			InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => index.All);
			Assert.Contains("'Armor.cost' declared 2 times", error.Message);
		}

		[Fact]
		public void AnUnknownIdIsNamedInTheError()
		{
			CheckIndex<string> index = new CheckIndex<string>(() => new[] { "Armor.cost" }, id => id);

			InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => index.For("Armour.cost"));
			Assert.Contains("'Armour.cost'", error.Message);
		}
	}
}
