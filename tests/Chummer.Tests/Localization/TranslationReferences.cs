using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml;
using Chummer.Tests.Kernel;

namespace Chummer.Tests.Localization
{
	// - a port of the translation pass in XmlManager.Load
	// - a translation whose lookup misses is dropped without a word: the item shows in English
	// - completeness is not checked: an untranslated item is unfinished work, not a defect
	public static class TranslationReferences
	{
		public enum Kind
		{
			File,
			Item,
			Text,
			Spec,
			Metavariant,
			Advantage,
			Unreached,
		}

		public enum Outcome
		{
			Applied,
			Dropped,
			Crashes,
		}

		public sealed class Entry
		{
			public Entry(string language, string fileName, Kind kind, string key, Outcome outcome,
				XmlNode target = null, string payload = null)
			{
				Language = language;
				FileName = fileName;
				Kind = kind;
				Key = key;
				Outcome = outcome;
				Target = target;
				Payload = payload;
			}

			public string Language { get; }

			public string FileName { get; }

			public Kind Kind { get; }

			public string Key { get; }

			public Outcome Outcome { get; }

			// - the English node the lookup finds, null unless applied
			public XmlNode Target { get; }

			// - what the pass writes onto the target
			public string Payload { get; }

			// - the allowlist key and the failure text
			public string Display => Language + " " + FileName + " " + Kind.ToString().ToLowerInvariant() + ": " + Key;
		}

		// - the language data files LanguageManager loads, one per language
		public static IReadOnlyList<string> Languages => CachedEntries.Value.Keys.OrderBy(l => l, StringComparer.Ordinal).ToArray();

		public static IReadOnlyList<Entry> EntriesFor(string language)
		{
			return CachedEntries.Value[language];
		}

		public static IEnumerable<Entry> AllEntries => CachedEntries.Value.Values.SelectMany(entries => entries);

		public sealed class TranslatedText
		{
			public TranslatedText(string language, string location, string text)
			{
				Language = language;
				Location = location;
				Text = text;
			}

			public string Language { get; }

			public string Location { get; }

			public string Text { get; }

			// - control characters spelled out: a tab or line break must be visible in the report
			public string Display => Language + " " + Location + " -> [" + Text.Replace("\t", "\\t").Replace("\r", "\\r")
				.Replace("\n", "\\n") + "]";
		}

		public static IEnumerable<TranslatedText> AllTexts => CachedTexts.Value;

		// - its own documents: the entry pass may run on another thread
		private static readonly Lazy<IReadOnlyList<TranslatedText>> CachedTexts = new Lazy<IReadOnlyList<TranslatedText>>(() =>
			LanguageFiles().SelectMany(path => TextsIn(LanguageOf(path), Xml.Load(path))).ToArray());

		// - the text of every translate element and attribute, as XmlDocument reads it for the app
		public static IEnumerable<TranslatedText> TextsIn(string language, XmlDocument languageDoc)
		{
			return TranslationsUnder(languageDoc.DocumentElement).Select(node => new TranslatedText(language,
				BlockFileOf(node) + " " + PathOf(node) + EnclosingNameOf(node),
				node.Name == "translate" ? node.InnerText : ((XmlElement)node).GetAttribute("translate")));
		}

		private static readonly string LanguageDir = Path.Combine(DataPaths.RepoRoot, "Chummer", "lang");

		private const string LanguageDataSuffix = "_data.xml";

		// - one pass up front: XmlDocument is not safe under xUnit's parallel classes
		private static readonly Lazy<IReadOnlyDictionary<string, IReadOnlyList<Entry>>> CachedEntries =
			new Lazy<IReadOnlyDictionary<string, IReadOnlyList<Entry>>>(LoadEntries);

		// - Load matches @file exactly, unlike File.Exists on Windows
		public static bool IsDataFile(string fileName)
		{
			return DataFileNames.Value.Contains(fileName);
		}

		private static readonly Lazy<HashSet<string>> DataFileNames = new Lazy<HashSet<string>>(() =>
			new HashSet<string>(Directory.EnumerateFiles(DataPaths.ChummerDataDir, "*.xml").Select(Path.GetFileName),
				StringComparer.Ordinal));

		private static IReadOnlyDictionary<string, IReadOnlyList<Entry>> LoadEntries()
		{
			Dictionary<string, XmlDocument> english = new Dictionary<string, XmlDocument>(StringComparer.Ordinal);
			Func<string, XmlDocument> englishFor = fileName =>
			{
				if (!english.ContainsKey(fileName))
				{
					english[fileName] = IsDataFile(fileName)
						? Xml.Load(Path.Combine(DataPaths.ChummerDataDir, fileName))
						: null;
				}

				return english[fileName];
			};

			return LanguageFiles()
				.ToDictionary(LanguageOf, path => EntriesIn(LanguageOf(path), Xml.Load(path), englishFor),
					StringComparer.Ordinal);
		}

