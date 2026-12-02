using System;
using System.Collections.Generic;
using Xunit;

namespace Chummer.Tests.Kernel
{
	public class SourceAnchorDetectionTests
	{
		private static readonly SourceLines Source = SourceLines.Of(new[]
		{
			"public class Gear",
			"{",
			"	public void Create(XmlNode objXmlGear)",
			"	{",
			"		foreach (XmlNode objXmlChild in objXmlGear.SelectNodes(\"gears/usegear\"))",
			"			Add(objXmlChild);",
			"		// objXmlGear.SelectNodes(\"addweapon\")",
			"	}",
			"",
			"	public void Load(XmlNode objNode)",
			"	{",
			"		_strName = objNode[\"name\"].InnerText;",
			"		_strAlt = objNode[\"name\"].InnerText;",
			"	}",
			"}",
		});

		private static SourceAnchors.Resolution Resolve(string member, string snippet, int occurrence = 0, int of = 0)
		{
			return SourceAnchors.Resolve(new SourceAnchor("x.cs", member, snippet, occurrence, of), Source);
		}

		[Fact]
		public void ASnippetInItsMemberResolvesToItsLine()
		{
			SourceAnchors.Resolution resolution = Resolve("Gear.Create", "SelectNodes(\"gears/usegear\")");

			Assert.Null(resolution.Failure);
			Assert.Equal(5, resolution.Line);
		}

		// - the mutation a line number cannot see: the code moved, the line still holds something
		[Fact]
		public void ASnippetInAnotherMemberOfTheFileFails()
		{
			Assert.Contains("not in", Resolve("Gear.Load", "SelectNodes(\"gears/usegear\")").Failure);
		}

		[Fact]
		public void ASnippetOnlyInACommentFails()
		{
			Assert.Contains("not in", Resolve("Gear.Create", "SelectNodes(\"addweapon\")").Failure);
		}

		[Fact]
		public void AnUnknownMemberFails()
		{
			Assert.Contains("no member", Resolve("Gear.Save", "objNode").Failure);
		}

		[Fact]
		public void ASnippetTwiceInItsMemberNeedsAnOccurrence()
		{
			Assert.Contains("2 times", Resolve("Gear.Load", "objNode[\"name\"]").Failure);
		}

		[Fact]
		public void AnOccurrencePicksOneOfSeveralHits()
		{
			Assert.Equal(12, Resolve("Gear.Load", "objNode[\"name\"]", 1, 2).Line);
			Assert.Equal(13, Resolve("Gear.Load", "objNode[\"name\"]", 2, 2).Line);
		}

		// - a hit added before the anchor would move the pick to another line
		[Fact]
		public void AHitCountOtherThanTheTotalFails()
		{
			Assert.Contains("2 times", Resolve("Gear.Load", "objNode[\"name\"]", 1, 3).Failure);
		}

		[Fact]
		public void AnOccurrenceOnAUniqueSnippetFails()
		{
			Assert.Contains("1 time", Resolve("Gear.Create", "Add(objXmlChild)", 1, 2).Failure);
		}

		[Theory]
		[InlineData(-1, 0)]
		[InlineData(1, 0)]
		[InlineData(0, 2)]
		[InlineData(1, 1)]
		[InlineData(3, 2)]
		public void AnOccurrenceThatPicksNoHitIsRejected(int occurrence, int of)
		{
			Assert.Throws<ArgumentException>(() => new SourceAnchor("x.cs", "Gear.Load", "objNode", occurrence, of));
		}

		[Fact]
		public void AnEmptySnippetIsRejected()
		{
			Assert.Throws<ArgumentException>(() => new SourceAnchor("x.cs", "Gear.Create", ""));
		}

		[Fact]
		public void TheSiteNamesFileAndLine()
		{
			Assert.Equal("x.cs:5", Resolve("Gear.Create", "SelectNodes(\"gears/usegear\")").Site);
		}

		[Theory]
		[InlineData("// see frmCreate.cs:120", true)]
		[InlineData("Add(item); // then (:345) after it", true)]
		[InlineData("/* clsUnique.cs:5589 */", true)]
		[InlineData("Site(\"x.cs:3\"); // and x.cs:4", true)]
		[InlineData("Site(\"x.cs:3\");", false)]
		[InlineData("// a \"file.cs:NNNN\" pointer", false)]
		[InlineData("// at 12:30, a ratio of 1:20", false)]
		public void OnlyALineNumberInACommentCounts(string line, bool cited)
		{
			Assert.Equal(cited ? new[] { 1 } : new int[0], CommentPointerLines(line));
		}

		[Fact]
		public void ABlockCommentCountsOnEveryLine()
		{
			Assert.Equal(new[] { 2 }, CommentPointerLines("/*", "  clsUnique.cs:5589", "*/"));
		}

		private static IEnumerable<int> CommentPointerLines(params string[] raw)
		{
			return SourceAnchors.CommentPointerLines(raw, SourceLines.Of(raw).Code);
		}
	}
}
