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
				{ nameof(ExpressionChecks.PackRuleIds) + "(armorcapacity)", 7 },
				{ nameof(ExpressionChecks.PackRuleIds) + "(avail)", 15 },
				{ nameof(ExpressionChecks.PackRuleIds) + "(capacity)", 6 },
				{ nameof(ExpressionChecks.PackRuleIds) + "(cost)", 13 },
				{ nameof(ExpressionChecks.PackRuleIds) + "(ess)", 1 },
				{ nameof(ExpressionChecks.RuleIds) + "(armorcapacity)", 5 },
				{ nameof(ExpressionChecks.RuleIds) + "(avail)", 12 },
				{ nameof(ExpressionChecks.RuleIds) + "(capacity)", 6 },
				{ nameof(ExpressionChecks.RuleIds) + "(cost)", 11 },
				{ nameof(ExpressionChecks.RuleIds) + "(ess)", 2 },
			};
	}
}
