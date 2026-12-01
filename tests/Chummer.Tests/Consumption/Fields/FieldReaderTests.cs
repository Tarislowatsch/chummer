using System;
using System.Collections.Generic;
using System.Linq;
using Chummer.Tests.Consumption.Bonus;
using Chummer.Tests.Kernel;
using Xunit;

namespace Chummer.Tests.Consumption.Fields
{
	public class FieldReaderTests
	{
		// - key "file name": the name appears in no literal of the code
		// - vehicles.xml: a mod's body and pilot limits are never checked
		// - powers.xml: Enhanced Perception's INT cap on levels is never enforced
		private static readonly IReadOnlyDictionary<string, int> KnownUnreadNames =
			new Dictionary<string, int>(StringComparer.Ordinal)
			{
				{ "powers.xml cap", 1 },
				{ "vehicles.xml bodymax", 2 },
				{ "vehicles.xml bodymin", 6 },
				{ "vehicles.xml pilotmin", 2 },
			};

		// - key "file | item | group/tag": the item stays selectable without the requirement
		// - metamagic.xml: frmSelectMetamagic reads required/allof only
		// - spells.xml and vehicles.xml: no consumer reads required at all
		private static readonly IReadOnlyDictionary<string, int> KnownUnreadRequirements =
			new Dictionary<string, int>(StringComparer.Ordinal)
			{
				{ "metamagic.xml | Home Advantage | required/oneof/metamagic", 2 },
				{ "metamagic.xml | Patronage | required/oneof/metamagic", 2 },
				{ "spells.xml | Geopathic Connection | required/allof/metamagic", 2 },
				{ "spells.xml | Ley Sight | required/allof/metamagic", 1 },
				{ "spells.xml | Manifest Sha | required/allof/metamagic", 2 },
				{ "spells.xml | Yang Zhai | required/allof/metamagic", 2 },
				{ "vehicles.xml | Drone Rack, Large Landing | required/bodymin", 1 },
				{ "vehicles.xml | Drone Rack, Large | required/bodymin", 1 },
				{ "vehicles.xml | Drone Rack, Mini | required/bodymin", 1 },
				{ "vehicles.xml | Drone Rack, Multilaunch | required/bodymin", 1 },
				{ "vehicles.xml | Drone Rack, Small Landing | required/bodymin", 1 },
				{ "vehicles.xml | Drone Rack, Small | required/bodymin", 1 },
				{ "vehicles.xml | Flying Fox Gliding System | required/bodymax", 1 },
				{ "vehicles.xml | Fuzzy Logic | required/pilotmin", 1 },
				{ "vehicles.xml | Lighter Than Air | required/bodymax", 1 },
				{ "vehicles.xml | Smart Tires | required/pilotmin", 1 },
			};

		[Fact]
		public void EveryElementNameIsSpelledBySomeCodeLiteral()
		{
			PinReport.AssertEqual("Element names no code literal spells", KnownUnreadNames,
				FieldReaders.UnreadNames(FieldReaders.AllElementNames, FieldReaders.LiteralIdentifiers)
					.ToDictionary(name => name.Entry, name => name.Count, StringComparer.Ordinal));
		}

		[Fact]
		public void EveryRequirementHasAConsumerThatReadsIt()
		{
			PinReport.AssertEqual("Requirements no consumer reads", KnownUnreadRequirements,
				FieldReaders.UnreadRequirements(FieldReaders.AllRequirementUses, FieldReaders.Readers,
						FieldReaders.TagsReadBy)
					.GroupBy(use => use.Entry, StringComparer.Ordinal)
					.ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal));
		}

		// - key "file group": tags the consumer source reads
		// - a missing tag fails loudly, an over-reaching extractor would hide one
		// - bumping a number is only correct for a deliberately added or removed check
		private static readonly IReadOnlyDictionary<string, int> PinnedTagCounts =
			new Dictionary<string, int>(StringComparer.Ordinal)
			{
				{ "echoes.xml required/allof", 4 },
				{ "metamagic.xml required/allof", 4 },
				{ "powers.xml required/allof", 1 },
				{ "powers.xml required/oneof", 1 },
				{ "qualities.xml forbidden/oneof", 5 },
				{ "qualities.xml required/allof", 14 },
				{ "qualities.xml required/oneof", 14 },
			};

