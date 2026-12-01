using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.ExceptionServices;
using System.Xml;

namespace Chummer.Tests.Kernel
{
	public static class RuleCorpus
	{
		// - everything the registered contracts extracted from one file
		public sealed class RuleFile
		{
			private readonly IReadOnlyDictionary<Type, object> _slices;
			private readonly IReadOnlyDictionary<Type, ExceptionDispatchInfo> _failures;

			public RuleFile(DataPaths.DataFile file, IReadOnlyDictionary<Type, object> slices,
				IReadOnlyDictionary<Type, ExceptionDispatchInfo> failures)
			{
				File = file;
				_slices = slices;
				_failures = failures;
			}

			public DataPaths.DataFile File { get; }

			public string FilePath => File.FilePath;

			public string FileName => Path.GetFileName(File.FilePath);

			// - rethrows what Extract captured, with the original stack
			public TSlice Slice<TSlice>()
			{
				ExceptionDispatchInfo failure;
				if (_failures.TryGetValue(typeof(TSlice), out failure))
					failure.Throw();

				object slice;
				if (_slices.TryGetValue(typeof(TSlice), out slice))
					return (TSlice)slice;

				throw new InvalidOperationException("No registered contract extracts " + typeof(TSlice).Name
					+ " from " + File.Label + (File.IsPack ? " (a pack file)." : "."));
			}

			// - null when the slice was extracted or never attempted
			public Exception FailureOf(Type sliceType)
			{
				ExceptionDispatchInfo failure;
				return _failures.TryGetValue(sliceType, out failure) ? failure.SourceException : null;
			}
		}

		// - the top-level files, as Load reads them before any pack
		public static IReadOnlyList<RuleFile> Files => CachedFiles.Value.TopLevel;

		// - top-level files first, then every pack paired with one, see DataPaths.DataFilesWithPacks
		public static IReadOnlyList<RuleFile> FilesWithPacks => CachedFiles.Value.All;

		public static RuleFile FileAt(string xmlPath)
		{
			return CachedFiles.Value.ByPath[xmlPath];
		}

		public static IReadOnlyList<IFileContract> Contracts => CachedContracts.Value;

		private static readonly Lazy<IReadOnlyList<IFileContract>> CachedContracts =
			new Lazy<IReadOnlyList<IFileContract>>(() => ContractsAmong(typeof(RuleCorpus).Assembly.GetTypes()));

		// - public and non-abstract: a detection test's private probe stays out
		public static IReadOnlyList<IFileContract> ContractsAmong(IEnumerable<Type> types)
		{
			IFileContract[] contracts = types
				.Where(type => type.IsClass && !type.IsAbstract && type.IsVisible
					&& typeof(IFileContract).IsAssignableFrom(type))
				.OrderBy(type => type.FullName, StringComparer.Ordinal)
				.Select(type => (IFileContract)Activator.CreateInstance(type))
				.ToArray();

			EnsureOneContractPerSlice(contracts);
			return contracts;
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
		private static readonly Lazy<(IReadOnlyList<RuleFile> TopLevel, IReadOnlyList<RuleFile> All,
			IReadOnlyDictionary<string, RuleFile> ByPath)> CachedFiles =
			new Lazy<(IReadOnlyList<RuleFile>, IReadOnlyList<RuleFile>, IReadOnlyDictionary<string, RuleFile>)>(() =>
			{
				RuleFile[] all = DataPaths.DataFilesWithPacks
					.Select(file => Extract(new ParsedFile(file, Xml.Load(file.FilePath)), Contracts))
					.ToArray();

				return (all.Where(file => !file.File.IsPack).ToArray(), all,
					all.ToDictionary(file => file.FilePath, StringComparer.Ordinal));
			});

		// - public so the detection tests can drive it with hand-built XML and probe contracts
		// - a throwing contract is kept apart: the others still extract their slices
		public static RuleFile Extract(ParsedFile file, IEnumerable<IFileContract> contracts)
		{
			Dictionary<Type, object> slices = new Dictionary<Type, object>();
			Dictionary<Type, ExceptionDispatchInfo> failures = new Dictionary<Type, ExceptionDispatchInfo>();

			foreach (IFileContract contract in contracts.Where(contract => contract.IncludesPacks || !file.File.IsPack))
			{
				try
				{
					slices.Add(contract.SliceType, contract.Extract(file));
				}
				catch (Exception error)
				{
					failures.Add(contract.SliceType, ExceptionDispatchInfo.Capture(error));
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
