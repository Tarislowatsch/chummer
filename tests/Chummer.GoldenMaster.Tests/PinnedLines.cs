using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// - prints the actual lines as C# literals: a deliberate change is pasted back into the pin
	internal static class PinnedLines
	{
		public static void AssertEqual(string headline, IEnumerable<string> pinned, IEnumerable<string> actual)
		{
			string[] lines = actual.ToArray();
			Assert.True(lines.SequenceEqual(pinned, StringComparer.Ordinal),
				headline + ":\n" + string.Join("\n", lines.Select(line => "\"" + line + "\",")));
		}
	}
}
