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
	public static class VehicleModBonuses
	{
		public static readonly IReadOnlyList<string> Getters = new[] { "Vehicle.TotalAccel", "Vehicle.TotalSpeed" };

		// - packs included: a pack's mod reaches the same getters
		// - "<file> <mod> <field> = '<value>'" for the failure lines
		public static IEnumerable<(string Label, XmlNode Bonus)> Bonuses()
		{
			return DataPaths.FilesWithPacks("vehicles.xml").SelectMany(path => Xml.Load(path)
				.SelectNodes("/chummer/mods/mod/bonus/accel | /chummer/mods/mod/bonus/speed").Cast<XmlNode>()
				.Select(bonus => (Path.GetFileName(path) + " " + bonus.ParentNode.ParentNode["name"].InnerText + " "
					+ bonus.Name + " = '" + bonus.InnerText + "'", bonus)));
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
