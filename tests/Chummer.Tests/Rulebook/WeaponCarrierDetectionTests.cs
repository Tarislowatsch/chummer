using System.Collections.Generic;
using System.Linq;
using Chummer.Tests.Kernel;
using Declarations = System.Collections.Generic.IReadOnlyDictionary<string,
	System.Collections.Generic.IReadOnlyCollection<string>>;
using Xunit;

namespace Chummer.Tests.Rulebook
{
	// - hand-built input: the shipped data shows none of these cases
	public class WeaponCarrierDetectionTests
	{
		[Theory]
		[InlineData(null, null, true)]
		[InlineData(null, "a", true)]
		[InlineData("a", null, false)]
		[InlineData("a", "a", true)]
		[InlineData("a", "b", false)]
		public void APacksCarrierReachesOnlyItsOwnPack(string carrierScope, string weaponScope, bool reached)
		{
			WeaponCarriers.Weapon weapon = CarrierOnly(weaponScope, "Grenade", "gear addweapon");

			Assert.Equal(!reached, Unreachable(new[] { weapon }, new WeaponCarriers.Carry(carrierScope, "gear addweapon",
				"Grenade", null)).Any());
		}

		// - Gear.Create looks the name up under category = 'Gear' only
		[Fact]
		public void ACarrierWhoseFilterRejectsTheWeaponDoesNotReachIt()
		{
			WeaponCarriers.Weapon weapon = CarrierOnly(null, "Spur", "quality addweapon");

			Assert.Single(Unreachable(new[] { weapon }, new WeaponCarriers.Carry(null, "gear addweapon", "Spur", null)));
		}

		[Fact]
		public void TheRealRulesFilterByCategory()
		{
			WeaponCarriers.Weapon weapon = WeaponCarriers.WeaponsIn(null, Xml.Parse(
				"<chummer><weapons><weapon><name>Spur</name><category>Quality</category></weapon></weapons></chummer>"))
				.Single();

			Assert.Contains("quality addweapon", weapon.AdmittedBy);
			Assert.DoesNotContain("gear addweapon", weapon.AdmittedBy);
		}

		[Fact]
		public void AnUnderbarrelOfAnUnreachableWeaponIsUnreachable()
		{
			WeaponCarriers.Weapon[] weapons =
			{
				CarrierOnly(null, "Parent", "gear addweapon", "weapon underbarrel"),
				CarrierOnly(null, "Child", "weapon underbarrel"),
			};
			WeaponCarriers.Carry underbarrel = new WeaponCarriers.Carry(null, "weapon underbarrel", "Child", "Parent");

			Assert.Equal(new[] { "Parent", "Child" }, Unreachable(weapons, underbarrel).Select(weapon => weapon.Name));
			Assert.Empty(Unreachable(weapons, underbarrel, new WeaponCarriers.Carry(null, "gear addweapon", "Parent", null)));
		}

		// - the child comes first: one pass over the list cannot reach it
		[Fact]
		public void AChildListedBeforeItsParentIsReachedOnALaterPass()
		{
			WeaponCarriers.Weapon[] weapons =
			{
				CarrierOnly(null, "Child", "weapon underbarrel"),
				CarrierOnly(null, "Parent", "gear addweapon"),
			};

			Assert.Empty(Unreachable(weapons,
				new WeaponCarriers.Carry(null, "weapon underbarrel", "Child", "Parent"),
				new WeaponCarriers.Carry(null, "gear addweapon", "Parent", null)));
		}

		[Fact]
		public void AnOverrideTakesItsItemsBaseCarrierAwayFromThatPack()
		{
			WeaponCarriers.Weapon weapon = CarrierOnly("a", "Grenade", "gear addweapon");
			WeaponCarriers.Carry carry = new WeaponCarriers.Carry(null, "gear addweapon", "Grenade", null, "gear.xml/gears/Kit");

			Assert.Empty(WeaponCarriers.Unreachable(new[] { weapon }, new[] { carry }));
			Assert.Single(WeaponCarriers.Unreachable(new[] { weapon }, new[] { carry },
				new[] { WeaponCarriers.KeyOf("a", "gear.xml/gears/Kit") }));
			Assert.Empty(WeaponCarriers.Unreachable(new[] { weapon }, new[] { carry },
				new[] { WeaponCarriers.KeyOf("b", "gear.xml/gears/Kit") }));
		}

		[Fact]
		public void AWeaponWithoutCategoryNeedsACarrier()
		{
			Assert.True(WeaponCarriers.WeaponsIn("a", Xml.Parse(
				"<chummer><weapons><weapon><name>Rewritten</name></weapon></weapons></chummer>")).Single().CarrierOnly);
		}

		// - "Bottle" sits in Blades and Clubs in the real weapons.xml
		[Fact]
		public void ACarrierFindsOnlyTheFirstEntryOfAName()
		{
			WeaponCarriers.Weapon[] weapons = WeaponCarriers.WeaponsIn(null, Xml.Parse("<chummer><weapons>"
				+ "<weapon><name>Bottle</name><category>Blades</category></weapon>"
				+ "<weapon><name>Bottle</name><category>Underbarrel Weapons</category></weapon></weapons></chummer>"))
				.ToArray();

			WeaponCarriers.Weapon unreached = WeaponCarriers.Unreachable(weapons,
				new[] { new WeaponCarriers.Carry(null, "vehicle weapons", "Bottle", null) }).Single();

			Assert.Same(weapons[1], unreached);
		}

