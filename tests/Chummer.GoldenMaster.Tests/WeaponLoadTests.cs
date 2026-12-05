using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// - the de-DE prints run under en-us: no fixture loads a weapon under a translation
	[Collection(AppHost.Collection)]
	public class WeaponLoadTests
	{
		// - "<language> | <weapon> | range, name, page, category" after a save with an empty range
		private static readonly string[] Pinned =
		{
			"en-us | Hammerli 620S | Heavy Pistols, Hammerli 620S, 317, Light Pistols",
			"en-us | Ares Predator IV | , Ares Predator IV, 317, Heavy Pistols",
			"en-us | Unknown Blaster | , Unknown Blaster, 317, Unknown Pistols",
			"en-us | Say \"Hi\" | , Say \"Hi\", 317, Say \"Pistols\"",
			"de | Hammerli 620S | Heavy Pistols, Hammerli 620S, 362, Leichte Pistolen",
			"de | Ares Predator IV | , Ares Predator IV, 362, Schwere Pistolen",
			"de | Unknown Blaster | , Unknown Blaster, 317, Unknown Pistols",
			"de | Say \"Hi\" | , Say \"Hi\", 317, Say \"Pistols\"",
		};

		[Fact]
		public void ALoadedWeaponTakesItsRangeAndTranslationFromTheData()
		{
			string[] lines = new Probe().Lines().Select(line => "en-us | " + line)
				.Concat(TranslatedLoad.InLanguage<Probe>("de", probe => probe.Lines())
					.Select(line => "de | " + line))
				.ToArray();

			PinnedLines.AssertEqual("Loaded weapons differ from the pin", Pinned, lines);
		}

		public sealed class Probe : LanguageWorker
		{
			public string[] Lines()
			{
				return new[]
				{
					Loaded("Hammerli 620S", null, null),
					Loaded("Ares Predator IV", null, null),
					// - a custom weapon gone from the data: neither the item nor its category resolves
					Loaded("Ares Predator IV", "Unknown Blaster", "Unknown Pistols"),
					// - custom data or an edited save may put a quote into a name
					Loaded("Ares Predator IV", "Say \"Hi\"", "Say \"Pistols\""),
				};
			}

			private static string Loaded(string dataName, string savedName, string savedCategory)
			{
				Character character = new Character();
				XmlNode node = XmlManager.Instance.Load("weapons.xml")
					.SelectSingleNode("/chummer/weapons/weapon[name = \"" + dataName + "\"]");
				Weapon created = ProbeObjects.NewWeapon(character, node);

				XmlDocument save = Saved(created);
				save.SelectSingleNode("weapon/range").InnerText = "";
				if (savedName != null)
					save.SelectSingleNode("weapon/name").InnerText = savedName;
				if (savedCategory != null)
					save.SelectSingleNode("weapon/category").InnerText = savedCategory;

				Weapon loaded = new Weapon(character);
				try
				{
					loaded.Load(save.DocumentElement);
				}
				catch (Exception exception)
				{
					return (savedName ?? dataName) + " | throws " + exception.GetType().Name;
				}

				string range = Saved(loaded).SelectSingleNode("weapon/range").InnerText;
				return (savedName ?? dataName) + " | " + range
					+ ", " + loaded.DisplayNameShort + ", " + loaded.Page + ", " + loaded.DisplayCategory;
			}

			private static XmlDocument Saved(Weapon weapon)
			{
				StringBuilder text = new StringBuilder();
				using (XmlTextWriter writer = new XmlTextWriter(new StringWriter(text)))
					weapon.Save(writer);
				XmlDocument document = new XmlDocument();
				document.LoadXml(text.ToString());
				return document;
			}
		}
	}
}
