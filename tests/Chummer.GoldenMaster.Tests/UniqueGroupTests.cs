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
		// - C between the two Bs: the tooltip shows only the last group in its list
		private static readonly KeyValuePair<string, int>[] Groups =
		{
			new KeyValuePair<string, int>("A", 2),
			new KeyValuePair<string, int>("B", 1),
			new KeyValuePair<string, int>("C", 4),
			new KeyValuePair<string, int>("B", 3),
		};

		// - case -> result over the groups above, read off the running code
		// - exact: one case per loop that collects group names
		private static readonly IReadOnlyDictionary<string, string> Pinned =
			new Dictionary<string, string>(StringComparer.Ordinal)
			{
				{ "AttributeModifiers", "9" },
				{ "AttributeModifiers custom", "9" },
				{ "AttributeValueModifiers", "9" },
				{ "ToolTip", "LOG (1) + C4 (4)" },
				{ "ToolTip custom", "LOG (1) + C4 (4)" },
				{ "ValueOf", "9" },
				{ "ValueOf custom", "9" },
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
				improvement.SourceName = group.Key + group.Value;
				improvement.UniqueName = group.Key;
				improvement.Value = group.Value;
				improvement.Augmented = group.Value;
				improvement.Custom = custom;
				character.Improvements.Add(improvement);
			}
			return character;
		}
	}
}
