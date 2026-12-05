using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml;

namespace Chummer.Tests.Rulebook
{
	// - the form only shows in the display: Spell.DisplayRange replaces its parts piece by piece
	public static class SpellRanges
	{
		// - the forms frmCreateSpell builds, plus LOI from the data
		public static readonly IReadOnlyCollection<string> KnownForms =
			new HashSet<string>(StringComparer.Ordinal)
			{
				"T", "T (A)", "LOS", "LOS (A)", "LOI",
			};

		// - "<file>: <spell>" to its range, for every range outside the known forms
		// - grouped: a name twice in one file must report, not throw
		public static IReadOnlyDictionary<string, string> UnknownIn(
			IEnumerable<SpellData.SpellFile> files)
		{
			return files.SelectMany(UnknownInFile)
				.GroupBy(found => found.Key, found => found.Value, StringComparer.Ordinal)
				.ToDictionary(group => group.Key, group => string.Join(", ", group), StringComparer.Ordinal);
		}

		private static IEnumerable<KeyValuePair<string, string>> UnknownInFile(SpellData.SpellFile file)
		{
			return SpellData.SpellsIn(file.Document)
				.Where(spell => !KnownForms.Contains(RangeOf(spell)))
				.Select(spell => new KeyValuePair<string, string>(
					file.Label + ": " + SpellData.NameOf(spell), RangeOf(spell)));
		}

		public static IEnumerable<string> RangesIn(XmlDocument spells)
		{
			return SpellData.SpellsIn(spells).Select(RangeOf);
		}

		private static string RangeOf(XmlNode spell)
		{
			return spell["range"]?.InnerText ?? "(none)";
		}
	}
}
