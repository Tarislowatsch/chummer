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
			"de | Arnis De Mano | +1 DV on Club attacks -> +1 DV on Club attacks",
			"de | Arnis De Mano | +1 DV on Blades attacks -> +1 DV on Blades attacks",
			"de | Escrima | +1 DV on Club attacks -> +1 DV on Club attacks",
			"de | Escrima | +1 DV on Blades attacks -> +1 DV on Blades attacks",
			"de | Kali | +1 DV on Club attacks -> +1 DV on Club attacks",
			"de | Kali | +1 DV on Blades attacks -> +1 DV on Blades attacks",
			"de | Boxing | +1 DV on Unarmed Combat attacks -> +1 DV on Unarmed Combat attacks",
			"de | Musti Yudha | +1 DV on Unarmed Combat attacks -> +1 DV on Unarmed Combat attacks",
			"de | Rince an Bhata Uisce Bheatha | +1 DV on Unarmed Combat attacks -> +1 DV on Unarmed Combat attacks",
			"de | Karate | +1 DV on Unarmed Combat attacks -> +1 DV on Unarmed Combat attacks",
			"de | Kenpo | +1 DV on Unarmed Combat attacks -> +1 DV on Unarmed Combat attacks",
			"de | Soo Bahk Do | +1 DV on Unarmed Combat attacks -> +1 DV on Unarmed Combat attacks",
			"de | Kiai | +1 on Intimidation Tests -> +1 on Intimidation Tests",
			"de | Tai Chi Ch'uan | +1 on Intimidation Tests -> +1 on Intimidation Tests",
			"de | Krav Maga | +1 die on Called Shots to disarm -> +1 Würfel für Angesagtes Ziel zum Entwaffnen",
			"de | Hasidut | +1 die on Called Shots to disarm -> +1 Würfel für Angesagtes Ziel zum Entwaffnen",
			"de | ROSS | +1 die on Called Shots to disarm -> +1 Würfel für Angesagtes Ziel zum Entwaffnen",
			"de | Kung Fu | +1 DV on Unarmed Combat attacks -> +1 DV on Unarmed Combat attacks",
			"de | Hwarang-do | +1 DV on Unarmed Combat attacks -> +1 DV on Unarmed Combat attacks",
			"de | Wushu | +1 DV on Unarmed Combat attacks -> +1 DV on Unarmed Combat attacks",
			"de | Muay Thai | +1 DV on Unarmed Combat attacks -> +1 DV on Unarmed Combat attacks",
			"de | Kickboxing | +1 DV on Unarmed Combat attacks -> +1 DV on Unarmed Combat attacks",
			"de | Savate | +1 DV on Unarmed Combat attacks -> +1 DV on Unarmed Combat attacks",
			"de | Ninjutsu | +1 die on Infiltration Tests -> +1 die on Infiltration Tests",
			"de | Pentjak-Silat | +1 die on Attacks to Knockdown -> +1 Würfel für Angriffe zum Niederschlag",
			"de | Bersilat | +1 die on Attacks to Knockdown -> +1 Würfel für Angriffe zum Niederschlag",
			"de | Gatka | +1 die on Attacks to Knockdown -> +1 Würfel für Angriffe zum Niederschlag",
			"de | Sangre y Acero | +1 DV on Blades attacks -> +1 DV on Blades attacks",
			"de | Sangre y Acero | Reduce ranged combat 'attacker in melee combat' modifier by 1 -> Senkung des Fernkampfmodifikators „Angreifer im Nahkampf“ um 1",
			"de | Eztlitzli | +1 DV on Blades attacks -> +1 DV on Blades attacks",
			"de | Eztlitzli | Reduce ranged combat 'attacker in melee combat' modifier by 1 -> Senkung des Fernkampfmodifikators „Angreifer im Nahkampf“ um 1",
			"de | Ars Cybernetica | +1 DV on Blades attacks -> +1 DV on Blades attacks",
			"de | Ars Cybernetica | Reduce ranged combat 'attacker in melee combat' modifier by 1 -> Senkung des Fernkampfmodifikators „Angreifer im Nahkampf“ um 1",
			"de | Tae Kwon Do | +1 DV on Unarmed Combat attacks -> +1 DV on Unarmed Combat attacks",
			"de | Hapkido | +1 DV on Unarmed Combat attacks -> +1 DV on Unarmed Combat attacks",
			"de | Savate (Alternate) | +1 DV on Unarmed Combat attacks -> +1 DV on Unarmed Combat attacks",
			"de | Wildcat | +1 DV on Unarmed Combat attacks -> +1 DV on Unarmed Combat attacks",
			"fr | Arnis De Mano | +1 DV on Club attacks -> +1 DV on Club attacks",
			"fr | Arnis De Mano | +1 DV on Blades attacks -> +1 DV on Blades attacks",
			"fr | Escrima | +1 DV on Club attacks -> +1 DV on Club attacks",
			"fr | Escrima | +1 DV on Blades attacks -> +1 DV on Blades attacks",
			"fr | Kali | +1 DV on Club attacks -> +1 DV on Club attacks",
			"fr | Kali | +1 DV on Blades attacks -> +1 DV on Blades attacks",
			"fr | Boxing | +1 DV on Unarmed Combat attacks -> +1 DV on Unarmed Combat attacks",
			"fr | Musti Yudha | +1 DV on Unarmed Combat attacks -> +1 DV on Unarmed Combat attacks",
			"fr | Rince an Bhata Uisce Bheatha | +1 DV on Unarmed Combat attacks -> +1 DV on Unarmed Combat attacks",
			"fr | Karate | +1 DV on Unarmed Combat attacks -> +1 DV on Unarmed Combat attacks",
			"fr | Karate | +1 die for Full Parry -> +1 dé pour la parade totale",
			"fr | Kenpo | +1 DV on Unarmed Combat attacks -> +1 DV on Unarmed Combat attacks",
			"fr | Kenpo | +1 die for Full Parry -> +1 dé pour la parade totale",
			"fr | Soo Bahk Do | +1 DV on Unarmed Combat attacks -> +1 DV on Unarmed Combat attacks",
			"fr | Soo Bahk Do | +1 die for Full Parry -> +1 dé pour la parade totale",
			"fr | Kiai | +1 on Intimidation Tests -> +1 on Intimidation Tests",
			"fr | Tai Chi Ch'uan | +1 on Intimidation Tests -> +1 on Intimidation Tests",
			"fr | Kung Fu | +1 DV on Unarmed Combat attacks -> +1 DV on Unarmed Combat attacks",
			"fr | Hwarang-do | +1 DV on Unarmed Combat attacks -> +1 DV on Unarmed Combat attacks",
			"fr | Wushu | +1 DV on Unarmed Combat attacks -> +1 DV on Unarmed Combat attacks",
			"fr | Muay Thai | +1 DV on Unarmed Combat attacks -> +1 DV on Unarmed Combat attacks",
			"fr | Kickboxing | +1 DV on Unarmed Combat attacks -> +1 DV on Unarmed Combat attacks",
			"fr | Savate | +1 DV on Unarmed Combat attacks -> +1 DV on Unarmed Combat attacks",
			"fr | Ninjutsu | +1 die on Surprise Tests when initiating an attack -> +1 dé aux tests de surprise en embuscade (peut être pris 2 fois)",
			"fr | Ninjutsu | +1 die for Gymnastics Dodge -> +1 dé pour l'esquive acrobatique",
			"fr | Ninjutsu | +1 die on Infiltration Tests -> +1 die on Infiltration Tests",
			"fr | Sangre y Acero | +1 DV on Blades attacks -> +1 DV on Blades attacks",
			"fr | Eztlitzli | +1 DV on Blades attacks -> +1 DV on Blades attacks",
			"fr | Ars Cybernetica | +1 DV on Blades attacks -> +1 DV on Blades attacks",
			"fr | Tae Kwon Do | +1 DV on Unarmed Combat attacks -> +1 DV on Unarmed Combat attacks",
			"fr | Hapkido | +1 DV on Unarmed Combat attacks -> +1 DV on Unarmed Combat attacks",
			"fr | Savate (Alternate) | +1 DV on Unarmed Combat attacks -> +1 DV on Unarmed Combat attacks",
			"fr | Wildcat | +1 DV on Unarmed Combat attacks -> +1 DV on Unarmed Combat attacks",
			"fr | Wrestling | +1 die on Subduing -> +1 dé pour maîtriser l'adversaire",
			"fr | Glima | +1 die on Subduing -> +1 dé pour maîtriser l'adversaire",
			"fr | Sumo | +1 die on Subduing -> +1 dé pour maîtriser l'adversaire",
			"fr | Brazilian Jiu-Jitsu | +1 die on Subduing -> +1 dé pour maîtriser l'adversaire",
		};

		// - per language: advantages checked, translated, a quoted custom advantage and art
		// - a probe that reaches no translated advantage would pass on any lookup
		private static readonly string[] PinnedReach =
		{
			"de | checked: 147",
			"de | translated: 147",
			"de | quoted advantage: throws XPathException",
			"de | quoted art: +1 Würfel für Volles Ausweichen",
			"fr | checked: 147",
			"fr | translated: 147",
			"fr | quoted advantage: throws XPathException",
			"fr | quoted art: +1 dé pour l'esquive totale",
			"jp | checked: 147",
			"jp | translated: 0",
			"jp | quoted advantage: throws XPathException",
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
