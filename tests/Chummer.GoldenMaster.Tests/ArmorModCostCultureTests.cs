using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// No fixture carries these mods: the print shows TotalCost, but never for them.
	[Collection(AppHost.Collection)]
	public class ArmorModCostCultureTests
	{
		// - Victory breaks: its price does not end in 0
		// - Armor Jacket is the control: a whole tenth prints alike in every culture
		private static readonly string[] Armors = { "Victory (Ares)", "Armor Jacket" };

		// - "mod | armor" -> mod cost under en-US and de-DE, read off the running code
		// - exact: every mod in armor.xml priced from its armor
		private static readonly IReadOnlyDictionary<string, string> PinnedCosts =
			new Dictionary<string, string>(StringComparer.Ordinal)
			{
				{ "Natural Fiber | Armor Jacket", "en-US 90, de-DE 90" },
				{ "Natural Fiber | Victory (Ares)", "en-US 3, de-DE 25" },
				{ "YNT SoftWeave | Armor Jacket", "en-US 90, de-DE 90" },
				{ "YNT SoftWeave | Victory (Ares)", "en-US 3, de-DE 25" },
			};

		[Fact]
		public void ModCostsArePinnedPerCulture()
		{
			Dictionary<string, string> actual = new Dictionary<string, string>(StringComparer.Ordinal);
			XmlDocument data = XmlManager.Instance.Load("armor.xml");
			IEnumerable<XmlNode> mods = data.SelectNodes("/chummer/mods/mod").Cast<XmlNode>()
				.Where(mod => mod["cost"].InnerText.Contains("Armor Cost"));
			foreach (XmlNode mod in mods)
			{
				foreach (string armor in Armors)
				{
					XmlNode armorNode = data.SelectSingleNode("/chummer/armors/armor[name = \"" + armor + "\"]");
					int armorCost = Convert.ToInt32(armorNode["cost"].InnerText, CultureInfo.InvariantCulture);
					string cost = mod["cost"].InnerText;
					actual.Add(mod["name"].InnerText + " | " + armor, "en-US " + Cost(cost, armorCost, Fixtures.Baseline)
						+ ", de-DE " + Cost(cost, armorCost, Fixtures.German));
				}
			}

			string[] differing = actual.Keys.Union(PinnedCosts.Keys, StringComparer.Ordinal)
				.Where(key => !actual.ContainsKey(key) || !PinnedCosts.ContainsKey(key) || actual[key] != PinnedCosts[key])
				.OrderBy(key => key, StringComparer.Ordinal)
				.Select(key => key + ": " + (actual.ContainsKey(key) ? actual[key] : "no case")
					+ ", pinned " + (PinnedCosts.ContainsKey(key) ? PinnedCosts[key] : "nothing"))
				.ToArray();
			Assert.True(differing.Length == 0, "Armor mod costs differ from the pin:\n" + string.Join("\n", differing));
		}

		private static int Cost(string cost, int armorCost, CultureInfo culture)
		{
			Thread thread = Thread.CurrentThread;
			CultureInfo ambient = thread.CurrentCulture;
			thread.CurrentCulture = culture;
			try
			{
				Character character = new Character();
				Armor armor = new Armor(character);
				armor.Cost = armorCost;
				ArmorMod mod = new ArmorMod(character);
				mod.Cost = cost;
				mod.Parent = armor;
				return mod.TotalCost;
			}
			finally
			{
				thread.CurrentCulture = ambient;
			}
		}
	}
}
