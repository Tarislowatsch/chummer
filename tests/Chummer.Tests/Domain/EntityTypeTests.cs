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

		[Fact]
		public void EveryEntityTypeNameIsUnique()
		{
			EntityTypes.EnsureNamesAreUnique(EntityTypes.All);
		}
	}
}
