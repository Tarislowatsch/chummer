using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml;
using Chummer.Tests.Kernel;

namespace Chummer.Tests.Consumption.Expressions
{
	// - a drain is XPath once its consumer has swapped each attribute code for a value
	// - PrintToStream evaluates it without a try: a code left in throws on print
	// - the forms evaluate it inside a try: a failure silently leaves the shown value stale
	public static class DrainExpressions
	{
		public sealed class Consumer
		{
			public Consumer(SourceAnchor start, string dataFile)
			{
				Start = start;
				DataFile = dataFile;
			}

			// - the chain's first Replace
			public SourceAnchor Start { get; }

			public string DataFile { get; }
		}

		private const string Print = "clsCharacter.cs";
		private const string Career = "frmCareer.cs";
		private const string Create = "frmCreate.cs";
		private const string PrintDrain = "string strDrain = strDrainAtt.Replace(";
		private const string FormDrain = "string strDrain = lblDrainAttributes.Text.Replace(";
		private const string FormFading = "string strFading = lblFadingAttributes.Text.Replace(";

		// - traditions feed the MAG chains, streams the RES chains
		// - the forms read the label filled from <drain>, not the node itself
		public static readonly IReadOnlyList<Consumer> Consumers = new[]
		{
			new Consumer(new SourceAnchor(Print, "Character.PrintToStream", PrintDrain, 1, 2), "traditions.xml"),
			new Consumer(new SourceAnchor(Print, "Character.PrintToStream", PrintDrain, 2, 2), "streams.xml"),
			new Consumer(new SourceAnchor(Career, "frmCareer.frmCareer_Load", FormDrain), "traditions.xml"),
			new Consumer(new SourceAnchor(Career, "frmCareer.frmCareer_Load", FormFading), "streams.xml"),
			new Consumer(new SourceAnchor(Career, "frmCareer.treSpells_AfterSelect", FormDrain), "traditions.xml"),
			new Consumer(new SourceAnchor(Career, "frmCareer.UpdateCharacterInfo", FormDrain), "traditions.xml"),
			new Consumer(new SourceAnchor(Career, "frmCareer.UpdateCharacterInfo", FormFading), "streams.xml"),
			new Consumer(new SourceAnchor(Create, "frmCreate.treSpells_AfterSelect", FormDrain), "traditions.xml"),
			new Consumer(new SourceAnchor(Create, "frmCreate.UpdateCharacterInfo", FormDrain), "traditions.xml"),
			new Consumer(new SourceAnchor(Create, "frmCreate.UpdateCharacterInfo", FormFading), "streams.xml"),
		};

		private const string DrainTip = "strTip = lblDrainAttributes.Text.Replace(";
		private const string FadingTip = "strTip = lblFadingAttributes.Text.Replace(";
		private const string DrainLabel = "lblDrainAttributes.Text = lblDrainAttributes.Text.Replace(\"BOD\"";
		private const string FadingLabel = "lblFadingAttributes.Text = lblFadingAttributes.Text.Replace(\"BOD\"";
		private const string AttributeTotal = "strAttributes = strAttributes.Replace(\"BOD\"";

		// - every other chain wide enough to look like a drain consumer
		public static readonly IReadOnlyList<(SourceAnchor Start, string Reason)> OtherChains = new[]
		{
			(new SourceAnchor("clsImprovement.cs", "ImprovementManager.ValueToInt", "strValue = strValue.Replace(\"BOD\""),
				"ValueToInt bonus values"),
			(new SourceAnchor(Career, "frmCareer.treSpells_AfterSelect", DrainTip), "drain tooltip text"),
			(new SourceAnchor(Career, "frmCareer.cboTradition_SelectedIndexChanged", DrainLabel), "localizes the drain label"),
			(new SourceAnchor(Career, "frmCareer.cboStream_SelectedIndexChanged", FadingLabel), "localizes the fading label"),
			(new SourceAnchor(Career, "frmCareer.UpdateCharacterInfo", FadingTip), "fading tooltip text"),
			(new SourceAnchor(Create, "frmCreate.treSpells_AfterSelect", DrainTip), "drain tooltip text"),
			(new SourceAnchor(Create, "frmCreate.cboTradition_SelectedIndexChanged", DrainLabel), "localizes the drain label"),
			(new SourceAnchor(Create, "frmCreate.UpdateCharacterInfo", FadingTip), "fading tooltip text"),
			(new SourceAnchor("frmSelectQuality.cs", "frmSelectQuality.RequirementMet", AttributeTotal, 1, 2),
				"attributetotal requirements"),
			(new SourceAnchor("frmSelectQuality.cs", "frmSelectQuality.RequirementMet", AttributeTotal, 2, 2),
				"attributetotal requirements"),
		};

