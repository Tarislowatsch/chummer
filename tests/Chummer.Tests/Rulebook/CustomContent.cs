using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml;
using Chummer.Tests.Kernel;

namespace Chummer.Tests.Rulebook
{
	// - the packs' content, checked as XmlManager.Load would merge it (discovery: PackFiles)
	// - each check reparses its pack, not cached: pack files are tiny
	public static class CustomContent
	{
		public static IEnumerable<object[]> PackXmlWithSchemaFiles()
		{
			return PackFiles.Paired()
				.Select(file => new { file.FilePath, XsdPath = Path.ChangeExtension(file.BaseFilePath, ".xsd") })
				.Where(pair => File.Exists(pair.XsdPath))
				.Select(pair => new object[] { pair.FilePath, pair.XsdPath });
		}

		public static IEnumerable<object[]> PackFilesCitingBooks()
		{
			return PackFiles.Paired()
				.Where(file => BookReferences.In(Xml.Load(file.FilePath)).Count > 0)
				.Select(file => new object[] { file.FilePath });
		}

		// - per pack, not across packs: a user copies in only the packs they want
		public static IReadOnlyCollection<string> BookCodesVisibleTo(PackFiles.PackFile file)
		{
			IEnumerable<string> packCodes = PackFiles.Paired()
				.Where(other => string.Equals(other.PackName, file.PackName, StringComparison.Ordinal)
					&& !other.IsOverride
					&& string.Equals(other.BaseFileNames[0], "books.xml", StringComparison.Ordinal))
				.SelectMany(books => Xml.Load(books.FilePath).SelectNodes("/chummer/books/book/code").Cast<XmlNode>())
				.Select(code => code.InnerText);

			return new HashSet<string>(BookReferences.BookCodes.Concat(packCodes), StringComparer.Ordinal);
		}

		// One named entry in a pack file, keyed the way Load looks it up.
		public sealed class PackItem
		{
			public PackItem(string collection, string element, string name, string content)
			{
				Collection = collection;
				Element = element;
				Content = content;
				Name = name;
			}

			public string Collection { get; }

			public string Element { get; }

			public string Name { get; }

			// - the InnerXml an override writes over the base entry (clsXmlManager.cs:170)
			public string Content { get; }

			// - the exact query Load builds to find this entry's twin (clsXmlManager.cs:168, :353)
			public string XPath => "/chummer/" + Collection + "/" + Element + "[name = \"" + Name + "\"]";
		}

		// - only entries with a <name>, the ones Load matches against the base
		public static IEnumerable<PackItem> NamedItemsIn(XmlDocument pack)
		{
			return pack.DocumentElement.ChildNodes.Cast<XmlNode>()
				.Where(collection => collection.NodeType == XmlNodeType.Element)
				.SelectMany(collection => collection.ChildNodes.Cast<XmlNode>()
					.Where(item => item.NodeType == XmlNodeType.Element && item["name"] != null)
					.Select(item => new PackItem(collection.Name, item.Name, item["name"].InnerText, item.InnerXml)));
		}

		// - base file + lookup -> the distinct contents the given overrides would write there
		// - one content is harmless however many files carry it, two make load order decide
		public static IEnumerable<KeyValuePair<string, string[]>> ConflictingOverrides(
			IEnumerable<KeyValuePair<PackFiles.PackFile, XmlDocument>> overrides)
		{
			return overrides
				.SelectMany(pair => NamedItemsIn(pair.Value)
					.Select(item => new { Key = pair.Key.BaseFileNames[0] + item.XPath, item.Content, pair.Key.FileName }))
				.GroupBy(entry => entry.Key, StringComparer.Ordinal)
				.Where(group => group.Select(entry => entry.Content).Distinct(StringComparer.Ordinal).Count() > 1)
				.Select(group => new KeyValuePair<string, string[]>(group.Key,
					group.Select(entry => entry.FileName).OrderBy(name => name, StringComparer.Ordinal).ToArray()))
				.OrderBy(entry => entry.Key, StringComparer.Ordinal);
		}

