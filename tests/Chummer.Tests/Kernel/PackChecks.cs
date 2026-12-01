using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml;

namespace Chummer.Tests.Kernel
{
	// - the per-pack half of a contract: each pack reparsed per call, outside the corpus
	// - a pack check needs its own pack's definitions next to the top-level ones
	public sealed class PackChecks<TCheck>
	{
		private readonly Func<PackFiles.PackFile, XmlDocument, IEnumerable<TCheck>> _checksIn;
		private readonly Func<TCheck, string> _idOf;

		// - checksIn returns only checks that reach an entry: the rest would be always-green cases
		public PackChecks(Func<PackFiles.PackFile, XmlDocument, IEnumerable<TCheck>> checksIn,
			Func<TCheck, string> idOf)
		{
			_checksIn = checksIn;
			_idOf = idOf;
		}

		public IEnumerable<TCheck> In(string packPath)
		{
			return _checksIn(PackFiles.For(packPath), Xml.Load(packPath));
		}

		public IEnumerable<TCheck> All => PackFiles.Paired().SelectMany(file => In(file.FilePath));

		// - theory cases as (pack path, id)
		public IEnumerable<object[]> Cases(Func<TCheck, bool> where = null)
		{
			return PackFiles.Paired()
				.SelectMany(file => In(file.FilePath)
					.Where(check => where == null || where(check))
					.Select(check => new object[] { file.FilePath, _idOf(check) }));
		}

		public TCheck For(string packPath, string id)
		{
			return In(packPath).Single(check => string.Equals(_idOf(check), id, StringComparison.Ordinal));
		}
	}
}
