using System;
using System.Collections.Generic;
using System.Xml;
using Chummer.Tests.Kernel;
using Xunit;

namespace Chummer.Tests.Localization
{
	// - the shipped data shows only translated twins: these pin the other routes to a repeat
	public class SpecializationTextDetectionTests
	{
		private const string TwoSpecs = "<chummer><skills><skill><name>Pistols</name><specs>"
			+ "<spec>Revolvers</spec><spec>Holdouts</spec></specs></skill></skills></chummer>";

		private const string TwinSpecs = "<chummer><skills><skill><name>Pistols</name><specs>"
			+ "<spec>Revolvers</spec><spec>Revolvers</spec></specs></skill></skills></chummer>";

		[Fact]
		public void TwoSpecsTranslatedAlikeAreRepeated()
		{
			Assert.Equal(new[] { "de skills/Pistols: Pistole -> Revolvers, Holdouts" },
				Repeated(TwoSpecs, "skills/Pistols/0", "Pistole", "skills/Pistols/1", "Pistole"));
		}

		[Fact]
		public void ATranslationEqualToAnUntranslatedSpecIsRepeated()
		{
			Assert.Equal(new[] { "de skills/Pistols: Revolvers -> Revolvers, Holdouts" },
				Repeated(TwoSpecs, "skills/Pistols/1", "Revolvers"));
		}

		[Fact]
		public void DistinctTextsAreNotRepeated()
		{
			Assert.Empty(Repeated(TwoSpecs, "skills/Pistols/0", "Revolver"));
		}

		[Fact]
		public void EnglishTwinsAreRepeated()
		{
			Assert.Equal(new[] { "de skills/Pistols: Revolvers -> Revolvers, Revolvers" },
				Repeated(TwinSpecs));
		}

		[Fact]
		public void TheSameTextInTwoSkillsIsNotRepeated()
		{
			Assert.Empty(Repeated("<chummer><skills>"
				+ "<skill><name>Pistols</name><specs><spec>Revolvers</spec></specs></skill>"
				+ "<skill><name>Gunnery</name><specs><spec>Revolvers</spec></specs></skill>"
				+ "</skills></chummer>"));
		}

		// - the merge's lookup is spec[. = text]: only the first twin gets the translation
		[Fact]
		public void TwinSpecsKeepTheirOwnKeys()
		{
			XmlNodeList twins = Xml.Parse(TwinSpecs).SelectNodes("//spec");

			Assert.Equal("skills/Pistols/0", SpecializationTexts.SpecKey(twins[0]));
			Assert.Equal("skills/Pistols/1", SpecializationTexts.SpecKey(twins[1]));
		}

		// - XmlManager.Load sets the attribute once per entry: the last one stays
		[Fact]
		public void ALaterEntryForTheSameSpecWins()
		{
			XmlNode spec = Xml.Parse(TwoSpecs).SelectSingleNode("//spec");
			TranslationReferences.Entry[] entries =
			{
				SpecEntry(spec, "Trommel"),
				SpecEntry(spec, "Revolver"),
			};

			Assert.Equal("Revolver", SpecializationTexts.TranslationsOf(entries)["skills/Pistols/0"]);
		}

		// - a translation whose spec the English file lacks never reaches the list
		[Fact]
		public void ADroppedEntryIsIgnored()
		{
			TranslationReferences.Entry dropped = new TranslationReferences.Entry("de", "skills.xml",
				TranslationReferences.Kind.Spec, "Pistols: Derringers", TranslationReferences.Outcome.Dropped);

			Assert.Empty(SpecializationTexts.TranslationsOf(new[] { dropped }));
		}

		private static TranslationReferences.Entry SpecEntry(XmlNode target, string payload)
		{
			return new TranslationReferences.Entry("de", "skills.xml", TranslationReferences.Kind.Spec,
				"Pistols: Revolvers", TranslationReferences.Outcome.Applied, target, payload);
		}

		private static IEnumerable<string> Repeated(string english, params string[] keysAndTexts)
		{
			Dictionary<string, string> translations = new Dictionary<string, string>(StringComparer.Ordinal);
			for (int i = 0; i < keysAndTexts.Length; i += 2)
				translations.Add(keysAndTexts[i], keysAndTexts[i + 1]);

			foreach (KeyValuePair<string, string> entry in
				SpecializationTexts.RepeatedIn("de", Xml.Parse(english), translations))
			{
				yield return entry.Key + " -> " + entry.Value;
			}
		}
	}
}
