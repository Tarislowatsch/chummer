using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml;
using Chummer.Tests.Kernel;

namespace Chummer.Tests.Rulebook
{
	// - a reprint keeps its base's text: only the book page tells the two apart
	// - an owner from the reprint's book shows that page, every other owner the base's
	public static class ReprintReferences
	{
		public const string CritterPowersFile = "critterpowers.xml";

		public sealed class Reprint
		{
			public Reprint(string baseName, string name, string source)
			{
				BaseName = baseName;
				Name = name;
				Source = source;
			}

			public string BaseName { get; }

			public string Name { get; }

			public string Source { get; }
		}

		public sealed class Finding
		{
			public Finding(string ruleId, string owner, string ownerSource, string name, Reprint reprint)
			{
				RuleId = ruleId;
				Owner = owner;
				OwnerSource = ownerSource;
				Name = name;
				Reprint = reprint;
			}

			public string RuleId { get; }

			public string Owner { get; }

			public string OwnerSource { get; }

			public string Name { get; }

			public Reprint Reprint { get; }

			public string Expected => OwnerSource == Reprint.Source ? Reprint.Name : Reprint.BaseName;

			public bool Matches => string.Equals(Name, Expected, StringComparison.Ordinal);

			// - the pin key: which side of a reprint pair the rule's references take
			public string Side =>
				RuleId + ": " + (!Matches ? "wrong" : Name == Reprint.Name ? "reprint" : "base");

			public string Description => RuleId + ": " + Owner + " (" + (OwnerSource ?? "no source")
				+ ") names " + Name + ", expected " + Expected;
		}

		// - "<base> (<source>)" carrying that source, beside an item named <base>
		public static IReadOnlyList<Reprint> ReprintsIn(XmlDocument targets, string itemXPath)
		{
			XmlNode[] items = targets.SelectNodes(itemXPath).Cast<XmlNode>().ToArray();
			HashSet<string> names = new HashSet<string>(items.Select(item => item["name"]?.InnerText)
				.Where(name => name != null), StringComparer.Ordinal);

			List<Reprint> reprints = new List<Reprint>();
			foreach (XmlNode item in items)
			{
				string name = item["name"]?.InnerText;
				string source = item["source"]?.InnerText;
				string suffix = " (" + source + ")";
				if (name == null || source == null || !name.EndsWith(suffix, StringComparison.Ordinal))
					continue;

				string baseName = name.Substring(0, name.Length - suffix.Length);
				if (names.Contains(baseName))
					reprints.Add(new Reprint(baseName, name, source));
			}

			return reprints;
		}

		// - the owner is the nearest ancestor with a source: a metavariant before its metatype
		public static IEnumerable<Finding> FindingsIn(string ruleId, XmlDocument document,
			string referenceXPath, IReadOnlyList<Reprint> reprints)
		{
			foreach (XmlNode reference in document.SelectNodes(referenceXPath))
			{
				string name = reference.InnerText;
				Reprint reprint = reprints.FirstOrDefault(candidate =>
					string.Equals(candidate.Name, name, StringComparison.Ordinal)
					|| string.Equals(candidate.BaseName, name, StringComparison.Ordinal));
				if (reprint == null)
					continue;

				XmlNode owner = reference.SelectSingleNode("ancestor::*[source][1]");
				yield return new Finding(ruleId, owner?["name"]?.InnerText ?? "(unnamed)",
					owner?["source"]?.InnerText, name, reprint);
			}
		}

		public static IReadOnlyList<Reprint> Reprints => CachedReprints.Value;

		public static IReadOnlyList<Finding> Findings => CachedFindings.Value;

		public static IEnumerable<CrossFileReferences.ReferenceRule> CritterPowerRules =>
			CrossFileReferences.Rules
				.Where(rule => rule.Targets.Any(target => target.FileName == CritterPowersFile));

		private static readonly Lazy<IReadOnlyList<Reprint>> CachedReprints =
			new Lazy<IReadOnlyList<Reprint>>(() =>
				ReprintsIn(Load(CritterPowersFile), "/chummer/powers/power"));

		private static readonly Lazy<IReadOnlyList<Finding>> CachedFindings =
			new Lazy<IReadOnlyList<Finding>>(() => CritterPowerRules
				.SelectMany(rule => FindingsIn(rule.Id, Load(rule.SourceFile), rule.SourceXPath, Reprints))
				.ToArray());

		private static XmlDocument Load(string fileName)
		{
			return Xml.Load(Path.Combine(DataPaths.ChummerDataDir, fileName));
		}
	}
}
