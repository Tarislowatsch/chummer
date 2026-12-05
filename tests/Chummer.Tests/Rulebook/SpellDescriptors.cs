using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml;
using Chummer.Tests.Kernel;

namespace Chummer.Tests.Rulebook
{
	// - an empty descriptor crashes nothing: the spell just drops out of every descriptor filter
	public static class SpellDescriptors
	{
		// - Health and Geomancy Ritual spells print no descriptors in their books
		public static readonly IReadOnlyCollection<string> CategoriesWithDescriptors =
			new HashSet<string>(StringComparer.Ordinal)
			{
				"Combat", "Detection", "Illusion", "Manipulation",
			};

		public static IEnumerable<string> MissingIn(XmlDocument spells)
		{
			return SpellData.SpellsIn(spells)
				.Where(spell => CategoriesWithDescriptors.Contains(CategoryOf(spell)) && !HasDescriptor(spell))
				.Select(SpellData.NameOf);
		}

		// - "<category>: with" or "<category>: without", one count per spell
		public static IEnumerable<string> SidesIn(XmlDocument spells)
		{
			return SpellData.SpellsIn(spells)
				.Select(spell => CategoryOf(spell) + ": " + (HasDescriptor(spell) ? "with" : "without"));
		}

		private static string CategoryOf(XmlNode spell)
		{
			return spell["category"]?.InnerText ?? "(none)";
		}

		private static bool HasDescriptor(XmlNode spell)
		{
			return !string.IsNullOrEmpty(spell["descriptor"]?.InnerText);
		}
	}
}
