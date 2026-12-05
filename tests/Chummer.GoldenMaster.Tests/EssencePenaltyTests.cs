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
				{ "old save, ESS 2, created", "MAG 1, RES 1" },
				{ "old save, ESS 2, created, saved and loaded again", "MAG 1, RES 1" },
				{ "old save, ESS 2, created, RES instead of MAG", "MAG 5, RES 2" },
				{ "old save, ESS 2, created, start 2 saved", "MAG 5, RES 1" },
				{ "old save, ESS 2, in creation", "MAG 5, RES 1" },
				{ "old save, ESS 6, created", "MAG 5, RES 1" },
				// - above ESS 6 nothing is migrated: the Essence at finishing is not in the save
				{ "old save, ESS 12, created", "MAG 5, RES 1" },
				{ "ESS 2, finished now, saved and loaded", "MAG 5, RES 1" },
			};

		// - "<case> -> EssenceAtSpecialStart after the load"
		// - older versions saved some starts ten times too high
		private static readonly IReadOnlyDictionary<string, string> PinnedStart =
			new Dictionary<string, string>(StringComparer.Ordinal)
			{
				{ "ESS 12, start 10 saved", "10" },
				{ "ESS 12, start 100 saved", "10" },
				{ "ESS 12, start 6 saved", "12" },
				{ "ESS 6, start 5 saved", "5" },
				{ "ESS 6, start 55 saved", "5.5" },
				{ "ESS 6, custom EssenceMax +2, start 7 saved", "7" },
				{ "ESS 2, start 6 saved", "2" },
				{ "ESS 2, start 20 saved", "2" },
				{ "ESS 2, start 5 saved", "5" },
			};

		[Fact]
		public void ThePenaltyCountsFromTheMetatypeMaximum()
		{
			Dictionary<string, string> actual =
				new Dictionary<string, string>(StringComparer.Ordinal)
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
			Dictionary<string, string> actual =
				new Dictionary<string, string>(StringComparer.Ordinal);
			try
			{
				actual.Add("old save, ESS 2, created", Loaded(2, true, null, false));
				actual.Add("old save, ESS 2, created, saved and loaded again", Reloaded(2));
				actual.Add("old save, ESS 2, created, RES instead of MAG",
					Loaded(2, true, null, true));
				actual.Add("old save, ESS 2, created, start 2 saved", Loaded(2, true, "2", false));
				actual.Add("old save, ESS 2, in creation", Loaded(2, false, null, false));
				actual.Add("old save, ESS 6, created", Loaded(6, true, null, false));
				actual.Add("old save, ESS 12, created", Loaded(12, true, null, false));
				actual.Add("ESS 2, finished now, saved and loaded", Finished(2));
			}
			finally
			{
				File.Delete(SavePath);
			}

			PinnedLines.AssertEqual("Loaded MAG/RES differ from the pin", PinnedLoad, actual);
		}

		[Fact]
		public void TheLoadKeepsASavedStartBelowTheMaximum()
		{
			Dictionary<string, string> actual =
				new Dictionary<string, string>(StringComparer.Ordinal);
			try
			{
				actual.Add("ESS 12, start 10 saved", LoadedStart(12, "10"));
				actual.Add("ESS 12, start 100 saved", LoadedStart(12, "100"));
				actual.Add("ESS 12, start 6 saved", LoadedStart(12, "6"));
				actual.Add("ESS 6, start 5 saved", LoadedStart(6, "5"));
				actual.Add("ESS 6, start 55 saved", LoadedStart(6, "55"));
				actual.Add("ESS 6, custom EssenceMax +2, start 7 saved", LoadedStart(6, "7", 2));
				actual.Add("ESS 2, start 6 saved", LoadedStart(2, "6"));
				actual.Add("ESS 2, start 20 saved", LoadedStart(2, "20"));
				actual.Add("ESS 2, start 5 saved", LoadedStart(2, "5"));
			}
			finally
			{
				File.Delete(SavePath);
			}

			PinnedLines.AssertEqual("Loaded start differs from the pin", PinnedStart, actual);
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
		private static void Saved(int maximum, bool created, string start, bool resonance,
			int essenceMaxBonus = 0)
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
				maximum.ToString(CultureInfo.InvariantCulture);
			if (start != null)
				character.AppendChild(save.CreateElement("essenceatspecialstart"))
					.InnerText = start;
			if (essenceMaxBonus != 0)
			{
				Improvement bonus = new Improvement();
				bonus.ImproveType = Improvement.ImprovementType.EssenceMax;
				bonus.ImproveSource = Improvement.ImprovementSource.Custom;
				bonus.SourceName = "probe";
				bonus.Value = essenceMaxBonus;
				bonus.Custom = true;
				save.SelectSingleNode("/character/improvements").AppendChild(
					save.ImportNode(ProbeObjects.Saved(bonus.Save).DocumentElement, true));
			}
			save.Save(SavePath);
		}

		private static string Loaded(int maximum, bool created, string start, bool resonance)
		{
			Saved(maximum, created, start, resonance);
			return Values(LoadedCharacter());
		}

		private static string LoadedStart(int maximum, string start, int essenceMaxBonus = 0)
		{
			Saved(maximum, true, start, false, essenceMaxBonus);
			return LoadedCharacter().EssenceAtSpecialStart.ToString(CultureInfo.InvariantCulture);
		}

		private static string Reloaded(int essenceMaximum)
		{
			Saved(essenceMaximum, true, null, false);
			LoadedCharacter().Save();
			return Values(LoadedCharacter());
		}

		// - like frmCreate: Created is set long after MAG, so the start keeps its default
		private static string Finished(int essenceMaximum)
		{
			Saved(essenceMaximum, false, null, false);
			Character character = LoadedCharacter();
			character.Created = true;
			character.Save();
			return Values(LoadedCharacter());
		}

		private static XmlNode Attribute(XmlDocument save, string name)
		{
			return save.SelectSingleNode(
				"/character/attributes/attribute[name = \"" + name + "\"]");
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
