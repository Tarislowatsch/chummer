using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// - Gear.TotalAvail adds each "+" child's raw avail with Convert.ToInt32
	// - Anti-Removal Device is the one shipped child with a Rating in its avail
	[Collection(AppHost.Collection)]
	public class GearChildAvailTests
	{
		// - case -> parent's English TotalAvail or exception type, read off the running code
		// - Commercial Explosive is 8R at its minimum rating 3
		private static readonly IReadOnlyDictionary<string, string> PinnedAvails =
			new Dictionary<string, string>(StringComparer.Ordinal)
			{
				{ "Commercial Explosive with Anti-Removal Device R2", "FormatException" },
				{ "Commercial Explosive with Anti-Removal Device R6", "FormatException" },
				{ "Commercial Explosive with Area", "10R" },
			};

		[Fact]
		public void ChildAvailsAddToTheParent()
		{
			Dictionary<string, string> actual = new Dictionary<string, string>(StringComparer.Ordinal)
			{
				{ "Commercial Explosive with Anti-Removal Device R2", AvailWithChild("Anti-Removal Device", 2) },
				{ "Commercial Explosive with Anti-Removal Device R6", AvailWithChild("Anti-Removal Device", 6) },
				{ "Commercial Explosive with Area", AvailWithChild("Area", 0) },
			};

			string[] differing = actual.Keys.Union(PinnedAvails.Keys, StringComparer.Ordinal)
				.Where(key => !actual.ContainsKey(key) || !PinnedAvails.ContainsKey(key) || actual[key] != PinnedAvails[key])
				.OrderBy(key => key, StringComparer.Ordinal)
				.Select(key => key + ": " + (actual.ContainsKey(key) ? actual[key] : "no case")
					+ ", pinned " + (PinnedAvails.ContainsKey(key) ? PinnedAvails[key] : "nothing"))
				.ToArray();
			Assert.True(differing.Length == 0, "Gear avails differ from the pin:\n" + string.Join("\n", differing));
		}

		private static string AvailWithChild(string childName, int childRating)
		{
			Character character = new Character();
			Gear parent = NewGear(character, "Commercial Explosive", 3);
			parent.Children.Add(NewGear(character, childName, childRating));
			try
			{
				return parent.TotalAvail(false, true);
			}
			catch (Exception exception)
			{
				return exception.GetType().Name;
			}
		}

		private static Gear NewGear(Character character, string name, int rating)
		{
			XmlNode node = XmlManager.Instance.Load("gear.xml").SelectSingleNode("/chummer/gears/gear[name = \"" + name + "\"]");
			Gear gear = new Gear(character);
			gear.Create(node, character, new TreeNode(), rating, new List<Weapon>(), new List<TreeNode>(),
				blnAddImprovements: false, blnCreateChildren: false);
			return gear;
		}
	}
}
