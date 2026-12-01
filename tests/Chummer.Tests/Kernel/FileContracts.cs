using System;
using System.Xml;

namespace Chummer.Tests.Kernel
{
	// One data file as a contract sees it during the single parse.
	public sealed class ParsedFile
	{
		public ParsedFile(DataPaths.DataFile file, XmlDocument document)
		{
			File = file;
			Document = document;
		}

		public DataPaths.DataFile File { get; }

		// - only valid inside Extract: the corpus keeps records, never documents
		public XmlDocument Document { get; }

		public string FilePath => File.FilePath;

		public string FileName => System.IO.Path.GetFileName(File.FilePath);

		// - the rule tables are keyed by base file name: a pack file reads like the file it merges into
		public string BaseFileName => File.BaseFileName;

		public string Label => File.Label;
	}

	public interface IFileContract
	{
		Type SliceType { get; }

		bool IncludesPacks { get; }

		object Extract(ParsedFile file);
	}

	// - what one contract keeps of a file: immutable records, never the document
	// - a public subclass registers itself: RuleCorpus finds it by reflection
	public abstract class FileContract<TSlice> : IFileContract
	{
		// - false: top-level files only, the packs are checked per pack (see PackChecks)
		public virtual bool IncludesPacks => false;

		public abstract TSlice Extract(ParsedFile file);

		Type IFileContract.SliceType => typeof(TSlice);

		object IFileContract.Extract(ParsedFile file)
		{
			return Extract(file);
		}
	}
}
