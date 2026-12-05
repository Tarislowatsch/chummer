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

		// - case -> result: lists every case that differs, is missing or is not pinned
		public static void AssertEqual(string headline, IReadOnlyDictionary<string, string> pinned,
			IReadOnlyDictionary<string, string> actual)
		{
			string[] differing = actual.Keys.Union(pinned.Keys, StringComparer.Ordinal)
				.Where(key => !actual.ContainsKey(key) || !pinned.ContainsKey(key)
					|| actual[key] != pinned[key])
				.OrderBy(key => key, StringComparer.Ordinal)
				.Select(key => key + ": " + (actual.ContainsKey(key) ? actual[key] : "no case")
					+ ", pinned " + (pinned.ContainsKey(key) ? pinned[key] : "nothing"))
				.ToArray();
			Assert.True(differing.Length == 0, headline + ":\n" + string.Join("\n", differing));
		}
	}
}
