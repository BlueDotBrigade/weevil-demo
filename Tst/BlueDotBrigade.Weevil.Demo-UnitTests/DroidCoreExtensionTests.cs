namespace BlueDotBrigade.Weevil.Demo
{
	using System.Collections.Generic;
	using System.Collections.Immutable;
	using System.Globalization;
	using System.Linq;
	using BlueDotBrigade.Weevil.Analysis;
	using BlueDotBrigade.Weevil.Data;
	using BlueDotBrigade.Weevil.Demo.Analysis;
	using BlueDotBrigade.Weevil.Filter.Expressions.Regular;
	using BlueDotBrigade.Weevil.Navigation;
	using FluentAssertions;
	using Microsoft.VisualStudio.TestTools.UnitTesting;

	/// <remarks>
	/// The alias tests match each expression with Weevil's own <see cref="RegularExpression"/>, as its regular expression filter does.
	/// Weevil's alias expansion is internal to its Core, so the tests look an alias up by its name.
	/// </remarks>
	[TestClass]
	public class DroidCoreExtensionTests
	{
		private static IDictionary<string, string> Aliases => new DroidCoreExtension().GetFilterAliases(new ContextDictionary());

		[TestMethod]
		public void GivenWeevilsDefaultInsights_WhenInsightsAreRequested_ThenTheDroidsFollowThem()
		{
			ImmutableArray<IInsight> defaults = ImmutableArray.Create<IInsight>(new CriticalErrorsInsight(), new TimeGapInsight());

			ImmutableArray<IInsight> insights = new DroidCoreExtension().GetInsights(new ContextDictionary(), new TableOfContents(), defaults);

			insights.Take(2).Should().Equal(defaults);
			insights.Skip(2).Select(insight => insight.GetType()).Should().Equal(
				typeof(CpuVoltageSpikeInsight), typeof(RebootsInsight), typeof(PeakThreatLevelInsight), typeof(OfflinePeripheralsInsight));
		}

		[TestMethod]
		public void GivenTwoLogs_WhenInsightsAreRequested_ThenEachGetsItsOwn()
		{
			// An insight keeps the values it last found, so two open logs must not share one.
			var extension = new DroidCoreExtension();

			ImmutableArray<IInsight> first = extension.GetInsights(new ContextDictionary(), new TableOfContents(), ImmutableArray<IInsight>.Empty);
			ImmutableArray<IInsight> second = extension.GetInsights(new ContextDictionary(), new TableOfContents(), ImmutableArray<IInsight>.Empty);

			first.Should().HaveCount(4);
			first.Should().NotIntersectWith(second);
		}

		[TestMethod]
		public void GivenTheExtension_WhenRecordCountersAreRequested_ThenSeveritiesAreCounted()
		{
			new DroidCoreExtension().GetRecordCounters(new ContextDictionary()).Should().ContainSingle().Which.Should().BeOfType<SeverityMetrics>();
		}

		[TestMethod]
		[DataRow("#AllRecords", ".*")]
		[DataRow("#Warning", "@Severity=Warning")]
		[DataRow("#Critical", "@Severity=Critical")]
		public void GivenTheExtension_WhenAliasesAreRequested_ThenWeevilsOwnAreKept(string alias, string expression)
		{
			// Written out, rather than compared with the extension's own copy, so a changed expression fails here.
			Aliases.Should().Contain(alias, expression);
		}

		[TestMethod]
		public void GivenTheExtension_WhenAliasesAreRequested_ThenWeevilsAndTheDroidsAreReturned()
		{
			// A core extension's aliases replace Weevil's, so without its own a droid log would lose them.
			Aliases.Should().Contain(DroidCoreExtension.WeevilAliases).And.Contain(DroidCoreExtension.DroidAliases).And.HaveCount(9 + 5);
		}

		[TestMethod]
		public void GivenDroidLog_WhenMissionIsApplied_ThenTheDirectivesAreKept()
		{
			LinesKeptBy("#Mission").Should().Equal(1, 8, 15, 20, 65, 66, 272);
		}

		[TestMethod]
		public void GivenDroidLog_WhenThreatLevelIsApplied_ThenEachChangeOfLevelIsKept()
		{
			LinesKeptBy("#ThreatLevel").Should().Equal(115, 192, 196);
			ValuesOf("#ThreatLevel", "ThreatLevel").Should().Equal("Elevated", "High", "Critical");
		}

		[TestMethod]
		public void GivenDroidLog_WhenCpuVoltageIsApplied_ThenEachReadingIsKeptAsAValue()
		{
			LinesKeptBy("#CpuVoltage").Should().HaveCount(69);

			var readings = ValuesOf("#CpuVoltage", "Cpu1Voltage").Select(value => double.Parse(value, CultureInfo.InvariantCulture)).ToList();
			readings.Should().HaveCount(69);
			readings.Max().Should().Be(51.9);
			readings.Where(volts => volts != 51.9).Max().Should().Be(5.8);
		}

		[TestMethod]
		public void GivenDroidLog_WhenRebootIsApplied_ThenTheFatalErrorAndTheOperatingSystemLoadingAreKept()
		{
			LinesKeptBy("#Reboot").Should().Equal(214, 223);
		}

		[TestMethod]
		public void GivenDroidLog_WhenNoiseIsExcluded_ThenOnlyTheBusyComponentsAreHidden()
		{
			var noise = LinesKeptBy("#Noise").ToHashSet();

			var kept = TestData.ReadDroidLog().Where(record => !noise.Contains(record.LineNumber)).ToList();

			kept.Should().HaveCount(387 - 340, "StellarCartography writes 238 records and Diagnostics 102");
			kept.Should().NotContain(record => record.Content.Contains("[StellarCartography]") || record.Content.Contains("[Diagnostics]"));
		}

		[TestMethod]
		public void GivenTheDroidsAliases_WhenTheirExpressionsAreRead_ThenNoneContainsWeevilsOrOperator()
		{
			// Weevil splits a filter at each || before it replaces aliases, and again when it applies the filter.
			DroidCoreExtension.DroidAliases.Values.Should().NotContain(expression => expression.Contains("||"));
		}

		private static IEnumerable<int> LinesKeptBy(string alias)
		{
			var expression = new RegularExpression(Aliases[alias]);
			var content = new ContentBuffer();

			return TestData.ReadDroidLog().Where(record => expression.IsMatch(record, content)).Select(record => record.LineNumber).ToList();
		}

		private static IEnumerable<string> ValuesOf(string alias, string group)
		{
			// As Weevil's analyzers read a named group: they refuse a record where it matches twice.
			var expression = new RegularExpression(Aliases[alias]);

			return TestData.ReadDroidLog()
				.Select(record => expression.GetKeyValuePairs(record))
				.Where(values => values.ContainsKey(group))
				.Select(values => values[group])
				.ToList();
		}
	}
}
