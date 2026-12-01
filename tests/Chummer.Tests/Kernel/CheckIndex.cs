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
			// - checked for All too: a consumer that never looks up an id must still see duplicates
			_checks = new Lazy<IReadOnlyList<TCheck>>(() =>
			{
				TCheck[] checks = gather().ToArray();
				CaseIds.EnsureUnique(checks.Select(idOf), "These checks share a case id");
				return checks;
			});
			_byId = new Lazy<IReadOnlyDictionary<string, TCheck>>(
				() => _checks.Value.ToDictionary(idOf, StringComparer.Ordinal));
		}

		public IReadOnlyList<TCheck> All => _checks.Value;

		// - the cause depends on the contract: a typo, a stale id or an unscanned file
		public TCheck For(string id)
		{
			TCheck check;
			if (_byId.Value.TryGetValue(id, out check))
				return check;

			throw new InvalidOperationException("No check '" + id + "': no rule declares this id, "
				+ "or the file it reads was not scanned.");
		}
	}
}
