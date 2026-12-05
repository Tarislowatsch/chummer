using System;
using System.Collections.Generic;
using System.Linq;
using Chummer.Tests.Kernel;
using Xunit;

namespace Chummer.Tests.Localization
{
	public class SpecializationTextTests
	{
		// - fix new cases in the data, do not list them here
		private static readonly IReadOnlyDictionary<string, string> KnownRepeatedSpecializations =
			new Dictionary<string, string>(StringComparer.Ordinal)
			{
				{ "de skills/Heavy Weapons: Granatwerfer", "Grenade Launchers, Guided Missiles" },
				{ "fr knowledgeskills/Politics: Politique", "Political, Politics" },
				{ "jp knowledgeskills/Politics: 政治", "Political, Politics" },
			};

		[Fact]
		public void NoSkillShowsASpecializationTwice()
		{
			PinReport.AssertEqual("Specializations one skill shows twice", KnownRepeatedSpecializations,
				SpecializationTexts.RepeatedInData());
		}

		// - once the list above is empty, a selector that reads nothing would still pass
		// - bumping a number is only correct for a deliberate data change
		private static readonly IReadOnlyDictionary<string, int> PinnedSpecCounts =
			new Dictionary<string, int>(StringComparer.Ordinal)
			{
				{ "de", 970 },
				{ "en", 1000 },
				{ "fr", 988 },
				{ "jp", 943 },
			};

		[Fact]
		public void EveryLanguageReadsItsMeasuredSpecCount()
		{
			Dictionary<string, int> actual = TranslationReferences.Languages.ToDictionary(
				language => language,
				language => SpecializationTexts.TranslationsOf(
					TranslationReferences.EntriesFor(language)).Count,
				StringComparer.Ordinal);
			actual.Add("en", SpecializationTexts.SpecsIn(SpecializationTexts.EnglishSkills()).Count());

			PinReport.AssertEqual("Translated specs per language, every English spec as en",
				PinnedSpecCounts,
				actual);
		}
	}
}
