using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// - Weapon picks the exotic skill for these categories by an English spec literal
	// - this pins which stored spec finds the skill
	[Collection(AppHost.Collection)]
	public class LiteralSpecTests
	{
		private static readonly string[] Languages = { "en-us", "de", "fr", "jp" };

		// "language | category, spec as stored" -> dice pool | tooltip, read off the running code
		private static readonly IReadOnlyDictionary<string, string> PinnedPools =
			new Dictionary<string, string>(StringComparer.Ordinal)
			{
				{ "de | Flamethrowers, Flamethrowers", "5 | Exotic Ranged Weapon (5)" },
				{ "de | Flamethrowers, Flammenwerfer", "5 | Exotic Ranged Weapon (5)" },
				{ "de | Flamethrowers, Laser", "0 | Exotic Ranged Weapon (0)" },
				{ "de | Flamethrowers, Laser then Flammenwerfer", "5 | Exotic Ranged Weapon (5)" },
				{ "de | Laser Weapons, Flammenwerfer", "0 | Exotic Ranged Weapon (0)" },
				{ "de | Laser Weapons, Flammenwerfer then Laser", "5 | Exotic Ranged Weapon (5)" },
				{ "de | Laser Weapons, Laser", "5 | Exotic Ranged Weapon (5)" },
				{ "de | Laser Weapons, Laser Weapons", "5 | Exotic Ranged Weapon (5)" },
				{ "en-us | Flamethrowers, Flamethrowers", "5 | Exotic Ranged Weapon (5)" },
				{ "en-us | Flamethrowers, Laser Weapons", "0 | Exotic Ranged Weapon (0)" },
				{ "en-us | Flamethrowers, Laser Weapons then Flamethrowers", "5 | Exotic Ranged Weapon (5)" },
				{ "en-us | Laser Weapons, Flamethrowers", "0 | Exotic Ranged Weapon (0)" },
				{ "en-us | Laser Weapons, Flamethrowers then Laser Weapons", "5 | Exotic Ranged Weapon (5)" },
				{ "en-us | Laser Weapons, Laser Weapons", "5 | Exotic Ranged Weapon (5)" },
				{ "fr | Flamethrowers, Flamethrowers", "5 | Exotic Ranged Weapon (5)" },
				{ "fr | Flamethrowers, Laser Weapons", "0 | Exotic Ranged Weapon (0)" },
				{ "fr | Flamethrowers, Laser Weapons then Flamethrowers", "5 | Exotic Ranged Weapon (5)" },
				{ "fr | Laser Weapons, Flamethrowers", "0 | Exotic Ranged Weapon (0)" },
				{ "fr | Laser Weapons, Flamethrowers then Laser Weapons", "5 | Exotic Ranged Weapon (5)" },
				{ "fr | Laser Weapons, Laser Weapons", "5 | Exotic Ranged Weapon (5)" },
				{ "jp | Flamethrowers, Flamethrowers", "5 | Exotic Ranged Weapon (5)" },
				{ "jp | Flamethrowers, Laser Weapons", "0 | Exotic Ranged Weapon (0)" },
				{ "jp | Flamethrowers, Laser Weapons then Flamethrowers", "5 | Exotic Ranged Weapon (5)" },
				{ "jp | Laser Weapons, Flamethrowers", "0 | Exotic Ranged Weapon (0)" },
				{ "jp | Laser Weapons, Flamethrowers then Laser Weapons", "5 | Exotic Ranged Weapon (5)" },
				{ "jp | Laser Weapons, Laser Weapons", "5 | Exotic Ranged Weapon (5)" },
			};

		[Fact]
		public void DicePoolFindsTheSkillInEveryLanguage()
		{
			Dictionary<string, string> actual = new Dictionary<string, string>(StringComparer.Ordinal);
			foreach (string language in Languages)
			{
				foreach (string line in TranslatedLoad.InLanguage<Probe>(language, probe => probe.Pools()))
				{
					int split = line.IndexOf(" -> ", StringComparison.Ordinal);
					actual[language + " | " + line.Substring(0, split)] = line.Substring(split + 4);
				}
			}

			string[] differing = actual.Keys.Union(PinnedPools.Keys, StringComparer.Ordinal)
				.Where(key => !actual.ContainsKey(key) || !PinnedPools.ContainsKey(key) || actual[key] != PinnedPools[key])
				.OrderBy(key => key, StringComparer.Ordinal)
				.Select(key => "{ \"" + key + "\", \"" + (actual.ContainsKey(key) ? actual[key] : "no case")
					+ "\" }, pinned " + (PinnedPools.ContainsKey(key) ? PinnedPools[key] : "nothing"))
				.ToArray();
			Assert.True(differing.Length == 0, "Dice pools differ from the pin:\n" + string.Join("\n", differing));
		}

		public sealed class Probe : LanguageWorker
		{
			private const string Skill = "Exotic Ranged Weapon";

			private static readonly string[] Categories = { "Flamethrowers", "Laser Weapons" };

			public string[] Pools()
			{
				XmlDocument weapons = XmlManager.Instance.Load("weapons.xml");
				XmlNode skill = XmlManager.Instance.Load("skills.xml")
					.SelectSingleNode("/chummer/skills/skill[name = \"" + Skill + "\"]");
				string[] shown = Categories
					.Select(category => skill.SelectSingleNode("specs/spec[. = \"" + category + "\"]").Attributes["translate"]?.Value ?? category)
					.ToArray();
				List<string> pools = new List<string>();
				for (int i = 0; i < Categories.Length; i++)
				{
					// The other category's spec must not find the skill.
					string[] stored = { Categories[i], shown[i], shown[1 - i] };
					foreach (string spec in stored.Distinct(StringComparer.Ordinal))
						pools.Add(Categories[i] + ", " + spec + " -> " + Pool(weapons, Categories[i], spec));

					// A mismatching skill first: the second must match the translation looked up for the first.
					pools.Add(Categories[i] + ", " + shown[1 - i] + " then " + shown[i] + " -> "
						+ Pool(weapons, Categories[i], shown[1 - i], shown[i]));
				}

				return pools.ToArray();
			}

			private static string Pool(XmlDocument weapons, string category, params string[] specs)
			{
				Character character = new Character();
				foreach (string spec in specs)
				{
					character.Skills.Add(new Skill(character)
					{
						Name = Skill,
						Attribute = "AGI",
						ExoticSkill = true,
						Rating = 4,
						Specialization = spec,
					});
				}

				Weapon weapon = new Weapon(character);
				weapon.Create(weapons.SelectSingleNode("/chummer/weapons/weapon[category = \"" + category + "\"]"),
					character, new TreeNode(), null, null, null, false);
				return weapon.DicePool + " | " + weapon.DicePoolTooltip;
			}
		}
	}
}
