using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml;

namespace Chummer.Tests.Localization
{
	// - Weapon grants the +2 when the stored spec equals its DisplayCategory or its English category
	// - the spec list shows the spec's translation, DisplayCategory the category's
	public static class SpecCategories
	{
		// - key: <language> <skill>: <spec>, value: what the spec shows and what the category shows
		// - exotic skills compare the spec with the weapon's name, never its category
		public static IReadOnlyDictionary<string, string> Mismatches(IEnumerable<TranslationReferences.Entry> entries,
			XmlDocument skills, XmlDocument weapons)
		{
			HashSet<string> categories = new HashSet<string>(weapons.SelectNodes("/chummer/categories/category")
				.Cast<XmlNode>().Select(category => category.InnerText), StringComparer.Ordinal);
			TranslationReferences.Entry[] applied = entries
				.Where(entry => entry.Outcome == TranslationReferences.Outcome.Applied)
				.ToArray();

			// A repeated translation fails EachEnglishEntryIsTranslatedOnlyOncePerLanguage first.
			Dictionary<string, string> categoryShows = new Dictionary<string, string>(StringComparer.Ordinal);
			foreach (TranslationReferences.Entry entry in applied.Where(entry => entry.FileName == "weapons.xml"
				&& entry.Kind == TranslationReferences.Kind.Text && entry.Target.ParentNode.Name == "categories"))
			{
				categoryShows[entry.Language + "|" + entry.Target.InnerText] = entry.Payload;
			}

			Dictionary<string, string> mismatches = new Dictionary<string, string>(StringComparer.Ordinal);
			foreach (TranslationReferences.Entry entry in applied.Where(entry => entry.FileName == "skills.xml"
				&& entry.Kind == TranslationReferences.Kind.Spec))
			{
				XmlNode skill = entry.Target.ParentNode.ParentNode;
				string english = entry.Target.InnerText;
				if (skill.ParentNode.Name != "skills" || skill["exotic"]?.InnerText == "Yes" || !categories.Contains(english))
					continue;

				string key = entry.Language + " " + skill["name"].InnerText + ": " + english;
				string category = categoryShows.TryGetValue(entry.Language + "|" + english, out string shown) ? shown : english;
				if (entry.Payload != category && entry.Payload != english)
					mismatches.Add(key, "spec shows " + entry.Payload + ", category shows " + category);
			}

			return mismatches;
		}
	}
}
