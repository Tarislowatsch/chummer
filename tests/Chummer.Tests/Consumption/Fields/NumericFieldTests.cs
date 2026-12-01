using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Chummer.Tests.Domain;
using Chummer.Tests.Kernel;
using Xunit;

namespace Chummer.Tests.Consumption.Fields
{
	// - an unguarded Convert on a bad value closes the app, nothing upstream catches it
	// - inside a Create's empty catch the same value turns into 0 without a word
	// - the .xsd files type most of these fields as plain strings
	public class NumericFieldTests : ContractTests<NumericFields.Contract>
	{
		protected override IReadOnlyDictionary<string, int> PinnedCases { get; } =
			new Dictionary<string, int>(StringComparer.Ordinal)
			{
				{ nameof(NumericFields.Entities), 16 },
				{ nameof(NumericFields.PackEntities), 15 },
			};

		[Theory]
		[MemberData(nameof(NumericFields.Entities), MemberType = typeof(NumericFields))]
		public void EveryValueACreateConvertsParsesAsItsType(string entity)
		{
			AssertConvertible(NumericFields.CheckFor(entity));
		}

		[Theory]
		[MemberData(nameof(NumericFields.PackEntities), MemberType = typeof(NumericFields))]
		public void EveryPackValueACreateConvertsParsesAsItsType(string packPath, string entity)
		{
			AssertConvertible(NumericFields.PackCheckFor(packPath, entity));
		}

		private static void AssertConvertible(NumericFields.NumericFieldCheck check)
		{
			string entity = check.Entity;

			// Grouped by field: one bad copy-paste tends to repeat across entries.
			var unconvertible = check.Unconvertible
				.GroupBy(value => value.Field.Path + " as " + value.Field.Conversion, StringComparer.Ordinal)
				.OrderBy(group => group.Key, StringComparer.Ordinal)
				.ToArray();

			FailureReport.AssertNone(
				Path.GetFileName(check.FilePath) + " has " + entity + " values that "
					+ EntityTypes.Named(entity).ClassName + ".Create cannot convert",
				unconvertible,
				group => "<" + group.Key + "> fails on " + group.Count() + " entries, e.g. '"
					+ group.First().ItemName + "' = \"" + group.First().Value + "\"");
		}

		// - a scan gone blind reads zero fields and turns every case above green
		// - bumping the number is only correct for a deliberately added conversion
		[Fact]
		public void CreateMethodsConvertTheMeasuredFieldCount()
		{
			Assert.Equal(65, NumericFields.ConvertedFields.Values.Sum(fields => fields.Count));		}

		[Fact]
		public void EveryDivertedValueStillNamesAConvertedField()
		{
			Assert.Empty(NumericFields.StaleDivertedValueKeys());
		}

		[Fact]
		public void EveryConvertingCreateIsReachedByARule()
		{
			Assert.Empty(NumericFields.ClassesWithoutAnEntity());
		}
	}
}
