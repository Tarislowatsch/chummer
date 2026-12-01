using Chummer.Tests.Kernel;
using Xunit;

namespace Chummer.Tests.Consumption.Fields
{
	// - hand-built source: the real code shows today's catch-alls, never that a narrow one is spared
	public class CatchAllDetectionTests
	{
		private static int Count(params string[] lines)
		{
			return CatchAlls.CountIn(SourceLines.Of(lines));
		}

		[Theory]
		[InlineData("try { x(); } catch { }")]
		[InlineData("try { x(); } catch (Exception) { }")]
		[InlineData("try { x(); } catch (Exception ex) { Log(ex); }")]
		[InlineData("try { x(); } catch (System.Exception e) { }")]
		[InlineData("try { x(); } catch( Exception ){ }")]
		public void FindsACatchAll(string line)
		{
			Assert.Equal(1, Count(line));
		}

		[Fact]
		public void FindsACatchAllOverLines()
		{
			Assert.Equal(1, Count(
				"catch (Exception ex)",
				"{",
				"}"));
		}

		[Theory]
		[InlineData("try { x(); } catch (IOException) { }")]
		[InlineData("try { x(); } catch (XPathException ex) { }")]
		[InlineData("try { x(); } catch (Exception ex) when (ex is IOException) { }")]
		[InlineData("s = \"catch { }\";")]
		[InlineData("// catch { }")]
		[InlineData("Catcher.catchAll();")]
		public void SparesWhatIsNoCatchAll(string line)
		{
			Assert.Equal(0, Count(line));
		}

		[Fact]
		public void SparesAFilterOnTheNextLine()
		{
			Assert.Equal(0, Count(
				"catch (Exception ex)",
				"\twhen (ex is IOException)",
				"{",
				"}"));
		}

		[Fact]
		public void CountsEachBlock()
		{
			Assert.Equal(2, Count(
				"try { a(); } catch { }",
				"try { b(); } catch (Exception) { }"));
		}
	}
}
