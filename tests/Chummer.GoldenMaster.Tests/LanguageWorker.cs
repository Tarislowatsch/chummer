using System;

namespace Chummer.GoldenMaster.Tests
{
	// A worker in its own AppDomain, started by TranslatedLoad.InLanguage.
	public abstract class LanguageWorker : MarshalByRefObject
	{
		// The StartupPath field is per domain: redirect it before GlobalOptions reads it.
		public void Enter(string language)
		{
			AppHost.RedirectStartupPath();
			if (GlobalOptions.Instance.Language != language)
				throw new InvalidOperationException("GlobalOptions read " + GlobalOptions.Instance.Language + " instead of " + language + ".");
		}
	}
}
