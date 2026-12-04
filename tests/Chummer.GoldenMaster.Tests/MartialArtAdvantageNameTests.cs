using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// - one English advantage name carries a different translation in different martial arts
	// - an advantage must show the translation of its own art, after Create and after Load
	[Collection(AppHost.Collection)]
	public class MartialArtAdvantageNameTests
	{
		private static readonly string[] Languages = { "de", "fr", "jp" };

		// "language | art | advantage -> shown name", read off the running code
		private static readonly string[] KnownMismatches =
		{
		};

		// - per language: advantages checked, translated, a quoted custom advantage and art
		// - a probe that reaches no translated advantage would pass on any lookup
		private static readonly string[] PinnedReach =
		{
			"de | checked: 147",
			"de | translated: 147",
			"de | quoted advantage: Say \"Hi\"",
			"de | quoted art: +1 die for Full Dodge",
			"fr | checked: 147",
			"fr | translated: 147",
			"fr | quoted advantage: Say \"Hi\"",
			"fr | quoted art: +1 die for Full Dodge",
			"jp | checked: 147",
			"jp | translated: 0",
			"jp | quoted advantage: Say \"Hi\"",
			"jp | quoted art: +1 die for Full Dodge",
		};

		[Fact]
		public void EveryAdvantageShowsTheTranslationOfItsArt()
		{
			string[] lines = Languages
				.SelectMany(language => TranslatedLoad.InLanguage<Probe>(language, probe => probe.Lines())
					.Select(line => language + " | " + line))
				.ToArray();

			string[] mismatches = lines.Where(line => !line.Contains(" | reach ")).ToArray();
			Assert.True(mismatches.SequenceEqual(KnownMismatches, StringComparer.Ordinal),
				"Advantages that do not show their art's translation:\n" + string.Join("\n", mismatches.Select(line => "\"" + line + "\",")));

			string[] reach = lines.Where(line => line.Contains(" | reach ")).Select(line => line.Replace(" | reach ", " | ")).ToArray();
			Assert.True(reach.SequenceEqual(PinnedReach, StringComparer.Ordinal),
				"The advantages reached differ from the pin:\n" + string.Join("\n", reach.Select(line => "\"" + line + "\",")));
		}

		public sealed class Probe : LanguageWorker
		{
			// Custom data or an edited save may put a quote into a name.
			private const string QuotedName = "Say \"Hi\"";

			public string[] Lines()
			{
				List<string> mismatches = new List<string>();
				int checkedCount = 0;
				int translated = 0;
				foreach (XmlNode art in XmlManager.Instance.Load("martialarts.xml").SelectNodes("/chummer/martialarts/martialart"))
				{
					foreach (XmlNode node in art.SelectNodes("advantages/advantage"))
					{
						string name = node["name"].InnerText;
						string expected = node.Attributes["translate"] != null ? node.Attributes["translate"].Value : name;
						string created = Created(node);
						string loaded = Loaded(art, name);
						checkedCount++;
						translated += expected != name ? 1 : 0;

						string key = art["name"].InnerText + " | " + name + " -> ";
						if (created == loaded && created != expected)
							mismatches.Add(key + created);
						else if (created != loaded)
							mismatches.Add(key + "create " + created + ", load " + loaded);
					}
				}

				XmlNode aikido = XmlManager.Instance.Load("martialarts.xml").SelectSingleNode("/chummer/martialarts/martialart[name = \"Aikido\"]");
				XmlNode quotedArt = aikido.CloneNode(true);
				quotedArt["name"].InnerText = QuotedName;
				return mismatches
					.Concat(new[]
					{
						"reach checked: " + checkedCount,
						"reach translated: " + translated,
						"reach quoted advantage: " + Loaded(aikido, QuotedName),
						"reach quoted art: " + Loaded(quotedArt, aikido.SelectSingleNode("advantages/advantage/name").InnerText),
					})
					.ToArray();
			}

			private static string Created(XmlNode node)
			{
				try
				{
					MartialArtAdvantage advantage = new MartialArtAdvantage(new Character());
					advantage.Create(node, new Character(), new TreeNode());
					return advantage.DisplayNameShort;
				}
				catch (Exception exception)
				{
					return "throws " + exception.GetType().Name;
				}
			}

			// The save carries only the advantage's name: the art comes from the enclosing element.
			private static string Loaded(XmlNode art, string name)
			{
				try
				{
					XmlDocument save = new XmlDocument();
					XmlElement root = save.CreateElement("martialart");
					save.AppendChild(root);
					foreach (string field in new[] { "name", "source", "page" })
						root.AppendChild(save.CreateElement(field)).InnerText = art[field].InnerText;
					root.AppendChild(save.CreateElement("rating")).InnerText = "1";
					XmlNode saved = root.AppendChild(save.CreateElement("martialartadvantages")).AppendChild(save.CreateElement("martialartadvantage"));
					saved.AppendChild(save.CreateElement("guid")).InnerText = Guid.NewGuid().ToString();
					saved.AppendChild(save.CreateElement("name")).InnerText = name;

					MartialArt martialArt = new MartialArt(new Character());
					martialArt.Load(root);
					return martialArt.Advantages.Single().DisplayNameShort;
				}
				catch (Exception exception)
				{
					return "throws " + exception.GetType().Name;
				}
			}
		}
	}
}
