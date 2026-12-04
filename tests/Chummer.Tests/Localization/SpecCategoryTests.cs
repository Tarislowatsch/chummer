using System;
using System.Collections.Generic;
using System.IO;
using Chummer.Tests.Kernel;
using Xunit;

namespace Chummer.Tests.Localization
{
	public class SpecCategoryTests
	{
		// - a listed spec never earns the +2 in that language
		// - exact: a fixed translation must leave this list in the same change
		private static readonly IReadOnlyDictionary<string, string> KnownMismatches =
			new Dictionary<string, string>(StringComparer.Ordinal)
			{
				{ "de Heavy Weapons: Assault Cannons", "spec shows Sturmkanone, category shows Sturmkanonen" },
				{ "fr Automatics: Assault Rifles", "spec shows Fusils d’assaut, category shows Fusils d'assaut" },
				{ "fr Pistols: Holdouts", "spec shows Armes de poche, category shows Pistolets de poche" },
				{ "jp Heavy Weapons: Grenade Launchers", "spec shows グレネードランチャー, category shows グレネード・ランチャー" },
				{ "jp Pistols: Holdouts", "spec shows ホールドアウト, category shows ホールドアウト･ピストル" },
			};

		[Fact]
		public void EveryWeaponSpecShowsLikeItsCategory()
		{
			IReadOnlyDictionary<string, string> actual = SpecCategories.Mismatches(TranslationReferences.AllEntries,
				Xml.Load(Path.Combine(DataPaths.ChummerDataDir, "skills.xml")),
				Xml.Load(Path.Combine(DataPaths.ChummerDataDir, "weapons.xml")));

			PinReport.AssertEqual("Spec and category translations", KnownMismatches, actual);
		}
	}
}
