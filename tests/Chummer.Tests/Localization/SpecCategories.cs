using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml;

namespace Chummer.Tests.Localization
{
	// The spec list stores the shown translation: each rule checks it against what Weapon compares.
	public static class SpecCategories
	{
		private const string SpecLiteral = "\\bstrSpec = \"([^\"]+)\";";

		private const string SkillThenSpec = "\\bstrSkill = \"([^\"]+)\";\\s*" + SpecLiteral;

		// - Weapon grants the +2 when the stored spec equals its DisplayCategory or its English category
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
					mismatches.Add(entry.Language + " " + SkillSpec(entry),
						"spec shows " + entry.Payload + ", category shows " + category);
			}

			return mismatches;
		}

		// - <skill>: <spec>, from the cases of Weapon's skill switch that set both as literals
		// - Weapon then looks up that skill with a stored spec equal to the literal
		public static IReadOnlyList<string> LiteralSpecs(string code)
		{
			return Regex.Matches(code, SkillThenSpec).Cast<Match>()
				.Select(match => match.Groups[1].Value + ": " + match.Groups[2].Value)
				.Distinct(StringComparer.Ordinal)
				.OrderBy(spec => spec, StringComparer.Ordinal)
				.ToArray();
		}

		// A spec literal without a skill literal right before it is one LiteralSpecs cannot see.
		public static int UnpairedLiteralSpecs(string code)
		{
			return Regex.Matches(code, SpecLiteral).Count - Regex.Matches(code, SkillThenSpec).Count;
		}

		// Spell grants the +2 only when the stored Spellcasting spec equals its English category.
		public static IReadOnlyDictionary<string, string> SpellMismatches(IEnumerable<TranslationReferences.Entry> entries,
			XmlDocument spells)
		{
			HashSet<string> categories = new HashSet<string>(spells.SelectNodes("/chummer/categories/category")
				.Cast<XmlNode>().Select(category => category.InnerText), StringComparer.Ordinal);

			return SpecEntries(entries.Where(entry => entry.Outcome == TranslationReferences.Outcome.Applied))
				.Where(entry => entry.Target.ParentNode.ParentNode["name"].InnerText == "Spellcasting"
					&& categories.Contains(entry.Target.InnerText) && entry.Payload != entry.Target.InnerText)
				.ToDictionary(entry => entry.Language + " " + SkillSpec(entry),
					entry => "spec shows " + entry.Payload + ", spell compares " + entry.Target.InnerText,
					StringComparer.Ordinal);
		}

		private static IEnumerable<TranslationReferences.Entry> SpecEntries(IEnumerable<TranslationReferences.Entry> applied)
		{
			return applied.Where(entry => entry.FileName == "skills.xml" && entry.Kind == TranslationReferences.Kind.Spec);
		}

		// <skill>: <spec>, both in English.
		private static string SkillSpec(TranslationReferences.Entry entry)
		{
			return entry.Target.ParentNode.ParentNode["name"].InnerText + ": " + entry.Target.InnerText;
		}
	}
}
