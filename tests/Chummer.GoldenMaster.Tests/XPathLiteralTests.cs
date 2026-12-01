using System.Xml;
using System.Xml.XPath;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	[Collection(AppHost.Collection)]
	public class XPathLiteralTests
	{
		[Theory]
		[InlineData("Ares Predator", "\"Ares Predator\"")]
		[InlineData("Cat's Eyes", "\"Cat's Eyes\"")]
		[InlineData("Mortimer \"Trafalgar\"", "'Mortimer \"Trafalgar\"'")]
		[InlineData("a\"b'c", "concat(\"a\", '\"', \"b'c\")")]
		public void QuotesWithTheDelimiterTheValueLacks(string value, string literal)
		{
			Assert.Equal(literal, XPathLiteral.Of(value));
		}

		[Theory]
		[InlineData("")]
		[InlineData("\"")]
		[InlineData("'")]
		[InlineData("\"'")]
		[InlineData("'\"")]
		[InlineData("a\"\"b")]
		[InlineData("\"'\"'")]
		public void TheLiteralEvaluatesToTheValue(string value)
		{
			XPathNavigator navigator = new XmlDocument().CreateNavigator();

			Assert.Equal(value, navigator.Evaluate("string(" + XPathLiteral.Of(value) + ")"));
		}

		[Fact]
		public void AFilterFindsANameWithBothQuotes()
		{
			XmlDocument document = new XmlDocument();
			document.LoadXml("<gears><gear><name>a\"b'c</name></gear><gear><name>abc</name></gear></gears>");

			Assert.Equal(1, document.SelectNodes("/gears/gear[name = " + XPathLiteral.Of("a\"b'c") + "]").Count);
		}
	}
}
