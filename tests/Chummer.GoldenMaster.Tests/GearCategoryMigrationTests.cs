using System;
using System.Linq;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// - saves from older data carry gear categories that gear.xml no longer declares
	// - the de-DE prints run under en-us: no fixture loads such gear under a translation
	[Collection(AppHost.Collection)]
	public class GearCategoryMigrationTests
	{
		// - first line: language, saved name and category
		// - second line: name and category after the load, the shown category, the record lookup
		private static readonly string[] Pinned =
		{
			"en-us | Mage Sight Goggles / Vision Sensors and Imaging Devices"
				+ " | Mage Sight Goggles / Vision Enhancers"
				+ ", shown as Vision Enhancers, record",
			"en-us | Mage Sight Goggles / Vision Enhancers"
				+ " | unchanged, shown as Vision Enhancers, record",
			"en-us | Microphone / Audio Sensors and Enhancers"
				+ " | unchanged, shown as Audio Sensors and Enhancers, no record",
			"en-us | Docwagon Contract: Gold / Docwagon Contract"
				+ " | DocWagon Contract: Gold / DocWagon Contract"
				+ ", shown as DocWagon Contract, record",
			"en-us | Gas Mask / Camping and Survival Gear"
				+ " | unchanged, shown as Camping and Survival Gear, no record",
			"en-us | Unknown Goggles / Unknown Sensors"
				+ " | unchanged, shown as Unknown Sensors, no record",
			"en-us | Say \"Hi\" / Say \"Sensors\""
				+ " | unchanged, shown as Say \"Sensors\", no record",
			"en-us | Say \"Hi\" / Say \"Links\""
				+ " | unchanged, shown as Say \"Links\", no record",
			"en-us | Say \"Hi\" / Say \"Systems\""
				+ " | unchanged, shown as Say \"Systems\", no record",
			"de | Mage Sight Goggles / Vision Sensors and Imaging Devices"
				+ " | Mage Sight Goggles / Vision Enhancers"
				+ ", shown as Optische Geräte, record",
			"de | Mage Sight Goggles / Vision Enhancers"
				+ " | unchanged, shown as Optische Geräte, record",
			"de | Microphone / Audio Sensors and Enhancers"
				+ " | unchanged, shown as Audio Sensors and Enhancers, no record",
			"de | Docwagon Contract: Gold / Docwagon Contract"
				+ " | DocWagon Contract: Gold / DocWagon Contract"
				+ ", shown as DocWagon-Vertrag, record",
			"de | Gas Mask / Camping and Survival Gear"
				+ " | unchanged, shown as Camping- und Überlebensausrüstung, no record",
			"de | Unknown Goggles / Unknown Sensors"
				+ " | unchanged, shown as Unknown Sensors, no record",
			"de | Say \"Hi\" / Say \"Sensors\""
				+ " | unchanged, shown as Say \"Sensors\", no record",
			"de | Say \"Hi\" / Say \"Links\""
				+ " | unchanged, shown as Say \"Links\", no record",
			"de | Say \"Hi\" / Say \"Systems\""
				+ " | unchanged, shown as Say \"Systems\", no record",
		};

		[Fact]
		public void ALoadedGearTakesTheCategoryOfItsOnlyNamesake()
		{
			string[] lines = new Probe().Lines().Select(line => "en-us | " + line)
				.Concat(TranslatedLoad.InLanguage<Probe>("de", probe => probe.Lines())
					.Select(line => "de | " + line))
				.ToArray();

			PinnedLines.AssertEqual("Loaded gear differs from the pin", Pinned, lines);
		}

		public sealed class Probe : LanguageWorker
		{
			public string[] Lines()
			{
				return new[]
				{
					Loaded("Mage Sight Goggles", null, "Vision Sensors and Imaging Devices"),
					Loaded("Mage Sight Goggles", null, null),
					// - two namesakes: Audio Enhancers and Sensor Functions
					Loaded("Microphone", null, "Audio Sensors and Enhancers"),
					// - older data wrote DocWagon with a small w, in name and category
					Loaded("DocWagon Contract: Gold",
						"Docwagon Contract: Gold", "Docwagon Contract"),
					// - a declared category stays, even when the name lives elsewhere
					Loaded("Gas Mask", null, "Camping and Survival Gear"),
					// - custom gear gone from the data: neither the item nor its category resolves
					Loaded("Mage Sight Goggles", "Unknown Goggles", "Unknown Sensors"),
					// - custom data or an edited save may put a quote into a name
					Loaded("Mage Sight Goggles", "Say \"Hi\"", "Say \"Sensors\""),
					// - both hide Gear.Load with a copy of their own
					// - Load is called directly: the class does not follow from the category
					Loaded("Sony Emperor", "Say \"Hi\"", "Say \"Links\"", AsCommlink),
					Loaded("Vector Xim", "Say \"Hi\"", "Say \"Systems\"", AsOperatingSystem),
				};
			}

			private static Gear AsGear(Character character, XmlNode node)
			{
				Gear gear = new Gear(character);
				gear.Load(node);
				return gear;
			}

			private static Gear AsCommlink(Character character, XmlNode node)
			{
				Commlink commlink = new Commlink(character);
				commlink.Load(node);
				return commlink;
			}

			private static Gear AsOperatingSystem(Character character, XmlNode node)
			{
				OperatingSystem system = new OperatingSystem(character);
				system.Load(node);
				return system;
			}

			private static string Loaded(string dataName, string savedName, string savedCategory,
				Func<Character, XmlNode, Gear> load = null)
			{
				load = load ?? AsGear;
				Character character = new Character();
				XmlDocument data = XmlManager.Instance.Load("gear.xml");
				string record = "/chummer/gears/gear[name = " + XPathLiteral.Of(dataName) + "]";
				Gear created = ProbeObjects.NewGear(character, data.SelectSingleNode(record));

				XmlDocument save = ProbeObjects.Saved(created.Save);
				if (savedName != null)
					save.SelectSingleNode("gear/name").InnerText = savedName;
				if (savedCategory != null)
					save.SelectSingleNode("gear/category").InnerText = savedCategory;
				string saved = save.SelectSingleNode("gear/name").InnerText
					+ " / " + save.SelectSingleNode("gear/category").InnerText;

				Gear loaded;
				try
				{
					loaded = load(character, save.DocumentElement);
				}
				catch (Exception exception)
				{
					return saved + " | throws " + exception.GetType().Name;
				}

				// - the career form looks gear up by name and category: null there skips its checks
				string lookup = "/chummer/gears/gear[name = " + XPathLiteral.Of(loaded.Name)
					+ " and category = " + XPathLiteral.Of(loaded.Category) + "]";
				bool found = data.SelectSingleNode(lookup) != null;
				string after = loaded.Name + " / " + loaded.Category;
				return saved + " | " + (after == saved ? "unchanged" : after)
					+ ", shown as " + loaded.DisplayCategory
					+ ", " + (found ? "record" : "no record");
			}
		}
	}
}
