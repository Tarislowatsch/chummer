using System;
using System.Collections.Generic;
using System.Drawing;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace Chummer.GoldenMaster.Tests
{
	// Opens a fixture in frmCreate or frmCareer as frmMain.LoadCharacter does, then prints it.
	public sealed class FormHost
	{
		public static readonly FormHost Shared = new FormHost(TimeSpan.FromSeconds(60));

		private readonly TimeSpan timeout;

		// - a timed-out thread keeps running beside every later run
		// - it shares GlobalOptions and the XmlManager caches with them
		private string hungRun;

		internal FormHost(TimeSpan timeout)
		{
			this.timeout = timeout;
		}

		public sealed class Result
		{
			public string Output;
			public Exception Error;

			// The hook leaves this window alone.
			internal Form OwnForm;

			// The test thread reads these while a hung run may still write them.
			private readonly object gate = new object();
			private readonly List<string> titles = new List<string>();
			private readonly List<string> texts = new List<string>();

			public string[] DialogTitles
			{
				get { lock (gate) return titles.ToArray(); }
			}

			public string[] DialogTexts
			{
				get { lock (gate) return texts.ToArray(); }
			}

			internal void AddDialog(string title, string text)
			{
				lock (gate)
				{
					titles.Add(title);
					texts.Add(text);
				}
			}
		}

		public Result Open(string relativePath)
		{
			return Open(relativePath, Fixtures.PrintLoaded);
		}

		// Runs on the form's thread while the form is still open.
		public Result Open(string relativePath, Func<Character, string> whileOpen)
		{
			return Run(relativePath, result => OpenFixture(relativePath, whileOpen, result));
		}

		// - STA: the forms register drag and drop
		// - a thread of its own: a hung dialog must not block the test runner
		internal Result Run(string label, Func<Result, string> body)
		{
			if (hungRun != null)
				throw new InvalidOperationException(label + " was not run: " + hungRun
					+ " timed out earlier, and its thread may still be running.");

			Result result = new Result();
			Thread thread = new Thread(() => RunOnThisThread(body, result));
			thread.SetApartmentState(ApartmentState.STA);
			thread.IsBackground = true;
			thread.CurrentCulture = Fixtures.Baseline;
			thread.Start();
			if (!thread.Join(timeout))
			{
				hungRun = label;
				throw new TimeoutException(label + " did not finish within " + timeout + "."
					+ " Dialogs: " + string.Join(" | ", result.DialogTexts));
			}
			return result;
		}

		private static void RunOnThisThread(Func<Result, string> body, Result result)
		{
			// Exceptions from event handlers end here, not in the caller of Show.
			ThreadExceptionEventHandler onThreadException = (sender, e) =>
			{
				if (result.Error == null)
					result.Error = e.Exception;
			};
			// - an OK-only MessageBox asks twice and ignores the first answer
			// - each request is answered, each window recorded once
			HashSet<IntPtr> dismissed = new HashSet<IntPtr>();
			HookProc dismissOtherWindows = (code, wParam, lParam) =>
			{
				if (code == HCBT_DESTROYWND)
					dismissed.Remove(wParam);
				Form own = result.OwnForm;
				bool isOwn = own != null && own.IsHandleCreated && wParam == own.Handle;
				if (code != HCBT_ACTIVATE || isOwn)
					return CallNextHookEx(IntPtr.Zero, code, wParam, lParam);
				uint flags = SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE;
				SetWindowPos(wParam, IntPtr.Zero, OffScreen, OffScreen, 0, 0, flags);
				string answer = Dismiss(wParam);
				if (dismissed.Add(wParam))
					result.AddDialog(WindowText(wParam), Describe(wParam) + " -> " + answer);
				// Nonzero refuses the activation.
				return new IntPtr(1);
			};
			IntPtr hook = IntPtr.Zero;
			Application.ThreadException += onThreadException;
			try
			{
				uint threadId = GetCurrentThreadId();
				hook = SetWindowsHookEx(WH_CBT, dismissOtherWindows, IntPtr.Zero, threadId);
				if (hook == IntPtr.Zero)
					throw new InvalidOperationException("SetWindowsHookEx failed with "
						+ Marshal.GetLastWin32Error() + ".");
				result.Output = body(result);
			}
			catch (Exception e)
			{
				if (result.Error == null)
					result.Error = e;
			}
			finally
			{
				if (hook != IntPtr.Zero)
					UnhookWindowsHookEx(hook);
				GC.KeepAlive(dismissOtherWindows);
				Application.ThreadException -= onThreadException;
			}
		}

		// - a MessageBox without a Cancel button ignores WM_CLOSE
		// - Cancel, then No, then OK: the answer that changes the least
		private static string Dismiss(IntPtr hwnd)
		{
			if (ClassName(hwnd) == DialogClass)
			{
				foreach (int id in new[] { IDCANCEL, IDNO, IDOK })
				{
					IntPtr button = GetDlgItem(hwnd, id);
					if (button == IntPtr.Zero)
						continue;
					PostMessage(hwnd, WM_COMMAND, new IntPtr(id), button);
					return WindowText(button);
				}
			}
			PostMessage(hwnd, WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
			return "WM_CLOSE";
		}

		// Shown without activation: the user's focus stays where it was.
		internal sealed class QuietForm : Form
		{
			protected override bool ShowWithoutActivation => true;
		}

		// - invisible, off screen, without a taskbar entry
		// - the form passed in needs ShowWithoutActivation
		internal static void ShowQuietly(Form form, Result result)
		{
			result.OwnForm = form;
			form.ShowInTaskbar = false;
			form.Opacity = 0;
			form.StartPosition = FormStartPosition.Manual;
			form.Location = new Point(OffScreen, OffScreen);
			form.Show();
			// Runs Shown: the form posts it after Load.
			Application.DoEvents();
		}

		private sealed class QuietCreate : frmCreate
		{
			public QuietCreate(Character character) : base(character) { }
			protected override bool ShowWithoutActivation => true;
		}

		private sealed class QuietCareer : frmCareer
		{
			public QuietCareer(Character character) : base(character) { }
			protected override bool ShowWithoutActivation => true;
		}

		private static string OpenFixture(
			string relativePath, Func<Character, string> whileOpen, Result result)
		{
			Form form = null;
			// - stands in for frmMain's toolStrip: Load merges into a strip of that name
			// - without it, Merge finds the form's own strip and throws
			ToolStrip mainToolStrip = new ToolStrip { Name = "toolStrip" };
			try
			{
				Character character = Fixtures.Load(relativePath, new RecordingMugshotStore());
				if (character.Created)
				{
					QuietCareer career = new QuietCareer(character);
					career.Loading = true;
					form = career;
				}
				else
				{
					QuietCreate create = new QuietCreate(character);
					create.Loading = true;
					form = create;
				}

				ShowQuietly(form, result);
				if (result.Error != null)
					return null;

				AssertLoadFinished(form, character);
				return whileOpen(character);
			}
			finally
			{
				// Dispose, not Close: Close asks about unsaved changes.
				if (form != null)
					form.Dispose();
				mainToolStrip.Dispose();
			}
		}

		// - UpdateCharacterInfo at the end of Load fills lblINI
		// - a Load that stopped early would otherwise print like a plain Load
		private static void AssertLoadFinished(Form form, Character character)
		{
			Type type = form.GetType().BaseType;
			BindingFlags instance = BindingFlags.NonPublic | BindingFlags.Instance;
			FieldInfo field = type.GetField("lblINI", instance);
			if (field == null)
				throw new InvalidOperationException(type.Name + " has no field lblINI.");
			string shown = ((Label)field.GetValue(form)).Text;
			if (shown != character.Initiative)
				throw new InvalidOperationException("The form did not finish loading:"
					+ " lblINI shows '"
					+ shown + "', the character has '" + character.Initiative + "'.");
		}

		private static string WindowText(IntPtr hwnd)
		{
			StringBuilder text = new StringBuilder(1024);
			GetWindowText(hwnd, text, text.Capacity);
			return text.ToString();
		}

		private static string ClassName(IntPtr hwnd)
		{
			StringBuilder name = new StringBuilder(256);
			GetClassName(hwnd, name, name.Capacity);
			return name.ToString();
		}

		private static string Describe(IntPtr hwnd)
		{
			StringBuilder description = new StringBuilder("'" + WindowText(hwnd) + "'");
			EnumChildWindows(hwnd, (child, lParam) =>
			{
				string text = WindowText(child);
				if (text.Length > 0)
					description.Append(" [" + text.Replace("\r", "").Replace("\n", " ") + "]");
				return true;
			}, IntPtr.Zero);
			return description.ToString();
		}

		private const string DialogClass = "#32770";
		private const int OffScreen = -32000;
		private const int WH_CBT = 5;
		private const int HCBT_ACTIVATE = 5;
		private const int HCBT_DESTROYWND = 4;
		private const int WM_CLOSE = 0x10;
		private const int WM_COMMAND = 0x111;
		private const int IDOK = 1;
		private const int IDCANCEL = 2;
		private const int IDNO = 7;
		private const uint SWP_NOSIZE = 0x1;
		private const uint SWP_NOZORDER = 0x4;
		private const uint SWP_NOACTIVATE = 0x10;

		private delegate IntPtr HookProc(int code, IntPtr wParam, IntPtr lParam);

		private delegate bool EnumWindowsProc(IntPtr hwnd, IntPtr lParam);

		[DllImport("user32.dll", SetLastError = true)]
		private static extern IntPtr SetWindowsHookEx(
			int idHook, HookProc lpfn, IntPtr hMod, uint dwThreadId);

		[DllImport("user32.dll")]
		private static extern bool UnhookWindowsHookEx(IntPtr hhk);

		[DllImport("user32.dll")]
		private static extern IntPtr CallNextHookEx(
			IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

		[DllImport("kernel32.dll")]
		private static extern uint GetCurrentThreadId();

		[DllImport("user32.dll")]
		private static extern bool PostMessage(IntPtr hWnd, int Msg, IntPtr wParam, IntPtr lParam);

		[DllImport("user32.dll")]
		private static extern IntPtr GetDlgItem(IntPtr hDlg, int nIDDlgItem);

		[DllImport("user32.dll")]
		private static extern bool SetWindowPos(
			IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

		[DllImport("user32.dll", CharSet = CharSet.Unicode)]
		private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

		[DllImport("user32.dll", CharSet = CharSet.Unicode)]
		private static extern int GetClassName(
			IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

		[DllImport("user32.dll")]
		private static extern bool EnumChildWindows(
			IntPtr hWndParent, EnumWindowsProc lpEnumFunc, IntPtr lParam);
	}
}
