using System;
using System.Collections.Generic;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// - precedence2 is an ordinary group: the book wants exactly that
	// - Jigsaw Skull and False Front: the higher device counts, other Disguise bonuses add
	[Collection(AppHost.Collection)]
	public class SkillPrecedenceTests
	{
		private const string Skill = "Disguise";

		private static readonly IReadOnlyDictionary<string, string> Pinned =
			new Dictionary<string, string>(StringComparer.Ordinal)
			{
				{ "False Front 4, Jigsaw Skull 3", "4" },
				{ "False Front 2, Jigsaw Skull 3", "3" },
				{ "False Front 2, Jigsaw Skull 3, ungrouped 1", "4" },
			};

		[Fact]
		public void TheHigherDisguiseDeviceCountsAndOtherBonusesAdd()
		{
			Dictionary<string, string> actual = new Dictionary<string, string>(StringComparer.Ordinal);
			actual.Add("False Front 4, Jigsaw Skull 3", DicePool(4, 3, false));
			actual.Add("False Front 2, Jigsaw Skull 3", DicePool(2, 3, false));
			actual.Add("False Front 2, Jigsaw Skull 3, ungrouped 1", DicePool(2, 3, true));

			PinnedLines.AssertEqual("Disguise dice pool modifiers differ from the pin", Pinned, actual);
		}

		private static string DicePool(int falseFront, int jigsawSkull, bool ungrouped)
		{
			Character character = new Character();
			Skill skill = ProbeObjects.NewSkill(character, Skill, "INT", false, 1, "");
			character.Skills.Add(skill);
			ImprovementManager manager = new ImprovementManager(character);
			Assert.True(manager.CreateImprovements(Improvement.ImprovementSource.Bioware, "front",
				SkillBonusOf("bioware.xml", "biowares/bioware", "False Front"), false, falseFront));
			Assert.True(manager.CreateImprovements(Improvement.ImprovementSource.Cyberware, "skull",
				SkillBonusOf("cyberware.xml", "cyberwares/cyberware", "Jigsaw Skull"), false, jigsawSkull));
			if (ungrouped)
			{
				Assert.True(manager.CreateImprovements(Improvement.ImprovementSource.Custom, "other",
					Bonus("<specificskill><name>" + Skill + "</name><bonus>1</bonus></specificskill>")));
			}

			return skill.DicePoolModifiers.ToString();
		}

		// - only the Disguise node: Jigsaw Skull's condition monitor box is beside the point
		private static XmlNode SkillBonusOf(string fileName, string collection, string name)
		{
			XmlNode node = XmlManager.Instance.Load(fileName)
				.SelectSingleNode("/chummer/" + collection + "[name = \"" + name + "\"]/bonus/specificskill");
			Assert.NotNull(node);
			Assert.Equal("2", node.Attributes["precedence"].InnerText);
			return Bonus(node.OuterXml);
		}

		private static XmlNode Bonus(string content)
		{
			XmlDocument document = new XmlDocument();
			document.LoadXml("<bonus>" + content + "</bonus>");
			return document.DocumentElement;
		}
	}
}
