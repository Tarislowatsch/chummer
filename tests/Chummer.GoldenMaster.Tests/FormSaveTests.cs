using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.ExceptionServices;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// Opens a fixture in its form, saves it, and compares the file with the original save.
	[Collection(AppHost.Collection)]
	[Trait(FormPrintTests.TraitName, FormPrintTests.TraitValue)]
	public class FormSaveTests
	{
		private static readonly string ScratchDirectory =
			Path.Combine(Path.GetTempPath(), "Chummer.GoldenMaster.FormSave");

		// - fixtures whose spirit names the form blanks today
		// - an entry that keeps its names fails its fixture
		internal static readonly HashSet<string> KnownSpiritNameLosses =
			new HashSet<string>(StringComparer.Ordinal)
		{
			@"Horizon Adventures\Columbian Subterfuge\Amazonia Guerilla Cell Fighter (Naga).chum",
			@"Horizon Adventures\Columbian Subterfuge\The Vicar General.chum",
		};

		public static IEnumerable<object[]> SpiritCases()
		{
			IEnumerable<string> withSpirits = FormPrintTests.OpenableFixtures()
				.Where(path => !FormPrintTests.KnownOpenFailures.ContainsKey(path))
				.Where(path => SpiritNames(Path.Combine(Fixtures.CharactersDir, path)).Length > 0);
			string shard = Environment.GetEnvironmentVariable(FormPrintTests.ShardVariable);
			return FormPrintTests.InShard(withSpirits, shard)
				.Select(path => new object[] { path });
		}

		// A killed run skips the finally below.
		public FormSaveTests()
		{
			if (Directory.Exists(ScratchDirectory))
				Directory.Delete(ScratchDirectory, true);
		}

		[Theory]
		[MemberData(nameof(SpiritCases))]
		public void SavingAfterOpeningKeepsTheSpiritNames(string relativePath)
		{
			Directory.CreateDirectory(ScratchDirectory);
			string saved = Path.Combine(ScratchDirectory, Guid.NewGuid().ToString("N") + ".chum");
			try
			{
				FormHost.Result result = FormHost.Shared.Open(relativePath, character =>
				{
					character.FileName = saved;
					character.Save();
					return null;
				});
				if (result.Error != null)
					ExceptionDispatchInfo.Capture(result.Error).Throw();

				string[] original = SpiritNames(Path.Combine(Fixtures.CharactersDir, relativePath));
				string[] kept = SpiritNames(saved);
				if (!KnownSpiritNameLosses.Contains(relativePath))
				{
					Assert.Equal(original, kept);
					return;
				}

				Assert.False(original.SequenceEqual(kept), relativePath
					+ " keeps its spirit names now: remove it from KnownSpiritNameLosses.");
				Assert.Contains("", kept);
			}
			finally
			{
				File.Delete(saved);
			}
		}

		// Read from the files, not a loaded character: the oracle must not depend on Load.
		private static string[] SpiritNames(string path)
		{
			XmlDocument save = new XmlDocument();
			save.Load(path);
			return save.SelectNodes("/character/spirits/spirit/name").Cast<XmlNode>()
				.Select(node => node.InnerText).ToArray();
		}
	}
}
