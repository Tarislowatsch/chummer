using System.IO;
using System.Text.RegularExpressions;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// - Load builds the skill list on default.xml's options, then reads the character's own file
	// - the book filter must follow that second read
	[Collection(AppHost.Collection)]
	public class BookFilterTests
	{
		private const string SettingsName = "booktest_sr4only.xml";

		private static readonly string SettingsPath = Path.Combine(AppHost.AppDirectory, "settings", SettingsName);
		private static readonly string SavePath = Path.Combine(AppHost.AppDirectory, "booktest.chum");

		// - a killed run skips the finally below and leaves both files behind
		public BookFilterTests()
		{
			DeleteFiles();
		}

		[Fact]
		public void ALoadedCharacterFiltersByItsOwnSettings()
		{
			WriteSettings();
			WriteSave();
			try
			{
				Character character = new Character();
				character.MugshotStore = new RecordingMugshotStore();
				character.FileName = SavePath;
				Assert.True(character.Load());

				Assert.Equal(1, Regex.Matches(character.Options.BookXPath(), "source = ").Count);
			}
			finally
			{
				DeleteFiles();
			}
		}

		private static void WriteSettings()
		{
			XmlDocument settings = new XmlDocument();
			settings.Load(Path.Combine(AppHost.AppDirectory, "settings", "default.xml"));
			XmlNode books = settings.SelectSingleNode("/settings/books");
			books.RemoveAll();
			XmlElement book = settings.CreateElement("book");
			book.InnerText = "SR4";
			books.AppendChild(book);
			settings.Save(SettingsPath);
		}

		private static void WriteSave()
		{
			XmlDocument save = new XmlDocument();
			save.Load(Path.Combine(Fixtures.CharactersDir, "examples", "Street Samurai.chum"));
			save.SelectSingleNode("/character/settings").InnerText = SettingsName;
			save.Save(SavePath);
		}

		private static void DeleteFiles()
		{
			File.Delete(SettingsPath);
			File.Delete(SavePath);
		}
	}
}
