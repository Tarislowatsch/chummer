using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// - no shipped "/[" capacity has a bracketed first half: neither quirk triggers
	// - the pins set the capacity directly, standing in for custom data
	[Collection(AppHost.Collection)]
	public class CapacityQuirkTests
	{
		// An evaluated first half would read "[3]".
		private const int Rating = 3;
		private const string Unevaluated = "[Rating]/[2]";
		private const string Double = "[3]/[1]";

		// - case -> result or exception type, read off the running code
		// - exact: each calculator once, each CapacityRemaining reader of "/[" once
		private static readonly IReadOnlyDictionary<string, string> PinnedResults =
			new Dictionary<string, string>(StringComparer.Ordinal)
			{
				{ "Armor.CapacityRemaining, 5 with gear [3]/[1]", "4" },
				{ "Armor.CapacityRemaining, 5 with mod [3]/[1]", "4" },
				{ "ArmorMod.CalculatedCapacity [Rating]/[2]", "[Rating]/[2]" },
				{ "Cyberware.CalculatedCapacity [Rating]/[2]", "[Rating]/[2]" },
				{ "Cyberware.CapacityRemaining, 5 with child [3]/[1]", "2" },
				{ "Cyberware.CapacityRemaining, own [Rating]/[2]", "FormatException" },
				{ "Gear.CalculatedArmorCapacity [Rating]/[2]", "[Rating]/[2]" },
				{ "Gear.CalculatedCapacity [Rating]/[2]", "[Rating]/[2]" },
				{ "Gear.CapacityRemaining, 5 with child [3]/[1]", "4" },
				{ "Gear.CapacityRemaining, own [Rating]/[2]", "FormatException" },
			};

		[Fact]
		public void CapacityQuirksArePinned()
		{
			Dictionary<string, string> actual = new Dictionary<string, string>(StringComparer.Ordinal)
			{
				{ "ArmorMod.CalculatedCapacity " + Unevaluated, Result(() => NewArmorMod(Unevaluated).CalculatedCapacity) },
				{ "Cyberware.CalculatedCapacity " + Unevaluated, Result(() => NewCyberware(Unevaluated).CalculatedCapacity) },
				{ "Gear.CalculatedCapacity " + Unevaluated, Result(() => NewGear(Unevaluated, "").CalculatedCapacity) },
				{ "Gear.CalculatedArmorCapacity " + Unevaluated, Result(() => NewGear("", Unevaluated).CalculatedArmorCapacity) },
				{ "Cyberware.CapacityRemaining, own " + Unevaluated, Result(() => NewCyberware(Unevaluated).CapacityRemaining) },
				{ "Gear.CapacityRemaining, own " + Unevaluated, Result(() => NewGear(Unevaluated, "").CapacityRemaining) },
				{ "Cyberware.CapacityRemaining, 5 with child " + Double, Result(() => CyberwareWithChild(Double).CapacityRemaining) },
				{ "Gear.CapacityRemaining, 5 with child " + Double, Result(() => GearWithChild(Double).CapacityRemaining) },
				{ "Armor.CapacityRemaining, 5 with mod " + Double, Result(() => ArmorWith(NewArmorMod(Double), null).CapacityRemaining) },
				{ "Armor.CapacityRemaining, 5 with gear " + Double, Result(() => ArmorWith(null, NewGear("", Double)).CapacityRemaining) },
			};

			string[] differing = actual.Keys.Union(PinnedResults.Keys, StringComparer.Ordinal)
				.Where(key => !actual.ContainsKey(key) || !PinnedResults.ContainsKey(key) || actual[key] != PinnedResults[key])
				.OrderBy(key => key, StringComparer.Ordinal)
				.Select(key => key + ": " + (actual.ContainsKey(key) ? actual[key] : "no case")
					+ ", pinned " + (PinnedResults.ContainsKey(key) ? PinnedResults[key] : "nothing"))
				.ToArray();
			Assert.True(differing.Length == 0, "Capacity results differ from the pin:\n" + string.Join("\n", differing));
		}

		// A bracketed first half in shipped data would reach both quirks.
		[Fact]
		public void NoShippedCapacityHasABracketedFirstHalf()
		{
			string[] capacities = Directory.GetFiles(Path.Combine(AppHost.AppDirectory, "data"), "*.xml")
				.Where(path => !Path.GetFileName(path).StartsWith("custom", StringComparison.OrdinalIgnoreCase))
				.SelectMany(path => XDocument.Load(path).Descendants()
					.Where(element => element.Name.LocalName == "capacity" || element.Name.LocalName == "armorcapacity")
					.Select(element => element.Value))
				.Where(capacity => capacity.Contains("/["))
				.ToArray();

			Assert.Equal(4, capacities.Length);
			Assert.All(capacities, capacity => Assert.DoesNotContain("[", capacity.Substring(0, capacity.IndexOf("/[", StringComparison.Ordinal))));
		}

		private static string Result<T>(Func<T> read)
		{
			try
			{
				return read().ToString();
			}
			catch (Exception exception)
			{
				return exception.GetType().Name;
			}
		}

		private static ArmorMod NewArmorMod(string capacity)
		{
			ArmorMod mod = new ArmorMod(new Character());
			mod.ArmorCapacity = capacity;
			mod.Rating = Rating;
			return mod;
		}

		private static Cyberware NewCyberware(string capacity)
		{
			Cyberware cyberware = new Cyberware(new Character());
			cyberware.Capacity = capacity;
			cyberware.Rating = Rating;
			return cyberware;
		}

		private static Gear NewGear(string capacity, string armorCapacity)
		{
			Gear gear = new Gear(new Character());
			gear.Capacity = capacity;
			gear.ArmorCapacity = armorCapacity;
			gear.MaxRating = Rating;
			gear.Rating = Rating;
			return gear;
		}

		private static Cyberware CyberwareWithChild(string childCapacity)
		{
			Cyberware parent = NewCyberware("5");
			parent.Children.Add(NewCyberware(childCapacity));
			return parent;
		}

		private static Gear GearWithChild(string childCapacity)
		{
			Gear parent = NewGear("5", "");
			parent.Children.Add(NewGear(childCapacity, ""));
			return parent;
		}

		// Armor deducts its mods and gear only with ArmorSuitCapacity on.
		private static Armor ArmorWith(ArmorMod mod, Gear gear)
		{
			Character character = new Character();
			character.Options.ArmorSuitCapacity = true;
			Armor armor = new Armor(character);
			armor.ArmorCapacity = "5";
			if (mod != null)
				armor.ArmorMods.Add(mod);
			if (gear != null)
				armor.Gear.Add(gear);
			return armor;
		}
	}
}
