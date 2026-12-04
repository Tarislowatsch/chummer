using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// - DicePoolTooltip copies the skill lookup and every bonus of DicePool
	// - the numbers in the tooltip must add up to the pool
	[Collection(AppHost.Collection)]
	public class DicePoolTooltipTests
	{
		// "weapon, order: dice pool | tooltip", read off the running code
		private static readonly string[] KnownMismatches =
		{
		};

		// - how many runs each bonus reached, read off the running code
		// - a bonus no run reaches would let its copies drift unseen
		private static readonly string[] PinnedReach =
		{
			"ammo: 1486",
			"smartlink: 160",
			"specialization: 681",
		};

		[Fact]
		public void TooltipAddsUpToThePool()
		{
			string[] lines = TranslatedLoad.InLanguage<Probe>("en-us", probe => probe.Lines());
			string[] mismatches = lines.Where(line => !line.StartsWith("reach ", StringComparison.Ordinal)).ToArray();
			Assert.True(mismatches.SequenceEqual(KnownMismatches, StringComparer.Ordinal),
				"Tooltips that do not add up to the pool:\n" + string.Join("\n", mismatches.Select(line => "\"" + line + "\",")));

			string[] reach = lines.Where(line => line.StartsWith("reach ", StringComparison.Ordinal)).Select(line => line.Substring(6)).ToArray();
			Assert.True(reach.SequenceEqual(PinnedReach, StringComparer.Ordinal),
				"The bonuses reached differ from the pin:\n" + string.Join("\n", reach.Select(line => "\"" + line + "\",")));
		}

		public sealed class Probe : LanguageWorker
		{
			public string[] Lines()
			{
				XmlNodeList skills = XmlManager.Instance.Load("skills.xml").SelectNodes("/chummer/skills/skill");
				XmlNode ammoBonus = XmlManager.Instance.Load("gear.xml").SelectSingleNode("/chummer/gears/gear[name = \"Ammo: Deathdealer\"]/weaponbonus");
				List<string> mismatches = new List<string>();
				Dictionary<string, int> reach = new Dictionary<string, int>(StringComparer.Ordinal) { { "ammo", 0 }, { "smartlink", 0 }, { "specialization", 0 } };
				foreach (XmlNode node in XmlManager.Instance.Load("weapons.xml").SelectNodes("/chummer/weapons/weapon"))
				{
					// - two copies of every skill: a lookup that picks the other one changes the sum
					// - a non-exotic skill takes the first copy: only own spec first reaches the +2
					foreach (bool ownSpecFirst in new[] { false, true })
					{
						Character character = new Character();
						Weapon weapon = ProbeObjects.NewWeapon(character, node, true);

						// Ahead of the default skills: an emptied list rebuilds them.
						character.Skills.InsertRange(0, skills.Cast<XmlNode>().SelectMany(skill => ownSpecFirst
							? new[] { NewSkill(character, skill, weapon.DisplayNameShort, 3), NewSkill(character, skill, "Other", 1) }
							: new[] { NewSkill(character, skill, "Other", 1), NewSkill(character, skill, weapon.DisplayNameShort, 3) }));

						character.Improvements.Add(new Improvement { ImproveType = Improvement.ImprovementType.Smartlink, Enabled = true });
						Gear ammo = new Gear(character) { Name = "Ammo: Deathdealer", WeaponBonus = ammoBonus };
						character.Gear.Add(ammo);
						weapon.AmmoLoaded = ammo.InternalId;

						string pool = weapon.DicePool;
						string tooltip = weapon.DicePoolTooltip;
						int total = int.Parse(Regex.Matches(pool, @"-?\d+").Cast<Match>().Last().Value);
						int sum = Regex.Matches(tooltip, @"\((-?\d+)\)").Cast<Match>().Sum(match => int.Parse(match.Groups[1].Value));
						if (sum != total)
							mismatches.Add(weapon.Name + ", " + (ownSpecFirst ? "own spec first" : "own spec last") + ": " + pool + " | " + tooltip);

						reach["ammo"] += tooltip.Contains(" + Ammo: Deathdealer (1)") ? 1 : 0;
						reach["smartlink"] += tooltip.Contains(" + Smartlink (2)") ? 1 : 0;
						reach["specialization"] += tooltip.Contains(" + Specialization (2)") ? 1 : 0;
					}
				}

				return mismatches.OrderBy(line => line, StringComparer.Ordinal)
					.Concat(reach.OrderBy(entry => entry.Key, StringComparer.Ordinal).Select(entry => "reach " + entry.Key + ": " + entry.Value))
					.ToArray();
			}

			private static Skill NewSkill(Character character, XmlNode skill, string spec, int rating)
			{
				return ProbeObjects.NewSkill(character, skill["name"].InnerText, skill["attribute"].InnerText,
					skill["exotic"] != null, rating, spec);
			}
		}
	}
}
