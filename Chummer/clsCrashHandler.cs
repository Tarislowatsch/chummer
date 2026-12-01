using System;
using System.Collections.Generic;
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

		// - the dialog pumps messages: a repeating Paint error would stack dialogs
		// - only the first nested error is logged: a timer error must not vanish
		private static bool reporting;
		private static bool nestedLogged;

		// - first thing in Main: the mode cannot change once a window exists
		// - ThreadException covers the UI thread, UnhandledException the start and other threads
		public static void Install()
		{
			Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
			Application.ThreadException += (sender, args) => AskToContinue(args.Exception);
			AppDomain.CurrentDomain.UnhandledException += (sender, args) => ReportFatal(args.ExceptionObject as Exception);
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

		// - the install folder first: users look for the log next to the program
		// - an install under Program Files is read-only for users
		private static string[] LogFolders()
		{
			return new[]
			{
				Application.StartupPath,
				Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Chummer"),
			};
		}

		// - the first folder that takes the log wins, null when none does
		public static string WriteLog(IEnumerable<string> folders, Exception exception, DateTime time)
		{
			string name = "crash_" + time.ToString("yyyyMMdd-HHmmss-fff", CultureInfo.InvariantCulture) + ".txt";
			string text = Describe(exception, time);
			foreach (string folder in folders)
			{
				try
				{
					Directory.CreateDirectory(folder);
					string path = Path.Combine(folder, name);
					File.WriteAllText(path, text);
					return path;
				}
				catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is SecurityException)
				{
				}
			}
			return null;
		}

		// - the innermost message: a failed start shows only "type initializer threw" outside
		public static string Cause(Exception exception)
		{
			return exception == null ? "No details available." : exception.GetBaseException().Message;
		}

		private static string WriteLog(Exception exception)
		{
			return WriteLog(LogFolders(), exception, DateTime.Now);
		}

		private static string Message(Exception exception, string log)
		{
			return "Chummer ran into an unexpected error."
				+ Environment.NewLine + Environment.NewLine
				+ Cause(exception)
				+ Environment.NewLine + Environment.NewLine
				+ (log == null ? "The error log could not be written." : "Details were written to:" + Environment.NewLine + log)
				+ Environment.NewLine + Environment.NewLine;
		}

		// - no button names in the text: Windows labels them in its own language
		// - Environment.Exit: Application.Exit would run the save prompts on the half-done change
		private static void AskToContinue(Exception exception)
		{
			if (reporting)
			{
				if (!nestedLogged)
					WriteLog(exception);
				nestedLogged = true;
				return;
			}

			reporting = true;
			try
			{
				DialogResult answer = MessageBox.Show(Message(exception, WriteLog(exception))
					+ "Continue working? Unsaved changes may be incomplete, save under a new name to be safe."
					+ Environment.NewLine + "Otherwise Chummer closes at once and unsaved changes are lost.",
					Caption, MessageBoxButtons.YesNo, MessageBoxIcon.Error);
				if (answer == DialogResult.No)
					Environment.Exit(1);
			}
			finally
			{
				reporting = false;
				nestedLogged = false;
			}
		}

		// - Exit even when the report fails: Windows would add its own crash dialog
		private static void ReportFatal(Exception exception)
		{
			try
			{
				MessageBox.Show(Message(exception, WriteLog(exception)) + "Chummer will now close.", Caption, MessageBoxButtons.OK, MessageBoxIcon.Error);
			}
			finally
			{
				Environment.Exit(1);
			}
		}
	}
}
