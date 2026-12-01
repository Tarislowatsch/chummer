using System;
using System.Collections.Generic;
using System.Linq;
using Chummer.Tests.Kernel;
using Xunit;

namespace Chummer.Tests.Consumption.Expressions
{
	public class DrainExpressionTests
	{
		[Fact]
		public void EveryDrainEvaluatesAtEveryConsumer()
		{
			Dictionary<string, DrainExpressions.Chain> chains = DrainExpressions.ApplicationChains()
				.ToDictionary(chain => chain.Site, StringComparer.Ordinal);
			List<string> failures = new List<string>();

			foreach (DrainExpressions.Consumer consumer in DrainExpressions.Consumers)
			{
				string[] drains = DrainExpressions.DrainValuesFor(consumer.DataFile).ToArray();
				Assert.True(drains.Length > 0, consumer.DataFile + " yields no <drain> to check.");

				string site = SiteOf(consumer.Start);
				DrainExpressions.Chain chain;
				Assert.True(chains.TryGetValue(site, out chain), "No attribute chain starts at " + site + ".");

				foreach (string drain in drains)
				{
					string failure = DrainExpressions.FailureOf(drain, chain.Codes);
					if (failure != null)
						failures.Add(site + ": " + consumer.DataFile + " '" + drain + "' " + failure);
				}
			}

			FailureReport.AssertNone("These drains break where they are evaluated", failures);
		}

		// - a consumer missing from the table would keep its codes unchecked
		[Fact]
		public void EveryWideAttributeChainIsClassified()
		{
			DrainExpressions.Chain[] found = DrainExpressions.ApplicationChains()
				.Where(chain => chain.Codes.Distinct(StringComparer.Ordinal).Count() >= DrainExpressions.MinimumChainCodes)
				.ToArray();
			string[] listed = DrainExpressions.Consumers.Select(consumer => consumer.Start)
				.Concat(DrainExpressions.OtherChains.Select(other => other.Start))
				.Select(SiteOf)
				.ToArray();

			string[] differences = found.Where(chain => !listed.Contains(chain.Site, StringComparer.Ordinal))
				.Select(chain => "unlisted " + chain.Site + " in " + chain.Member)
				.Concat(listed.Except(found.Select(chain => chain.Site), StringComparer.Ordinal)
					.Select(site => "no chain at " + site))
				.ToArray();

			FailureReport.AssertNoneInFull("Attribute chains and the consumer table disagree", differences);
		}

		// - each read feeds either PrintToStream or a label the form chains evaluate
		// - a new read is a cue to find its evaluation and list it
		[Fact]
		public void OnlyTheKnownSitesReadDrain()
		{
			const string read = "[\"drain\"]";
			Assert.Equal(
				new[]
				{
					new SourceAnchor("clsCharacter.cs", "Character.PrintToStream", read, 1, 2),
					new SourceAnchor("clsCharacter.cs", "Character.PrintToStream", read, 2, 2),
					new SourceAnchor("frmCareer.cs", "frmCareer.frmCareer_Load", read, 1, 2),
					new SourceAnchor("frmCareer.cs", "frmCareer.frmCareer_Load", read, 2, 2),
					new SourceAnchor("frmCareer.cs", "frmCareer.cboTradition_SelectedIndexChanged", read),
					new SourceAnchor("frmCareer.cs", "frmCareer.cboStream_SelectedIndexChanged", read),
					new SourceAnchor("frmCreate.cs", "frmCreate.cboTradition_SelectedIndexChanged", read),
					new SourceAnchor("frmCreate.cs", "frmCreate.cboStream_SelectedIndexChanged", read),
				}.Select(SiteOf),
				DrainExpressions.DrainReadSites());
		}

		// - an anchor that does not resolve shows up as its own entry in the comparison
		private static string SiteOf(SourceAnchor anchor)
		{
			SourceAnchors.Resolution resolution = SourceAnchors.Resolve(anchor);
			return resolution.Failure == null ? resolution.Site : "unresolved " + SourceAnchors.FailureOf(anchor);
		}
	}
}
