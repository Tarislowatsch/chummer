using System;
using System.Globalization;
using System.IO;
using System.Security;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace Chummer
{
	// - the last net for what no catch handles: write a log, then tell the user
	// - English only: the language files may be what failed to load
	public static class CrashHandler
	{
		private const string Caption = "Chummer error";

		// - first thing in Main: the mode cannot change once a window exists
		// - ThreadException covers the UI thread, UnhandledException the start and other threads
		public static void Install()
		{
			Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
			Application.ThreadException += (sender, args) => Report(args.Exception, true);
			AppDomain.CurrentDomain.UnhandledException += (sender, args) => Report(args.ExceptionObject as Exception, false);
		}

		public static string Describe(Exception exception, DateTime time)
		{
			StringBuilder text = new StringBuilder();
			text.AppendLine("Time: " + time.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
			text.AppendLine("Version: " + typeof(CrashHandler).Assembly.GetName().Version);
			text.AppendLine("Culture: " + Thread.CurrentThread.CurrentCulture.Name + ", UI " + Thread.CurrentThread.CurrentUICulture.Name);
			text.AppendLine();
			text.Append(exception == null ? "No exception object." : exception.ToString());
			return text.ToString();
		}

		// - null when the log cannot be written, e.g. a read-only install folder
		public static string WriteLog(string directory, Exception exception, DateTime time)
		{
			string path = Path.Combine(directory, "crash_" + time.ToString("yyyyMMdd-HHmmss-fff", CultureInfo.InvariantCulture) + ".txt");
			try
			{
				File.WriteAllText(path, Describe(exception, time));
				return path;
			}
			catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is SecurityException)
			{
				return null;
			}
		}

		// - the innermost message: a failed start shows only "type initializer threw" outside
		public static string Cause(Exception exception)
		{
			return exception == null ? "No details available." : exception.GetBaseException().Message;
		}

		// - Continue keeps the half-done change, like the WinForms dialog did before
		// - Exit after a fatal error: Windows would add its own crash dialog
		private static void Report(Exception exception, bool canContinue)
		{
			string log = WriteLog(Application.StartupPath, exception, DateTime.Now);
			string message = "Chummer ran into an unexpected error."
				+ Environment.NewLine + Environment.NewLine
				+ Cause(exception)
				+ Environment.NewLine + Environment.NewLine
				+ (log == null ? "The error log could not be written." : "Details were written to:" + Environment.NewLine + log);

			if (!canContinue)
			{
				MessageBox.Show(message + Environment.NewLine + Environment.NewLine + "Chummer will now close.",
					Caption, MessageBoxButtons.OK, MessageBoxIcon.Error);
				Environment.Exit(1);
				return;
			}

			DialogResult answer = MessageBox.Show(message + Environment.NewLine + Environment.NewLine
				+ "Continue? Unsaved changes may be incomplete. Save under a new name to be safe."
				+ Environment.NewLine + "Yes continues, No closes Chummer.",
				Caption, MessageBoxButtons.YesNo, MessageBoxIcon.Error);
			if (answer == DialogResult.No)
				Application.Exit();
		}
	}
}
