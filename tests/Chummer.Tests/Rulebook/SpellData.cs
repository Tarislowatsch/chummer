using System.Collections.Generic;
using System.Linq;
using System.Xml;
using Chummer.Tests.Kernel;

namespace Chummer.Tests.Rulebook
{
	// - the spell files as Load merges them, read by every spell guard
	public static class SpellData
	{
		public sealed class SpellFile
		{
			public SpellFile(string label, XmlDocument document)
			{
				Label = label;
				Document = document;
			}

			public string Label { get; }

			public XmlDocument Document { get; }
		}

		public static IReadOnlyList<SpellFile> Files =>
			DataPaths.DataFilesWithPacksOf("spells.xml")
				.Select(file => new SpellFile(file.Label, Xml.Load(file.FilePath)))
				.ToArray();

		public static IEnumerable<XmlNode> SpellsIn(XmlDocument spells)
		{
			return spells.SelectNodes("/chummer/spells/spell").Cast<XmlNode>();
		}

		public static string NameOf(XmlNode spell)
		{
			return spell["name"]?.InnerText ?? "(unnamed)";
		}
	}
}
