using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Xunit;

namespace Chummer.Tests.Kernel
{
	// - the real pins only show today's sources are counted, never what a miscount looks like
	public class CasePinDetectionTests
	{
		[Fact]
		public void ASourceCountsItsRows()
		{
			Assert.Equal(new Dictionary<string, int> { { "Three", 3 } },
				CasePins.CountsAmong(Methods(nameof(Probes.UsesThree)), typeof(Probes)));
		}

		// - a total per member would hide one field losing what another gains
		[Fact]
		public void EachArgumentListIsItsOwnSource()
		{
			Assert.Equal(new Dictionary<string, int> { { "Rows(2)", 2 }, { "Rows(4)", 4 } },
				CasePins.CountsAmong(Methods(nameof(Probes.UsesRows)), typeof(Probes)));
		}

		[Fact]
		public void TwoTheoriesSharingASourceCountItOnce()
		{
			Assert.Equal(new Dictionary<string, int> { { "Three", 3 } },
				CasePins.CountsAmong(Methods(nameof(Probes.UsesThree), nameof(Probes.AlsoUsesThree)), typeof(Probes)));
		}

		// - without a MemberType xUnit looks the source up on the test class itself
		[Fact]
		public void ASourceBelongsToTheTypeXunitReadsItFrom()
		{
			MethodInfo[] methods = Methods(nameof(Probes.UsesThree), nameof(Probes.UsesOtherOwner));

			Assert.Equal(new[] { "Three" }, CasePins.CountsAmong(methods, typeof(Probes)).Keys);
			Assert.Equal(new[] { "One" }, CasePins.CountsAmong(methods, typeof(OtherOwner)).Keys);
		}

		[Fact]
		public void OnlyTheoriesAreTestMethods()
		{
			Assert.Equal(new[] { "AlsoUsesThree", "UsesOtherOwner", "UsesRows", "UsesThree" },
				CasePins.TestMethods(new[] { typeof(Probes) }).Select(method => method.Name).OrderBy(name => name, StringComparer.Ordinal));
		}

		// - the pin-class probes below are private for exactly this reason
		[Fact]
		public void APrivateClassIsNotRunnable()
		{
			Assert.Contains(typeof(CasePinDetectionTests), CasePins.RunnableTypes);
			Assert.DoesNotContain(typeof(OtherOwner), CasePins.RunnableTypes);
			Assert.DoesNotContain(typeof(ProbeCasePins), CasePins.RunnableTypes);
		}

		// - a subclass of a pin class inherits CasesArePinned: it pins the contract a second time
		[Fact]
		public void EveryConcreteSubclassCountsAsACasePinClass()
		{
			Assert.Equal(new Dictionary<string, int> { { typeof(ProbeContract).FullName, 2 } },
				CasePins.TestClassesPerContract(new[]
				{
					typeof(ProbeCasePins), typeof(MoreProbeCasePins), typeof(AbstractProbeCasePins), typeof(Probes),
				}));
		}

		private static MethodInfo[] Methods(params string[] names)
		{
			return names.Select(name => typeof(Probes).GetMethod(name)).ToArray();
		}

		// - abstract: xUnit discovers no test in it
		// - not private: xUnit1000 rejects a private class with theories
		public abstract class Probes
		{
			public static IEnumerable<object[]> Three()
			{
				return Enumerable.Range(1, 3).Select(row => new object[] { row });
			}

			public static IEnumerable<object[]> Rows(int count)
			{
				return Enumerable.Range(1, count).Select(row => new object[] { row });
			}

			[Theory]
			[MemberData(nameof(Three))]
			public void UsesThree(int row)
			{
				Assert.True(row > 0);
			}

			[Theory]
			[MemberData(nameof(Three))]
			public void AlsoUsesThree(int row)
			{
				Assert.True(row > 0);
			}

			[Theory]
			[MemberData(nameof(Rows), 2)]
			[MemberData(nameof(Rows), 4)]
			public void UsesRows(int row)
			{
				Assert.True(row > 0);
			}

			[Theory]
			[MemberData(nameof(OtherOwner.One), MemberType = typeof(OtherOwner))]
			public void UsesOtherOwner(int row)
			{
				Assert.True(row > 0);
			}

			public void IsNoTheory()
			{
			}
		}

		private class OtherOwner
		{
			public static IEnumerable<object[]> One()
			{
				yield return new object[] { 1 };
			}
		}

		// - abstract: RuleCorpus registers no such contract
		private abstract class ProbeContract : FileContract<ProbeContract>
		{
		}

		// - the real registration guard would see this pin class if RunnableTypes let it through
		private class ProbeCasePins : ContractTests<ProbeContract>
		{
			protected override IReadOnlyDictionary<string, int> PinnedCases => new Dictionary<string, int>();
		}

		private class MoreProbeCasePins : ProbeCasePins
		{
		}

		private abstract class AbstractProbeCasePins : ContractTests<ProbeContract>
		{
		}
	}
}
