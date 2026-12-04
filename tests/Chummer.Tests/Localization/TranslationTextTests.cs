using System;
using System.Collections.Generic;
using System.Linq;
using Chummer.Tests.Kernel;
using Xunit;

namespace Chummer.Tests.Localization
{
	public class TranslationTextTests
	{
		// - the app shows a translation unchanged, edge whitespace included
		// - exact: an entry leaves this list in the change that fixes its data
		private static readonly IReadOnlyDictionary<string, int> KnownEdgeWhitespace =
			new Dictionary<string, int>(StringComparer.Ordinal)
			{
			};

		[Fact]
		public void NoTranslationStartsOrEndsWithWhitespace()
		{
			Dictionary<string, int> actual = TranslationReferences.AllTexts
				.Where(text => text.Text != text.Text.Trim())
				.GroupBy(text => text.Display, StringComparer.Ordinal)
				.ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal);

			PinReport.AssertEqual("Translations with whitespace at an edge", KnownEdgeWhitespace, actual);
		}

		// - once the list above is empty, a selector that reads nothing would still pass
		// - bumping a number is only correct for a deliberate data change
		private static readonly IReadOnlyDictionary<string, int> PinnedTextCounts =
			new Dictionary<string, int>(StringComparer.Ordinal)
			{
				{ "de", 7474 },
				{ "fr", 5709 },
				{ "jp", 3127 },
			};

		[Fact]
		public void EveryLanguageChecksItsMeasuredTextCount()
		{
			Dictionary<string, int> actual = TranslationReferences.AllTexts
				.GroupBy(text => text.Language, StringComparer.Ordinal)
				.ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal);

			PinReport.AssertEqual("Translated texts per language", PinnedTextCounts, actual);
		}
	}
}
