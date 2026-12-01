using System;
using System.Collections.Generic;
using System.Linq;

namespace Chummer.Tests.Kernel
{
	// - a contract's top-level checks, gathered once from the corpus and looked up by case id
	public sealed class CheckIndex<TCheck>
	{
		private readonly Lazy<IReadOnlyList<TCheck>> _checks;
		private readonly Lazy<IReadOnlyDictionary<string, TCheck>> _byId;

		public CheckIndex(Func<IEnumerable<TCheck>> gather, Func<TCheck, string> idOf)
		{
			_checks = new Lazy<IReadOnlyList<TCheck>>(() => gather().ToArray());
			_byId = new Lazy<IReadOnlyDictionary<string, TCheck>>(() =>
			{
				CaseIds.EnsureUnique(_checks.Value.Select(idOf), "These checks share a case id");
				return _checks.Value.ToDictionary(idOf, StringComparer.Ordinal);
			});
		}

		public IReadOnlyList<TCheck> All => _checks.Value;

		// - throws naming the id: a declared rule whose file was never scanned has no check
		public TCheck For(string id)
		{
			TCheck check;
			if (_byId.Value.TryGetValue(id, out check))
				return check;

			throw new InvalidOperationException("No check '" + id + "': its file was not scanned.");
		}
	}
}
