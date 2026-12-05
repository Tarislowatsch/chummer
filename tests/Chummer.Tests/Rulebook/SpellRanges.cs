using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml;
using Chummer.Tests.Kernel;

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

		// - spell name to its range, for every range outside the known forms
		public static IReadOnlyDictionary<string, string> UnknownIn(IEnumerable<XmlDocument> spellFiles)
		{
			return spellFiles.SelectMany(SpellsIn)
				.Where(spell => !KnownForms.Contains(RangeOf(spell)))
				.ToDictionary(spell => spell["name"]?.InnerText ?? "(unnamed)", RangeOf,
					StringComparer.Ordinal);
		}

		public static IEnumerable<string> RangesIn(XmlDocument spells)
		{
			return SpellsIn(spells).Select(RangeOf);
		}

		public static IReadOnlyList<XmlDocument> Data =>
			DataPaths.FilesWithPacks("spells.xml").Select(Xml.Load).ToArray();

		private static IEnumerable<XmlNode> SpellsIn(XmlDocument spells)
		{
			return spells.SelectNodes("/chummer/spells/spell").Cast<XmlNode>();
		}

		private static string RangeOf(XmlNode spell)
		{
			return spell["range"]?.InnerText ?? "(none)";
		}
	}
}
