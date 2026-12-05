using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// - ValueOf readers outside the attributes: threshold offset, spell category, initiative
	[Collection(AppHost.Collection)]
	public class PrecedenceValueOfTests
	{
		private const Improvement.ImprovementType Offset = Improvement.ImprovementType.CMThresholdOffset;
		private const Improvement.ImprovementType Category = Improvement.ImprovementType.SpellCategory;
		private const Improvement.ImprovementType Initiative = Improvement.ImprovementType.Initiative;

		// - case -> result, read off the running code
		private static readonly IReadOnlyDictionary<string, string> Pinned =
			new Dictionary<string, string>(StringComparer.Ordinal)
			{
				// - High Pain Tolerance 2 against Damage Compensators 1 and Pain Resistance 2
				{ "threshold offset precedence0 below ungrouped", "3" },
				{ "threshold offset precedence0 below ungrouped, house rule", "2" },
				{ "threshold offset precedence0 above ungrouped", "3" },
				{ "threshold offset precedence1 below ungrouped", "2" },
				{ "threshold offset precedence1 below ungrouped, house rule", "1" },
				// - two foci (3, 1) and a mentor's +2 on the same category
				{ "spell category precedence0 with mentor", "5" },
				{ "spell category precedence0 with mentor, house rule", "5" },
				{ "initiative precedence1 below ungrouped", "3" },
				// - Boosted Reflexes 2 and Infected: Nosferatu, their initiative nodes from the data
				{ "initiative unique name, precedence 1", "precedence1" },
				{ "initiative unique name, no precedence", "" },
				{ "initiative Boosted Reflexes 2 and Nosferatu", "3" },
			};

		[Fact]
		public void PrecedenceOutsideTheAttributesIsPinned()
		{
			Dictionary<string, string> actual = new Dictionary<string, string>(StringComparer.Ordinal);
			foreach (bool houseRule in new[] { false, true })
			{
				string suffix = houseRule ? ", house rule" : "";
				actual.Add("threshold offset precedence0 below ungrouped" + suffix,
					ValueOf(Offset, null, houseRule, Grouped("precedence0", 2), Ungrouped(1), Ungrouped(2)));
				actual.Add("spell category precedence0 with mentor" + suffix, ValueOf(Category, "Combat",
					houseRule, Grouped("precedence0", 3), Grouped("precedence0", 1), Ungrouped(2)));
			}
			actual.Add("threshold offset precedence0 above ungrouped",
				ValueOf(Offset, null, false, Grouped("precedence0", 3), Ungrouped(1)));
			actual.Add("threshold offset precedence1 below ungrouped",
				ValueOf(Offset, null, false, Grouped("precedence1", 1), Ungrouped(2)));
			actual.Add("threshold offset precedence1 below ungrouped, house rule",
				ValueOf(Offset, null, true, Grouped("precedence1", 1), Ungrouped(2)));
			actual.Add("initiative precedence1 below ungrouped",
				ValueOf(Initiative, null, false, Grouped("precedence1", 1), Ungrouped(3)));

			actual.Add("initiative unique name, precedence 1",
				Created("<bonus><initiative precedence=\"1\">2</initiative></bonus>", 1).Single().UniqueName);
			actual.Add("initiative unique name, no precedence",
				Created("<bonus><initiative>2</initiative></bonus>", 1).Single().UniqueName);

			Character character = new Character();
			ImprovementManager manager = new ImprovementManager(character);
			XmlNode boosted = InitiativeOf("cyberware.xml", "cyberwares/cyberware", "Boosted Reflexes");
			XmlNode nosferatu = InitiativeOf("qualities.xml", "qualities/quality", "Infected: Nosferatu");
			Assert.True(manager.CreateImprovements(Improvement.ImprovementSource.Cyberware, "boosted",
				boosted, false, 2));
			Assert.True(manager.CreateImprovements(Improvement.ImprovementSource.Quality, "nosferatu",
				nosferatu));
			actual.Add("initiative Boosted Reflexes 2 and Nosferatu",
				manager.ValueOf(Initiative).ToString());

			PinnedLines.AssertEqual("Precedence results differ from the pin", Pinned, actual);
		}

		private static KeyValuePair<string, int> Grouped(string group, int value)
		{
			return new KeyValuePair<string, int>(group, value);
		}

		private static KeyValuePair<string, int> Ungrouped(int value)
		{
			return new KeyValuePair<string, int>("", value);
		}

		private static string ValueOf(Improvement.ImprovementType type, string improvedName,
			bool houseRule, params KeyValuePair<string, int>[] entries)
		{
			Character character = new Character();
			character.Options.PrecedenceReplacesUngrouped = houseRule;
			foreach (KeyValuePair<string, int> entry in entries)
			{
				Improvement improvement = new Improvement();
				improvement.ImproveType = type;
				improvement.ImproveSource = Improvement.ImprovementSource.Custom;
				improvement.ImprovedName = improvedName ?? "";
				improvement.SourceName = entry.Key + entry.Value;
				improvement.UniqueName = entry.Key;
				improvement.Value = entry.Value;
				character.Improvements.Add(improvement);
			}

			return new ImprovementManager(character).ValueOf(type, false, improvedName).ToString();
		}

		private static IEnumerable<Improvement> Created(string bonus, int rating)
		{
			Character character = new Character();
			ImprovementManager manager = new ImprovementManager(character);
			Assert.True(manager.CreateImprovements(Improvement.ImprovementSource.Cyberware, "pin",
				Xml(bonus), false, rating));
			return character.Improvements;
		}

		// - only the initiative node: the rest of the bonus would add tabs and attributes
		private static XmlNode InitiativeOf(string fileName, string collection, string name)
		{
			XmlNode initiative = XmlManager.Instance.Load(fileName)
				.SelectSingleNode("/chummer/" + collection + "[name = \"" + name + "\"]/bonus/initiative");
			Assert.NotNull(initiative);
			return Xml("<bonus>" + initiative.OuterXml + "</bonus>");
		}

		private static XmlNode Xml(string bonus)
		{
			XmlDocument document = new XmlDocument();
			document.LoadXml(bonus);
			return document.DocumentElement;
		}
	}
}
