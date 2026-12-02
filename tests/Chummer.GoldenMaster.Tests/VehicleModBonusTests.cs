using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// - TotalAccel adds a "+" bonus and multiplies anything else, TotalSpeed always multiplies
	// - Mercedes Commando Faux Frame is the one shipped mod with a plain negative modifier
	[Collection(AppHost.Collection)]
	public class VehicleModBonusTests
	{
		private const string Car = "BMW RV430 (Sedan)";

		// - case -> "accel, speed" or exception type per getter, read off the running code
		// - the sedan is 20/50 at speed 195
		private static readonly IReadOnlyDictionary<string, string> PinnedBonuses =
			new Dictionary<string, string>(StringComparer.Ordinal)
			{
				{ "no mod", "20/50, 195" },
				{ "Lighter Than Air", "10/25, 98" },
				{ "Mercedes Commando Faux Frame", "FormatException, 0" },
				{ "Turbocharger R2", "30/70, 195" },
			};

		[Fact]
		public void ModsChangeAccelAndSpeed()
		{
			Dictionary<string, string> actual = new Dictionary<string, string>(StringComparer.Ordinal)
			{
				{ "no mod", Bonuses(null, 0) },
				{ "Lighter Than Air", Bonuses("Lighter Than Air", 0) },
				{ "Mercedes Commando Faux Frame", Bonuses("Mercedes Commando Faux Frame", 0) },
				{ "Turbocharger R2", Bonuses("Turbocharger", 2) },
			};

			string[] differing = actual.Keys.Union(PinnedBonuses.Keys, StringComparer.Ordinal)
				.Where(key => !actual.ContainsKey(key) || !PinnedBonuses.ContainsKey(key) || actual[key] != PinnedBonuses[key])
				.OrderBy(key => key, StringComparer.Ordinal)
				.Select(key => key + ": " + (actual.ContainsKey(key) ? actual[key] : "no case")
					+ ", pinned " + (PinnedBonuses.ContainsKey(key) ? PinnedBonuses[key] : "nothing"))
				.ToArray();
			Assert.True(differing.Length == 0, "Vehicle bonuses differ from the pin:\n" + string.Join("\n", differing));
		}

		private static string Bonuses(string modName, int rating)
		{
			XmlDocument document = XmlManager.Instance.Load("vehicles.xml");
			Character character = new Character();
			Vehicle vehicle = new Vehicle(character);
			vehicle.Create(document.SelectSingleNode("/chummer/vehicles/vehicle[name = \"" + Car + "\"]"), new TreeNode(),
				null, null, null, null, null, false);
			if (modName != null)
			{
				VehicleMod mod = new VehicleMod(character);
				mod.Create(document.SelectSingleNode("/chummer/mods/mod[name = \"" + modName + "\"]"), new TreeNode(), rating);
				vehicle.Mods.Add(mod);
			}

			return Read(() => vehicle.TotalAccel) + ", " + Read(() => vehicle.TotalSpeed.ToString());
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
