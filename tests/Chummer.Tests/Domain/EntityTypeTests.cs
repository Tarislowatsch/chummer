using System;
using System.Collections.Generic;
using System.Linq;
using Chummer.Tests.Kernel;
using Xunit;

namespace Chummer.Tests.Domain
{
	public class EntityTypeTests
	{
		// - the only guard that looks at the production code rather than at the registry or the data
		// - blind spot: a new unguarded read inside a Create it already knows about
		[Fact]
		public void EveryCreateMethodHasAnEntityTypeAndEveryTypeACreate()
		{
			FailureReport.AssertNoneInFull("The registry in " + nameof(EntityTypes) + " and the Create(XmlNode ...) "
				+ "methods in the sources disagree",
				EntityTypes.RegistryMismatches(EntityTypes.CreateSites(), EntityTypes.All).ToArray());
		}

		// - the guard above sees classes only: a type on a wrong but existing class stays green there
		// - exact: a new or changed pairing means re-reading the borrowed Create
		private static readonly IReadOnlyDictionary<string, string> PinnedBorrowedCreates =
			new Dictionary<string, string>(StringComparer.Ordinal)
			{
				{ "Bioware", "Cyberware" },
				{ "Echo", "Metamagic" },
			};

		[Fact]
		public void OnlyThePinnedTypesBorrowAnotherClassesCreate()
		{
			PinReport.AssertEqual("Types built by another class's Create", PinnedBorrowedCreates,
				EntityTypes.All.Where(type => type.Name != type.ClassName)
					.ToDictionary(type => type.Name, type => type.ClassName, StringComparer.Ordinal));
		}

		[Fact]
		public void EveryEntityTypeNameIsUnique()
		{
			EntityTypes.EnsureNamesAreUnique(EntityTypes.All);
		}
	}
}
