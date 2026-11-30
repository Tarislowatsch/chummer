using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// The print writes the raw capacity: only CalculatedCapacity shows the evaluated one.
	[Collection(AppHost.Collection)]
	public class ProgramCapacityCultureTests
	{
		// - ratings 1 to 6: above every program maxrating, unbounded ones stop at RES
		private const int HighestRating = 6;

		// - "capacity | rating" -> capacity under en-US and de-DE, read off the running code
		// - exact: every rating-based capacity in programs.xml
		private static readonly IReadOnlyDictionary<string, string> PinnedCapacities =
			new Dictionary<string, string>(StringComparer.Ordinal)
			{
				{ "Rating/2 | 1", "en-US 1, de-DE 5" },
				{ "Rating/2 | 2", "en-US 1, de-DE 1" },
				{ "Rating/2 | 3", "en-US 2, de-DE 15" },
				{ "Rating/2 | 4", "en-US 2, de-DE 2" },
				{ "Rating/2 | 5", "en-US 3, de-DE 25" },
				{ "Rating/2 | 6", "en-US 3, de-DE 3" },
			};

		[Fact]
		public void CapacitiesArePinnedPerCulture()
		{
			Dictionary<string, string> actual = new Dictionary<string, string>(StringComparer.Ordinal);
			IEnumerable<string> capacities = XmlManager.Instance.Load("programs.xml")
				.SelectNodes("/chummer/programs/program/capacity").Cast<XmlNode>()
				.Select(capacity => capacity.InnerText)
				.Where(capacity => capacity.Contains("Rating"))
				.Distinct(StringComparer.Ordinal);
			foreach (string capacity in capacities)
			{
				for (int rating = 1; rating <= HighestRating; rating++)
					actual.Add(capacity + " | " + rating, "en-US " + Capacity(capacity, rating, Fixtures.Baseline)
						+ ", de-DE " + Capacity(capacity, rating, Fixtures.German));
			}

			string[] differing = actual.Keys.Union(PinnedCapacities.Keys, StringComparer.Ordinal)
				.Where(key => !actual.ContainsKey(key) || !PinnedCapacities.ContainsKey(key) || actual[key] != PinnedCapacities[key])
				.OrderBy(key => key, StringComparer.Ordinal)
				.Select(key => key + ": " + (actual.ContainsKey(key) ? actual[key] : "no case")
					+ ", pinned " + (PinnedCapacities.ContainsKey(key) ? PinnedCapacities[key] : "nothing"))
				.ToArray();
			Assert.True(differing.Length == 0, "Program capacities differ from the pin:\n" + string.Join("\n", differing));
		}

		private static int Capacity(string capacity, int rating, CultureInfo culture)
		{
			Thread thread = Thread.CurrentThread;
			CultureInfo ambient = thread.CurrentCulture;
			thread.CurrentCulture = culture;
			try
			{
				TechProgram program = new TechProgram(new Character());
				program.Capacity = capacity;
				program.Rating = rating;
				return program.CalculatedCapacity;
			}
			finally
			{
				thread.CurrentCulture = ambient;
			}
		}
	}
}
