using System;
using System.Collections.Generic;
using System.Globalization;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// - frmCreate sets the MAG maximum from this penalty: a negative one crashed the Great Dragons
	[Collection(AppHost.Collection)]
	public class EssencePenaltyTests
	{
		// - "<case> -> EssencePenalty"
		private static readonly IReadOnlyDictionary<string, string> Pinned =
			new Dictionary<string, string>(StringComparer.Ordinal)
			{
				{ "ESS 6", "0" },
				{ "ESS 6, 2 lost", "2" },
				{ "ESS 12", "-6" },
				{ "ESS 12, 1 lost", "-5" },
				{ "ESS 2", "4" },
				{ "ESS 0", "6" },
				{ "ESS 12, MAG gained at 10, then 2 regained", "-2" },
				{ "ESS 6, MAG gained at 6", "0" },
				{ "ESS 12, MAG gained at 6, then 6 regained", "-6" },
			};

		[Fact]
		public void ThePenaltyCountsFromTheMetatypeMaximum()
		{
			Dictionary<string, string> actual = new Dictionary<string, string>(StringComparer.Ordinal)
			{
				{ "ESS 6", Penalty(Character(6, 0)) },
				{ "ESS 6, 2 lost", Penalty(Character(6, -2)) },
				{ "ESS 12", Penalty(Character(12, 0)) },
				{ "ESS 12, 1 lost", Penalty(Character(12, -1)) },
				{ "ESS 2", Penalty(Character(2, 0)) },
				{ "ESS 0", Penalty(Character(0, 0)) },
				{ "ESS 12, MAG gained at 10, then 2 regained", Penalty(GainedMagic(12, -2)) },
				{ "ESS 6, MAG gained at 6", Penalty(GainedMagic(6, 0)) },
				{ "ESS 12, MAG gained at 6, then 6 regained", Penalty(GainedMagic(12, -6)) },
			};

			PinnedLines.AssertEqual("EssencePenalty differs from the pin", Pinned, actual);
		}

		private static Character Character(int essenceMaximum, int essenceChange)
		{
			Character character = new Character();
			string maximum = essenceMaximum.ToString(CultureInfo.InvariantCulture);
			character.ESS.AssignLimits("0", maximum, maximum);
			if (essenceChange != 0)
				ChangeEssence(character, essenceChange);
			return character;
		}

		// - the MAG setter stores the current Essence once the character is created
		private static Character GainedMagic(int essenceMaximum, int essenceChangeAtGain)
		{
			Character character = Character(essenceMaximum, essenceChangeAtGain);
			character.Created = true;
			character.MAGEnabled = true;
			new ImprovementManager(character)
				.RemoveImprovements(Improvement.ImprovementSource.Custom, "probe");
			return character;
		}

		private static void ChangeEssence(Character character, int change)
		{
			new ImprovementManager(character).CreateImprovement(
				"", Improvement.ImprovementSource.Custom, "probe",
				Improvement.ImprovementType.Essence, "", change);
		}

		private static string Penalty(Character character)
		{
			return character.EssencePenalty.ToString(CultureInfo.InvariantCulture);
		}
	}
}
