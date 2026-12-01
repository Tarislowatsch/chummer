using System;
using System.Collections.Generic;
using Chummer.Tests.Kernel;

namespace Chummer.Tests.Consumption.Expressions
{
	// - the theories are split by field: their pins need one shared class
	public class ExpressionCheckTests : ContractTests<ExpressionChecks.Contract>
	{
		protected override IReadOnlyDictionary<string, int> PinnedCases { get; } =
			new Dictionary<string, int>(StringComparer.Ordinal)
			{
				{ "PackRuleIds(armorcapacity)", 7 },
				{ "PackRuleIds(avail)", 15 },
				{ "PackRuleIds(capacity)", 6 },
				{ "PackRuleIds(cost)", 13 },
				{ "PackRuleIds(ess)", 1 },
				{ "RuleIds(armorcapacity)", 5 },
				{ "RuleIds(avail)", 12 },
				{ "RuleIds(capacity)", 6 },
				{ "RuleIds(cost)", 11 },
				{ "RuleIds(ess)", 2 },
			};
	}
}
