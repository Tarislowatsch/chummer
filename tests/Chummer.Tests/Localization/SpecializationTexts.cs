using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml;
using Chummer.Tests.Kernel;

namespace Chummer.Tests.Localization
{
	// - SkillControl lists a spec's translate, else its English text
	// - two specs of one skill with the same text cannot be told apart
	public static class SpecializationTexts
	{
		// - "<language> <collection>/<skill>: <shown text>" -> the English specs behind it
		public static IReadOnlyDictionary<string, string> RepeatedInData()
		{
			XmlDocument english = EnglishSkills();
			Dictionary<string, string> repeated = RepeatedIn("en", english,
				new Dictionary<string, string>(StringComparer.Ordinal));
			foreach (string language in TranslationReferences.Languages)
			{
				foreach (KeyValuePair<string, string> entry in RepeatedIn(language, english,
					TranslationsOf(TranslationReferences.EntriesFor(language))))
				{
					repeated.Add(entry.Key, entry.Value);
				}
			}

			return repeated;
		}

		// - keyed by SpecKey, so any copy of skills.xml can be read against them
		// - a later entry for the same spec wins: the merge sets the attribute again
		public static Dictionary<string, string> TranslationsOf(
			IEnumerable<TranslationReferences.Entry> entries)
		{
			Dictionary<string, string> translations = new Dictionary<string, string>(StringComparer.Ordinal);
			foreach (TranslationReferences.Entry entry in entries
				.Where(entry => entry.FileName == "skills.xml"
					&& entry.Kind == TranslationReferences.Kind.Spec
					&& entry.Outcome == TranslationReferences.Outcome.Applied))
			{
				translations[SpecKey(entry.Target)] = entry.Payload;
			}

			return translations;
		}

		public static Dictionary<string, string> RepeatedIn(string language, XmlDocument english,
			IReadOnlyDictionary<string, string> translations)
		{
			Dictionary<string, string> repeated = new Dictionary<string, string>(StringComparer.Ordinal);
			foreach (IGrouping<XmlNode, XmlNode> skill in SpecsIn(english)
				.GroupBy(spec => spec.ParentNode.ParentNode))
			{
				string label = language + " " + skill.Key.ParentNode.Name + "/"
					+ skill.Key["name"].InnerText + ": ";
				foreach (IGrouping<string, XmlNode> shown in skill
					.GroupBy(spec => Shown(spec, translations), StringComparer.Ordinal)
					.Where(group => group.Count() > 1))
				{
					repeated.Add(label + shown.Key, string.Join(", ", shown.Select(spec => spec.InnerText)));
				}
			}

			return repeated;
		}

		public static XmlDocument EnglishSkills()
		{
			return Xml.Load(Path.Combine(DataPaths.ChummerDataDir, "skills.xml"));
		}

		// - every spec of an active or knowledge skill, as the skill lists them
		public static IEnumerable<XmlNode> SpecsIn(XmlDocument english)
		{
			return english.SelectNodes("/chummer/*/skill[name]/specs/spec").Cast<XmlNode>();
		}

		// - collection, skill and position: the merge's lookup finds the first spec of a text
		public static string SpecKey(XmlNode spec)
		{
			XmlNode skill = spec.ParentNode.ParentNode;
			int position = skill.SelectNodes("specs/spec").Cast<XmlNode>().ToList().IndexOf(spec);
			return skill.ParentNode.Name + "/" + skill["name"].InnerText + "/" + position;
		}

		private static string Shown(XmlNode spec, IReadOnlyDictionary<string, string> translations)
		{
			string translation;
			return translations.TryGetValue(SpecKey(spec), out translation) ? translation : spec.InnerText;
		}
	}
}
