using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Xunit;

namespace Chummer.Tests.Kernel
{
	// - a [Theory] over an empty MemberData source reports green on zero cases
	public static class CasePins
	{
		// - every MemberData source on the owner's members, keyed like SourceKey
		public static IReadOnlyDictionary<string, int> Of(Type owner)
		{
			return CountsAmong(TestMethods(RunnableTypes), owner);
		}

		// - visible types only: xUnit runs no test of a private class
		public static IEnumerable<Type> RunnableTypes => typeof(CasePins).Assembly.GetTypes().Where(type => type.IsVisible);

		// - public so the detection tests can drive it with probe methods
		// - one count per key: theories sharing a source with the same arguments share its data
		public static IReadOnlyDictionary<string, int> CountsAmong(IEnumerable<MethodInfo> methods, Type owner)
		{
			return methods
				.SelectMany(method => method.GetCustomAttributes<MemberDataAttribute>()
					.Select(data => (Method: method, Data: data)))
				.Where(source => (source.Data.MemberType ?? source.Method.ReflectedType) == owner)
				.GroupBy(source => SourceKey(source.Data), StringComparer.Ordinal)
				.ToDictionary(group => group.Key,
					group => group.First().Data.GetData(group.First().Method).Count(), StringComparer.Ordinal);
		}

		public static string SourceKey(MemberDataAttribute data)
		{
			object[] arguments = data.Parameters ?? new object[0];
			return arguments.Length == 0 ? data.MemberName : data.MemberName + "(" + string.Join(", ", arguments) + ")";
		}

		public static IEnumerable<MethodInfo> TestMethods(IEnumerable<Type> types)
		{
			return types
				.Where(type => type.IsClass)
				.SelectMany(type => type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static
					| BindingFlags.DeclaredOnly))
				.Where(method => method.IsDefined(typeof(TheoryAttribute), true));
		}

		// - the contract each concrete ContractTests subclass pins, with how many classes do
		public static IReadOnlyDictionary<string, int> TestClassesPerContract(IEnumerable<Type> types)
		{
			return types
				.Where(type => type.IsClass && !type.IsAbstract)
				.Select(PinnedContract)
				.Where(contract => contract != null)
				.GroupBy(contract => contract.FullName, StringComparer.Ordinal)
				.ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal);
		}

		private static Type PinnedContract(Type type)
		{
			for (Type current = type.BaseType; current != null; current = current.BaseType)
			{
				if (current.IsGenericType && current.GetGenericTypeDefinition() == typeof(ContractTests<>))
					return current.GetGenericArguments()[0];
			}

			return null;
		}
	}

	// - one subclass per registered contract, guarded in RuleCorpusTests
	public abstract class ContractTests<TContract> where TContract : IFileContract
	{
		// - one entry per MemberData source on the contract's module, keyed by CasePins.SourceKey
		protected abstract IReadOnlyDictionary<string, int> PinnedCases { get; }

		// - fails on an unpinned source and on a stale pin
		[Fact]
		public void CasesArePinned()
		{
			Type module = typeof(TContract).DeclaringType
				?? throw new InvalidOperationException(typeof(TContract).FullName + " is not nested in its module.");

			PinReport.AssertEqual("Theory cases of " + module.Name, PinnedCases, CasePins.Of(module));
		}
	}
}
