using System;
using System.Collections.Generic;
using System.Linq;

namespace Chummer.Tests.Kernel
{
	// - a theory case id must be unique: xUnit drops a duplicated case without a word
	public static class CaseIds
	{
		// - checked on the declarations: a later ToDictionary on net48 would not even name the key
		public static void EnsureUnique(IEnumerable<string> ids, string headline)
		{
			string[] duplicated = ids
				.GroupBy(id => id, StringComparer.Ordinal)
				.Where(group => group.Count() > 1)
				.Select(group => "'" + group.Key + "' declared " + group.Count() + " times")
				.OrderBy(entry => entry, StringComparer.Ordinal)
				.ToArray();

			if (duplicated.Length > 0)
				throw new InvalidOperationException(headline + ":\n  " + string.Join("\n  ", duplicated));
		}
	}
}
