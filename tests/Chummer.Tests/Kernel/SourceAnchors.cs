using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Chummer.Tests.Kernel
{
	// - a place in the application that outlives shifted lines: file, member, code snippet
	// - Phase 4 moves every line: a "file.cs:NNNN" pointer would go stale unseen
	public sealed class SourceAnchor
	{
		public SourceAnchor(string file, string member, string snippet, int occurrence = 0, int of = 0)
		{
			if (string.IsNullOrEmpty(snippet))
				throw new ArgumentException("An empty snippet matches every line of the member.", nameof(snippet));

			bool unique = occurrence == 0 && of == 0;
			if (!unique && !(of >= 2 && occurrence >= 1 && occurrence <= of))
				throw new ArgumentException("Occurrence " + occurrence + " of " + of + " picks no hit.", nameof(occurrence));

			File = file;
			Member = member;
			Snippet = snippet;
			Occurrence = occurrence;
			Of = of;
		}

		public string File { get; }

		// - "Class.Member" as SourceMembers.EnclosingMembers names it
		public string Member { get; }

		// - comment-free code, literals kept
		public string Snippet { get; }

		// - 1-based pick among several hits in the member, 0 when the snippet is unique there
		public int Occurrence { get; }

		// - the exact number of hits: an extra one would shift the pick unseen
		public int Of { get; }

		public string Display => File + " " + Member + (Occurrence > 0 ? " #" + Occurrence + "/" + Of : "");
	}

	public static class SourceAnchors
	{
		public sealed class Resolution
		{
			public Resolution(string site, int line, string failure)
			{
				Site = site;
				Line = line;
				Failure = failure;
			}

			// - "file.cs:line" as the lexer scans name their sites, never written into a table
			public string Site { get; }

			// - 1-based, 0 when the anchor does not resolve
			public int Line { get; }

			// - null when the anchor resolves, otherwise why not
			public string Failure { get; }
		}

		// - public so the detection tests can drive it with hand-built source
		public static Resolution Resolve(SourceAnchor anchor, SourceLines source)
		{
			return Resolve(anchor, source, SourceMembers.EnclosingMembers(source));
		}

		public static Resolution Resolve(SourceAnchor anchor)
		{
			SourceCorpus.SourceFile[] files = SourceCorpus.Files.Where(file => file.Name == anchor.File).ToArray();
			if (files.Length != 1)
				return Unresolved(anchor, files.Length + " files named " + anchor.File + " under Chummer/");

			return Resolve(anchor, files[0].Source, CachedMembers.Value[anchor.File]);
		}

		// - null when the anchor resolves, otherwise "anchor (snippet): why"
		public static string FailureOf(SourceAnchor anchor)
		{
			return FailureOf(anchor, Resolve(anchor));
		}

		public static string FailureOf(SourceAnchor anchor, Resolution resolution)
		{
			return resolution.Failure == null ? null : anchor.Display + " (" + anchor.Snippet + "): " + resolution.Failure;
		}

		private static Resolution Resolve(SourceAnchor anchor, SourceLines source, string[] members)
		{
			int[] memberLines = Enumerable.Range(0, members.Length)
				.Where(i => members[i] == anchor.Member)
				.ToArray();
			if (memberLines.Length == 0)
				return Unresolved(anchor, "no member " + anchor.Member);

			int[] hits = memberLines
				.SelectMany(i => Offsets(source.Code[i], anchor.Snippet).Select(offset => i))
				.ToArray();
			if (hits.Length == 0)
				return Unresolved(anchor, "snippet not in " + anchor.Member);

			int expected = Math.Max(anchor.Of, 1);
			if (hits.Length != expected)
			{
				return Unresolved(anchor, "snippet " + hits.Length + (hits.Length == 1 ? " time" : " times")
					+ " in " + anchor.Member + ", expected " + expected);
			}

			int line = hits[Math.Max(anchor.Occurrence, 1) - 1] + 1;
			return new Resolution(anchor.File + ":" + line, line, null);
		}

		private static IEnumerable<int> Offsets(string code, string snippet)
		{
			for (int offset = code.IndexOf(snippet, StringComparison.Ordinal); offset >= 0;
				offset = code.IndexOf(snippet, offset + snippet.Length, StringComparison.Ordinal))
			{
				yield return offset;
			}
		}

		private static Resolution Unresolved(SourceAnchor anchor, string failure)
		{
			return new Resolution(anchor.File, 0, failure);
		}

		// - a file name with a line number: one pattern for the code and the comment guard
		public const string FileLinePattern = @"\w\.cs:\d";

		// - comments also continue a pointer with a bare line number
		private static readonly Regex CommentPointer =
			new Regex(FileLinePattern + @"|(?<![\w.]):\d{2,}", RegexOptions.Compiled);

		// - 1-based lines whose comment cites a line number
		// - a hit the lexed code lacks sits in a comment
		public static IEnumerable<int> CommentPointerLines(string[] raw, string[] code)
		{
			return Enumerable.Range(0, raw.Length)
				.Where(i => CommentPointer.Matches(raw[i]).Count > CommentPointer.Matches(code[i]).Count)
				.Select(i => i + 1);
		}

		// - per file, once: over a hundred anchors share a few files of up to 27k lines
		private static readonly Lazy<IReadOnlyDictionary<string, string[]>> CachedMembers =
			new Lazy<IReadOnlyDictionary<string, string[]>>(() => SourceCorpus.Files
				.GroupBy(file => file.Name, StringComparer.Ordinal)
				.Where(group => group.Count() == 1)
				.ToDictionary(group => group.Key, group => SourceMembers.EnclosingMembers(group.Single().Source),
					StringComparer.Ordinal));
	}
}
