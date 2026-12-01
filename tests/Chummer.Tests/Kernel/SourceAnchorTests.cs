using System;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace Chummer.Tests.Kernel
{
	public class SourceAnchorTests
	{
		private static readonly Regex LinePointer = new Regex(@"\w\.cs:\d", RegexOptions.Compiled);

		// - a "file.cs:NNNN" in code goes stale unseen when Phase 4 moves the line
		// - detection tests are exempt: their sites point into hand-built source
		// - comments are not scanned, they check nothing
		[Fact]
		public void NoTestCodeNamesAnApplicationLine()
		{
			string[] pointers = SourceCorpus.TestProjectFiles
				.Where(file => !file.Name.EndsWith("DetectionTests.cs", StringComparison.Ordinal))
				.SelectMany(file => file.Source.Code
					.Select((line, index) => (File: file.Name, Number: index + 1, Line: line))
					.Where(entry => LinePointer.IsMatch(entry.Line)))
				.Select(entry => entry.File + ":" + entry.Number + " " + entry.Line.Trim())
				.ToArray();

			FailureReport.AssertNone("Name these places with a SourceAnchor", pointers);
		}
	}
}
