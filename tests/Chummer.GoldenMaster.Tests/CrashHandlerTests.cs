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

		[Fact]
		public void WriteLogWritesTheDescriptionUnderATimestampedName()
		{
			string directory = Path.Combine(Path.GetTempPath(), "chummer-crash-" + Guid.NewGuid().ToString("N"));
			Directory.CreateDirectory(directory);
			try
			{
				Exception exception = Thrown();

				string path = CrashHandler.WriteLog(directory, exception, Time);

				Assert.Equal(Path.Combine(directory, "crash_20261201-090507-042.txt"), path);
				Assert.Equal(CrashHandler.Describe(exception, Time), File.ReadAllText(path));
			}
			finally
			{
				Directory.Delete(directory, true);
			}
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

		// - a log that cannot be written must not raise a second error inside the handler
		[Fact]
		public void WriteLogReturnsNullWhenTheFolderIsMissing()
		{
			string directory = Path.Combine(Path.GetTempPath(), "chummer-crash-" + Guid.NewGuid().ToString("N"));

			Assert.Null(CrashHandler.WriteLog(directory, Thrown(), Time));
			Assert.False(Directory.Exists(directory));
		}
	}
}
