namespace BlueDotBrigade.Weevil.Demo
{
	using System.Collections.Immutable;
	using BlueDotBrigade.Weevil.Analysis;
	using BlueDotBrigade.Weevil.Navigation;
	using FluentAssertions;
	using Microsoft.VisualStudio.TestTools.UnitTesting;

	[TestClass]
	public class DroidCoreExtensionTests
	{
		[TestMethod]
		public void GivenWeevilsDefaultInsights_WhenInsightsAreRequested_ThenTheyAreReturned()
		{
			ImmutableArray<IInsight> defaults = ImmutableArray.Create<IInsight>(new CriticalErrorsInsight(), new TimeGapInsight());

			ImmutableArray<IInsight> insights = new DroidCoreExtension().GetInsights(new ContextDictionary(), new TableOfContents(), defaults);

			insights.Should().Equal(defaults);
		}

		[TestMethod]
		[DataRow("#AllRecords", ".*")]
		[DataRow("#Critical", "@Severity=Critical")]
		[DataRow("#Warning", "@Severity=Warning")]
		public void GivenTheExtension_WhenAliasesAreRequested_ThenWeevilsOwnAreKept(string alias, string expression)
		{
			// A core extension's aliases replace Weevil's, so without these a droid log would lose them.
			new DroidCoreExtension().GetFilterAliases(new ContextDictionary()).Should().Contain(alias, expression);
		}

		[TestMethod]
		public void GivenTheExtension_WhenRecordCountersAreRequested_ThenSeveritiesAreCounted()
		{
			new DroidCoreExtension().GetRecordCounters(new ContextDictionary()).Should().ContainSingle().Which.Should().BeOfType<SeverityMetrics>();
		}
	}
}
