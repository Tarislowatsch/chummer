using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// - frmCareer removes a deleted gear from its Parent's children: a wrong Parent keeps it
	[Collection(AppHost.Collection)]
	public class GearChildParentTests
	{
		// - "<package>: <gear> under <holder>, parent <Parent>", read off the running code
		private static readonly string[] KnownWrongParents =
		{
			"Iris Antivirus: Viral Resistance under Analyze, parent Iris Antivirus",
			"Iris Antivirus: Viral Resistance under Purge, parent Iris Antivirus",
			"Homewrecker: Shredder under Attack, parent Homewrecker",
			"Homewrecker: Area under Attack, parent Homewrecker",
			"Homewrecker: Armor Piercing under Attack, parent Homewrecker",
			"Pocket Hacker: Pilot under Agent, parent Pocket Hacker",
			"Pocket Hacker: Browse under Agent, parent Pocket Hacker",
			"Pocket Hacker: Exploit under Agent, parent Pocket Hacker",
			"Pocket Hacker: Stealth under Agent, parent Pocket Hacker",
			"Singularity Seeker: Crashguard under Browse, parent Singularity Seeker",
			"Singularity Seeker: Pilot under Agent, parent Singularity Seeker",
			"Singularity Seeker: Browse under Agent, parent Singularity Seeker",
		};

		// - every gear package whose usegear nests a usegear, as measured in gear.xml
		[Theory]
		[InlineData("Pocket Hacker")]
		[InlineData("Singularity Seeker")]
		[InlineData("Homewrecker")]
		[InlineData("Iris Antivirus")]
		public void EveryGrandchildPointsToItsHolder(string package)
		{
			Character character = new Character();
			XmlNode node = XmlManager.Instance.Load("gear.xml")
				.SelectSingleNode("/chummer/gears/gear[name = \"" + package + "\"]");
			Gear gear = new Gear(character);
			gear.Create(node, character, new TreeNode(), 0, new List<Weapon>(), new List<TreeNode>());

			List<string> wrong = new List<string>();
			int grandchildren = Collect(package, gear, 0, wrong);

			Assert.True(grandchildren > 0, package + " creates no grandchild: the case checks nothing");
			PinnedLines.AssertEqual("Gear whose Parent is not its holder",
				KnownWrongParents.Where(line => line.StartsWith(package + ":")), wrong);
		}

		private static int Collect(string package, Gear holder, int depth, List<string> wrong)
		{
			int grandchildren = 0;
			foreach (Gear child in holder.Children)
			{
				if (depth > 0)
					grandchildren++;
				if (child.Parent != holder)
				{
					wrong.Add(package + ": " + child.Name + " under " + holder.Name + ", parent "
						+ (child.Parent == null ? "none" : child.Parent.Name));
				}

				grandchildren += Collect(package, child, depth + 1, wrong);
			}

			return grandchildren;
		}
	}
}
