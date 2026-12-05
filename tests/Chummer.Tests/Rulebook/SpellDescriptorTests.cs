using System;
using System.Collections.Generic;
using System.Linq;
using Chummer.Tests.Kernel;
using Xunit;

namespace Chummer.Tests.Rulebook
{
	public class SpellDescriptorTests
	{
		// - Hazard Pay prints these two without descriptors
		private static readonly HashSet<string> KnownSpellsWithoutDescriptor =
			new HashSet<string>(StringComparer.Ordinal)
			{
				"Air Filter",
				"Insulate",
			};

		[Fact]
		public void EverySpellOfACategoryWithDescriptorsHasOne()
		{
			FailureReport.AssertNoneInFull("Spells without a descriptor",
				Missing().Where(name => !KnownSpellsWithoutDescriptor.Contains(name)).ToArray());
		}

		[Fact]
		public void AllowlistedSpellsStillLackADescriptor()
		{
			string[] missing = Missing().ToArray();
			FailureReport.AssertNoneInFull(
				"These spells have a descriptor (or are gone) and must be removed from "
					+ nameof(KnownSpellsWithoutDescriptor),
				KnownSpellsWithoutDescriptor.Where(name => !missing.Contains(name, StringComparer.Ordinal))
					.OrderBy(name => name, StringComparer.Ordinal).ToArray());
		}

		// - a selector that reads nothing would pass both tests above
		private static readonly IReadOnlyDictionary<string, int> PinnedSides =
			new Dictionary<string, int>(StringComparer.Ordinal)
			{
				{ "Combat: with", 49 },
				{ "Detection: with", 46 },
				{ "Geomancy Ritual: without", 4 },
				{ "Health: with", 6 },
				{ "Health: without", 27 },
				{ "Illusion: with", 43 },
				{ "Manipulation: with", 76 },
				{ "Manipulation: without", 2 },
			};

		[Fact]
		public void EveryCategoryReachesItsMeasuredSpells()
		{
			PinReport.AssertEqual("Spells per category, with and without descriptor", PinnedSides,
				SpellData.Files.SelectMany(file => SpellDescriptors.SidesIn(file.Document))
					.GroupBy(side => side, StringComparer.Ordinal)
					.ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal));
		}

		private static IEnumerable<string> Missing()
		{
			return SpellData.Files.SelectMany(file => SpellDescriptors.MissingIn(file.Document));
		}
	}
}
