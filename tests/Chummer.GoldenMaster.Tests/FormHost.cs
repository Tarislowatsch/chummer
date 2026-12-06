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
	public static class FormHost
	{
		// A dialog that ignores WM_CLOSE keeps its thread alive until then.
		public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(60);

		public sealed class Result
		{
			public string Print;
			public Exception Error;
			public readonly List<string> DialogTitles = new List<string>();
			public readonly List<string> DialogTexts = new List<string>();
		}

		// - STA: the forms register drag and drop
		// - a thread of its own: a hung dialog must not block the test runner
		public static Result Open(string relativePath)
		{
			Result result = new Result();
			Thread thread = new Thread(() => OpenOnThisThread(relativePath, result));
			thread.SetApartmentState(ApartmentState.STA);
			thread.IsBackground = true;
			thread.CurrentCulture = Fixtures.Baseline;
			thread.Start();
			if (!thread.Join(Timeout))
				throw new TimeoutException(relativePath + " did not open within " + Timeout + "."
					+ " Dialogs: " + string.Join(" | ", result.DialogTexts));
			return result;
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

		private static void OpenOnThisThread(string relativePath, Result result)
		{
			Form form = null;
			// - stands in for frmMain's toolStrip: Load merges into a strip of that name
			// - without it, Merge finds the form's own strip and throws
			ToolStrip mainToolStrip = null;
			// Exceptions from event handlers end here, not in the caller of Show.
			ThreadExceptionEventHandler onThreadException = (sender, e) =>
			{
				if (result.Error == null)
					result.Error = e.Exception;
			};
			HookProc closeOtherWindows = (code, wParam, lParam) =>
			{
				if (code != HCBT_ACTIVATE || (form != null && form.IsHandleCreated && wParam == form.Handle))
					return CallNextHookEx(IntPtr.Zero, code, wParam, lParam);
				result.DialogTitles.Add(WindowText(wParam));
				result.DialogTexts.Add(Describe(wParam));
				uint flags = SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE;
				SetWindowPos(wParam, IntPtr.Zero, OffScreen, OffScreen, 0, 0, flags);
				PostMessage(wParam, WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
				// Nonzero refuses the activation.
				return new IntPtr(1);
			};
			IntPtr hook = IntPtr.Zero;
			Application.ThreadException += onThreadException;
			try
			{
				hook = SetWindowsHookEx(WH_CBT, closeOtherWindows, IntPtr.Zero, GetCurrentThreadId());
				if (hook == IntPtr.Zero)
					throw new InvalidOperationException("SetWindowsHookEx failed with " + Marshal.GetLastWin32Error() + ".");

				mainToolStrip = new ToolStrip { Name = "toolStrip" };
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

				form.ShowInTaskbar = false;
				form.Opacity = 0;
				form.StartPosition = FormStartPosition.Manual;
				form.Location = new Point(OffScreen, OffScreen);
				form.Show();
				// Runs Shown: the form posts it after Load.
				Application.DoEvents();
				if (result.Error != null)
					return;

				AssertLoadFinished(form, character);
				result.Print = Fixtures.PrintLoaded(character);
			}
			catch (Exception e)
			{
				if (result.Error == null)
					result.Error = e;
			}
			finally
			{
				// Dispose, not Close: Close asks about unsaved changes.
				if (form != null)
					form.Dispose();
				if (mainToolStrip != null)
					mainToolStrip.Dispose();
				if (hook != IntPtr.Zero)
					UnhookWindowsHookEx(hook);
				GC.KeepAlive(closeOtherWindows);
				Application.ThreadException -= onThreadException;
			}
		}

		// - UpdateCharacterInfo at the end of Load fills lblINI
		// - a Load that stopped early would otherwise print like a plain Load
		private static void AssertLoadFinished(Form form, Character character)
		{
			FieldInfo field = form.GetType().BaseType.GetField("lblINI", BindingFlags.NonPublic | BindingFlags.Instance);
			if (field == null)
				throw new InvalidOperationException(form.GetType().BaseType.Name + " has no field lblINI.");
			string shown = ((Label)field.GetValue(form)).Text;
			if (shown != character.Initiative)
				throw new InvalidOperationException("The form did not finish loading: lblINI shows '" + shown + "',"
					+ " the character has '" + character.Initiative + "'.");
		}

		private static string WindowText(IntPtr hwnd)
		{
			StringBuilder text = new StringBuilder(1024);
			GetWindowText(hwnd, text, text.Capacity);
			return text.ToString();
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

		private const int OffScreen = -32000;
		private const int WH_CBT = 5;
		private const int HCBT_ACTIVATE = 5;
		private const int WM_CLOSE = 0x10;
		private const uint SWP_NOSIZE = 0x1;
		private const uint SWP_NOZORDER = 0x4;
		private const uint SWP_NOACTIVATE = 0x10;

		private delegate IntPtr HookProc(int code, IntPtr wParam, IntPtr lParam);

		private delegate bool EnumWindowsProc(IntPtr hwnd, IntPtr lParam);

		[DllImport("user32.dll", SetLastError = true)]
		private static extern IntPtr SetWindowsHookEx(int idHook, HookProc lpfn, IntPtr hMod, uint dwThreadId);

		[DllImport("user32.dll")]
		private static extern bool UnhookWindowsHookEx(IntPtr hhk);

		[DllImport("user32.dll")]
		private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

		[DllImport("kernel32.dll")]
		private static extern uint GetCurrentThreadId();

		[DllImport("user32.dll")]
		private static extern bool PostMessage(IntPtr hWnd, int Msg, IntPtr wParam, IntPtr lParam);

		[DllImport("user32.dll")]
		private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

		[DllImport("user32.dll", CharSet = CharSet.Unicode)]
		private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

		[DllImport("user32.dll")]
		private static extern bool EnumChildWindows(IntPtr hWndParent, EnumWindowsProc lpEnumFunc, IntPtr lParam);
	}
}
