using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// - no shipped row breaks today: every attribute formula is STR or BOD times a whole number
	// - only the custom row below shows the culture defect
	[Collection(AppHost.Collection)]
	public class WeaponRangeCultureTests
	{
		// Different values: a STR row read as BOD would change its pin.
		private const int Strength = 4;
		private const int Body = 5;

		private static readonly string CustomRangePath =
			Path.Combine(AppHost.AppDirectory, "data", "custom_culturetest_ranges.xml");

		// - a killed run skips the finally below and leaves the file behind
		// - xUnit builds the class per test: neither test starts with it
		public WeaponRangeCultureTests()
		{
			File.Delete(CustomRangePath);
		}

		// - category -> short, medium, long and extreme under en-US and de-DE
		// - exact: every row in ranges.xml with an attribute in a band
		private static readonly IReadOnlyDictionary<string, string> PinnedRanges =
			new Dictionary<string, string>(StringComparer.Ordinal)
			{
				{ "Aerodynamic Grenades", "en-US 0-8 9-16 17-32 33-60, de-DE 0-8 9-16 17-32 33-60" },
				{ "Blowguns", "en-US 0-5 6-10 11-15 16-20, de-DE 0-5 6-10 11-15 16-20" },
				{ "Bows", "en-US 0-4 5-40 41-120 121-240, de-DE 0-4 5-40 41-120 121-240" },
				{ "Grenades", "en-US 0-8 9-16 17-24 25-40, de-DE 0-8 9-16 17-24 25-40" },
				{ "Shuriken", "en-US 0-4 5-8 9-20 21-28, de-DE 0-4 5-8 9-20 21-28" },
				{ "Thrown Knife", "en-US 0-4 5-8 9-12 13-20, de-DE 0-4 5-8 9-12 13-20" },
			};

		[Fact]
		public void RangesArePinnedPerCulture()
		{
			Dictionary<string, string> actual = new Dictionary<string, string>(StringComparer.Ordinal);
			IEnumerable<string> categories = XmlManager.Instance.Load("ranges.xml")
				.SelectNodes("/chummer/ranges/range").Cast<XmlNode>()
				.Where(row => row.ChildNodes.Cast<XmlNode>()
					.Any(band => band.Name != "category" && (band.InnerText.Contains("STR") || band.InnerText.Contains("BOD"))))
				.Select(row => row["category"].InnerText);
			foreach (string category in categories)
				actual.Add(category, "en-US " + Ranges(category, Fixtures.Baseline) + ", de-DE " + Ranges(category, Fixtures.German));

			string[] differing = actual.Keys.Union(PinnedRanges.Keys, StringComparer.Ordinal)
				.Where(key => !actual.ContainsKey(key) || !PinnedRanges.ContainsKey(key) || actual[key] != PinnedRanges[key])
				.OrderBy(key => key, StringComparer.Ordinal)
				.Select(key => key + ": " + (actual.ContainsKey(key) ? actual[key] : "no case")
					+ ", pinned " + (PinnedRanges.ContainsKey(key) ? PinnedRanges[key] : "nothing"))
				.ToArray();
			Assert.True(differing.Length == 0, "Weapon ranges differ from the pin:\n" + string.Join("\n", differing));
		}

		// - a user's custom data file can bring a fractional range
		// - BOD 5 times n.5 ends in ,5 under de-DE
		[Fact]
		public void FractionalCustomRangeIsCultureFree()
		{
			const string category = "Culture Test Range";
			File.WriteAllText(CustomRangePath,"<chummer><ranges><range><category>" + category + "</category><min>0</min>"
				+ "<short>BOD*0.5</short><medium>BOD*1.5</medium><long>BOD*2.5</long><extreme>BOD*3.5</extreme>"
				+ "</range></ranges></chummer>");
			try
			{
				Assert.Equal("en-US 0-2 3-7 8-12 13-17, de-DE 0-2 3-7 8-12 13-17",
					"en-US " + Ranges(category, Fixtures.Baseline) + ", de-DE " + Ranges(category, Fixtures.German));
			}
			finally
			{
				File.Delete(CustomRangePath);
			}
		}

		private static string Ranges(string category, CultureInfo culture)
		{
			Thread thread = Thread.CurrentThread;
			CultureInfo ambient = thread.CurrentCulture;
			thread.CurrentCulture = culture;
			try
			{
				Character character = new Character();
				character.STR.Value = Strength;
				character.BOD.Value = Body;
				Weapon weapon = new Weapon(character);
				weapon.SetRange(category);
				return string.Join(" ", weapon.RangeShort, weapon.RangeMedium, weapon.RangeLong, weapon.RangeExtreme);
			}
			finally
			{
				thread.CurrentCulture = ambient;
			}
		}
	}
}