		// - fewer codes is a single-purpose formula: weapon damage STR, spell range MAG
		public const int MinimumChainCodes = 5;

		public sealed class Chain
		{
			public Chain(string site, string member, IReadOnlyList<string> codes)
			{
				Site = site;
				Member = member;
				Codes = codes;
			}

			public string Site { get; }

			// - what an anchor for an unlisted chain names
			public string Member { get; }

			// - in the order the consumer substitutes them
			public IReadOnlyList<string> Codes { get; }
		}

		private static readonly Regex Substitution = new Regex(
			@"\.Replace\(\s*(?:""([A-Z]{3})""|LanguageManager\.Instance\.GetString\(\s*""(String_Attribute[A-Z]{3}Short)""\s*\))\s*,",
			RegexOptions.Compiled);

		// - consecutive lines with at least one attribute Replace form one chain
		// - GetString resolves through en-us.xml, the language the tests replay
		// - public so the detection tests can drive it with hand-built source
		public static IEnumerable<Chain> ChainsIn(string fileName, SourceLines source,
			IReadOnlyDictionary<string, string> english)
		{
			string[] code = source.Code;
			string[] members = SourceMembers.EnclosingMembers(source);
			List<string> codes = new List<string>();
			int start = -1;

			for (int i = 0; i <= code.Length; i++)
			{
				MatchCollection matches = i < code.Length ? Substitution.Matches(code[i]) : null;
				if (matches != null && matches.Count > 0)
				{
					if (start < 0)
						start = i;

					codes.AddRange(matches.Cast<Match>().Select(match => match.Groups[1].Success
						? match.Groups[1].Value
						: english[match.Groups[2].Value]));
					continue;
				}

				if (start >= 0)
					yield return new Chain(fileName + ":" + (start + 1), members[start], codes.ToArray());

				start = -1;
				codes.Clear();
			}
		}

		public static IReadOnlyList<Chain> ApplicationChains()
		{
			return SourceCorpus.Files
				.SelectMany(file => ChainsIn(file.Name, file.Source, EnglishStrings.TextByKey))
				.ToArray();
		}

		// - "file:line" of every ["drain"] read, the source of both the node and the label route
		public static IEnumerable<string> DrainReadSites()
		{
			foreach (SourceCorpus.SourceFile file in SourceCorpus.Files)
			{
				string[] code = file.Source.Code;
				for (int i = 0; i < code.Length; i++)
				{
					if (code[i].Contains("[\"drain\"]"))
						yield return file.Name + ":" + (i + 1);
				}
			}
		}

		// - the merged view: a pack's traditions join the base file's
		public static IEnumerable<string> DrainValuesFor(string dataFile)
		{
			return DataPaths.FilesWithPacks(dataFile)
				.SelectMany(path => Xml.Load(path).SelectNodes("/chummer/traditions/tradition/drain")
					.Cast<XmlNode>())
				.Select(drain => drain.InnerText)
				.Distinct(StringComparer.Ordinal);
		}

		private static readonly Regex LeftoverCode = new Regex(@"[A-Z]{2,}", RegexOptions.Compiled);

		// - distinct values, shifted per round: a division may only break on some attributes
		// - integral, not just finite: the forms parse the result as Int32 text
		// - null when the drain passes, otherwise why it fails
		public static string FailureOf(string drain, IReadOnlyList<string> codes)
		{
			for (int shift = 1; shift <= 6; shift++)
			{
				string expression = drain;
				for (int k = 0; k < codes.Count; k++)
					expression = expression.Replace(codes[k], (shift + k).ToString(CultureInfo.InvariantCulture));

				Match leftover = LeftoverCode.Match(expression);
				if (leftover.Success)
					return "leaves " + leftover.Value + " unreplaced";

				object result;
				try
				{
					result = ExpressionChecks.Evaluate(expression);
				}
				catch (Exception exception)
				{
					return exception.GetType().Name + " on '" + expression + "'";
				}

				if (!(result is double))
					return "'" + expression + "' is no number";

				double number = (double)result;
				if (double.IsNaN(number) || double.IsInfinity(number) || number != Math.Floor(number))
					return "'" + expression + "' = " + number.ToString(CultureInfo.InvariantCulture);
			}

			return null;
		}
	}
}
