using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// - no fixture carries Boosted Reflexes: the save is a fixture plus one hand-saved ware
	[Collection(AppHost.Collection)]
	public class InitiativeLoadTests
	{
		private static readonly string SavePath =
			Path.Combine(AppHost.AppDirectory, "initiativetest.chum");

		// - a killed run skips the finally below and leaves the file behind
		public InitiativeLoadTests()
		{
			File.Delete(SavePath);
		}

		// - "<case> -> group of the Boosted Reflexes bonus, Initiative total"
		private static readonly IReadOnlyDictionary<string, string> Pinned =
			new Dictionary<string, string>(StringComparer.Ordinal)
			{
				// - Boosted Reflexes 2 against an ungrouped +3: the higher side counts
				{ "saved without group", "precedence1, 3" },
				{ "saved with group", "precedence1, 3" },
				{ "saved without group, ware gone", ", 5" },
			};

		[Fact]
		public void AnOldSaveTakesTheGroupFromItsWare()
		{
			Dictionary<string, string> actual = new Dictionary<string, string>(StringComparer.Ordinal);
			try
			{
				actual.Add("saved without group", Loaded("", true));
				actual.Add("saved with group", Loaded("precedence1", true));
				actual.Add("saved without group, ware gone", Loaded("", false));
			}
			finally
			{
				File.Delete(SavePath);
			}

			PinnedLines.AssertEqual("Loaded initiative differs from the pin", Pinned, actual);
		}

		private static string Loaded(string savedGroup, bool keepWare)
		{
			Character scratch = new Character();
			Cyberware ware = new Cyberware(scratch);
			XmlNode node = XmlManager.Instance.Load("cyberware.xml")
				.SelectSingleNode("/chummer/cyberwares/cyberware[name = \"Boosted Reflexes\"]");
			ware.Create(node, scratch, GlobalOptions.CyberwareGrades.GetGrade("Standard"),
				Improvement.ImprovementSource.Cyberware, 2,
				new TreeNode(), new List<Weapon>(), new List<TreeNode>());
			Improvement boosted = scratch.Improvements
				.Single(improvement => improvement.ImproveType == Improvement.ImprovementType.Initiative);
			boosted.UniqueName = savedGroup;

			Improvement infected = new Improvement();
			infected.ImproveType = Improvement.ImprovementType.Initiative;
			infected.ImproveSource = Improvement.ImprovementSource.Quality;
			infected.SourceName = "infected";
			infected.Value = 3;

			XmlDocument save = new XmlDocument();
			save.Load(Path.Combine(Fixtures.CharactersDir, "examples", "Street Samurai.chum"));
			XmlNode improvements = save.SelectSingleNode("/character/improvements");
			improvements.AppendChild(save.ImportNode(Saved(boosted.Save), true));
			improvements.AppendChild(save.ImportNode(Saved(infected.Save), true));
			if (keepWare)
				save.SelectSingleNode("/character/cyberwares")
					.AppendChild(save.ImportNode(Saved(ware.Save), true));
			save.Save(SavePath);

			Character character = new Character();
			character.MugshotStore = new RecordingMugshotStore();
			character.FileName = SavePath;
			Assert.True(character.Load());
			Improvement loaded = character.Improvements
				.Single(improvement => improvement.SourceName == ware.InternalId);
			return loaded.UniqueName + ", "
				+ new ImprovementManager(character).ValueOf(Improvement.ImprovementType.Initiative);
		}

		private static XmlNode Saved(Action<XmlTextWriter> save)
		{
			StringBuilder text = new StringBuilder();
			using (XmlTextWriter writer = new XmlTextWriter(new StringWriter(text)))
				save(writer);
			XmlDocument document = new XmlDocument();
			document.LoadXml(text.ToString());
			return document.DocumentElement;
		}
	}
}
