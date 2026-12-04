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
			"smartlink: 162",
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

		// - "language | weapon: tooltip" for a found, a missing and a useskill skill, read off the running code
		// - the skill name must show like the skill list shows it
		private static readonly string[] PinnedNames =
		{
			"en-us | Ares Predator IV: Pistols (0)",
			"en-us | Parashield Dart Pistol: Exotic Ranged Weapon (0)",
			"en-us | Hardliner Gloves: Unarmed Combat (0)",
			"de | Ares Predator IV: Pistols (0)",
			"de | Parashield Dart Pistol: Exotic Ranged Weapon (0)",
			"de | Hardliner Gloves: Unarmed Combat (0)",
			"fr | Ares Predator IV: Pistols (0)",
			"fr | Parashield Dart Pistol: Exotic Ranged Weapon (0)",
			"fr | Hardliner Gloves: Unarmed Combat (0)",
			"jp | Ares Predator IV: Pistols (0)",
			"jp | Parashield Dart Pistol: Exotic Ranged Weapon (0)",
			"jp | Hardliner Gloves: Unarmed Combat (0)",
		};

		[Fact]
		public void TooltipNamesTheSkillInEveryLanguage()
		{
			string[] names = new[] { "en-us", "de", "fr", "jp" }
				.SelectMany(language => TranslatedLoad.InLanguage<NameProbe>(language, probe => probe.Names())
					.Select(line => language + " | " + line))
				.ToArray();
			Assert.True(names.SequenceEqual(PinnedNames, StringComparer.Ordinal),
				"Tooltip skill names differ from the pin:\n" + string.Join("\n", names.Select(line => "\"" + line + "\",")));
		}

		public sealed class NameProbe : LanguageWorker
		{
			// Ares Predator IV finds Pistols, the Dart Pistol finds no exotic skill, Hardliner Gloves uses Unarmed Combat.
			private static readonly string[] Weapons = { "Ares Predator IV", "Parashield Dart Pistol", "Hardliner Gloves" };

			public string[] Names()
			{
				XmlDocument weapons = XmlManager.Instance.Load("weapons.xml");
				return Weapons.Select(name =>
				{
					Character character = new Character();
					Weapon weapon = ProbeObjects.NewWeapon(character, weapons.SelectSingleNode("/chummer/weapons/weapon[name = \"" + name + "\"]"));
					return name + ": " + weapon.DicePoolTooltip;
				}).ToArray();
			}
		}

		public sealed class Probe : LanguageWorker
		{
			public string[] Lines()
			{
				XmlNodeList skills = XmlManager.Instance.Load("skills.xml").SelectNodes("/chummer/skills/skill");
				HashSet<string> exotic = new HashSet<string>(skills.Cast<XmlNode>().Where(skill => skill["exotic"] != null)
					.Select(skill => skill["name"].InnerText), StringComparer.Ordinal);
				XmlNode ammoBonus = XmlManager.Instance.Load("gear.xml").SelectSingleNode("/chummer/gears/gear[name = \"Ammo: Deathdealer\"]/weaponbonus");
				List<string> mismatches = new List<string>();
				Dictionary<string, int> reach = new Dictionary<string, int>(StringComparer.Ordinal) { { "ammo", 0 }, { "smartlink", 0 }, { "specialization", 0 } };
				foreach (XmlNode node in XmlManager.Instance.Load("weapons.xml").SelectNodes("/chummer/weapons/weapon"))
				{
					// - three copies of every skill: a lookup that picks another one changes the sum
					// - a non-exotic skill takes the first copy: only own spec first reaches the +2
					foreach (bool ownSpecFirst in new[] { false, true })
					{
						Character character = new Character();
						Weapon weapon = ProbeObjects.NewWeapon(character, node, true);

						// - ahead of the default skills: an emptied list rebuilds them
						// - the category copy comes last: Flamethrowers and Laser Weapons look up that literal
						character.Skills.InsertRange(0, skills.Cast<XmlNode>().SelectMany(skill => ownSpecFirst
							? new[] { NewSkill(character, skill, weapon.DisplayNameShort, 3), NewSkill(character, skill, "Other", 1), NewSkill(character, skill, weapon.Category, 3) }
							: new[] { NewSkill(character, skill, "Other", 1), NewSkill(character, skill, weapon.DisplayNameShort, 3), NewSkill(character, skill, weapon.Category, 3) }));

						character.Improvements.Add(new Improvement { ImproveType = Improvement.ImprovementType.Smartlink, Enabled = true });
						Gear ammo = new Gear(character) { Name = "Ammo: Deathdealer", WeaponBonus = ammoBonus };
						character.Gear.Add(ammo);
						weapon.AmmoLoaded = ammo.InternalId;

						string pool = weapon.DicePool;
						string tooltip = weapon.DicePoolTooltip;
						int total = int.Parse(Regex.Matches(pool, @"-?\d+").Cast<Match>().Last().Value);
						Match[] parts = tooltip.Split(new[] { " + " }, StringSplitOptions.None)
							.Select(part => Regex.Match(part, @"^(.*) \((-?\d+)\)$")).ToArray();
						string run = weapon.Name + ", " + (ownSpecFirst ? "own spec first" : "own spec last") + ": " + pool + " | " + tooltip;
						if (parts.Any(part => !part.Success))
						{
							mismatches.Add(run);
							continue;
						}

						// - exotic skills look up the weapon's own spec (total 4), others take the first copy
						// - so a lookup that misses in both getters alike still fails here
						int expected = exotic.Contains(parts[0].Groups[1].Value) || ownSpecFirst ? 4 : 2;
						if (parts.Sum(part => int.Parse(part.Groups[2].Value)) != total || int.Parse(parts[0].Groups[2].Value) != expected)
							mismatches.Add(run);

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
