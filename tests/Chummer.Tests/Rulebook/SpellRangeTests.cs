using System;
using System.Collections.Generic;
using System.Linq;
using Chummer.Tests.Kernel;
using Xunit;

namespace Chummer.Tests.Rulebook
{
	public class SpellRangeTests
	{
		// - fix new cases in the data, do not list them here
		private static readonly IReadOnlyDictionary<string, string> KnownUnusualRanges =
			new Dictionary<string, string>(StringComparer.Ordinal)
			{
			};

		[Fact]
		public void EverySpellRangeHasAKnownForm()
		{
			PinReport.AssertEqual("Spell ranges outside the known forms", KnownUnusualRanges,
				SpellRanges.UnknownIn(SpellData.Files));
		}

		// - once the list above is empty, a selector that reads nothing would still pass
		// - bumping a number is only correct for a deliberate data change
		private static readonly IReadOnlyDictionary<string, int> PinnedRanges =
			new Dictionary<string, int>(StringComparer.Ordinal)
			{
				{ "LOI", 4 },
				{ "LOS", 75 },
				{ "LOS (A)", 77 },
				{ "T", 94 },
				{ "T (A)", 3 },
			};

		[Fact]
		public void EveryRangeReachesItsMeasuredSpells()
		{
			PinReport.AssertEqual("Spells per range", PinnedRanges,
				SpellData.Files.SelectMany(file => SpellRanges.RangesIn(file.Document))
					.GroupBy(range => range, StringComparer.Ordinal)
					.ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal));
		}
	}
}
