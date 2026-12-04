using System.IO;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	[Collection(AppHost.Collection)]
	public class PrecedenceOptionTests
	{
		private const string Element = "precedencereplacesungrouped";
		private const string SettingsName = "precedencetest.xml";

		private static readonly string DefaultPath = Path.Combine(AppHost.AppDirectory, "settings", "default.xml");
		private static readonly string SettingsPath = Path.Combine(AppHost.AppDirectory, "settings", SettingsName);

		// A killed run skips the finally blocks below and leaves the file behind.
		public PrecedenceOptionTests()
		{
			File.Delete(SettingsPath);
		}

		[Fact]
		public void DefaultSettingsPredateTheOption()
		{
			XmlDocument settings = new XmlDocument();
			settings.Load(DefaultPath);
			Assert.Null(settings.SelectSingleNode("/settings/" + Element));
		}

		// - set before Load: Load must reset it
		// - a missing element and an unreadable value both mean off
		[Theory]
		[InlineData(null)]
		[InlineData("yes")]
		public void WithoutAReadableValueTheOptionIsOff(string value)
		{
			WriteSettings(value);
			try
			{
				CharacterOptions options = new CharacterOptions();
				options.PrecedenceReplacesUngrouped = true;
				Assert.True(options.Load(SettingsName));
				Assert.False(options.PrecedenceReplacesUngrouped);
			}
			finally
			{
				File.Delete(SettingsPath);
			}
		}

		[Fact]
		public void TheOptionSurvivesSaveAndLoad()
		{
			WriteSettings(null);
			try
			{
				CharacterOptions options = new CharacterOptions();
				Assert.True(options.Load(SettingsName));
				options.PrecedenceReplacesUngrouped = true;
				options.Save();

				CharacterOptions reloaded = new CharacterOptions();
				Assert.True(reloaded.Load(SettingsName));
				Assert.True(reloaded.PrecedenceReplacesUngrouped);
			}
			finally
			{
				File.Delete(SettingsPath);
			}
		}

		private static void WriteSettings(string value)
		{
			XmlDocument settings = new XmlDocument();
			settings.Load(DefaultPath);
			if (value != null)
			{
				XmlElement element = settings.CreateElement(Element);
				element.InnerText = value;
				settings.DocumentElement.AppendChild(element);
			}
			settings.Save(SettingsPath);
		}
	}
}
