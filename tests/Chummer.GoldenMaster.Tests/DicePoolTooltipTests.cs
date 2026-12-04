using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// - DicePoolTooltip copies the skill lookup of DicePool
	// - the numbers in the tooltip must add up to the pool
	[Collection(AppHost.Collection)]
	public class DicePoolTooltipTests
	{
		// "weapon: dice pool | tooltip", read off the running code
		private static readonly string[] KnownMismatches =
		{
			"Ares S-III Super Squirt: 4 | Exotic Ranged Weapon (2)",
			"Fichetti Pain Inducer: 4 | Exotic Ranged Weapon (2)",
			"Functional Tail (Thagomizer): 4 | Exotic Melee Weapon (2)",
			"Goring Horns: 4 | Exotic Melee Weapon (2)",
			"Hardliner Gloves: 2 | Unarmed Combat (4) + Specialization (2)",
			"Mini Rocket Cigarette: 4 | Exotic Ranged Weapon (2)",
			"Monofilament Chainsaw: 4 | Exotic Melee Weapon (2)",
			"Parashield Dart Pistol: 4 | Exotic Ranged Weapon (2)",
			"Parashield Dart Rifle: 4 | Exotic Ranged Weapon (2)",
			"Victorinox SmartStaff: Polearm: 4 | Exotic Melee Weapon (2)",
		};

		[Fact]
		public void TooltipAddsUpToThePool()
		{
			string[] mismatches = TranslatedLoad.InLanguage<Probe>("en-us", probe => probe.Mismatches());
			Assert.True(mismatches.SequenceEqual(KnownMismatches, StringComparer.Ordinal),
				"Tooltips that do not add up to the pool:\n" + string.Join("\n", mismatches.Select(line => "\"" + line + "\",")));
		}

		public sealed class Probe : LanguageWorker
		{
			public string[] Mismatches()
			{
				XmlNodeList skills = XmlManager.Instance.Load("skills.xml").SelectNodes("/chummer/skills/skill");
				List<string> mismatches = new List<string>();
				foreach (XmlNode node in XmlManager.Instance.Load("weapons.xml").SelectNodes("/chummer/weapons/weapon"))
				{
					Character character = new Character();
					Weapon weapon = new Weapon(character);
					weapon.Create(node, character, new TreeNode(), null, null, null, false);

					// - two of every skill: a lookup that finds the other one changes the sum
					// - ahead of the default skills: an emptied list rebuilds them
					character.Skills.InsertRange(0, skills.Cast<XmlNode>().SelectMany(skill => new[]
					{
						NewSkill(character, skill, "Other", 1),
						NewSkill(character, skill, weapon.DisplayNameShort, 3),
					}));

					string pool = weapon.DicePool;
					string tooltip = weapon.DicePoolTooltip;
					int total = int.Parse(Regex.Matches(pool, @"-?\d+").Cast<Match>().Last().Value);
					int sum = Regex.Matches(tooltip, @"\((-?\d+)\)").Cast<Match>().Sum(match => int.Parse(match.Groups[1].Value));
					if (sum != total)
						mismatches.Add(weapon.Name + ": " + pool + " | " + tooltip);
				}

				return mismatches.OrderBy(line => line, StringComparer.Ordinal).ToArray();
			}

			private static Skill NewSkill(Character character, XmlNode skill, string spec, int rating)
			{
				return new Skill(character)
				{
					Name = skill["name"].InnerText,
					Attribute = skill["attribute"].InnerText,
					ExoticSkill = skill["exotic"] != null,
					Rating = rating,
					Specialization = spec,
				};
			}
		}
	}
}