		private static IEnumerable<string> LanguageFiles()
		{
			return Directory.EnumerateFiles(LanguageDir, "*" + LanguageDataSuffix);
		}

		private static string LanguageOf(string path)
		{
			string fileName = Path.GetFileName(path);
			return fileName.Substring(0, fileName.Length - LanguageDataSuffix.Length);
		}

		// - public so the detection tests can drive it with hand-built XML
		// - englishFor returns null for a file the data directory does not have
		public static IReadOnlyList<Entry> EntriesIn(string language, XmlDocument languageDoc,
			Func<string, XmlDocument> englishFor)
		{
			List<Entry> entries = new List<Entry>();
			HashSet<XmlNode> read = new HashSet<XmlNode>();

			foreach (XmlElement block in languageDoc.SelectNodes("/chummer/chummer[@file]").OfType<XmlElement>())
			{
				string fileName = block.GetAttribute("file");
				XmlDocument englishDoc = englishFor(fileName);

				// - Load only ever asks for files that exist: a block for any other is never read
				entries.Add(new Entry(language, fileName, Kind.File, fileName,
					englishDoc == null ? Outcome.Dropped : Outcome.Applied));
				if (englishDoc == null)
				{
					read.UnionWith(TranslationsUnder(block));
					continue;
				}

				foreach (XmlElement type in block.ChildNodes.OfType<XmlElement>())
				{
					foreach (XmlElement child in type.ChildNodes.OfType<XmlElement>())
						entries.AddRange(EntriesOf(language, fileName, englishDoc, type, child, read));
				}
			}

			// - a translation outside every lookup is lost as surely as one whose lookup misses
			entries.AddRange(TranslationsUnder(languageDoc.DocumentElement)
				.Where(node => !read.Contains(node))
				.Select(node => new Entry(language, BlockFileOf(node), Kind.Unreached, PathOf(node), Outcome.Dropped)));

			return entries;
		}

		// - a <translate> element or an element carrying translate="…"
		private static IEnumerable<XmlNode> TranslationsUnder(XmlNode root)
		{
			return root.SelectNodes(".//translate | .//*[@translate]").Cast<XmlNode>();
		}

		private static string BlockFileOf(XmlNode node)
		{
			return (node.SelectSingleNode("ancestor::chummer[@file][1]") as XmlElement)?.GetAttribute("file") ?? "(no block)";
		}

		private static XmlNode OwnerOf(XmlNode node)
		{
			return node.Name == "translate" ? node.ParentNode : node;
		}

		// - an advantage repeats under several arts: the art tells them apart
		private static string EnclosingNameOf(XmlNode node)
		{
			XmlNode name = OwnerOf(node).SelectSingleNode("ancestor::*[name][1]/name");
			return name == null ? "" : " (in " + name.InnerText + ")";
		}

		// - element path below the block, then the text a reader would search for
		private static string PathOf(XmlNode node)
		{
			XmlNode owner = OwnerOf(node);
			List<string> path = new List<string>();
			for (XmlNode step = owner; step != null && !(step is XmlElement element && element.HasAttribute("file"))
				&& step.ParentNode is XmlElement; step = step.ParentNode)
			{
				path.Insert(0, step.Name);
			}

			string text = owner["name"]?.InnerText ?? owner.InnerText;
			return string.Join("/", path) + ": " + text;
		}

		private static readonly string[] ItemFields = { "translate", "page", "code", "advantage", "disadvantage" };

		private static readonly string[] MetavariantFields = { "translate", "page" };

		// - only what Load copies: whitespace or a comment elsewhere is no second translation
		private static string FieldsOf(XmlElement element, string[] fields)
		{
			return string.Join("|", fields.Select(field => element[field]?.InnerXml ?? ""));
		}

