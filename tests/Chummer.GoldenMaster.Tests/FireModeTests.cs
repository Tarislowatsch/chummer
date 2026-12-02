using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// - frmCareer enables its ammo menus through Weapon.AllowMode with the codes SS, SA, BF and FA
	// - the menus cannot run here: this pins what AllowMode answers them in each language
	[Collection(AppHost.Collection)]
	public class FireModeTests
	{
		private static readonly string[] Languages = { "en-us", "de", "fr", "jp" };

		// - "language | case" -> weapons in weapons.xml allowing the code, read off the running code
		// - the mod case is Ares Predator IV (SA) with Firing Selection Change, Small Mod (FA)
		// - fr allows SA only because its translation of SA is SA
		private static readonly IReadOnlyDictionary<string, string> PinnedAnswers =
			new Dictionary<string, string>(StringComparer.Ordinal)
			{
				{ "de | BF allowed", "0" },
				{ "de | FA allowed", "0" },
				{ "de | SA allowed", "0" },
				{ "de | SS allowed", "0" },
				{ "de | mod adds FA", "refused" },
				{ "en-us | BF allowed", "138" },
				{ "en-us | FA allowed", "120" },
				{ "en-us | SA allowed", "250" },
				{ "en-us | SS allowed", "117" },
				{ "en-us | mod adds FA", "allowed" },
				{ "fr | BF allowed", "0" },
				{ "fr | FA allowed", "0" },
				{ "fr | SA allowed", "250" },
				{ "fr | SS allowed", "0" },
				{ "fr | mod adds FA", "refused" },
				{ "jp | BF allowed", "138" },
				{ "jp | FA allowed", "120" },
				{ "jp | SA allowed", "250" },
				{ "jp | SS allowed", "117" },
				{ "jp | mod adds FA", "allowed" },
			};

		[Fact]
		public void AllowModeAnswersInEveryLanguage()
		{
			Dictionary<string, string> actual = new Dictionary<string, string>(StringComparer.Ordinal);
			foreach (string language in Languages)
			{
				foreach (string line in TranslatedLoad.InLanguage<Probe>(language, probe => probe.Answers()))
				{
					int split = line.LastIndexOf(": ", StringComparison.Ordinal);
					actual.Add(language + " | " + line.Substring(0, split), line.Substring(split + 2));
				}
			}

			string[] differing = actual.Keys.Union(PinnedAnswers.Keys, StringComparer.Ordinal)
				.Where(key => !actual.ContainsKey(key) || !PinnedAnswers.ContainsKey(key) || actual[key] != PinnedAnswers[key])
				.OrderBy(key => key, StringComparer.Ordinal)
				.Select(key => key + ": " + (actual.ContainsKey(key) ? actual[key] : "no case")
					+ ", pinned " + (PinnedAnswers.ContainsKey(key) ? PinnedAnswers[key] : "nothing"))
				.ToArray();
			Assert.True(differing.Length == 0, "AllowMode answers differ from the pin:\n" + string.Join("\n", differing));
		}

		public sealed class Probe : LanguageWorker
		{
			private static readonly string[] Codes = { "SS", "SA", "BF", "FA" };

			public string[] Answers()
			{
				XmlDocument document = XmlManager.Instance.Load("weapons.xml");
				Character character = new Character();
				List<Weapon> weapons = new List<Weapon>();
				foreach (XmlNode node in document.SelectNodes("/chummer/weapons/weapon"))
					weapons.Add(NewWeapon(character, node));

				List<string> answers = Codes
					.Select(code => code + " allowed: " + weapons.Count(weapon => weapon.AllowMode(code)))
					.ToList();

				Weapon predator = NewWeapon(character, document.SelectSingleNode("/chummer/weapons/weapon[name = \"Ares Predator IV\"]"));
				WeaponMod mod = new WeaponMod(character);
				mod.Create(document.SelectSingleNode("/chummer/mods/mod[name = \"Firing Selection Change, Small Mod (FA)\"]"), new TreeNode());
				predator.WeaponMods.Add(mod);
				answers.Add("mod adds FA: " + (predator.AllowMode("FA") ? "allowed" : "refused"));
				return answers.ToArray();
			}

			private static Weapon NewWeapon(Character character, XmlNode node)
			{
				Weapon weapon = new Weapon(character);
				weapon.Create(node, character, new TreeNode(), null, null, null, false);
				return weapon;
			}
		}
	}
}
