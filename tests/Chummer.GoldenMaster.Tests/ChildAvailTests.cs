using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// - a parent's TotalAvail adds every "+" child's avail to its own
	// - Anti-Removal Device is the one shipped child with a Rating in its avail
	[Collection(AppHost.Collection)]
	public class ChildAvailTests
	{
		// - case -> parent's TotalAvail or exception type, read off the running code
		// - Commercial Explosive is 8R at its minimum rating 3, Armor Jacket 2
		// - gear goes onto armor without a category filter: the device reaches a jacket too
		// - an absolute avail with a "+" inside, as White Noise Generator has, is no surcharge
		private static readonly IReadOnlyDictionary<string, string> PinnedAvails =
			new Dictionary<string, string>(StringComparer.Ordinal)
			{
				{ "Armor Jacket with Anti-Removal Device R2", "4F" },
				{ "Armor Jacket with Area", "4R" },
				{ "Armor Jacket with White Noise Generator R2", "2" },
				{ "Commercial Explosive with Anti-Removal Device R2", "10F" },
				{ "Commercial Explosive with Anti-Removal Device R6", "14F" },
				{ "Commercial Explosive with Area", "10R" },
				{ "Cyberware 4 with child +(Rating)F R2", "6F" },
				{ "Cyberware 4 with child +2R", "6R" },
				{ "Cyberware 4 with child Rating + 1 R2", "4" },
			};

		[Fact]
		public void ChildAvailsAddToTheParent()
		{
			Dictionary<string, string> actual = new Dictionary<string, string>(StringComparer.Ordinal)
			{
				{ "Armor Jacket with Anti-Removal Device R2", ArmorWithGear("Anti-Removal Device", 2) },
				{ "Armor Jacket with Area", ArmorWithGear("Area", 0) },
				{ "Armor Jacket with White Noise Generator R2", ArmorWithGear("White Noise Generator", 2) },
				{ "Commercial Explosive with Anti-Removal Device R2", GearWithChild("Anti-Removal Device", 2) },
				{ "Commercial Explosive with Anti-Removal Device R6", GearWithChild("Anti-Removal Device", 6) },
				{ "Commercial Explosive with Area", GearWithChild("Area", 0) },
				{ "Cyberware 4 with child +(Rating)F R2", CyberwareWithChild("+(Rating)F", 2) },
				{ "Cyberware 4 with child +2R", CyberwareWithChild("+2R", 0) },
				{ "Cyberware 4 with child Rating + 1 R2", CyberwareWithChild("Rating + 1", 2) },
			};

			string[] differing = actual.Keys.Union(PinnedAvails.Keys, StringComparer.Ordinal)
				.Where(key => !actual.ContainsKey(key) || !PinnedAvails.ContainsKey(key) || actual[key] != PinnedAvails[key])
				.OrderBy(key => key, StringComparer.Ordinal)
				.Select(key => key + ": " + (actual.ContainsKey(key) ? actual[key] : "no case")
					+ ", pinned " + (PinnedAvails.ContainsKey(key) ? PinnedAvails[key] : "nothing"))
				.ToArray();
			Assert.True(differing.Length == 0, "Child avails differ from the pin:\n" + string.Join("\n", differing));
		}

		private static string GearWithChild(string childName, int childRating)
		{
			Character character = new Character();
			Gear parent = NewGear(character, "Commercial Explosive", 3);
			parent.Children.Add(NewGear(character, childName, childRating));
			return Read(() => parent.TotalAvail(false, true));
		}

		private static string ArmorWithGear(string gearName, int gearRating)
		{
			Character character = new Character();
			XmlNode node = XmlManager.Instance.Load("armor.xml").SelectSingleNode("/chummer/armors/armor[name = \"Armor Jacket\"]");
			Armor armor = new Armor(character);
			armor.Create(node, new TreeNode(), null, false, false);
			armor.Gear.Add(NewGear(character, gearName, gearRating));
			return Read(() => armor.TotalAvail);
		}

		// - no shipped cyberware child has a Rating formula with R or F: the avail is set directly
		private static string CyberwareWithChild(string childAvail, int childRating)
		{
			Character character = new Character();
			Cyberware parent = new Cyberware(character);
			parent.Avail = "4";
			Cyberware child = new Cyberware(character);
			child.Avail = childAvail;
			child.Rating = childRating;
			parent.Children.Add(child);
			return Read(() => parent.TotalAvail);
		}

		private static Gear NewGear(Character character, string name, int rating)
		{
			XmlNode node = XmlManager.Instance.Load("gear.xml").SelectSingleNode("/chummer/gears/gear[name = \"" + name + "\"]");
			Gear gear = new Gear(character);
			gear.Create(node, character, new TreeNode(), rating, new List<Weapon>(), new List<TreeNode>(),
				blnAddImprovements: false, blnCreateChildren: false);
			return gear;
		}

		private static string Read(Func<string> getter)
		{
			try
			{
				return getter();
			}
			catch (Exception exception)
			{
				return exception.GetType().Name;
			}
		}
	}
}
