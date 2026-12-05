using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Windows.Forms;
using System.Xml;

namespace Chummer.GoldenMaster.Tests
{
	internal static class ProbeObjects
	{
		internal static Gear NewGear(Character character, XmlNode node)
		{
			Gear gear = new Gear(character);
			gear.Create(node, character, new TreeNode(), 0,
				new List<Weapon>(), new List<TreeNode>());
			return gear;
		}

		// - pass an object's Save, e.g. Saved(weapon.Save)
		internal static XmlDocument Saved(Action<XmlTextWriter> save)
		{
			StringBuilder text = new StringBuilder();
			using (XmlTextWriter writer = new XmlTextWriter(new StringWriter(text)))
				save(writer);
			XmlDocument document = new XmlDocument();
			document.LoadXml(text.ToString());
			return document;
		}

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
