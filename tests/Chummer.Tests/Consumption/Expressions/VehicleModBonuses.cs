using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.XPath;
using Chummer.Tests.Kernel;

namespace Chummer.Tests.Consumption.Expressions
{
	// - Vehicle.TotalAccel and TotalSpeed read a mod's <accel> and <speed> bonus
	// - a "+" marks an amount to add, anything else is a factor on the base value
	public static class VehicleModBonuses
	{
		public static readonly IReadOnlyList<string> Getters = new[] { "Vehicle.TotalAccel", "Vehicle.TotalSpeed" };

		public static XmlDocument Load()
		{
			return Xml.Load(Path.Combine(DataPaths.ChummerDataDir, "vehicles.xml"));
		}

		public static IEnumerable<XmlNode> Bonuses(XmlDocument vehicles)
		{
			return vehicles.SelectNodes("/chummer/mods/mod/bonus/accel | /chummer/mods/mod/bonus/speed").Cast<XmlNode>();
		}

		// - port of both getters: throws exactly where they would
		// - accel reads the first two halves of its "/" pair, speed has no pair
		public static void Evaluate(string field, string value, int rating)
		{
			if (!value.Contains("+"))
			{
				Convert.ToDecimal(value, Cultures.Application);
				return;
			}

			string[] parts = field == "accel" ? value.Split('/') : new[] { value };
			XPathNavigator navigator = new XmlDocument().CreateNavigator();
			for (int i = 0; i < (field == "accel" ? 2 : 1); i++)
			{
				string expression = parts[i].Replace("Rating", rating.ToString(Cultures.Application)).Replace("+", string.Empty);
				Convert.ToDecimal(navigator.Evaluate(navigator.Compile(expression)), Cultures.Application);
			}
		}
	}
}