		// - mentor and paragon choices are left out: a translated one would show up as unreached
		private static IEnumerable<Entry> EntriesOf(string language, string fileName, XmlDocument english,
			XmlElement type, XmlElement child, HashSet<XmlNode> read)
		{
			Func<Kind, string, string, string, Entry> entry = (kind, key, xPath, payload) =>
			{
				XmlNode target = Resolve(english, xPath, key, out Outcome outcome);
				return new Entry(language, fileName, kind, key, outcome, target, payload);
			};
			Func<Kind, string, Entry> crash = (kind, key) =>
				new Entry(language, fileName, kind, key + " (no name)", Outcome.Crashes);

			if (child["translate"] != null)
				read.Add(child["translate"]);

			if (ItemFields.Any(field => child[field] != null))
			{
				// - Load reads the name unguarded for each of these fields
				if (child["name"] == null)
					yield return crash(Kind.Item, type.Name + "/" + child.Name);
				else
				{
					string name = Decoded(child["name"]);
					yield return entry(Kind.Item, name,
						"/chummer/" + type.Name + "/" + child.Name + "[name = \"" + name + "\"]", FieldsOf(child, ItemFields));
				}
			}

			if (child.Attributes["translate"] != null)
			{
				read.Add(child);
				string text = child.InnerXml.Replace("&amp;", "&");
				yield return entry(Kind.Text, text, "/chummer/" + type.Name + "/" + child.Name + "[. = \"" + text + "\"]",
					child.GetAttribute("translate"));
			}

			// - the nested lookups below take InnerXml as is, without &amp; decoding
			if (fileName == "skills.xml" && child["specs"] != null)
			{
				foreach (XmlElement spec in child.SelectNodes("specs/spec[@translate]").OfType<XmlElement>())
				{
					read.Add(spec);
					string skill = child["name"]?.InnerXml;
					yield return skill == null
						? crash(Kind.Spec, spec.InnerXml)
						: entry(Kind.Spec, skill + ": " + spec.InnerXml, "/chummer/" + type.Name + "/skill[name = \""
							+ skill + "\"]/specs/spec[. = \"" + spec.InnerXml + "\"]", spec.GetAttribute("translate"));
				}
			}

			if (fileName == "metatypes.xml" && child["metavariants"] != null)
			{
				foreach (XmlElement metavariant in child.SelectNodes("metavariants/metavariant").OfType<XmlElement>())
				{
					if (metavariant["translate"] != null)
						read.Add(metavariant["translate"]);
					if (metavariant["translate"] == null && metavariant["page"] == null)
						continue;

					string metatype = child["name"]?.InnerXml;
					string name = metavariant["name"]?.InnerXml;
					if (metatype == null || name == null)
					{
						yield return crash(Kind.Metavariant, (metatype ?? "?") + "/" + (name ?? "?"));
						continue;
					}

					yield return entry(Kind.Metavariant, metatype + "/" + name, "/chummer/metatypes/metatype[name = \""
						+ metatype + "\"]/metavariants/metavariant[name = \"" + name + "\"]", FieldsOf(metavariant, MetavariantFields));
				}
			}

			if (fileName == "martialarts.xml" && child["advantages"] != null)
			{
				foreach (XmlElement advantage in child.SelectNodes("advantages/advantage[@translate]")
					.OfType<XmlElement>())
				{
					read.Add(advantage);
					string art = child["name"]?.InnerXml;
					yield return art == null
						? crash(Kind.Advantage, advantage.InnerXml)
						: entry(Kind.Advantage, art + ": " + advantage.InnerXml,
							"/chummer/martialarts/martialart[name = \"" + art + "\"]/advantages/advantage[name = \""
							+ advantage.InnerXml + "\"]", advantage.GetAttribute("translate"));
				}
			}
		}

		// - Load concatenates the key into a double-quoted XPath literal: a quote breaks the query
		private static XmlNode Resolve(XmlDocument english, string xPath, string key, out Outcome outcome)
		{
			if (key.Contains("\""))
			{
				outcome = Outcome.Crashes;
				return null;
			}

			XmlNode target = english.SelectSingleNode(xPath);
			outcome = target == null ? Outcome.Dropped : Outcome.Applied;
			return target;
		}

		// - Load appends a second <translate> unread, or overwrites the first @translate
		// - grouped by node, not by key: a duplicate English name pulls two keys onto one node
		public static IEnumerable<Repeat> RepeatedTargets(IEnumerable<Entry> entries)
		{
			return entries
				.Where(entry => entry.Target != null)
				.GroupBy(entry => new { entry.Language, entry.Kind, entry.Target })
				.Where(group => group.Count() > 1)
				.Select(group => new Repeat(group.Key.Language + " " + group.First().FileName + " "
					+ group.Key.Kind.ToString().ToLowerInvariant() + ": " + TargetPathOf(group.Key.Target),
					group.Count(), group.Select(entry => entry.Payload).Distinct(StringComparer.Ordinal).Count()))
				.OrderBy(repeat => repeat.Key, StringComparer.Ordinal);
		}

		public sealed class Repeat
		{
			public Repeat(string key, int count, int distinctPayloads)
			{
				Key = key;
				Count = count;
				DistinctPayloads = distinctPayloads;
			}

			public string Key { get; }

			public int Count { get; }

			public int DistinctPayloads { get; }

			public string Description => Count + " entries, " + DistinctPayloads
				+ (DistinctPayloads == 1 ? " translation" : " translations");
		}

		private static string TargetPathOf(XmlNode target)
		{
			List<string> path = new List<string>();
			for (XmlNode step = target; step != null && step.ParentNode is XmlElement; step = step.ParentNode)
				path.Insert(0, step["name"] != null && step != target ? step.Name + "[" + step["name"].InnerText + "]" : step.Name);

			return string.Join("/", path) + ": " + (target["name"]?.InnerText ?? target.InnerText);
		}

		private static string Decoded(XmlNode name)
		{
			return name.InnerXml.Replace("&amp;", "&");
		}
	}
}