		[Fact]
		public void EachReaderReadsTheMeasuredTags()
		{
			PinReport.AssertEqual("Tags read per consumer", PinnedTagCounts,
				FieldReaders.Readers.ToDictionary(reader => reader.Key,
					reader => FieldReaders.TagsReadBy(reader).Count, StringComparer.Ordinal));
		}

		// - a mistyped item path or group matches no data: its reader would vouch for nothing
		[Fact]
		public void EveryReaderMatchesARequirementInTheData()
		{
			string[] vacant = FieldReaders.Readers
				.Where(reader => !FieldReaders.AllRequirementUses.Any(use => use.BaseFile == reader.File
					&& use.ItemPath == reader.ItemPath && use.Group == reader.Group))
				.Select(reader => reader.Key + " (" + reader.Consumer + ")")
				.ToArray();

			FailureReport.AssertNoneInFull("These readers match nothing", vacant);
		}

		// - a new consumer would leave the pinned findings standing while the code already reads them
		[Fact]
		public void EveryRequirementLiteralBelongsToAListedReader()
		{
			string[] unlisted = FieldReaders.UnlistedRequirementLiterals(NameLookups.AllLiterals,
					FieldReaders.Readers, FieldReaders.KnownExtraReaders)
				.Select(literal => literal.Site + " \"" + literal.Text + "\"")
				.ToArray();

			FailureReport.AssertNoneInFull("Add a reader or a known extra reader for", unlisted);
		}

		[Fact]
		public void EveryKnownExtraReaderStillReadsItsTag()
		{
			HashSet<string> read = new HashSet<string>(NameLookups.AllLiterals
				.SelectMany(literal => FieldReaders.RequirementMentionsIn(literal.Text)
					.Select(mention => literal.File + " " + mention.Display)), StringComparer.Ordinal);
			string[] stale = FieldReaders.KnownExtraReaders.Keys.Where(key => !read.Contains(key)).ToArray();

			FailureReport.AssertNoneInFull("Remove from KnownExtraReaders", stale);
		}

		[Fact]
		public void EveryConsumerStillSelectsItsGroup()
		{
			string[] moved = FieldReaders.Readers
				.Select(reader => (reader, Resolution: SourceAnchors.Resolve(reader.Consumer)))
				.Select(pair => pair.Resolution.Failure != null
					? pair.reader.Key + ": " + SourceAnchors.FailureOf(pair.reader.Consumer)
					: FieldReaders.ConsumerLineSelectsGroup(pair.reader, pair.Resolution.Site, NameLookups.AllLiterals)
						? null
						: pair.reader.Key + ": " + pair.Resolution.Site + " selects no " + pair.reader.Group)
				.Where(failure => failure != null)
				.ToArray();

			FailureReport.AssertNoneInFull("Re-read these consumers and fix their anchors", moved);
		}

		// - key "file handler/field": the field has no effect on the character
		// - addattribute: CreateImprovements reads only name, to enable MAG or RES
		private static readonly IReadOnlyDictionary<string, int> KnownUnreadHandlerFields =
			new Dictionary<string, int>(StringComparer.Ordinal)
			{
				{ "critters.xml addattribute/aug", 312 },
				{ "critters.xml addattribute/max", 312 },
				{ "critters.xml addattribute/min", 312 },
				{ "critters.xml addattribute/val", 312 },
				{ "custom content/Dumpshock Datahaven Issue 1/custom_datahaven1_critters.xml addattribute/aug", 1 },
				{ "custom content/Dumpshock Datahaven Issue 1/custom_datahaven1_critters.xml addattribute/max", 1 },
				{ "custom content/Dumpshock Datahaven Issue 1/custom_datahaven1_critters.xml addattribute/min", 1 },
				{ "custom content/Dumpshock Datahaven Issue 1/custom_datahaven1_critters.xml addattribute/val", 1 },
				{ "metatypes.xml addattribute/aug", 65 },
				{ "metatypes.xml addattribute/max", 65 },
				{ "metatypes.xml addattribute/min", 65 },
				{ "metatypes.xml addattribute/val", 65 },
				{ "qualities.xml addattribute/aug", 31 },
				{ "qualities.xml addattribute/max", 31 },
				{ "qualities.xml addattribute/min", 31 },
				{ "qualities.xml addattribute/val", 31 },
			};

