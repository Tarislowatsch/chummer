using System;
using System.Collections.Generic;
using System.Linq;
using Chummer.Tests.Kernel;
using Xunit;

namespace Chummer.Tests.Domain
{
	// - the real sources only show today's registry matches, never that a gap would be reported
	public class EntityTypeDetectionTests
	{
		[Fact]
		public void ACreateWithoutAnEntityTypeIsReported()
		{
			string[] mismatches = EntityTypes.RegistryMismatches(
				new[] { Site("Armor", "a.cs:10"), Site("Drone", "b.cs:20") },
				new[] { TypeOf("Armor") }).ToArray();

			Assert.Equal(new[] { "Drone: Create at b.cs:20 has no entity type" }, mismatches);
		}

		[Fact]
		public void AnEntityTypeWhoseClassHasNoCreateIsReported()
		{
			string[] mismatches = EntityTypes.RegistryMismatches(
				new[] { Site("Armor", "a.cs:10") },
				new[] { TypeOf("Armor"), TypeOf("Armour") }).ToArray();

			Assert.Equal(new[] { "Armour: named by an entity type, but declares no Create(XmlNode ...)" }, mismatches);
		}

		// - two Creates in one class leave it unclear which one a contract was read off
		[Fact]
		public void ASecondCreateInARegisteredClassIsReported()
		{
			string[] mismatches = EntityTypes.RegistryMismatches(
				new[] { Site("Armor", "a.cs:10"), Site("Armor", "a.cs:90") },
				new[] { TypeOf("Armor") }).ToArray();

			Assert.Equal(new[] { "Armor: 2 Create methods at a.cs:10, a.cs:90" }, mismatches);
		}

		// - two types sharing a class is the Bioware/Echo case, not a gap
		[Fact]
		public void TwoTypesSharingOneCreateAreAccepted()
		{
			Assert.Empty(EntityTypes.RegistryMismatches(
				new[] { Site("Cyberware", "a.cs:10") },
				new[] { TypeOf("Cyberware"), new EntityType("Bioware", "Cyberware", "bioware.xml", "/chummer") }));
		}

		[Fact]
		public void TwoTypesSharingANameAreRejected()
		{
			InvalidOperationException error = Assert.Throws<InvalidOperationException>(
				() => EntityTypes.EnsureNamesAreUnique(new[] { TypeOf("Metamagic"), TypeOf("Metamagic") }));

			Assert.Contains("'Metamagic' declared 2 times", error.Message);
		}

		[Fact]
		public void AnUnknownNameThrowsInsteadOfMatchingNothing()
		{
			KeyNotFoundException error = Assert.Throws<KeyNotFoundException>(() => EntityTypes.Named("Cyberwear"));

			Assert.Contains("'Cyberwear'", error.Message);
		}

		// - a line break after the paren must not hide a Create from the scan
		[Fact]
		public void TheScanFindsASignatureBrokenAfterTheParen()
		{
			SourceLines source = SourceLines.Of(new[]
			{
				"public class Drone",
				"{",
				"	public void Create(",
				"		XmlNode objXmlDrone, Character objCharacter)",
				"	{",
				"	}",
				"	public void Create(Drone objOther)",
				"	{",
				"	}",
				"}",
			});

			EntityTypes.CreateMethod method = EntityTypes.CreateMethodsIn(source).Single();

			Assert.Equal(new object[] { "Drone", 2, "objXmlDrone" },
				new object[] { method.ClassName, method.LineIndex, method.Parameter });
		}

		private static KeyValuePair<string, string> Site(string className, string site)
		{
			return new KeyValuePair<string, string>(className, site);
		}

		private static EntityType TypeOf(string name)
		{
			return new EntityType(name, name, name.ToLowerInvariant() + ".xml", "/chummer");
		}
	}
}
