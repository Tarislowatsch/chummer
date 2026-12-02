using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Chummer.Tests.Kernel;
using Xunit;

namespace Chummer.Tests.Rulebook
{
	// - a code books.xml does not declare never matches an enabled book: the entry is unbuyable
	// - filter sites: frmSelectWeapon.cs:82, frmSelectArmorMod.cs:58, frmSelectProgramOption.cs:37
	// - deliberately no allowlist: the data is clean today
	public class BookReferenceTests : ContractTests<BookReferences.Contract>
	{
		protected override IReadOnlyDictionary<string, int> PinnedCases { get; } =
			new Dictionary<string, int>(StringComparer.Ordinal)
			{
				// - derivable: 27 top-level files minus the four carrying no <source>
				{ nameof(BookReferences.TopLevelRuleXmlFilesCitingBooks), 23 },
			};

		// - the data-side theory cannot notice books.xml quietly losing a code no entry cites
		// - the next entry to cite the lost code would then look like the defect
		[Fact]
		public void BookCodesFindsEveryDeclaredBook()
		{
			Assert.Equal(42, BookReferences.BookCodes.Count);
		}

		[Theory]
		[MemberData(nameof(BookReferences.TopLevelRuleXmlFilesCitingBooks), MemberType = typeof(BookReferences))]
		public void EverySourceCitesADeclaredBook(string xmlPath)
		{
			// Grouped by code: one dropped book is one problem, not hundreds of identical lines.
			var unknown = BookReferences
				.Undeclared(BookReferences.For(xmlPath), BookReferences.BookCodes)
				.GroupBy(reference => reference.Code, StringComparer.Ordinal)
				.OrderBy(group => group.Key, StringComparer.Ordinal)
				.ToArray();

			FailureReport.AssertNone(
				Path.GetFileName(xmlPath) + " cites " + unknown.Length
					+ " book code(s) that books.xml does not declare",
				unknown,
				group => "'" + group.Key + "' used by " + group.Count()
					+ " entries, e.g. '" + group.First().ItemName + "'");
		}
	}
}