		[Fact]
		public void EveryHandlerFieldIsReadByItsBranch()
		{
			PinReport.AssertEqual("Handler fields no branch reads", KnownUnreadHandlerFields,
				FieldReaders.UnreadHandlerFields(FieldReaders.AllHandlerFields, FieldReaders.HandlerBranches)
					.GroupBy(field => field.Entry, StringComparer.Ordinal)
					.ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal));
		}

		// - a missing field fails loudly, an over-reaching extractor would hide one
		// - swapskillattribute's one rule block is empty: only custom improvements fill it
		private static readonly IReadOnlyDictionary<string, string> MeasuredHandlerFields =
			new Dictionary<string, string>(StringComparer.Ordinal)
			{
				{ "addattribute", "name" },
				{ "conditionmonitor", "overflow physical stun threshold thresholdoffset" },
				{ "livingpersona", "biofeedback firewall response signal system" },
				{ "selectattribute", "affectbase attribute aug excludeattribute max min val" },
				{ "selectskill", "@excludecategory @limittoskill @skillcategory @skillgroup applytorating max val" },
				{ "selectskillgroup", "@excludecategory applytorating bonus" },
				{ "swapskillattribute", "attribute" },
			};

		[Fact]
		public void EachIndexedHandlerReadsTheMeasuredFields()
		{
			PinReport.AssertEqual("Fields read per handler", MeasuredHandlerFields,
				FieldReaders.HandlerBranches.ToDictionary(branch => branch.Handler, branch => Sorted(branch.Fields),
					StringComparer.Ordinal));
		}

		// - read forms the unread check depends on: a lost one would let a repeat or a chain go green
		private static readonly IReadOnlyDictionary<string, string> MeasuredHandlerReadForms =
			new Dictionary<string, string>(StringComparer.Ordinal)
			{
				{ "selectattribute every copy", "attribute excludeattribute" },
				{ "selectskill chain 1", "@skillgroup [text skillgroup] @skillcategory [text skillcategory]"
					+ " @excludecategory [text excludecategory] @limittoskill [text limittoskill]" },
				{ "swapskillattribute every copy", "attribute" },
			};

		[Fact]
		public void EachIndexedHandlerReadsInTheMeasuredForms()
		{
			PinReport.AssertEqual("Read forms per handler", MeasuredHandlerReadForms,
				FieldReaders.HandlerBranches
					.Where(branch => branch.EveryCopy.Count > 0)
					.Select(branch => (Key: branch.Handler + " every copy", Value: Sorted(branch.EveryCopy)))
					.Concat(FieldReaders.HandlerBranches.SelectMany(branch => branch.Chains
						.Select((chain, index) => (Key: branch.Handler + " chain " + (index + 1), Value: string.Join(" ", chain)))))
					.ToDictionary(entry => entry.Key, entry => entry.Value, StringComparer.Ordinal));
		}

		// - the data shapes the read forms guard: an extractor that drops them would hide every finding
		private static readonly IReadOnlyDictionary<string, int> MeasuredHandlerShapes =
			new Dictionary<string, int>(StringComparer.Ordinal)
			{
				{ "selectattribute/attribute (repeated)", 6 },
				{ "selectattribute/excludeattribute (repeated)", 12 },
				{ "selectskill/@excludecategory", 5 },
				{ "selectskill/@skillcategory", 2 },
				{ "selectskill/@skillgroup", 2 },
				{ "selectskillgroup/@excludecategory", 2 },
			};

		[Fact]
		public void HandlerBlocksHaveTheMeasuredAttributesAndRepeats()
		{
			PinReport.AssertEqual("Attributes and repeated children per handler", MeasuredHandlerShapes,
				FieldReaders.AllHandlerFields
					.Where(field => field.Repeated || field.Tag.StartsWith(FieldReaders.AttributePrefix, StringComparison.Ordinal))
					.GroupBy(field => field.Handler + "/" + field.Tag + (field.Repeated ? " (repeated)" : ""),
						StringComparer.Ordinal)
					.ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal));
		}

		// - deliberately no allowlist: no block text names an earlier link today
		[Fact]
		public void NoChainPicksAnAbsentAttribute()
		{
			string[] crashing = FieldReaders.ChainsPickingAnAbsentAttribute(FieldReaders.AllHandlerFields,
				FieldReaders.HandlerBranches).ToArray();

			FailureReport.AssertNone("These blocks make the chain read a missing attribute", crashing);
		}

		// - a text test outside a chain would decide a branch the unread check never models
		[Fact]
		public void EveryTextTestIsAChainLink()
		{
			string[] unlinked = FieldReaders.HandlerBranches
				.SelectMany(branch => branch.UnlinkedTextTests.Select(site => branch.Handler + " " + site))
				.ToArray();

			FailureReport.AssertNoneInFull("The chain scan misses these OuterXml tests", unlinked);
		}

		// - a text test in a handler outside IndexedHandlers would escape the check above
		[Fact]
		public void EveryTextTestInTheConsumerLiesInAnIndexedBranch()
		{
			HashSet<string> covered = new HashSet<string>(
				FieldReaders.HandlerBranches.SelectMany(branch => branch.TextTestSites), StringComparer.Ordinal);

			string[] outside = FieldReaders.TextTestSitesIn(BonusVocabulary.HandlerConsumerFile,
					SourceCorpus.File(BonusVocabulary.HandlerConsumerFile).Source)
				.Where(site => !covered.Contains(site))
				.ToArray();

			FailureReport.AssertNoneInFull("These OuterXml tests lie outside every indexed handler branch", outside);
		}

		private static readonly IReadOnlyDictionary<string, string> MeasuredHandlerDispatch =
			new Dictionary<string, string>(StringComparer.Ordinal)
			{
				{ "addattribute/name", "MAG RES" },
				{ "selectskill/applytorating", "yes" },
				{ "selectskillgroup/applytorating", "yes" },
			};

		[Fact]
		public void EachIndexedHandlerDispatchesOnTheMeasuredValues()
		{
			PinReport.AssertEqual("Compared values per handler field", MeasuredHandlerDispatch,
				FieldReaders.HandlerBranches
					.SelectMany(branch => branch.Dispatch.Select(entry => (Key: branch.Handler + "/" + entry.Key, entry.Value)))
					.ToDictionary(entry => entry.Key, entry => Sorted(entry.Value), StringComparer.Ordinal));
		}

		private static string Sorted(IEnumerable<string> values)
		{
			return string.Join(" ", values.OrderBy(value => value, StringComparer.Ordinal));
		}

		// - deliberately no allowlist: every compared value matches today
		[Fact]
		public void EveryDispatchedHandlerValueMatchesAComparison()
		{
			string[] unhandled = FieldReaders.UnhandledHandlerValues(FieldReaders.AllHandlerFields,
					FieldReaders.HandlerBranches)
				.GroupBy(field => field.Entry + " = \"" + field.Value + "\"", StringComparer.Ordinal)
				.Select(group => group.Key + " ×" + group.Count())
				.OrderBy(line => line, StringComparer.Ordinal)
				.ToArray();

			FailureReport.AssertNone("No comparison in the branch matches", unhandled);
		}

		// - key "file text": a line number would break on every unrelated edit above it
		// - Commlink prints its matrix condition monitor under the bonus handler's name
		private static readonly IReadOnlyDictionary<string, int> KnownForeignHandlerLiterals =
			new Dictionary<string, int>(StringComparer.Ordinal)
			{
				{ "clsEquipment.cs \"conditionmonitor\"", 1 },
			};

		[Fact]
		public void NoLiteralOutsideItsBranchNamesAnIndexedHandler()
		{
			PinReport.AssertEqual("Handler literals outside their branch (extend the extraction?)",
				KnownForeignHandlerLiterals,
				FieldReaders.HandlerBranches
					.SelectMany(branch => FieldReaders.HandlerLiteralsOutsideBranch(NameLookups.AllLiterals, branch))
					.GroupBy(literal => literal.File + " \"" + literal.Text + "\"", StringComparer.Ordinal)
					.ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal));
		}

		[Fact]
		public void EveryFieldLiteralInABranchIsExtracted()
		{
			string[] missed = FieldReaders.HandlerBranches
				.SelectMany(branch => FieldReaders.UnextractedFields(branch, FieldReaders.AllHandlerFields
						.Where(field => field.Handler == branch.Handler).Select(field => field.Tag))
					.Select(field => branch.Handler + "/" + field))
				.ToArray();

			FailureReport.AssertNoneInFull("The indexer pattern misses", missed);
		}
	}
}
