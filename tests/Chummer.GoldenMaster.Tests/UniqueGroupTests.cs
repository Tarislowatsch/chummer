using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// No fixture repeats a group after a different one in a single call: none shows the defect.
	[Collection(AppHost.Collection)]
	public class UniqueGroupTests
	{
		// - C between the two Bs: each group shows once, with its highest entry
		// - the empty key is ungrouped, with 0 like Initiation on MAG in the fixtures
		private static readonly KeyValuePair<string, int>[] Groups =
		{
			new KeyValuePair<string, int>("", 0),
			new KeyValuePair<string, int>("A", 2),
			new KeyValuePair<string, int>("B", 1),
			new KeyValuePair<string, int>("C", 4),
			new KeyValuePair<string, int>("B", 3),
		};

		// - case -> result, read off the running code
		// - exact: one case per loop that collects group names, one per branch of the precedence chain
		private static readonly IReadOnlyDictionary<string, string> Pinned =
			new Dictionary<string, string>(StringComparer.Ordinal)
			{
				{ "AttributeModifiers", "9" },
				{ "AttributeModifiers custom", "9" },
				{ "AttributeValueModifiers", "9" },
				{ "ToolTip", "LOG (1) + Ungrouped0 (0) + A2 (2) + B3 (3) + C4 (4)" },
				{ "ToolTip custom", "LOG (1) + Ungrouped0 (0) + A2 (2) + B3 (3) + C4 (4)" },
				{ "ValueOf", "9" },
				{ "ValueOf custom", "9" },
				// - precedence keeps the armor penalty
				// - Other2 is below both group results (3, 4): dropping it is correct
				{ "AttributeModifiers precedence0", "0" },
				{ "AttributeModifiers precedence1", "1" },
				{ "ToolTip precedence0", "REA (1) + Booster3 (3) + Ballistic Encumbrance (-1) + Impact Encumbrance (-2)" },
				{ "ToolTip precedence1", "REA (1) + Booster1 (1) + Booster3 (3) + Ballistic Encumbrance (-1) + Impact Encumbrance (-2)" },
				{ "AttributeModifiers A", "2" },
				{ "ToolTip A", "REA (1) + Other2 (2) + Booster3 (3) + Ballistic Encumbrance (-1) + Impact Encumbrance (-2)" },
				// two ungrouped bonuses (+2, +1) against one booster (+1)
				{ "AttributeModifiers precedence0 below ungrouped", "3" },
				{ "AttributeModifiers precedence1 below ungrouped", "3" },
				{ "AttributeValueModifiers precedence0 below ungrouped", "3" },
				{ "AttributeValueModifiers precedence1 below ungrouped", "3" },
				{ "ToolTip precedence0 below ungrouped", "REA (1) + Other2 (2) + Other1 (1)" },
				{ "ToolTip precedence1 below ungrouped", "REA (1) + Other2 (2) + Other1 (1)" },
				{ "AttributeModifiers precedence0 below ungrouped, house rule", "1" },
				{ "AttributeModifiers precedence1 below ungrouped, house rule", "1" },
				{ "AttributeValueModifiers precedence0 below ungrouped, house rule", "1" },
				{ "AttributeValueModifiers precedence1 below ungrouped, house rule", "1" },
				{ "ToolTip precedence0 below ungrouped, house rule", "REA (1) + Booster1 (1)" },
				{ "ToolTip precedence1 below ungrouped, house rule", "REA (1) + Booster1 (1)" },
				// - one ungrouped bonus (+1) against one booster (+1): the value is the same either way
				// - only the tooltip shows which side a tie keeps
				{ "ToolTip precedence0 tie", "REA (1) + Booster1 (1)" },
				{ "ToolTip precedence1 tie", "REA (1) + Booster1 (1)" },
			};

		[Fact]
		public void UniqueGroupsArePinned()
		{
			Dictionary<string, string> actual = new Dictionary<string, string>(StringComparer.Ordinal);
			foreach (bool custom in new[] { false, true })
			{
				string suffix = custom ? " custom" : "";
				Character reach = With(Improvement.ImprovementType.Reach, "", custom);
				actual.Add("ValueOf" + suffix, new ImprovementManager(reach).ValueOf(Improvement.ImprovementType.Reach).ToString());
				Attribute logic = With(Improvement.ImprovementType.Attribute, "LOG", custom).LOG;
				actual.Add("AttributeModifiers" + suffix, logic.AttributeModifiers.ToString());
				actual.Add("ToolTip" + suffix, logic.ToolTip());
			}
			actual.Add("AttributeValueModifiers",
				With(Improvement.ImprovementType.Attribute, "LOGBase", false).LOG.AttributeValueModifiers.ToString());
			Improvement.ImprovementType attribute = Improvement.ImprovementType.Attribute;
			Improvement.ImprovementSource armor = Improvement.ImprovementSource.ArmorEncumbrance;
			Improvement.ImprovementSource other = Improvement.ImprovementSource.Custom;
			// A is an ordinary group: the plain branch.
			foreach (string group in new[] { "precedence0", "precedence1", "A" })
			{
				Character character = new Character();
				character.Improvements.Add(Create(attribute, "REA", group, 1, other, "Booster1", false));
				character.Improvements.Add(Create(attribute, "REA", group, 3, other, "Booster3", false));
				character.Improvements.Add(Create(attribute, "REA", "", -1, armor, "Ballistic Encumbrance", false));
				character.Improvements.Add(Create(attribute, "REA", "", -2, armor, "Impact Encumbrance", false));
				// An ungrouped bonus like Lightning Reflexes.
				character.Improvements.Add(Create(attribute, "REA", "", 2, other, "Other2", false));
				actual.Add("AttributeModifiers " + group, character.REA.AttributeModifiers.ToString());
				actual.Add("ToolTip " + group, character.REA.ToolTip());
			}
			foreach (bool houseRule in new[] { false, true })
			foreach (string group in new[] { "precedence0", "precedence1" })
			{
				string key = group + " below ungrouped" + (houseRule ? ", house rule" : "");
				Character character = NextToUngrouped(group, "REA", houseRule, 2, 1);
				actual.Add("AttributeModifiers " + key, character.REA.AttributeModifiers.ToString());
				actual.Add("ToolTip " + key, character.REA.ToolTip());
				actual.Add("AttributeValueModifiers " + key,
					NextToUngrouped(group, "REABase", houseRule, 2, 1).REA.AttributeValueModifiers.ToString());
			}
			foreach (string group in new[] { "precedence0", "precedence1" })
				actual.Add("ToolTip " + group + " tie", NextToUngrouped(group, "REA", false, 1).REA.ToolTip());

			string[] differing = actual.Keys.Union(Pinned.Keys, StringComparer.Ordinal)
				.Where(key => !actual.ContainsKey(key) || !Pinned.ContainsKey(key) || actual[key] != Pinned[key])
				.OrderBy(key => key, StringComparer.Ordinal)
				.Select(key => key + ": " + (actual.ContainsKey(key) ? actual[key] : "no case")
					+ ", pinned " + (Pinned.ContainsKey(key) ? Pinned[key] : "nothing"))
				.ToArray();
			Assert.True(differing.Length == 0, "Unique groups differ from the pin:\n" + string.Join("\n", differing));
		}

		// Ungrouped bonuses like Lightning Reflexes (+2) and Acceleration (+1) next to one booster.
		private static Character NextToUngrouped(string group, string improvedName, bool houseRule, params int[] ungrouped)
		{
			Improvement.ImprovementType attribute = Improvement.ImprovementType.Attribute;
			Improvement.ImprovementSource other = Improvement.ImprovementSource.Custom;
			Character character = new Character();
			character.Options.PrecedenceReplacesUngrouped = houseRule;
			character.Improvements.Add(Create(attribute, improvedName, group, 1, other, "Booster1", false));
			foreach (int value in ungrouped)
				character.Improvements.Add(Create(attribute, improvedName, "", value, other, "Other" + value, false));
			return character;
		}

		private static Character With(Improvement.ImprovementType type, string improvedName, bool custom)
		{
			Character character = new Character();
			foreach (KeyValuePair<string, int> group in Groups)
			{
				string sourceName = (group.Key == "" ? "Ungrouped" : group.Key) + group.Value;
				character.Improvements.Add(Create(type, improvedName, group.Key, group.Value,
					Improvement.ImprovementSource.Custom, sourceName, custom));
			}
			return character;
		}

		// Value feeds ValueOf, Augmented times Rating feeds the attribute.
		private static Improvement Create(Improvement.ImprovementType type, string improvedName, string unique, int value,
			Improvement.ImprovementSource source, string sourceName, bool custom)
		{
			Improvement improvement = new Improvement();
			improvement.ImproveType = type;
			improvement.ImproveSource = source;
			improvement.ImprovedName = improvedName;
			improvement.SourceName = sourceName;
			improvement.UniqueName = unique;
			improvement.Value = value;
			improvement.Augmented = value;
			improvement.Custom = custom;
			return improvement;
		}
	}
}
