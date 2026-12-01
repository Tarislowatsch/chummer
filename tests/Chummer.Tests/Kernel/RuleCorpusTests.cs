using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Chummer.Tests.Kernel
{
	public class RuleCorpusTests
	{
		// - exact: a contract that stops deriving from FileContract drops out of the parse unseen
		// - the value says whether its scope includes the packs
		private static readonly IReadOnlyDictionary<string, bool> PinnedContracts =
			new Dictionary<string, bool>(StringComparer.Ordinal)
			{
				{ "Chummer.Tests.Consumption.Bonus.BonusValues+Contract", true },
				{ "Chummer.Tests.Consumption.Bonus.BonusVocabulary+Contract", false },
				{ "Chummer.Tests.Consumption.Expressions.ExpressionChecks+Contract", false },
				{ "Chummer.Tests.Consumption.Fields.FieldReaders+Contract", true },
				{ "Chummer.Tests.Consumption.Fields.NumericFields+Contract", false },
				{ "Chummer.Tests.Consumption.Fields.RequiredFields+Contract", false },
				{ "Chummer.Tests.Rulebook.BookReferences+Contract", false },
				{ "Chummer.Tests.Rulebook.CategoryDeclarations+Contract", false },
				{ "Chummer.Tests.Rulebook.CrossFileReferences+Contract", false },
				{ "Chummer.Tests.Rulebook.NameUniqueness+Contract", false },
			};

		[Fact]
		public void TheRegisteredContractsAreThePinnedOnes()
		{
			PinReport.AssertEqual("Registered contracts", PinnedContracts,
				RuleCorpus.Contracts.ToDictionary(contract => contract.GetType().FullName,
					contract => contract.IncludesPacks, StringComparer.Ordinal));
		}

		// - a contract without its ContractTests subclass has no case pins at all
		[Fact]
		public void EveryContractHasOneCasePinClass()
		{
			PinReport.AssertEqual("Case-pin classes per contract",
				RuleCorpus.Contracts.ToDictionary(contract => contract.GetType().FullName, contract => 1,
					StringComparer.Ordinal),
				CasePins.TestClassesPerContract(CasePins.RunnableTypes));
		}

		// - names the failing contract and file in one place
		[Fact]
		public void EveryContractExtractsFromEveryFileInItsScope()
		{
			string[] failed = RuleCorpus.FilesWithPacks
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
