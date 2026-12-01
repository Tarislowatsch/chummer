using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Chummer.Tests.Kernel;

namespace Chummer.Tests.Consumption.Fields
{
	// - control text is typed or displayed, never a data key
	// - a '"' in it ends the XPath literal early: XPathException
	public static class ControlTextLookups
	{
		// One value spliced between two literals that open and close an XPath string.
		public sealed class Splice
		{
			public Splice(string file, int line, string expression)
			{
				File = file;
				Line = line;
				Expression = expression;
			}

			public string File { get; }

			public int Line { get; }

			public string Expression { get; }

			public bool IsControlText => ControlText.IsMatch(Expression);
		}

		// - ".Text" on a control, not ".InnerText" on a node
		private static readonly Regex ControlText = new Regex(@"\.Text\b");

		// - public so the detection tests can drive it with hand-built source
		// - the code between the literals may run over several lines
		// - a literal inside open brackets, like node["name"], belongs to the expression
		public static IEnumerable<Splice> SplicesIn(string fileName, SourceLines source)
		{
			string[] code = source.Code;
			int openLine = -1;
			string expression = null;
			int depth = 0;

			for (int i = 0; i < code.Length; i++)
			{
				if (expression != null)
					expression += " ";

				foreach (NameLookups.Token token in NameLookups.Tokenize(code[i]))
				{
					if (!token.IsLiteral)
					{
						if (expression != null)
						{
							expression += token.Text;
							depth += token.Text.Count(c => c == '(' || c == '[') - token.Text.Count(c => c == ')' || c == ']');
						}
						continue;
					}

					if (expression != null && depth > 0)
					{
						expression += "\"" + token.Text + "\"";
						continue;
					}

					if (expression != null && token.Text.StartsWith("\"", StringComparison.Ordinal))
						yield return new Splice(fileName, openLine, Normalize(expression));

					expression = token.Text.EndsWith("\"", StringComparison.Ordinal) ? "" : null;
					depth = 0;
					openLine = i + 1;
				}
			}
		}

		private static string Normalize(string expression)
		{
			return Regex.Replace(expression, @"\s+", " ").Trim().Trim('+').Trim();
		}

		// "file expression" -> splices, exact: each is a '"' away from an XPathException
		public static readonly IReadOnlyDictionary<string, int> KnownControlTextSplices =
			new Dictionary<string, int>(StringComparer.Ordinal)
			{
				// typed into an editable combo box
				{ "SkillControl.cs cboSkillName.Text", 2 },
				// the node text is the translated weapon name, not the key
				{ "frmCareer.cs treVehicles.SelectedNode.Text", 1 },
				{ "frmCreate.cs treVehicles.SelectedNode.Text", 1 },
				// typed name of a new suite or kit
				{ "frmCreateCyberwareSuite.cs txtName.Text", 1 },
				{ "frmCreatePACKSKit.cs txtName.Text", 1 },
				// typed into the search box, on every keystroke
				{ "frmSelectArmor.cs txtSearch.Text.ToUpper()", 2 },
				{ "frmSelectCyberware.cs txtSearch.Text.ToUpper()", 2 },
				{ "frmSelectGear.cs txtSearch.Text.ToUpper()", 2 },
				{ "frmSelectPower.cs txtSearch.Text.ToUpper()", 2 },
				{ "frmSelectProgram.cs txtSearch.Text.ToUpper()", 2 },
				{ "frmSelectQuality.cs txtSearch.Text.ToUpper()", 2 },
				{ "frmSelectSpell.cs txtSearch.Text.ToUpper()", 2 },
				{ "frmSelectVehicle.cs txtSearch.Text.ToUpper()", 2 },
				{ "frmSelectVehicleMod.cs txtSearch.Text.ToUpper()", 2 },
				{ "frmSelectWeapon.cs txtSearch.Text.ToUpper()", 2 },
				// a suite name, typed by the user in the suite editor
				{ "frmSelectCyberwareSuite.cs lstCyberware.Text", 1 },
			};

		public static IReadOnlyList<Splice> All => Cached.Value;

		private static readonly Lazy<IReadOnlyList<Splice>> Cached =
			new Lazy<IReadOnlyList<Splice>>(() => SourceCorpus.Files
				.SelectMany(file => SplicesIn(file.Name, file.Source))
				.ToArray());
	}
}