		// - frmSelectWeapon.cs:47-62 lists every <category> node without deduplicating
		// - the pack's copy lacks the translation: Load applies it before merging packs
		// - override files are exempt: their blocks are never merged
		public static IEnumerable<string> RedeclaredCategories(PackFiles.PackFile file, XmlDocument pack)
		{
			if (file.IsOverride)
				return Enumerable.Empty<string>();

			IReadOnlyDictionary<string, IReadOnlyCollection<string>> baseBlocks =
				CategoryDeclarations.For(file.BaseFilePath);

			return CategoryDeclarations.DeclarationBlocksIn(pack.DocumentElement, file.FileName)
				.SelectMany(block => block.Value
					.Where(value => Values(baseBlocks, block.Key).Contains(value, StringComparer.Ordinal))
					.Select(value => block.Key + "/" + value));
		}

		// - custom entries the base already names: Load drops them (clsXmlManager.cs:354-357)
		// - override entries the base does not name: Load ignores them (clsXmlManager.cs:169)
		// - one function for both: the same lookup, read with opposite expectations
		public static IEnumerable<PackItem> ItemsLoadDiscards(PackFiles.PackFile file, XmlDocument pack,
			XmlDocument baseDocument)
		{
			return NamedItemsIn(pack)
				.Where(item => (baseDocument.SelectSingleNode(item.XPath) != null) != file.IsOverride);
		}

		// - Load appends a custom file's <categories> next to the base block, pickers read both
		// - an override file's blocks are never merged (clsXmlManager.cs:164-171 needs a <name>)
		public static IReadOnlyDictionary<string, IReadOnlyCollection<string>> CategoryDeclarationsVisibleTo(
			PackFiles.PackFile file, XmlDocument pack)
		{
			IReadOnlyDictionary<string, IReadOnlyCollection<string>> baseBlocks =
				CategoryDeclarations.For(file.BaseFilePath);
			if (file.IsOverride)
				return baseBlocks;

			IReadOnlyDictionary<string, IReadOnlyCollection<string>> packBlocks =
				CategoryDeclarations.DeclarationBlocksIn(pack.DocumentElement, file.FileName);

			return baseBlocks.Keys.Union(packBlocks.Keys, StringComparer.Ordinal)
				.ToDictionary(
					block => block,
					block => (IReadOnlyCollection<string>)Values(baseBlocks, block).Concat(Values(packBlocks, block)).ToArray(),
					StringComparer.Ordinal);
		}

		// - scope resolved against the base file name: overrides and exemptions apply unchanged
		// - every collection of the base file too: a pack's block joins the picker without items
		public static IEnumerable<CategoryDeclarations.CategoryContract> CategoryContractsIn(PackFiles.PackFile file,
			XmlDocument pack)
		{
			IReadOnlyDictionary<string, IReadOnlyCollection<string>> declarations =
				CategoryDeclarationsVisibleTo(file, pack);
			ILookup<string, XmlNode> packCollections = CategoryDeclarations.CatalogueCollectionsIn(pack.DocumentElement)
				.ToLookup(collection => collection.Name, StringComparer.Ordinal);
			IEnumerable<string> baseCollections = CategoryDeclarations.CategoryKeyedCollections()
				.Where(testCase => string.Equals(Path.GetFileName((string)testCase[0]), file.BaseFileName,
					StringComparison.Ordinal))
				.Select(testCase => (string)testCase[1]);

			foreach (string collectionName in baseCollections.Union(packCollections.Select(group => group.Key),
				StringComparer.Ordinal))
			{
				string block;
				IReadOnlyCollection<string> declared;
				if (!CategoryDeclarations.TryResolveDeclarationBlock(file.BaseFileName, collectionName,
						declarations, out block, out declared))
				{
					continue;
				}

				yield return new CategoryDeclarations.CategoryContract(file.BaseFilePath, collectionName, block, declared,
					packCollections[collectionName].SelectMany(CategoryDeclarations.UsagesIn).ToArray());
			}
		}

		public static IEnumerable<CategoryDeclarations.CategoryUsage> UndeclaredCategoryUsages(PackFiles.PackFile file,
			XmlDocument pack)
		{
			return CategoryContractsIn(file, pack).SelectMany(contract => contract.UndeclaredUsages());
		}

		private static IEnumerable<string> Values(
			IReadOnlyDictionary<string, IReadOnlyCollection<string>> blocks, string block)
		{
			IReadOnlyCollection<string> values;
			return blocks.TryGetValue(block, out values) ? values : Enumerable.Empty<string>();
		}
	}
}