		// - Reference.ItemName would name the vehicle or the kit's weapon instead
		[Fact]
		public void AKitCarrierIsSourcedToTheKit()
		{
			System.Xml.XmlDocument packs = Xml.Parse("<chummer><packs><pack><name>Kit</name>"
				+ "<vehicles><vehicle><name>Car</name><weapons><weapon><name>Gun</name></weapon></weapons></vehicle></vehicles>"
				+ "<weapons><weapon><name>Rifle</name><underbarrel>Launcher</underbarrel></weapon></weapons>"
				+ "</pack></packs></chummer>");

			WeaponCarriers.Carry[] carries = WeaponCarriers.CarriesIn(null, "packs.xml", packs).ToArray();

			Assert.Equal(new[] { "Gun", "Launcher", "Rifle" }, carries.Select(carry => carry.Name).OrderBy(name => name));
			Assert.All(carries, carry => Assert.Equal("packs.xml/packs/Kit", carry.Source));
		}

		[Theory]
		[InlineData("custom", "Fresh")]
		[InlineData("override", "Taken")]
		public void LoadedPartKeepsOnlyWhatLoadMerges(string prefix, string kept)
		{
			PackFiles.PackFile file = new PackFiles.PackFile(@"C:\pack\" + prefix + "_test_weapons.xml", prefix,
				new[] { "weapons.xml" });
			System.Xml.XmlDocument pack = WeaponCarriers.LoadedPart(file, Xml.Parse("<chummer><weapons>"
				+ "<weapon><name>Taken</name><underbarrel>Child</underbarrel></weapon>"
				+ "<weapon><name>Fresh</name><underbarrel>Child</underbarrel></weapon></weapons></chummer>"),
				Xml.Parse("<chummer><weapons><weapon><name>Taken</name></weapon></weapons></chummer>"));

			Assert.Equal(new[] { kept },
				pack.SelectNodes("/chummer/weapons/weapon/name").Cast<System.Xml.XmlNode>().Select(name => name.InnerText));
		}

		// - the DocWagon CRT Air Unit sat in a misspelt vehicle category, yet "carried" its weapons
		[Fact]
		public void AnUnlistedCarrierDoesNotReachItsWeapon()
		{
			WeaponCarriers.Weapon weapon = CarrierOnly(null, "Gun", "vehicle weapons");

			Assert.Single(Unreachable(new[] { weapon },
				new WeaponCarriers.Carry(null, "vehicle weapons", "Gun", null, carrierListed: false)));
			Assert.Empty(Unreachable(new[] { weapon },
				new WeaponCarriers.Carry(null, "vehicle weapons", "Gun", null)));
		}

		// - a weapon carrier counts through its own reachability: carrier-only categories are unlisted
		[Fact]
		public void AnUnderbarrelIgnoresTheListingOfItsWeapon()
		{
			WeaponCarriers.Weapon[] weapons =
			{
				CarrierOnly(null, "Parent", "gear addweapon"),
				CarrierOnly(null, "Child", "weapon underbarrel"),
			};

			Assert.Empty(Unreachable(weapons,
				new WeaponCarriers.Carry(null, "weapon underbarrel", "Child", "Parent", carrierListed: false),
				new WeaponCarriers.Carry(null, "gear addweapon", "Parent", null)));
		}

		[Theory]
		[InlineData("<vehicle><name>Van</name><category>Cars</category></vehicle>", true)]
		[InlineData("<vehicle><name>Van</name><category>Rotocraft</category></vehicle>", false)]
		[InlineData("<vehicle><name>Van</name></vehicle>", false)]
		public void ACarrierIsListedOnlyUnderADeclaredCategory(string vehicle, bool listed)
		{
			System.Xml.XmlNode item = Xml.Parse("<chummer><vehicles>" + vehicle + "</vehicles></chummer>")
				.SelectSingleNode("/chummer/vehicles/vehicle");

			Assert.Equal(listed, WeaponCarriers.IsListed(item, Declared("vehicles", "Cars")));
		}

		[Fact]
		public void CarriesInMarksTheCarriersThePredicateRejects()
		{
			const string weapons = "<weapons><weapon><name>Gun</name></weapon></weapons>";
			System.Xml.XmlDocument vehicles = Xml.Parse("<chummer><vehicles>"
				+ "<vehicle><name>Van</name><category>Cars</category>" + weapons + "</vehicle>"
				+ "<vehicle><name>Heli</name><category>Rotocraft</category>" + weapons + "</vehicle>"
				+ "</vehicles></chummer>");
			Declarations declared = Declared("vehicles", "Cars");

			Assert.Equal(new[] { true, false }, WeaponCarriers.CarriesIn(null, "vehicles.xml", vehicles,
				item => WeaponCarriers.IsListed(item, declared)).Select(carry => carry.CarrierListed));
		}

		[Fact]
		public void ACollectionWithoutCategoryContractIsListed()
		{
			System.Xml.XmlNode item = Xml
				.Parse("<chummer><packs><pack><name>Kit</name></pack></packs></chummer>")
				.SelectSingleNode("/chummer/packs/pack");

			Assert.True(WeaponCarriers.IsListed(item, Declared("vehicles", "Cars")));
		}

		private static Declarations Declared(string collection, params string[] categories)
		{
			return new Dictionary<string, IReadOnlyCollection<string>>
			{
				{ collection, new HashSet<string>(categories) },
			};
		}

		private static WeaponCarriers.Weapon CarrierOnly(string scope, string name, params string[] admittedBy)
		{
			return new WeaponCarriers.Weapon(scope, name, true, admittedBy);
		}

		private static WeaponCarriers.Weapon[] Unreachable(WeaponCarriers.Weapon[] weapons,
			params WeaponCarriers.Carry[] carries)
		{
			return WeaponCarriers.Unreachable(weapons, carries).ToArray();
		}
	}
}
