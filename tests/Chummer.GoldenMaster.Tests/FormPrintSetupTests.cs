using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// No FormPrint trait: these guards run in every job.
	[Collection(AppHost.Collection)]
	public class FormPrintSetupTests
	{
		private static readonly string[] Paths =
			Enumerable.Range(0, 10).Select(i => "f" + i).ToArray();

		[Theory]
		[InlineData(1)]
		[InlineData(2)]
		[InlineData(3)]
		[InlineData(4)]
		public void ShardsCoverEveryFixtureExactlyOnce(int count)
		{
			List<string> covered = Enumerable.Range(0, count)
				.SelectMany(index => FormPrintTests.InShard(Paths, index + "/" + count))
				.ToList();
			Assert.Equal(Paths, covered.OrderBy(path => path, StringComparer.Ordinal));
		}

		[Fact]
		public void NoShardRunsEveryFixture()
		{
			Assert.Equal(Paths, FormPrintTests.InShard(Paths, null));
			Assert.Equal(Paths, FormPrintTests.InShard(Paths, ""));
		}

		[Theory]
		[InlineData("3/3")]
		[InlineData("-1/3")]
		[InlineData("0/0")]
		[InlineData("1")]
		[InlineData("a/3")]
		[InlineData("0/3/1")]
		public void MalformedShardThrows(string shard)
		{
			Assert.Throws<ArgumentException>(() => FormPrintTests.InShard(Paths, shard).ToList());
		}

		// The theory skips unprintable fixtures: an entry for one would never be checked.
		[Fact]
		public void EveryListedFixtureIsOpened()
		{
			HashSet<string> opened =
				new HashSet<string>(FormPrintTests.OpenableFixtures(), StringComparer.Ordinal);
			IEnumerable<string> listed = FormPrintTests.KnownFormDifferences
				.Concat(FormPrintTests.KnownOpenFailures.Keys)
				.Concat(FormPrintTests.KnownDialogs.Keys)
				.Concat(FormSaveTests.KnownSpiritNameLosses);
			Assert.Empty(listed.Where(path => !opened.Contains(path)));
		}

		// A fixture that fails to open prints nothing to differ.
		[Fact]
		public void NoFixtureBothFailsAndDiffers()
		{
			Assert.Empty(FormPrintTests.KnownOpenFailures.Keys
				.Where(FormPrintTests.KnownFormDifferences.Contains));
		}
	}
}
