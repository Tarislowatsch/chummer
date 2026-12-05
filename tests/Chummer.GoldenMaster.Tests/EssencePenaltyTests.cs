using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// - frmCreate sets the MAG maximum from this penalty: a negative one crashed the Great Dragons
	[Collection(AppHost.Collection)]
	public class EssencePenaltyTests
	{
		private static readonly string SavePath =
			Path.Combine(AppHost.AppDirectory, "essencepenaltytest.chum");

		// - a killed run skips the finally below and leaves the file behind
		public EssencePenaltyTests()
		{
			File.Delete(SavePath);
		}

		// - "<case> -> EssencePenalty"
		private static readonly IReadOnlyDictionary<string, string> Pinned =
			new Dictionary<string, string>(StringComparer.Ordinal)
			{
				{ "ESS 6", "0" },
				{ "ESS 6, 2 lost", "2" },
				{ "ESS 12", "0" },
				{ "ESS 12, 1 lost", "1" },
				{ "ESS 2", "0" },
				{ "ESS 0", "0" },
				{ "ESS 12, MAG gained at 10, then 2 regained", "-2" },
				{ "ESS 6, MAG gained at 6", "0" },
				{ "ESS 6, MAG gained at 4, then 2 regained", "-2" },
				{ "ESS 12, MAG gained at 6, then 6 regained", "0" },
			};

		// - "<case> -> MAG, RES after the load"
		// - the Combat Mage fixture saves MAG 5 and RES 1
		private static readonly IReadOnlyDictionary<string, string> PinnedLoad =
			new Dictionary<string, string>(StringComparer.Ordinal)
			{
				{ "ESS 2, created", "MAG 1, RES 1" },
				{ "ESS 2, created, saved and loaded again", "MAG 1, RES 1" },
				{ "ESS 2, created, RES instead of MAG", "MAG 5, RES 2" },
				{ "ESS 2, created, start 2 saved", "MAG 5, RES 1" },
				{ "ESS 2, in creation", "MAG 5, RES 1" },
				{ "ESS 6, created", "MAG 5, RES 1" },
				{ "ESS 12, created", "MAG 5, RES 1" },
			};

		[Fact]
		public void ThePenaltyCountsFromTheMetatypeMaximum()
		{
			Dictionary<string, string> actual = new Dictionary<string, string>(StringComparer.Ordinal)
			{
				{ "ESS 6", Penalty(WithEssence(6, 0)) },
				{ "ESS 6, 2 lost", Penalty(WithEssence(6, -2)) },
				{ "ESS 12", Penalty(WithEssence(12, 0)) },
				{ "ESS 12, 1 lost", Penalty(WithEssence(12, -1)) },
				{ "ESS 2", Penalty(WithEssence(2, 0)) },
				{ "ESS 0", Penalty(WithEssence(0, 0)) },
				{ "ESS 12, MAG gained at 10, then 2 regained", Penalty(GainedMagic(12, -2)) },
				{ "ESS 6, MAG gained at 6", Penalty(GainedMagic(6, 0)) },
				{ "ESS 6, MAG gained at 4, then 2 regained", Penalty(GainedMagic(6, -2)) },
				{ "ESS 12, MAG gained at 6, then 6 regained", Penalty(GainedMagic(12, -6)) },
			};

			PinnedLines.AssertEqual("EssencePenalty differs from the pin", Pinned, actual);
		}

		[Fact]
		public void AnOldCareerSaveLosesThePenaltyCountedFromSix()
		{
			Dictionary<string, string> actual = new Dictionary<string, string>(StringComparer.Ordinal);
			try
			{
				actual.Add("ESS 2, created", Loaded(2, true, null, false));
				actual.Add("ESS 2, created, saved and loaded again", Reloaded());
				actual.Add("ESS 2, created, RES instead of MAG", Loaded(2, true, null, true));
				actual.Add("ESS 2, created, start 2 saved", Loaded(2, true, "2", false));
				actual.Add("ESS 2, in creation", Loaded(2, false, null, false));
				actual.Add("ESS 6, created", Loaded(6, true, null, false));
				actual.Add("ESS 12, created", Loaded(12, true, null, false));
			}
			finally
			{
				File.Delete(SavePath);
			}

			PinnedLines.AssertEqual("Loaded MAG/RES differ from the pin", PinnedLoad, actual);
		}

		private static Character WithEssence(int essenceMaximum, int essenceChange)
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
			Character character = WithEssence(essenceMaximum, essenceChangeAtGain);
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

		// - the fixture saves no essenceatspecialstart, like every other fixture
		private static string Loaded(int essenceMaximum, bool created, string savedStart, bool resonance)
		{
			XmlDocument save = new XmlDocument();
			save.Load(Path.Combine(Fixtures.CharactersDir, "examples", "Combat Mage.chum"));
			XmlNode character = save.SelectSingleNode("/character");
			character["created"].InnerText = created.ToString();
			character["magenabled"].InnerText = (!resonance).ToString();
			character["resenabled"].InnerText = resonance.ToString();
			if (resonance)
				Attribute(save, "RES")["value"].InnerText = "6";
			Attribute(save, "ESS")["metatypemax"].InnerText =
				essenceMaximum.ToString(CultureInfo.InvariantCulture);
			if (savedStart != null)
				character.AppendChild(save.CreateElement("essenceatspecialstart")).InnerText = savedStart;
			save.Save(SavePath);
			return Values(LoadedCharacter());
		}

		private static string Reloaded()
		{
			LoadedCharacter().Save();
			return Values(LoadedCharacter());
		}

		private static XmlNode Attribute(XmlDocument save, string name)
		{
			return save.SelectSingleNode("/character/attributes/attribute[name = \"" + name + "\"]");
		}

		private static Character LoadedCharacter()
		{
			Character character = new Character();
			character.MugshotStore = new RecordingMugshotStore();
			character.FileName = SavePath;
			Assert.True(character.Load());
			return character;
		}

		private static string Values(Character character)
		{
			return "MAG " + character.MAG.Value + ", RES " + character.RES.Value;
		}
	}
}
