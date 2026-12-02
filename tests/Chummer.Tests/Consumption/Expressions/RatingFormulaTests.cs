using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml;
using Chummer.Tests.Kernel;
using Xunit;

namespace Chummer.Tests.Consumption.Expressions
{
	// - the pickers cap the rating at <rating>: a formula over Rating on a 0 only ever sees 0
	// - "Rating * 200" then costs nothing, whatever the book says
	public class RatingFormulaTests
	{
		private static readonly string[] Fields = { "cost", "avail", "capacity", "armorcapacity", "ess", "slots" };

		// - format: <file label>/<name>, one line per entry
		private static readonly HashSet<string> KnownUnrated = new HashSet<string>(StringComparer.Ordinal)
		{
			// - kept as ChummerGenSR4 ships them, decided 02.12.2026
			"gear.xml/Missile: Inferno",
			"vehicles.xml/Mercedes Commando Faux Frame",
		};

		[Fact]
		public void NoUnratedItemUsesItsRating()
		{
			string[] unexpected = UnratedItemsUsingRating().Where(item => !KnownUnrated.Contains(item)).ToArray();

			FailureReport.AssertNone("These items have <rating>0 but a formula over Rating", unexpected);
		}

		// - a stale entry would silently cover a future item of the same name
		[Fact]
		public void AllowlistedItemsAllStillUseTheirRating()
		{
			HashSet<string> actual = new HashSet<string>(UnratedItemsUsingRating(), StringComparer.Ordinal);

			FailureReport.AssertNone("These allowlisted items no longer match: remove them",
				KnownUnrated.Where(item => !actual.Contains(item)).ToArray());
		}

		private static IEnumerable<string> UnratedItemsUsingRating()
		{
			return DataPaths.DataFilesWithPacks.SelectMany(file => Xml.Load(file.FilePath)
				.SelectNodes("//*[rating = '0']").Cast<XmlNode>()
				.Where(item => Fields.Any(field => item[field] != null && item[field].InnerText.Contains("Rating")))
				.Select(item => file.Label + "/" + (item["name"]?.InnerText ?? "(no name)")));
		}
	}
}
