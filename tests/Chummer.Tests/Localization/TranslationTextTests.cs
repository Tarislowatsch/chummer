using System;
using System.Collections.Generic;
using System.Linq;
using Chummer.Tests.Kernel;
using Xunit;

namespace Chummer.Tests.Localization
{
	public class TranslationTextTests
	{
		// - the app shows a translation unchanged, edge whitespace included
		// - exact: an entry leaves this list in the change that fixes its data
		private static readonly IReadOnlyDictionary<string, int> KnownEdgeWhitespace =
			new Dictionary<string, int>(StringComparer.Ordinal)
			{
				{ "de martialarts.xml martialarts/martialart/advantages/advantage: Reduce ranged combat 'attacker in melee combat' modifier by 1 (in Ars Cybernetica) -> [ Senkung des Fernkampfmodifikators „Angreifer im Nahkampf“ um 1]", 1 },
				{ "de martialarts.xml martialarts/martialart/advantages/advantage: Reduce ranged combat 'attacker in melee combat' modifier by 1 (in Eztlitzli) -> [ Senkung des Fernkampfmodifikators „Angreifer im Nahkampf“ um 1]", 1 },
				{ "de martialarts.xml martialarts/martialart/advantages/advantage: Reduce ranged combat 'attacker in melee combat' modifier by 1 (in Sangre y Acero) -> [ Senkung des Fernkampfmodifikators „Angreifer im Nahkampf“ um 1]", 1 },
				{ "de metamagic.xml metamagics/metamagic: Delay Spell -> [Zauberverzögerung ]", 1 },
				{ "de vehicles.xml mods/mod: Morphing License Plate -> [Smartschild\\t]", 1 },
				{ "de vehicles.xml vehicles/vehicle: Ares-Segway Terrier (PMV) -> [Ares-Segway Terrier ]", 1 },
				{ "de vehicles.xml vehicles/vehicle: Daiatsu-Caterpillar Horseman (PMV) -> [Daihatsu-Caterpillar Horseman ]", 1 },
				{ "de vehicles.xml vehicles/vehicle: Daiatsu-Caterpillar Horseman with Advanced Cargo Module (PMV) -> [Daihatsu-Caterpillar Horseman mit erweitertem Frachtmodule ]", 1 },
				{ "de vehicles.xml vehicles/vehicle: Daiatsu-Caterpillar Horseman with Cargo Module (PMV) -> [Daihatsu-Caterpillar Horseman mit Frachtmodule ]", 1 },
				{ "de vehicles.xml vehicles/vehicle: Daiatsu-Caterpillar Horseman with Drone Module (PMV) -> [Daihatsu-Caterpillar Horseman mit Drohnenmodul ]", 1 },
				{ "de vehicles.xml vehicles/vehicle: Daiatsu-Caterpillar Horseman with passenger Module (PMV) -> [Daihatsu-Caterpillar Horseman mit Passagiermodule ]", 1 },
				{ "fr spells.xml spells/spell: Alleviate Nausea -> [Soulagement de la nausée ]", 1 },
				{ "fr spells.xml spells/spell: Trid Entertainment -> [Spectacle tridéo ]", 1 },
			};

		[Fact]
		public void NoTranslationStartsOrEndsWithWhitespace()
		{
			Dictionary<string, int> actual = TranslationReferences.AllTexts
				.Where(text => text.Text != text.Text.Trim())
				.GroupBy(text => text.Display, StringComparer.Ordinal)
				.ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal);

			PinReport.AssertEqual("Translations with whitespace at an edge", KnownEdgeWhitespace, actual);
		}

		// - once the list above is empty, a selector that reads nothing would still pass
		// - bumping a number is only correct for a deliberate data change
		private static readonly IReadOnlyDictionary<string, int> PinnedTextCounts =
			new Dictionary<string, int>(StringComparer.Ordinal)
			{
				{ "de", 7474 },
				{ "fr", 5709 },
				{ "jp", 3127 },
			};

		[Fact]
		public void EveryLanguageChecksItsMeasuredTextCount()
		{
			Dictionary<string, int> actual = TranslationReferences.AllTexts
				.GroupBy(text => text.Language, StringComparer.Ordinal)
				.ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal);

			PinReport.AssertEqual("Translated texts per language", PinnedTextCounts, actual);
		}
	}
}
