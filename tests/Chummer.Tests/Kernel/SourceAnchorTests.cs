using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace Chummer.Tests.Kernel
{
	public class SourceAnchorTests
	{
		private static readonly Regex FileLinePointer = new Regex(SourceAnchors.FileLinePattern, RegexOptions.Compiled);

		// - detection tests are exempt: their sites point into hand-built source
		// - comments have their own guard below
		[Fact]
		public void NoTestCodeNamesAnApplicationLine()
		{
			string[] pointers = SourceCorpus.TestProjectFiles
				.Where(file => !file.Name.EndsWith("DetectionTests.cs", StringComparison.Ordinal))
				.SelectMany(file => file.Source.Code
					.Select((line, index) => (File: file.Name, Number: index + 1, Line: line))
					.Where(entry => FileLinePointer.IsMatch(entry.Line)))
				.Select(entry => entry.File + ":" + entry.Number + " " + entry.Line.Trim())
				.ToArray();

			FailureReport.AssertNone("Name these places with a SourceAnchor", pointers);
		}

		// - detection tests included: their comments cite real code
		[Fact]
		public void NoTestCommentNamesAnApplicationLine()
		{
			string[] pointers = SourceCorpus.TestProjectFiles
				.SelectMany(file =>
				{
					string[] raw = File.ReadAllLines(file.Path);
					return SourceAnchors.CommentPointerLines(raw, file.Source.Code)
						.Select(number => file.Name + ":" + number + " " + raw[number - 1].Trim());
				})
				.ToArray();

			FailureReport.AssertNone("Name these places by member, not by line", pointers);
		}
	}
}
