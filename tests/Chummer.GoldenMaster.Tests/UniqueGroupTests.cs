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
		// - exact: one case per loop that collects group names, one per precedence branch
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
				// - Other2 stays dropped: not every boost stacks with a precedence group
				{ "AttributeModifiers precedence0", "0" },
				{ "AttributeModifiers precedence1", "1" },
				{ "ToolTip precedence0", "REA (1) + Booster3 (3) + Ballistic Encumbrance (-1) + Impact Encumbrance (-2)" },
				{ "ToolTip precedence1", "REA (1) + Booster1 (1) + Booster3 (3) + Ballistic Encumbrance (-1) + Impact Encumbrance (-2)" },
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
			foreach (string precedence in new[] { "precedence0", "precedence1" })
			{
				Character character = new Character();
				character.Improvements.Add(Entry(precedence, 1, Improvement.ImprovementSource.Custom, "Booster1"));
				character.Improvements.Add(Entry(precedence, 3, Improvement.ImprovementSource.Custom, "Booster3"));
				character.Improvements.Add(Entry("", -1, Improvement.ImprovementSource.ArmorEncumbrance, "Ballistic Encumbrance"));
				character.Improvements.Add(Entry("", -2, Improvement.ImprovementSource.ArmorEncumbrance, "Impact Encumbrance"));
				// - an ungrouped bonus like Lightning Reflexes
				character.Improvements.Add(Entry("", 2, Improvement.ImprovementSource.Custom, "Other2"));
				actual.Add("AttributeModifiers " + precedence, character.REA.AttributeModifiers.ToString());
				actual.Add("ToolTip " + precedence, character.REA.ToolTip());
			}

			string[] differing = actual.Keys.Union(Pinned.Keys, StringComparer.Ordinal)
				.Where(key => !actual.ContainsKey(key) || !Pinned.ContainsKey(key) || actual[key] != Pinned[key])
				.OrderBy(key => key, StringComparer.Ordinal)
				.Select(key => key + ": " + (actual.ContainsKey(key) ? actual[key] : "no case")
					+ ", pinned " + (Pinned.ContainsKey(key) ? Pinned[key] : "nothing"))
				.ToArray();
			Assert.True(differing.Length == 0, "Unique groups differ from the pin:\n" + string.Join("\n", differing));
		}

		// - Value feeds ValueOf, Augmented times Rating feeds the attribute
		private static Character With(Improvement.ImprovementType type, string improvedName, bool custom)
		{
			Character character = new Character();
			foreach (KeyValuePair<string, int> group in Groups)
			{
				Improvement improvement = new Improvement();
				improvement.ImproveType = type;
				improvement.ImproveSource = Improvement.ImprovementSource.Custom;
				improvement.ImprovedName = improvedName;
				improvement.SourceName = (group.Key == "" ? "Ungrouped" : group.Key) + group.Value;
				improvement.UniqueName = group.Key;
				improvement.Value = group.Value;
				improvement.Augmented = group.Value;
				improvement.Custom = custom;
				character.Improvements.Add(improvement);
			}
			return character;
		}

		private static Improvement Entry(string unique, int augmented, Improvement.ImprovementSource source, string sourceName)
		{
			Improvement improvement = new Improvement();
			improvement.ImproveType = Improvement.ImprovementType.Attribute;
			improvement.ImproveSource = source;
			improvement.ImprovedName = "REA";
			improvement.SourceName = sourceName;
			improvement.UniqueName = unique;
			improvement.Augmented = augmented;
			return improvement;
		}
	}
}
