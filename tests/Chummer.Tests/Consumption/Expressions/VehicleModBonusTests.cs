using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml;
using Chummer.Tests.Kernel;
using Xunit;

namespace Chummer.Tests.Consumption.Expressions
{
	// - deliberately no allowlist: vehicles.xml is clean since the Faux Frame fix
	public class VehicleModBonusTests
	{
		// - two ratings: a formula that only breaks on one is still caught
		[Fact]
		public void EveryBonusEvaluates()
		{
			List<string> failures = new List<string>();
			XmlNode[] bonuses = VehicleModBonuses.Bonuses(VehicleModBonuses.Load()).ToArray();

			foreach (XmlNode bonus in bonuses)
			{
				foreach (int rating in new[] { 1, 6 })
				{
					try
					{
						VehicleModBonuses.Evaluate(bonus.Name, bonus.InnerText, rating);
					}
					catch (Exception exception)
					{
						failures.Add(bonus.ParentNode.ParentNode["name"].InnerText + " " + bonus.Name + " = '"
							+ bonus.InnerText + "' at " + rating + ": " + exception.GetType().Name);
					}
				}
			}

			Assert.True(bonuses.Length >= 16, "Only " + bonuses.Length + " accel and speed bonuses found, expected at least 16.");
			FailureReport.AssertNone("These vehicle mod bonuses throw in Vehicle.TotalAccel or TotalSpeed", failures);
		}

		// - an unmarked -15 evaluates fine but drives the value to 0: it was meant as an amount
		[Fact]
		public void EveryFactorIsAFraction()
		{
			string[] outOfRange = VehicleModBonuses.Bonuses(VehicleModBonuses.Load())
				.Where(bonus => !bonus.InnerText.Contains("+"))
				.Where(bonus => Math.Abs(Convert.ToDecimal(bonus.InnerText, Cultures.Application)) >= 1)
				.Select(bonus => bonus.ParentNode.ParentNode["name"].InnerText + " " + bonus.Name + " = '" + bonus.InnerText + "'")
				.ToArray();

			FailureReport.AssertNone("These factors reach 100 % or more: mark an amount with +", outOfRange);
		}

		// - updating a hash is only correct after re-reading the getter and fixing the port
		private static readonly IReadOnlyDictionary<string, string> PinnedFingerprints =
			new Dictionary<string, string>(StringComparer.Ordinal)
			{
				{ "Vehicle.TotalAccel", "93E66A71081BE1F5" },
				{ "Vehicle.TotalSpeed", "A44ED236862875ED" },
			};

		[Fact]
		public void NoGetterChangedSinceItsPortWasWritten()
		{
			PinReport.AssertEqual("Fingerprints of the ported getters", PinnedFingerprints,
				SourceMembers.Fingerprints(VehicleModBonuses.Getters));
		}
	}
}
