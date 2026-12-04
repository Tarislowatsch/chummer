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
		// - fix new cases in the data, do not list them here
		private static readonly IReadOnlyDictionary<string, int> KnownEdgeWhitespace =
			new Dictionary<string, int>(StringComparer.Ordinal)
			{
			};

		[Fact]
		public void NoTranslationStartsOrEndsWithWhitespace()
		{
			PinReport.AssertEqual("Translations with whitespace at an edge", KnownEdgeWhitespace,
				CountsBy(text => text.Display, text => text.Text != text.Text.Trim()));
		}

		// - Load copies an empty translation: lists and trees read from it show an empty entry
		// - exact: an entry leaves this list in the change that fixes its data
		private static readonly IReadOnlyDictionary<string, int> KnownEmptyTranslations =
			new Dictionary<string, int>(StringComparer.Ordinal)
			{
				{ "de critterpowers.xml categories/category: Allowed Optional Powers -> []", 1 },
				{ "de critterpowers.xml categories/category: Toxic Critter Powers -> []", 1 },
				{ "de gear.xml gears/gear: Austras Kok -> []", 1 },
				{ "de gear.xml gears/gear: Blackberry Cat -> []", 1 },
				{ "de spells.xml spells/spell: Shape Ice -> []", 1 },
			};

		[Fact]
		public void NoTranslationIsEmpty()
		{
			PinReport.AssertEqual("Empty translations", KnownEmptyTranslations,
				CountsBy(text => text.Display, text => text.Text.Length == 0));
		}

		// - once the lists above are empty, a selector that reads nothing would still pass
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
			PinReport.AssertEqual("Translated texts per language", PinnedTextCounts,
				CountsBy(text => text.Language, text => true));
		}

		private static Dictionary<string, int> CountsBy(
			Func<TranslationReferences.TranslatedText, string> key,
			Func<TranslationReferences.TranslatedText, bool> include)
		{
			return TranslationReferences.AllTexts.Where(include)
				.GroupBy(key, StringComparer.Ordinal)
				.ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal);
		}
	}
}
