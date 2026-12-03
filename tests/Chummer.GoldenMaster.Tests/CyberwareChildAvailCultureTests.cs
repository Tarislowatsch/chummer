using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// - a "+" avail with a Rating is a child's surcharge: TotalAvail evaluates it and prints "+" and the result
	// - no shipped row breaks today: every such formula is a whole number
	[Collection(AppHost.Collection)]
	public class CyberwareChildAvailCultureTests
	{
		// - case -> TotalAvail under en-US and de-DE, read off the running code
		// - exact: every cyberware in cyberware.xml with a "+" avail and a Rating, at its highest rating
		// - the set case brings the fraction a user's custom data file could bring
		private static readonly IReadOnlyDictionary<string, string> PinnedAvails =
			new Dictionary<string, string>(StringComparer.Ordinal)
			{
				{ "Bulk Modification R4", "en-US +4, de-DE +4" },
				{ "Customized Agility (2050) R20", "en-US +20, de-DE +20" },
				{ "Customized Agility R20", "en-US +17, de-DE +17" },
				{ "Customized Body (2050) R20", "en-US +20, de-DE +20" },
				{ "Customized Body R20", "en-US +17, de-DE +17" },
				{ "Customized Strength (2050) R20", "en-US +20, de-DE +20" },
				{ "Customized Strength R20", "en-US +17, de-DE +17" },
				{ "set +(Rating * 0.5)R R3", "en-US +1.5R, de-DE +1,5R" },
			};

		[Fact]
		public void ChildAvailsArePinnedPerCulture()
		{
			Dictionary<string, string> actual = new Dictionary<string, string>(StringComparer.Ordinal);
			foreach (XmlNode node in XmlManager.Instance.Load("cyberware.xml")
				.SelectNodes("/chummer/cyberwares/cyberware[starts-with(avail, \"+\") and contains(avail, \"Rating\")]"))
			{
				int rating = Convert.ToInt32(node["rating"].InnerText, CultureInfo.InvariantCulture);
				actual.Add(node["name"].InnerText + " R" + rating, Avails(node["avail"].InnerText, rating));
			}
			actual.Add("set +(Rating * 0.5)R R3", Avails("+(Rating * 0.5)R", 3));

			string[] differing = actual.Keys.Union(PinnedAvails.Keys, StringComparer.Ordinal)
				.Where(key => !actual.ContainsKey(key) || !PinnedAvails.ContainsKey(key) || actual[key] != PinnedAvails[key])
				.OrderBy(key => key, StringComparer.Ordinal)
				.Select(key => key + ": " + (actual.ContainsKey(key) ? actual[key] : "no case")
					+ ", pinned " + (PinnedAvails.ContainsKey(key) ? PinnedAvails[key] : "nothing"))
				.ToArray();
			Assert.True(differing.Length == 0, "Child avails differ from the pin:\n" + string.Join("\n", differing));
		}

		private static string Avails(string avail, int rating)
		{
			return "en-US " + Avail(avail, rating, Fixtures.Baseline) + ", de-DE " + Avail(avail, rating, Fixtures.German);
		}

		private static string Avail(string avail, int rating, CultureInfo culture)
		{
			Thread thread = Thread.CurrentThread;
			CultureInfo ambient = thread.CurrentCulture;
			thread.CurrentCulture = culture;
			try
			{
				Cyberware cyberware = new Cyberware(new Character());
				cyberware.Avail = avail;
				cyberware.Rating = rating;
				return cyberware.TotalAvail;
			}
			finally
			{
				thread.CurrentCulture = ambient;
			}
		}
	}
}
