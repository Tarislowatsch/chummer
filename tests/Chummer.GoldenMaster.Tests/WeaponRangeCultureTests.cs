using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// - no row breaks today: every attribute formula is STR or BOD times a whole number
	// - the pin cannot show the defect, only that the fix keeps every range
	[Collection(AppHost.Collection)]
	public class WeaponRangeCultureTests
	{
		// Different values: a STR row read as BOD would change its pin.
		private const int Strength = 4;
		private const int Body = 5;

		// - category -> short, medium, long and extreme under en-US and de-DE, read off the running code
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
