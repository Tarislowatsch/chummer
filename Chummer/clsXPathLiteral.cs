namespace Chummer
{
	// - XPath 1.0 has no escape inside a literal, only the other quote as delimiter
	// - a value with both quotes needs concat() with '"' between the pieces
	public static class XPathLiteral
	{
		public static string Of(string value)
		{
			if (!value.Contains("\""))
				return "\"" + value + "\"";
			if (!value.Contains("'"))
				return "'" + value + "'";
			return "concat(\"" + value.Replace("\"", "\", '\"', \"") + "\")";
		}
	}
}
