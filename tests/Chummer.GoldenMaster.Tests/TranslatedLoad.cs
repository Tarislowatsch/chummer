using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml;
using Microsoft.Win32;

namespace Chummer.GoldenMaster.Tests
{
	// - one AppDomain per language: LanguageManager loads a language once per domain
	// - XmlManager caches the merged documents in a static list as well
	public sealed class TranslatedLoad : LanguageWorker
	{
		// What the translation pass of XmlManager.Load adds to an item.
		private static readonly string[] AddedElements = { "translate", "altpage", "altcode", "altadvantage", "altdisadvantage" };

		private const string ChummerKey = @"Software\Chummer";

		// - the language goes in the registry, where the app reads it
		// - GlobalOptions' static constructor reads it, then loads and caches books, cyberware and bioware
		// - the registry sandbox is per process: the key must be gone before the next test
		internal static string[] Project(string language, IEnumerable<string> fileNames)
		{
			string[] files = fileNames.ToArray();
			return InLanguage<TranslatedLoad>(language, worker => worker.ProjectInThisDomain(files));
		}

		// - runs a fresh worker in a domain that starts under the given language
		// - the delegate runs here, against the worker's proxy
		internal static string[] InLanguage<TWorker>(string language, Func<TWorker, string[]> run)
			where TWorker : LanguageWorker
		{
			// The cleanup deletes HKCU\Software: outside the empty sandbox that is the user's real one.
			using (RegistryKey software = Registry.CurrentUser.OpenSubKey("Software"))
				if (software != null)
					throw new InvalidOperationException(@"HKCU\Software exists: the registry sandbox is not active.");

			AppHost.CreateVolatileCurrentUserKey(ChummerKey);
			try
			{
				using (RegistryKey key = Registry.CurrentUser.OpenSubKey(ChummerKey, true))
					key.SetValue("language", language);
				return RunInNewDomain(language, run);
			}
			finally
			{
				Registry.CurrentUser.DeleteSubKeyTree("Software", false);
			}
		}

		// A failing Unload must not skip the registry cleanup in the caller.
		private static string[] RunInNewDomain<TWorker>(string language, Func<TWorker, string[]> run)
			where TWorker : LanguageWorker
		{
			AppDomain domain = AppDomain.CreateDomain("TranslatedLoad " + language, null, AppDomain.CurrentDomain.SetupInformation);
			try
			{
				TWorker worker = (TWorker)domain.CreateInstanceAndUnwrap(typeof(TWorker).Assembly.FullName, typeof(TWorker).FullName);
				worker.Enter(language);
				return run(worker);
			}
			finally
			{
				AppDomain.Unload(domain);
			}
		}

		public string[] ProjectInThisDomain(string[] fileNames)
		{
			return fileNames.SelectMany(fileName => Lines(fileName, XmlManager.Instance.Load(fileName))).ToArray();
		}

		private static IEnumerable<string> Lines(string fileName, XmlDocument document)
		{
			foreach (XmlElement element in document.SelectNodes("//*").OfType<XmlElement>())
			{
				if (element.HasAttribute("translate"))
					yield return fileName + " " + PathOf(element) + " @translate = " + Escaped(element.GetAttribute("translate"));
				foreach (XmlElement added in element.ChildNodes.OfType<XmlElement>().Where(child => AddedElements.Contains(child.Name)))
					yield return fileName + " " + PathOf(added.ParentNode) + " " + added.Name + " = " + Escaped(added.InnerText);
			}
		}

		// Keyed by <name>, or by the text of a leaf such as a category or spec.
		private static string PathOf(XmlNode node)
		{
			List<string> steps = new List<string>();
			for (XmlNode step = node; step != null && step.ParentNode is XmlElement; step = step.ParentNode)
			{
				string key = step["name"] != null ? step["name"].InnerText
					: step.ChildNodes.OfType<XmlElement>().Any() ? null : step.InnerText;
				steps.Insert(0, key == null ? step.Name : step.Name + "[" + Escaped(key) + "]");
			}

			return "/" + string.Join("/", steps);
		}

		// One line per added value: a translation with a line break must not split it.
		private static string Escaped(string value)
		{
			return value.Replace("\\", "\\\\").Replace("\r", "\\r").Replace("\n", "\\n").Replace("\t", "\\t");
		}
	}
}
