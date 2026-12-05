using System;
using System.Collections.Generic;
using System.Linq;
using Chummer.Tests.Kernel;
using Xunit;

namespace Chummer.Tests.Rulebook
{
	public class ReprintReferenceTests
	{
		[Fact]
		public void EveryOwnerNamesTheVersionOfItsOwnBook()
		{
			FailureReport.AssertNone("Critter powers naming the other book's version",
				ReprintReferences.Findings.Where(finding => !finding.Matches).ToArray(),
				finding => finding.Description);
		}

		// - exact: a new reprint pair must be checked against its owners' books first
		[Fact]
		public void TheReprintPairsAreTheMeasuredOnes()
		{
			Assert.Equal(new[] { "Binding (RW)", "Engulf (RW)", "Spirit Pact (RW)" },
				ReprintReferences.Reprints.Select(reprint => reprint.Name)
					.OrderBy(name => name, StringComparer.Ordinal));
		}

		// - a rule whose references stop reading the data would pass the test above
		// - "none" with 0 marks a rule no reference takes: the first one becomes visible
		private static readonly IReadOnlyDictionary<string, int> PinnedSides =
			new Dictionary<string, int>(StringComparer.Ordinal)
			{
				{ "critter metavariant powers: none", 0 },
				{ "critter optional powers: base", 9 },
				{ "critter optional powers: reprint", 3 },
				{ "critter powers: base", 28 },
				{ "critter powers: reprint", 26 },
				{ "metatype optional powers: base", 3 },
				{ "metatype powers: base", 1 },
				{ "metavariant powers: none", 0 },
				{ "quality powers: none", 0 },
				{ "vessel powers: none", 0 },
			};

		[Fact]
		public void EveryRuleReachesItsMeasuredReferences()
		{
			Dictionary<string, int> actual = ReprintReferences.Findings
				.GroupBy(finding => finding.Side, StringComparer.Ordinal)
				.ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal);
			foreach (CrossFileReferences.ReferenceRule rule in ReprintReferences.CritterPowerRules
				.Where(rule => ReprintReferences.Findings.All(finding => finding.RuleId != rule.Id)))
			{
				actual.Add(rule.Id + ": none", 0);
			}

			PinReport.AssertEqual("References to a reprint pair per rule and side", PinnedSides, actual);
		}
	}
}
