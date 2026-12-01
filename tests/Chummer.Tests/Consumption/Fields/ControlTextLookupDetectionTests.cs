using System.Linq;
using Chummer.Tests.Kernel;
using Xunit;

namespace Chummer.Tests.Consumption.Fields
{
	// - hand-built source: the real code shows today's splices, never that a bad one is caught
	public class ControlTextLookupDetectionTests
	{
		private static ControlTextLookups.Splice[] Splices(params string[] lines)
		{
			return ControlTextLookups.SplicesIn("frmX.cs", SourceLines.Of(lines)).ToArray();
		}

		[Fact]
		public void FindsTypedTextInAFilter()
		{
			ControlTextLookups.Splice splice = Assert.Single(Splices(
				"x = d.SelectNodes(\"/chummer/gears/gear[contains(name, \\\"\" + txtSearch.Text.ToUpper() + \"\\\")]\");"));

			Assert.Equal("txtSearch.Text.ToUpper()", splice.Expression);
			Assert.Equal(1, splice.Line);
			Assert.True(splice.IsControlText);
		}

		[Fact]
		public void ANodeValueIsNoControlText()
		{
			Assert.False(Assert.Single(Splices(
				"x = d.SelectSingleNode(\"/chummer/gears/gear[name = \\\"\" + objNode[\"name\"].InnerText + \"\\\"]\");")).IsControlText);
		}

		[Fact]
		public void FindsASpliceSplitOverLines()
		{
			ControlTextLookups.Splice splice = Assert.Single(Splices(
				"x = d.SelectSingleNode(\"/chummer/gears/gear[name = \\\"\"",
				"\t+ txtName.Text",
				"\t+ \"\\\"]\");"));

			Assert.Equal("txtName.Text", splice.Expression);
			Assert.Equal(1, splice.Line);
		}

		[Fact]
		public void AQuotedValueOpensNoSplice()
		{
			Assert.Empty(Splices(
				"x = d.SelectSingleNode(\"/chummer/gears/gear[name = \" + XPathLiteral.Of(txtName.Text) + \"]\");"));
		}

		[Fact]
		public void TwoSplicesOnOneLineAreTwo()
		{
			Assert.Equal(new[] { "a.Text", "b" }, Splices(
				"s = \"[name = \\\"\" + a.Text + \"\\\" and category = \\\"\" + b + \"\\\"]\";").Select(splice => splice.Expression));
		}

		[Fact]
		public void ACommentedSpliceDoesNotCount()
		{
			Assert.Empty(Splices("// x = \"[name = \\\"\" + txtName.Text + \"\\\"]\";"));
		}
	}
}
