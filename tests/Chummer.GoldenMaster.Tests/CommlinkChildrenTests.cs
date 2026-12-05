using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// - no shipped commlink has a program child: only a custom file reaches the branch
	[Collection(AppHost.Collection)]
	public class CommlinkChildrenTests
	{
		private const string CommlinkName = "Child Test Commlink";

		private static readonly string CustomGearPath =
			Path.Combine(AppHost.AppDirectory, "data", "custom_childtest_gear.xml");

		// - a killed run skips the finally below and leaves the file behind
		public CommlinkChildrenTests()
		{
			File.Delete(CustomGearPath);
		}

		[Fact]
		public void AProgramUnderACommlinkGetsTheUnwiredPlugins()
		{
			File.WriteAllText(CustomGearPath, "<chummer><gears><gear><name>" + CommlinkName + "</name>"
				+ "<category>Commlink</category><rating>0</rating><response>3</response><signal>3</signal>"
				+ "<avail>0</avail><cost>0</cost><source>SR4</source><page>1</page>"
				+ "<gears><usegear><name>Analyze</name><category>Matrix Programs</category>"
				+ "<rating>2</rating></usegear></gears>"
				+ "</gear></gears></chummer>");
			try
			{
				Character character = new Character();
				if (!character.Options.Books.Contains("UN"))
					character.Options.Books.Add("UN");

				XmlNode node = XmlManager.Instance.Load("gear.xml")
					.SelectSingleNode("/chummer/gears/gear[name = \"" + CommlinkName + "\"]");
				Commlink commlink = new Commlink(character);
				commlink.Create(node, character, new TreeNode(), 0);

				Gear program = commlink.Children.Single();
				Assert.Equal("Analyze", program.Name);
				Assert.Equal(new[] { "Copy Protection", "Registration" },
					program.Children.Select(child => child.Name).ToArray());
			}
			finally
			{
				File.Delete(CustomGearPath);
			}
		}
	}
}
