using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml;

namespace Chummer.Tests.Kernel
{
	public static class RuleCorpus
	{
		// - everything the registered contracts extracted from one file
		public sealed class RuleFile
		{
			private readonly IReadOnlyDictionary<Type, object> _slices;
			private readonly IReadOnlyDictionary<Type, Exception> _failures;

			public RuleFile(DataPaths.DataFile file, IReadOnlyDictionary<Type, object> slices,
				IReadOnlyDictionary<Type, Exception> failures)
			{
				File = file;
				_slices = slices;
				_failures = failures;
			}

			public DataPaths.DataFile File { get; }

			public string FilePath => File.FilePath;

			public string FileName => Path.GetFileName(File.FilePath);

			// - a fresh exception per call: parallel classes rethrowing one instance garble its stack
			public TSlice Slice<TSlice>()
			{
				Exception failure;
				if (_failures.TryGetValue(typeof(TSlice), out failure))
				{
					throw new InvalidOperationException("Extracting " + typeof(TSlice).Name + " from " + File.Label
						+ " threw: " + failure.Message, failure);
				}

				object slice;
				if (_slices.TryGetValue(typeof(TSlice), out slice))
					return (TSlice)slice;

				throw new InvalidOperationException("No registered contract extracts " + typeof(TSlice).Name
					+ " from " + File.Label + (File.IsPack ? " (a pack file)." : "."));
			}

			// - null when the slice was extracted or never attempted
			public Exception FailureOf(Type sliceType)
			{
				Exception failure;
				return _failures.TryGetValue(sliceType, out failure) ? failure : null;
			}
		}

		// - the top-level files, as Load reads them before any pack
		public static IReadOnlyList<RuleFile> Files => CachedTopLevel.Value;

		// - top-level files first, then every pack paired with one, see DataPaths.DataFilesWithPacks
		public static IReadOnlyList<RuleFile> FilesWithPacks => CachedWithPacks.Value;

		// - for theory data: one throwing file must not take the whole theory down at discovery
		// - the skipped files fail EveryContractExtractsFromEveryFileInItsScope instead
		public static IEnumerable<RuleFile> FilesExtracting<TSlice>()
		{
			return Files.Where(file => file.FailureOf(typeof(TSlice)) == null);
		}

		// - top-level files only
		public static RuleFile FileAt(string xmlPath)
		{
			return CachedByPath.Value[xmlPath];
		}

		public static IReadOnlyList<IFileContract> Contracts => CachedContracts.Value;

		private static readonly Lazy<IReadOnlyList<IFileContract>> CachedContracts =
			new Lazy<IReadOnlyList<IFileContract>>(() => ContractsAmong(typeof(RuleCorpus).Assembly.GetTypes()));

		// - public and non-abstract: a detection test's private probe stays out
		// - closed only: an open generic cannot be instantiated
		public static IReadOnlyList<IFileContract> ContractsAmong(IEnumerable<Type> types)
		{
			IFileContract[] contracts = types
				.Where(type => type.IsClass && !type.IsAbstract && !type.ContainsGenericParameters && type.IsVisible
					&& typeof(IFileContract).IsAssignableFrom(type))
				.OrderBy(type => type.FullName, StringComparer.Ordinal)
				.Select(Instantiate)
				.ToArray();

			EnsureOneContractPerSlice(contracts);
			return contracts;
		}

		// - net48's MissingMethodException does not name the type it failed on
		internal static IFileContract Instantiate(Type type)
		{
			try
			{
				return (IFileContract)Activator.CreateInstance(type);
			}
			catch (Exception error)
			{
				throw new InvalidOperationException("Contract " + type.FullName + " could not be created: "
					+ error.Message, error);
			}
		}

		// - Slice<T> could not tell two contracts with one slice type apart
		public static void EnsureOneContractPerSlice(IEnumerable<IFileContract> contracts)
		{
			string[] shared = contracts
				.GroupBy(contract => contract.SliceType)
				.Where(group => group.Count() > 1)
				.Select(group => group.Key.Name + ": " + string.Join(", ", group.Select(contract => contract.GetType().FullName)))
				.ToArray();

			if (shared.Length > 0)
				throw new InvalidOperationException("These contracts share a slice type:\n  " + string.Join("\n  ", shared));
		}

		// - parsed once, for every contract: the suite was reparsing the same documents several times over
		// - cached as immutable records: XmlDocument is not safe under xUnit's parallel classes
		private static readonly Lazy<IReadOnlyList<RuleFile>> CachedTopLevel =
			new Lazy<IReadOnlyList<RuleFile>>(() => Load(DataPaths.DataFilesWithPacks.Where(file => !file.IsPack)));

		// - its own parse: a malformed pack must not take the top-level contracts down with it
		private static readonly Lazy<IReadOnlyList<RuleFile>> CachedPacks =
			new Lazy<IReadOnlyList<RuleFile>>(() => Load(DataPaths.DataFilesWithPacks.Where(file => file.IsPack)));

		private static readonly Lazy<IReadOnlyList<RuleFile>> CachedWithPacks =
			new Lazy<IReadOnlyList<RuleFile>>(() => CachedTopLevel.Value.Concat(CachedPacks.Value).ToArray());

		private static readonly Lazy<IReadOnlyDictionary<string, RuleFile>> CachedByPath =
			new Lazy<IReadOnlyDictionary<string, RuleFile>>(
				() => CachedTopLevel.Value.ToDictionary(file => file.FilePath, StringComparer.Ordinal));

		private static IReadOnlyList<RuleFile> Load(IEnumerable<DataPaths.DataFile> files)
		{
			return files.Select(file => Extract(new ParsedFile(file, Xml.Load(file.FilePath)), Contracts)).ToArray();
		}

		// - public so the detection tests can drive it with hand-built XML and probe contracts
		// - a throwing contract is kept apart: the others still extract their slices
		public static RuleFile Extract(ParsedFile file, IEnumerable<IFileContract> contracts)
		{
			Dictionary<Type, object> slices = new Dictionary<Type, object>();
			Dictionary<Type, Exception> failures = new Dictionary<Type, Exception>();

			foreach (IFileContract contract in contracts.Where(contract => contract.IncludesPacks || !file.File.IsPack))
			{
				try
				{
					slices.Add(contract.SliceType, contract.Extract(file));
				}
				catch (Exception error)
				{
					failures.Add(contract.SliceType, error);
				}
			}

			return new RuleFile(file.File, slices, failures);
		}

		// - file name, not path: the hand-written tables have to stay readable
		// - a path would not throw, the lookup would just find nothing
		internal static string TableKey(string fileName, string collectionName)
		{
			return CollectionKey(fileName, collectionName);
		}

		internal static string CacheKey(string xmlPath, string collectionName)
		{
			return CollectionKey(xmlPath, collectionName);
		}

		private static string CollectionKey(string file, string collectionName)
		{
			return file + "/" + collectionName;
		}

		// - the entry's own <name>, else the nearest ancestor's, else "(unnamed)"
		// - a nameless nested reference is reported under the entry a reader would open
		internal static string ItemLabel(XmlNode item)
		{
			return item["name"]?.InnerText ?? NearestItemName(item);
		}

		// - the closest ancestor with a <name>: a metavariant, not the metatype holding it
		// - the more specific of the two is the one a reader would go looking for
		internal static string NearestItemName(XmlNode node)
		{
			for (XmlNode ancestor = node.ParentNode; ancestor != null; ancestor = ancestor.ParentNode)
			{
				XmlElement name = (ancestor as XmlElement)?["name"];
				if (name != null)
					return name.InnerText;
			}

			return "(unnamed)";
		}
	}
}
