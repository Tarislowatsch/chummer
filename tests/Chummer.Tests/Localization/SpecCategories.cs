using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml;

namespace Chummer.Tests.Localization
{
	// - Weapon grants the +2 when the stored spec equals its DisplayCategory or its English category
	// - the spec list shows the spec's translation, DisplayCategory the category's
	public static class SpecCategories
	{
		// - key: <language> <skill>: <spec>, value: what the spec shows and what the category shows
		// - exotic skills use the spec to pick the skill, never for the +2
		public static IReadOnlyDictionary<string, string> Mismatches(IEnumerable<TranslationReferences.Entry> entries,
			XmlDocument weapons)
		{
			HashSet<string> categories = new HashSet<string>(weapons.SelectNodes("/chummer/categories/category")
				.Cast<XmlNode>().Select(category => category.InnerText), StringComparer.Ordinal);
			TranslationReferences.Entry[] applied = entries
				.Where(entry => entry.Outcome == TranslationReferences.Outcome.Applied)
				.ToArray();

			// Repeated translations are pinned elsewhere.
			Dictionary<string, string> categoryShows = new Dictionary<string, string>(StringComparer.Ordinal);
			foreach (TranslationReferences.Entry entry in applied.Where(entry => entry.FileName == "weapons.xml"
				&& entry.Kind == TranslationReferences.Kind.Text && entry.Target.ParentNode.Name == "categories"))
			{
				categoryShows[entry.Language + "|" + entry.Target.InnerText] = entry.Payload;
			}

			Dictionary<string, string> mismatches = new Dictionary<string, string>(StringComparer.Ordinal);
			foreach (TranslationReferences.Entry entry in SpecEntries(applied))
			{
				XmlNode skill = entry.Target.ParentNode.ParentNode;
				string english = entry.Target.InnerText;
				if (skill.ParentNode.Name != "skills" || skill["exotic"]?.InnerText == "Yes" || !categories.Contains(english))
					continue;

				string category = categoryShows.TryGetValue(entry.Language + "|" + english, out string shown) ? shown : english;
				if (entry.Payload != category && entry.Payload != english)
					mismatches.Add(KeyOf(entry, skill), "spec shows " + entry.Payload + ", category shows " + category);
			}

			return mismatches;
		}

		// - Weapon looks up the exotic skill whose stored spec equals one of these literals
		public static IReadOnlyList<string> LiteralSpecs(string code)
		{
			return Regex.Matches(code, "\\bstrSpec = \"([^\"]+)\"").Cast<Match>()
				.Select(match => match.Groups[1].Value)
				.Distinct(StringComparer.Ordinal)
				.OrderBy(spec => spec, StringComparer.Ordinal)
				.ToArray();
		}

		// - a translated literal spec stores the shown text: the lookup misses and the skill counts 0
		public static IReadOnlyDictionary<string, string> LiteralMismatches(IEnumerable<TranslationReferences.Entry> entries,
			IReadOnlyList<string> literals)
		{
			return SpecEntries(entries.Where(entry => entry.Outcome == TranslationReferences.Outcome.Applied))
				.Where(entry => literals.Contains(entry.Target.InnerText) && entry.Payload != entry.Target.InnerText)
				.ToDictionary(entry => KeyOf(entry, entry.Target.ParentNode.ParentNode),
					entry => "spec shows " + entry.Payload + ", weapon looks for " + entry.Target.InnerText,
					StringComparer.Ordinal);
		}

		private static IEnumerable<TranslationReferences.Entry> SpecEntries(IEnumerable<TranslationReferences.Entry> applied)
		{
			return applied.Where(entry => entry.FileName == "skills.xml" && entry.Kind == TranslationReferences.Kind.Spec);
		}

		private static string KeyOf(TranslationReferences.Entry entry, XmlNode skill)
		{
			return entry.Language + " " + skill["name"].InnerText + ": " + entry.Target.InnerText;
		}
	}
}
