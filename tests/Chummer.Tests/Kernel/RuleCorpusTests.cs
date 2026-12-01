using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Chummer.Tests.Kernel
{
	public class RuleCorpusTests
	{
		// - exact: a contract that stops deriving from FileContract drops out of the parse unseen
		private static readonly string[] PinnedContracts =
		{
			"Chummer.Tests.Consumption.Bonus.BonusVocabulary+Contract",
			"Chummer.Tests.Consumption.Expressions.ExpressionChecks+Contract",
			"Chummer.Tests.Consumption.Fields.NumericFields+Contract",
			"Chummer.Tests.Consumption.Fields.RequiredFields+Contract",
			"Chummer.Tests.Rulebook.BookReferences+Contract",
			"Chummer.Tests.Rulebook.CategoryDeclarations+Contract",
			"Chummer.Tests.Rulebook.CrossFileReferences+Contract",
			"Chummer.Tests.Rulebook.NameUniqueness+Contract",
		};

		[Fact]
		public void TheRegisteredContractsAreThePinnedOnes()
		{
			Assert.Equal(PinnedContracts, RuleCorpus.Contracts.Select(contract => contract.GetType().FullName));
		}

		// - names the failing contract and file in one place
		[Fact]
		public void EveryContractExtractsFromEveryFileInItsScope()
		{
			string[] failed = RuleCorpus.Files
				.SelectMany(file => RuleCorpus.Contracts
					.Select(contract => (Contract: contract, Error: file.FailureOf(contract.SliceType)))
					.Where(entry => entry.Error != null)
					.Select(entry => entry.Contract.GetType().FullName + " on " + file.File.Label + ": "
						+ entry.Error.Message))
				.ToArray();

			FailureReport.AssertNone("These contracts threw while extracting", failed);
		}
	}
}
