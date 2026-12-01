using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using System.Xml;
using System.Xml.XPath;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// - the old accessory lookup spliced the node text: Weapon.DisplayName
	// - the handler itself cannot run here: this pins why that lookup failed
	[Collection(AppHost.Collection)]
	public class VehicleWeaponLookupTests
	{
		// - "language | by node text, by Name" -> weapons in weapons.xml, read off the running code
		// - exact: every weapon in weapons.xml, created through Weapon.Create
		private static readonly IReadOnlyDictionary<string, string> PinnedOutcomes =
			new Dictionary<string, string>(StringComparer.Ordinal)
			{
				{ "de | by node text finds, by Name finds", "350" },
				{ "de | by node text misses, by Name finds", "392" },
				{ "de | by node text throws, by Name finds (Mortimer Trafalgar Gun Cane)", "1" },
				{ "en-us | by node text finds, by Name finds", "743" },
			};

		[Fact]
		public void TheNodeTextIsTheKeyOnlyInEnglish()
		{
			Dictionary<string, string> actual = new Dictionary<string, string>(StringComparer.Ordinal);
			foreach (string language in new[] { "en-us", "de" })
			{
				foreach (string line in TranslatedLoad.InLanguage<Probe>(language, probe => probe.Outcomes()))
				{
					int split = line.LastIndexOf(" x", StringComparison.Ordinal);
					actual.Add(language + " | " + line.Substring(0, split), line.Substring(split + 2));
				}
			}

			string[] differing = actual.Keys.Union(PinnedOutcomes.Keys, StringComparer.Ordinal)
				.Where(key => !actual.ContainsKey(key) || !PinnedOutcomes.ContainsKey(key) || actual[key] != PinnedOutcomes[key])
				.OrderBy(key => key, StringComparer.Ordinal)
				.Select(key => key + ": " + (actual.ContainsKey(key) ? actual[key] : "no case")
					+ ", pinned " + (PinnedOutcomes.ContainsKey(key) ? PinnedOutcomes[key] : "nothing"))
				.ToArray();
			Assert.True(differing.Length == 0, "Vehicle weapon lookups differ from the pin:\n" + string.Join("\n", differing));
		}

		public sealed class Probe : LanguageWorker
		{
			// The throwing weapon is named: a count alone would hide which one breaks.
			public string[] Outcomes()
			{
				XmlDocument document = XmlManager.Instance.Load("weapons.xml");
				Character character = new Character();
				List<string> outcomes = new List<string>();
				foreach (XmlNode node in document.SelectNodes("/chummer/weapons/weapon"))
				{
					Weapon weapon = new Weapon(character);
					weapon.Create(node, character, new TreeNode(), null, null, null, false);
					string byNodeText = Lookup(document, weapon.DisplayName);
					outcomes.Add("by node text " + byNodeText + ", by Name " + Lookup(document, weapon.Name)
						+ (byNodeText == "throws" ? " (" + weapon.Name + ")" : ""));
				}

				return outcomes.GroupBy(outcome => outcome, StringComparer.Ordinal)
					.Select(group => group.Key + " x" + group.Count())
					.ToArray();
			}

			// The old splice of frmCreate.cs and frmCareer.cs, before the lookup by Name.
			private static string Lookup(XmlDocument document, string text)
			{
				try
				{
					return document.SelectSingleNode("/chummer/weapons/weapon[name = \"" + text + "\"]") == null ? "misses" : "finds";
				}
				catch (XPathException)
				{
					return "throws";
				}
			}
		}
	}
}
