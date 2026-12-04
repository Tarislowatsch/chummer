using System.Windows.Forms;
using System.Xml;

namespace Chummer.GoldenMaster.Tests
{
	internal static class ProbeObjects
	{
		internal static Weapon NewWeapon(Character character, XmlNode node, bool createChildren = false)
		{
			Weapon weapon = new Weapon(character);
			weapon.Create(node, character, new TreeNode(), null, null, null, createChildren);
			return weapon;
		}

		internal static Skill NewSkill(Character character, string name, string attribute, bool exotic, int rating, string spec)
		{
			return new Skill(character)
			{
				Name = name,
				Attribute = attribute,
				ExoticSkill = exotic,
				Rating = rating,
				Specialization = spec,
			};
		}
	}
}
