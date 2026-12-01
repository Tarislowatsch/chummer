using System;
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

		private static SourceAnchors.Resolution Resolve(string member, string snippet, int occurrence = 0)
		{
			return SourceAnchors.Resolve(new SourceAnchor("x.cs", member, snippet, occurrence), Source);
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
			Assert.Equal(12, Resolve("Gear.Load", "objNode[\"name\"]", 1).Line);
			Assert.Equal(13, Resolve("Gear.Load", "objNode[\"name\"]", 2).Line);
		}

		[Fact]
		public void AnOccurrenceBeyondTheHitsFails()
		{
			Assert.Contains("2 times", Resolve("Gear.Load", "objNode[\"name\"]", 3).Failure);
		}

		// - an occurrence on a unique snippet would hide a second hit added later
		[Fact]
		public void AnOccurrenceOnAUniqueSnippetFails()
		{
			Assert.Contains("1 time", Resolve("Gear.Create", "Add(objXmlChild)", 1).Failure);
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
	}
}
