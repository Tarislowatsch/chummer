using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	[Collection(AppHost.Collection)]
	public class TranslationVerifyTests
	{
		// - de and fr translate every advantage: they must report none
		// - de with two gaps proves the advantage check runs at all
		private const string Gapped = "de-gaps";

		private const string UntranslatedAdvantage = "+1 DV on Blades attacks";
		private const string RemovedAdvantage = "+1 DV on Club attacks";

		// "language | exists | name | missing", read off the running code
		private static readonly string[] PinnedReports =
		{
			"de-gaps | False | " + RemovedAdvantage + " | ",
			"de-gaps | True | " + UntranslatedAdvantage + " | translate",
		};

		[Fact]
		public void VerifyReportsExactlyTheAdvantagesWithoutTranslation()
		{
			string[] reports = new[] { "de", "fr", Gapped }
				.SelectMany(language => Reports(language, "martialarts.xml", "advantage")).ToArray();
			Assert.True(reports.SequenceEqual(PinnedReports, StringComparer.Ordinal),
				"Advantages Verify reports:\n" + string.Join("\n", reports.Select(line => "\"" + line + "\",")));
		}

		// - "language | exists | name | missing", read off the running code
		// - the five metavariants of the Anaconda Shapeshifter, untranslated in de and fr
		private static readonly string[] PinnedMetavariantReports =
		{
			"de | False | Human | ",
			"de | False | Dwarf | ",
			"de | False | Elf | ",
			"de | False | Ork | ",
			"de | False | Troll | ",
			"fr | False | Human | ",
			"fr | False | Dwarf | ",
			"fr | False | Elf | ",
			"fr | False | Ork | ",
			"fr | False | Troll | ",
		};

		[Fact]
		public void VerifyReportsMissingMetavariantsByName()
		{
			string[] reports = new[] { "de", "fr" }
				.SelectMany(language => Reports(language, "metatypes.xml", "metavariant")).ToArray();
			Assert.True(reports.SequenceEqual(PinnedMetavariantReports, StringComparer.Ordinal),
				"Metavariants Verify reports:\n" + string.Join("\n", reports.Select(line => "\"" + line + "\",")));
		}

		// - "file | exists", read off the running code
		// - the override file is listed like a data file the language does not translate
		private static readonly string[] PinnedOverrideReports =
		{
			"override_verify_books.xml | False",
			"reach books.xml listed: True",
		};

		// - its own domain: Load would cache the override into books.xml for later tests
		[Fact]
		public void VerifySkipsOverrideFiles()
		{
			string[] lines = TranslatedLoad.InLanguage<OverrideProbe>("en-us", probe => probe.Lines());
			Assert.True(lines.SequenceEqual(PinnedOverrideReports, StringComparer.Ordinal),
				"Override files Verify reports:\n" + string.Join("\n", lines.Select(line => "\"" + line + "\",")));
		}

		public sealed class OverrideProbe : LanguageWorker
		{
			public string[] Lines()
			{
				string overridePath = Path.Combine(AppHost.AppDirectory, "data", "override_verify_books.xml");
				string resultPath = Path.Combine(AppHost.AppDirectory, "lang", "results_de.xml");
				XmlDocument results = new XmlDocument();
				try
				{
					File.WriteAllText(overridePath, "<chummer><books /></chummer>");
					XmlManager.Instance.Verify("de", Books());
					results.Load(resultPath);
				}
				finally
				{
					File.Delete(overridePath);
					File.Delete(resultPath);
				}

				return results.SelectNodes("/results/file[starts-with(@name, 'override')]").Cast<XmlElement>()
					.Select(file => file.GetAttribute("name") + " | " + file.GetAttribute("exists"))
					.Concat(new[] { "reach books.xml listed: " + (results.SelectSingleNode("/results/file[@name = 'books.xml']") != null) })
					.ToArray();
			}
		}

		private static IEnumerable<string> Reports(string language, string fileName, string element)
		{
			string langDirectory = Path.Combine(AppHost.AppDirectory, "lang");
			string gappedPath = Path.Combine(langDirectory, Gapped + "_data.xml");
			string resultPath = Path.Combine(langDirectory, "results_" + language + ".xml");
			XmlDocument results = new XmlDocument();
			try
			{
				if (language == Gapped)
					GappedCopyOfGerman(langDirectory).Save(gappedPath);
				XmlManager.Instance.Verify(language, Books());
				results.Load(resultPath);
			}
			finally
			{
				File.Delete(gappedPath);
				File.Delete(resultPath);
			}

			return results.SelectNodes("/results/file[@name = '" + fileName + "']//" + element).Cast<XmlNode>()
				.Select(report => language + " | " + report.Attributes["exists"].Value + " | " + report["name"].InnerText
					+ " | " + string.Join(", ", report.SelectNodes("missing").Cast<XmlNode>().Select(missing => missing.InnerText)));
		}

		// Two bonus advantages: one loses its translation, one is gone from the first art that has it.
		private static XmlDocument GappedCopyOfGerman(string langDirectory)
		{
			XmlDocument german = new XmlDocument();
			german.Load(Path.Combine(langDirectory, "de_data.xml"));
			XmlNode arts = german.SelectSingleNode("/chummer/chummer[@file = 'martialarts.xml']/martialarts");
			XmlElement untranslated = (XmlElement)arts.SelectSingleNode("martialart/advantages/advantage[. = '" + UntranslatedAdvantage + "']");
			untranslated.RemoveAttribute("translate");
			XmlNode removed = arts.SelectSingleNode("martialart/advantages/advantage[. = '" + RemovedAdvantage + "']");
			removed.ParentNode.RemoveChild(removed);
			return german;
		}

		private static List<string> Books()
		{
			return XmlManager.Instance.Load("books.xml").SelectNodes("/chummer/books/book/code")
				.Cast<XmlNode>().Select(code => code.InnerText).ToList();
		}
	}
}
