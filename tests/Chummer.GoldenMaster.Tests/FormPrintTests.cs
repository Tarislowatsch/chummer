using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.ExceptionServices;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// - trait and shards: docs/BUILDING.md, "Form net"
	// - every list below is exact: an entry that stops applying fails its fixture
	[Collection(AppHost.Collection)]
	[Trait(TraitName, TraitValue)]
	public class FormPrintTests
	{
		public const string TraitName = "Category";
		public const string TraitValue = "FormPrint";

		// - "index/count", e.g. "0/3"
		// - unset runs every fixture
		public const string ShardVariable = "CHUMMER_FORM_SHARD";

		// Their form print differs from the load print and has its own baseline.
		internal static readonly HashSet<string> KnownFormDifferences =
			new HashSet<string>(StringComparer.Ordinal)
		{
			@"10 Mercs\Iron Cavalry\The Iron Horse.chum",
			@"Horizon Adventures\Columbian Subterfuge\Amazonia Guerilla Cell Fighter (Naga).chum",
			@"Horizon Adventures\Columbian Subterfuge\The Vicar General.chum",
			@"Runner's Companion Contacts\Company Man.chum",
			@"Runner's Companion Contacts\Corporate Headhunter.chum",
			@"Runner's Companion Contacts\Firefighter.chum",
			@"Runner's Companion Contacts\Freedom Fighter.chum",
			@"Runner's Companion Contacts\High Stakes Negotiator.chum",
			@"Runner's Companion Contacts\Simsense Star.chum",
			@"Runner's Companion Contacts\Troll Street Dealer.chum",
			@"The Way of the Samurai\Troll Samurai.chum",
		};

		internal static readonly Dictionary<string, Type> KnownOpenFailures =
			new Dictionary<string, Type>(StringComparer.Ordinal)
		{
			// Its tradition is not in traditions.xml.
			{ @"10 Mercs\New Assets\Rainwalker.chum", typeof(NullReferenceException) },
		};

		// - window titles in order of appearance
		// - the host dismisses each one: see FormHost.Dismiss
		internal static readonly Dictionary<string, string[]> KnownDialogs =
			new Dictionary<string, string[]>(StringComparer.Ordinal)
		{
			{ @"Another Rainy Night\Teresa Castillo.chum", new[] { "Choose a Skill" } },
			{ @"examples\Gunslinger Adept.chum", new[] { "Choose a Skill" } },
		};

		public static IEnumerable<object[]> Cases()
		{
			return InShard(OpenableFixtures(), Environment.GetEnvironmentVariable(ShardVariable))
				.Select(path => new object[] { path });
		}

		// Unprintable fixtures have no baseline to compare with.
		internal static IEnumerable<string> OpenableFixtures()
		{
			return Fixtures.RelativePaths()
				.Where(path => !PrintTests.KnownPrintFailures.ContainsKey(path));
		}

		// No sign, no spaces: "-1/3" must not parse.
		private const NumberStyles Digits = NumberStyles.None;

		// - round robin over the sorted list: neighbours share a book and a cost profile
		// - a malformed value throws: a silently empty or full shard would hide the split
		internal static IEnumerable<string> InShard(IEnumerable<string> paths, string shard)
		{
			if (string.IsNullOrEmpty(shard))
				return paths;
			string[] parts = shard.Split('/');
			int index;
			int count;
			if (parts.Length != 2
				|| !int.TryParse(parts[0], Digits, CultureInfo.InvariantCulture, out index)
				|| !int.TryParse(parts[1], Digits, CultureInfo.InvariantCulture, out count)
				|| count < 1 || index >= count)
				throw new ArgumentException(ShardVariable + " must be \"index/count\""
					+ " with 0 <= index < count, not \"" + shard + "\".");
			return paths.Where((path, position) => position % count == index);
		}

		[Theory]
		[MemberData(nameof(Cases))]
		public void OpeningInTheFormKeepsThePrint(string relativePath)
		{
			FormHost.Result result = FormHost.Shared.Open(relativePath);

			string[] dialogs;
			if (!KnownDialogs.TryGetValue(relativePath, out dialogs))
				dialogs = new string[0];
			string[] shown = result.DialogTexts;
			Assert.True(dialogs.SequenceEqual(result.DialogTitles), relativePath + " showed "
				+ shown.Length + " dialog(s), KnownDialogs expects " + dialogs.Length + ":"
				+ string.Concat(shown.Select(text => "\n  " + text)));

			Type failure;
			if (KnownOpenFailures.TryGetValue(relativePath, out failure))
			{
				Assert.True(result.Error != null,
					relativePath + " opens now: remove it from KnownOpenFailures.");
				Assert.IsType(failure, result.Error);
				return;
			}

			if (result.Error != null)
				ExceptionDispatchInfo.Capture(result.Error).Throw();

			string print = Baselines.Format(result.Output);
			string loadBaseline = Baselines.PathFor(relativePath, Fixtures.Baseline);
			string mismatch = Baselines.Mismatch(loadBaseline, print);
			if (!KnownFormDifferences.Contains(relativePath))
			{
				Assert.True(mismatch == null, "Opening the form changes the print. " + mismatch
					+ "\nIf that is a finding, add the fixture to KnownFormDifferences"
					+ " and accept its form baseline.");
				return;
			}

			Assert.True(mismatch != null, relativePath + " prints like its load baseline now:"
				+ " remove it from KnownFormDifferences and delete its file under "
				+ Baselines.FormRoot + ".");
			string formBaseline =
				Baselines.PathFor(Baselines.FormRoot, relativePath, Fixtures.Baseline);
			Baselines.AssertMatches(formBaseline, result.Output);
		}
	}
}
