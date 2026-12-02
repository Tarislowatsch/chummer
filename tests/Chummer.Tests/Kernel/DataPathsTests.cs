using System.IO;
using System.Linq;
using Xunit;

namespace Chummer.Tests.Kernel
{
	// - a [Theory] with an empty MemberData source reports green on zero cases
	// - broken path resolution would silently disable the well-formedness theories
	public class DataPathsTests
	{
		[Fact]
		public void RuleXmlFilesFindsData()
		{
			Assert.True(DataPaths.RuleXmlFiles().Count() > 10);
		}

		[Fact]
		public void LangXmlFilesFindsTranslations()
		{
			Assert.True(DataPaths.LangXmlFiles().Count() > 1);
		}

		[Fact]
		public void SheetXslFilesFindsCharacterSheets()
		{
			Assert.True(DataPaths.SheetXslFiles().Count() > 1);
		}

		// - derivable: 16 sheets (8 top-level, 7 de, 1 fr) plus the one export template
		// - the four .xslt are left out on purpose: they compile through their includes
		[Fact]
		public void LoadableStylesheetsFindsEverySheetAndExport()
		{
			Assert.Equal(17, DataPaths.LoadableStylesheets().Count());
		}

		// - the orphan guard is green on zero partials: the selector needs its own pin
		// - Shadowrun 4 Base.xslt and ConditionMonitor.xslt, once at the top level and once in de
		[Fact]
		public void PartialStylesheetsFindsEveryPartial()
		{
			Assert.Equal(4, DataPaths.PartialStylesheets().Count);
		}

		// - exact count, not ">N": this file set is small and enumerable
		// - a dropped pair must fail immediately, not slip under a threshold
		// - bumping the number is only correct for a deliberate new data file plus schema
		[Fact]
		public void TopLevelRuleXmlWithSchemaFilesFindsAllPairs()
		{
			Assert.Equal(26, DataPaths.TopLevelRuleXmlWithSchemaFiles().Count());
		}

		// - 23 files in 6 packs: a discovery gap would drop a whole pack from every pack check
		// - also pins PackFiles.PairedCases: the pairing guard makes every file a paired one
		[Fact]
		public void PackFilesFindsEveryShippedPackFile()
		{
			Assert.Equal(23, PackFiles.All.Count);
		}

		// - top-level files plus every pack file Load would merge
		// - bumping the number is only correct for a deliberately added or removed data file
		[Fact]
		public void DataFilesWithPacksFindsEveryDataFile()
		{
			Assert.Equal(50, DataPaths.DataFilesWithPacks.Count);
		}

		[Fact]
		public void FilesWithPacksRejectsAMisspelledBaseFile()
		{
			Assert.Throws<FileNotFoundException>(() => DataPaths.FilesWithPacks("metatypes.xml", "Critters.xml"));
		}
	}
}
