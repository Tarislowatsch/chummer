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
		// - the name is the text of every child element, not the metavariant's name
		private static readonly string[] PinnedMetavariantReports =
		{
			"de | False | Human60Shift (Human)Distinctive StyleMAG1661critter2CI102 | ",
			"de | False | Dwarf75Shift (Dwarf)Distinctive StyleMAG1661critter2CI102 | ",
			"de | False | Elf80Shift (Elf)Distinctive StyleMAG1661critter2CI102 | ",
			"de | False | Ork70Shift (Ork)Distinctive StyleMAG1661critter-1CI102 | ",
			"de | False | Troll90Shift (Troll)Distinctive StyleMAG1661critter2CI102 | ",
			"fr | False | Human60Shift (Human)Distinctive StyleMAG1661critter2CI102 | ",
			"fr | False | Dwarf75Shift (Dwarf)Distinctive StyleMAG1661critter2CI102 | ",
			"fr | False | Elf80Shift (Elf)Distinctive StyleMAG1661critter2CI102 | ",
			"fr | False | Ork70Shift (Ork)Distinctive StyleMAG1661critter-1CI102 | ",
			"fr | False | Troll90Shift (Troll)Distinctive StyleMAG1661critter2CI102 | ",
		};

		[Fact]
		public void VerifyReportsMissingMetavariantsByName()
		{
			string[] reports = new[] { "de", "fr" }
				.SelectMany(language => Reports(language, "metatypes.xml", "metavariant")).ToArray();
			Assert.True(reports.SequenceEqual(PinnedMetavariantReports, StringComparer.Ordinal),
				"Metavariants Verify reports:\n" + string.Join("\n", reports.Select(line => "\"" + line + "\",")));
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
