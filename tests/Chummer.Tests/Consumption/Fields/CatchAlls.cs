using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Chummer.Tests.Kernel;

namespace Chummer.Tests.Consumption.Fields
{
	// - most catch-alls stand in for a null check on an optional field
	// - they swallow every other failure too, before a global handler can see it
	public static class CatchAlls
	{
		// - bare code: a "catch {" in a literal or comment is no block
		// - a when filter or a narrower type lets the rest through: not a catch-all
		private static readonly Regex CatchAll =
			new Regex(@"\bcatch\s*(\(\s*(System\s*\.\s*)?Exception(\s+\w+)?\s*\)\s*)?\{");

		// - public so the detection tests can drive it with hand-built source
		public static int CountIn(SourceLines source)
		{
			return CatchAll.Matches(string.Join("\n", source.Bare)).Count;
		}

		// - "path under Chummer/" -> catch-alls, exact: a ratchet that may only go down
		// - a new catch-all fails here, a removed one must lower its entry
		public static readonly IReadOnlyDictionary<string, int> KnownCatchAlls =
			new Dictionary<string, int>(StringComparer.Ordinal)
			{
				{ "SpiritControl.cs", 2 },
				{ "clsCharacter.cs", 67 },
				{ "clsCommon.cs", 2 },
				{ "clsEquipment.cs", 221 },
				{ "clsExpenses.cs", 2 },
				{ "clsImprovement.cs", 9 },
				{ "clsLanguageManager.cs", 12 },
				{ "clsOptions.cs", 88 },
				{ "clsUnique.cs", 62 },
				{ "frmCareer.cs", 145 },
				{ "frmCreate.cs", 175 },
				{ "frmHistory.cs", 1 },
				{ "frmMain.cs", 5 },
				{ "frmMetatype.cs", 4 },
				{ "frmOptions.cs", 71 },
				{ "frmPrintMultiple.cs", 1 },
				{ "frmSelectAdvancedLifestyle.cs", 1 },
				{ "frmSelectArmor.cs", 5 },
				{ "frmSelectArmorMod.cs", 1 },
				{ "frmSelectCritterPower.cs", 3 },
				{ "frmSelectCyberware.cs", 12 },
				{ "frmSelectGear.cs", 14 },
				{ "frmSelectItem.cs", 1 },
				{ "frmSelectMentorSpirit.cs", 2 },
				{ "frmSelectPACKSKit.cs", 1 },
				{ "frmSelectPower.cs", 4 },
				{ "frmSelectProgram.cs", 5 },
				{ "frmSelectQuality.cs", 5 },
				{ "frmSelectSpell.cs", 4 },
				{ "frmSelectVehicle.cs", 5 },
				{ "frmSelectVehicleMod.cs", 6 },
				{ "frmSelectWeapon.cs", 6 },
				{ "frmTest.cs", 53 },
				{ "frmViewer.cs", 4 },
			};

		public static IReadOnlyDictionary<string, int> All => Cached.Value;

		private static readonly Lazy<IReadOnlyDictionary<string, int>> Cached =
			new Lazy<IReadOnlyDictionary<string, int>>(() =>
			{
				string root = Path.Combine(DataPaths.RepoRoot, "Chummer") + Path.DirectorySeparatorChar;
				return SourceCorpus.Files
					.Select(file => new { Key = file.Path.Substring(root.Length).Replace('\\', '/'), Count = CountIn(file.Source) })
					.Where(file => file.Count > 0)
					.ToDictionary(file => file.Key, file => file.Count, StringComparer.Ordinal);
			});
	}
}
