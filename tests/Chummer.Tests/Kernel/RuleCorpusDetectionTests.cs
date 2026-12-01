using System;
using System.Collections.Generic;
using System.IO;
using Xunit;

namespace Chummer.Tests.Kernel
{
	// - the real contracts only show today's files extract cleanly, never what a failure does
	public class RuleCorpusDetectionTests
	{
		[Fact]
		public void AContractsSliceIsServedByItsType()
		{
			RuleCorpus.RuleFile file = RuleCorpus.Extract(Parsed(isPack: false), new IFileContract[] { new RootName() });

			Assert.Equal("chummer", file.Slice<RootNameSlice>().Name);
		}

		[Fact]
		public void AThrowingContractFailsOnlyItsOwnSlice()
		{
			RuleCorpus.RuleFile file = RuleCorpus.Extract(Parsed(isPack: false),
				new IFileContract[] { new Throwing(), new RootName() });

			InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => file.Slice<ThrowingSlice>());
			Assert.Contains("ThrowingSlice from probe.xml", error.Message);
			Assert.Contains("No entity type named 'Lifestile'.", error.Message);
			Assert.IsType<KeyNotFoundException>(error.InnerException);
			Assert.Same(error.InnerException, file.FailureOf(typeof(ThrowingSlice)));
			Assert.Equal("chummer", file.Slice<RootNameSlice>().Name);
		}

		[Fact]
		public void EachSliceCallThrowsAFreshException()
		{
			RuleCorpus.RuleFile file = RuleCorpus.Extract(Parsed(isPack: false), new IFileContract[] { new Throwing() });

			Exception first = Assert.Throws<InvalidOperationException>(() => file.Slice<ThrowingSlice>());
			Exception second = Assert.Throws<InvalidOperationException>(() => file.Slice<ThrowingSlice>());
			Assert.NotSame(first, second);
		}

		// - packs reach a contract only when it asks for them
		[Fact]
		public void ATopLevelContractSkipsPackFiles()
		{
			RuleCorpus.RuleFile file = RuleCorpus.Extract(Parsed(isPack: true),
				new IFileContract[] { new RootName(), new PackRootName() });

			InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => file.Slice<RootNameSlice>());
			Assert.Contains("(a pack file)", error.Message);
			Assert.Equal("chummer", file.Slice<PackRootNameSlice>().Name);
		}

		[Fact]
		public void TwoContractsSharingASliceTypeAreRejected()
		{
			InvalidOperationException error = Assert.Throws<InvalidOperationException>(
				() => RuleCorpus.EnsureOneContractPerSlice(new IFileContract[] { new RootName(), new RootNameAgain() }));

			Assert.Contains("RootNameSlice", error.Message);
		}

		// - the probes above would otherwise run against every real data file
		[Fact]
		public void APrivateContractIsNotDiscovered()
		{
			Assert.Empty(RuleCorpus.ContractsAmong(new[] { typeof(RootName), typeof(Throwing) }));
		}

		[Fact]
		public void AnOpenGenericContractIsNotDiscovered()
		{
			Assert.Empty(RuleCorpus.ContractsAmong(new[] { typeof(OpenProbe<>) }));
		}

		// - public: the visibility filter would already hide a private probe
		// - the real registration sees it too: there the generic filter keeps it out
		public sealed class OpenProbe<TSlice> : FileContract<TSlice>
		{
			public override TSlice Extract(ParsedFile file)
			{
				return default(TSlice);
			}
		}

		// - otherwise the cached error fails every corpus consumer without naming the culprit
		[Fact]
		public void AContractThatCannotBeCreatedIsNamed()
		{
			InvalidOperationException error = Assert.Throws<InvalidOperationException>(
				() => RuleCorpus.Instantiate(typeof(NeedsArgument)));

			Assert.Contains(typeof(NeedsArgument).FullName, error.Message);
		}

		private static ParsedFile Parsed(bool isPack)
		{
			string path = Path.Combine(DataPaths.ChummerDataDir, isPack ? "custom/pack/custom_probe.xml" : "probe.xml");
			return new ParsedFile(new DataPaths.DataFile(path, "probe.xml", isPack), Xml.Parse("<chummer />"));
		}

		private sealed class RootNameSlice
		{
			public RootNameSlice(string name)
			{
				Name = name;
			}

			public string Name { get; }
		}

		private sealed class PackRootNameSlice
		{
			public PackRootNameSlice(string name)
			{
				Name = name;
			}

			public string Name { get; }
		}

		private sealed class ThrowingSlice
		{
		}

		private sealed class RootName : FileContract<RootNameSlice>
		{
			public override RootNameSlice Extract(ParsedFile file)
			{
				return new RootNameSlice(file.Document.DocumentElement.Name);
			}
		}

		private sealed class RootNameAgain : FileContract<RootNameSlice>
		{
			public override RootNameSlice Extract(ParsedFile file)
			{
				return new RootNameSlice(file.Document.DocumentElement.Name);
			}
		}

		private sealed class PackRootName : FileContract<PackRootNameSlice>
		{
			public override bool IncludesPacks => true;

			public override PackRootNameSlice Extract(ParsedFile file)
			{
				return new PackRootNameSlice(file.Document.DocumentElement.Name);
			}
		}

		private sealed class NeedsArgument : FileContract<RootNameSlice>
		{
			private readonly string _name;

			public NeedsArgument(string name)
			{
				_name = name;
			}

			public override RootNameSlice Extract(ParsedFile file)
			{
				return new RootNameSlice(_name);
			}
		}

		private sealed class Throwing : FileContract<ThrowingSlice>
		{
			public override ThrowingSlice Extract(ParsedFile file)
			{
				throw new KeyNotFoundException("No entity type named 'Lifestile'.");
			}
		}
	}
}
