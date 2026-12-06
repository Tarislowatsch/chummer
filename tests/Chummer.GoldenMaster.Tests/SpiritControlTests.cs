﻿using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	[Collection(AppHost.Collection)]
	public class SpiritControlTests
	{
		private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

		// - "" is a spirit just added in the form
		// - Blood Spirit has no entry in critters.xml, the Greater Form has one
		[Theory]
		[InlineData("")]
		[InlineData("Spirit of Air")]
		[InlineData("Blood Spirit")]
		[InlineData("Spirit of Air, Greater Form")]
		public void RebuildKeepsTheNameAndAddsOnlyAnUnlistedKind(string name)
		{
			string[] listed = Listed("traditions.xml", "Hermetic");
			bool unlisted = name != "" && !listed.Contains(name);
			string[] expected = unlisted ? listed.Concat(new[] { name }).ToArray() : listed;

			string kept;
			Character character = new Character();
			string[] offered = Rebuild(character, SpiritType.Spirit, name, "Hermetic", out kept);

			Assert.Equal(expected, offered);
			Assert.Equal(name, kept);
		}

		// Sprite Link adds its sprite after the stream's list: it must not appear twice.
		[Fact]
		public void SpriteFromSpriteLinkIsOfferedOnce()
		{
			const string sprite = "Probe Sprite";
			Character character = new Character();
			character.RESEnabled = true;
			character.Improvements.Add(new Improvement
			{
				ImproveType = Improvement.ImprovementType.AddSprite,
				ImprovedName = sprite,
			});

			string kept;
			string[] offered = Rebuild(character, SpiritType.Sprite, sprite, "Default", out kept);

			Assert.Equal(Listed("streams.xml", "Default").Concat(new[] { sprite }), offered);
			Assert.Equal(sprite, kept);
		}

		// A language switch would leave translated documents in the shared XmlManager cache.
		[Fact]
		public void TranslatedKindKeepsItsNameAsValue()
		{
			XmlDocument critters = new XmlDocument();
			critters.LoadXml("<chummer><metatypes><metatype><name>Spirit of Air</name>"
				+ "<translate>Luftgeist</translate></metatype></metatypes></chummer>");
			MethodInfo method = typeof(SpiritControl).GetMethod(
				"CritterItem", BindingFlags.NonPublic | BindingFlags.Static);

			object[] arguments = { "Spirit of Air", critters };
			ListItem item = (ListItem)method.Invoke(null, arguments);

			Assert.Equal("Spirit of Air", item.Value);
			Assert.Equal("Luftgeist", item.Name);
		}

		// The control binds its list only on a shown form.
		private static string[] Rebuild(
			Character character, SpiritType type, string name, string tradition, out string kept)
		{
			Spirit spirit = new Spirit(character);
			spirit.EntityType = type;
			spirit.Name = name;
			string[] offered = null;
			FormHost.Result result = new FormHost(Timeout).Run("spirit list " + name, run =>
			{
				using (Form form = new FormHost.QuietForm())
				using (SpiritControl control = new SpiritControl())
				{
					control.SpiritObject = spirit;
					control.ForceChanged += sender => { };
					form.Controls.Add(control);
					FormHost.ShowQuietly(form, run);
					control.RebuildSpiritList(tradition);
					offered = SpiritNames(control).Items.Cast<ListItem>()
						.Select(item => item.Value).ToArray();
				}
				return null;
			});

			Assert.Null(result.Error);
			kept = spirit.Name;
			return offered;
		}

		private static ComboBox SpiritNames(SpiritControl control)
		{
			BindingFlags instance = BindingFlags.NonPublic | BindingFlags.Instance;
			FieldInfo field = typeof(SpiritControl).GetField("cboSpiritName", instance);
			return (ComboBox)field.GetValue(control);
		}

		// Read from the data file: the oracle must not share the control's lookup.
		private static string[] Listed(string file, string tradition)
		{
			XmlDocument data = new XmlDocument();
			data.Load(Path.Combine(AppHost.AppDirectory, "data", file));
			string path = "/chummer/traditions/tradition[name = '" + tradition + "']/spirits/*";
			return data.SelectNodes(path).Cast<XmlNode>().Select(node => node.InnerText).ToArray();
		}
	}
}
