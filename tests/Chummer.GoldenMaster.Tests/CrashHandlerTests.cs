using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	[Collection(AppHost.Collection)]
	public class CrashHandlerTests
	{
		private static readonly DateTime Time = new DateTime(2026, 12, 1, 9, 5, 7, 42);

		private static Exception Thrown()
		{
			try
			{
				throw new InvalidOperationException("boom");
			}
			catch (InvalidOperationException ex)
			{
				return ex;
			}
		}

		[Fact]
		public void DescribeCarriesTheExceptionWithItsStack()
		{
			Exception exception = Thrown();

			string text = CrashHandler.Describe(exception, Time);

			Assert.Contains(exception.ToString(), text);
			Assert.Contains(nameof(Thrown), text);
		}

		[Fact]
		public void DescribeNamesTheVersionAndTheCultures()
		{
			string text = CrashHandler.Describe(Thrown(), Time);

			Assert.Contains("Version: " + typeof(CrashHandler).Assembly.GetName().Version, text);
			Assert.Contains("Culture: " + Thread.CurrentThread.CurrentCulture.Name, text);
		}

		// - a German thread culture must not change the time in the log
		[Fact]
		public void DescribeWritesTheTimeInvariant()
		{
			CultureInfo before = Thread.CurrentThread.CurrentCulture;
			Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
			try
			{
				Assert.StartsWith("Time: 2026-12-01 09:05:07", CrashHandler.Describe(Thrown(), Time));
			}
			finally
			{
				Thread.CurrentThread.CurrentCulture = before;
			}
		}

		// - UnhandledException hands over an object: it need not be an Exception
		[Fact]
		public void DescribeToleratesAMissingException()
		{
			Assert.EndsWith("No exception object.", CrashHandler.Describe(null, Time));
		}

		// - a broken books.xml showed only the outer TypeInitializationException in the dialog
		[Fact]
		public void CauseIsTheInnermostMessage()
		{
			Exception exception = new TypeInitializationException("Chummer.GlobalOptions",
				new InvalidOperationException("wrapper", new XmlException("Unexpected end of file.")));

			Assert.Equal("Unexpected end of file.", CrashHandler.Cause(exception));
		}

		[Fact]
		public void CauseToleratesAMissingException()
		{
			Assert.Equal("No details available.", CrashHandler.Cause(null));
		}


		// - Main cannot run in a test: the source must show the install
		// - first statement: GlobalOptions and LanguageManager can throw at start
		[Fact]
		public void MainInstallsTheHandlerFirst()
		{
			string[] lines = File.ReadAllLines(Path.Combine(Fixtures.RepoRoot, "Chummer", "Program.cs"));
			int main = Array.FindIndex(lines, line => line.Contains("static void Main("));
			Assert.True(main >= 0, "Program.cs has no Main");

			string first = lines.Skip(main + 1)
				.Select(line => line.Trim())
				.First(line => line.Length > 0 && line != "{" && !line.StartsWith("//", StringComparison.Ordinal));

			Assert.Equal("CrashHandler.Install();", first);
		}


		[Fact]
		public void WriteLogWritesTheDescriptionUnderATimestampedName()
		{
			InTempRoot(root =>
			{
				Exception exception = Thrown();

				string path = CrashHandler.WriteLog(new[] { root }, exception, Time);

				Assert.Equal(Path.Combine(root, "crash_20261201-090507-042.txt"), path);
				Assert.Equal(CrashHandler.Describe(exception, Time), File.ReadAllText(path));
			});
		}

		// - the user folder may not exist yet on a first crash
		[Fact]
		public void WriteLogCreatesAMissingFolder()
		{
			InTempRoot(root =>
			{
				string folder = Path.Combine(root, "Chummer");

				string path = CrashHandler.WriteLog(new[] { folder }, Thrown(), Time);

				Assert.Equal(folder, Path.GetDirectoryName(path));
			});
		}

		// - an install under Program Files is read-only: the log must land elsewhere
		[Fact]
		public void WriteLogFallsBackWhenTheFirstFolderFails()
		{
			InTempRoot(root =>
			{
				string path = CrashHandler.WriteLog(new[] { Blocked(root), root }, Thrown(), Time);

				Assert.Equal(root, Path.GetDirectoryName(path));
			});
		}

		// - a log that cannot be written must not raise a second error inside the handler
		[Fact]
		public void WriteLogReturnsNullWhenNoFolderWorks()
		{
			InTempRoot(root => Assert.Null(CrashHandler.WriteLog(new[] { Blocked(root) }, Thrown(), Time)));
		}

		[Fact]
		public void LogFoldersAreTheInstallFolderThenTheUserFolder()
		{
			string user = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Chummer");

			Assert.Equal(new[] { System.Windows.Forms.Application.StartupPath, user }, CrashHandler.LogFolders());
		}

		// - a file where the folder should be: no folder can be created there
		private static string Blocked(string root)
		{
			string file = Path.Combine(root, "blocked");
			File.WriteAllText(file, string.Empty);
			return Path.Combine(file, "logs");
		}

		private static void InTempRoot(Action<string> test)
		{
			string root = Path.Combine(Path.GetTempPath(), "chummer-crash-" + Guid.NewGuid().ToString("N"));
			Directory.CreateDirectory(root);
			try
			{
				test(root);
			}
			finally
			{
				Directory.Delete(root, true);
			}
		}
	}
}
