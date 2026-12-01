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
		public void GivenTheExtension_WhenRecordCountersAreRequested_ThenSeveritiesAreCounted()
		{
			new DroidCoreExtension().GetRecordCounters(new ContextDictionary()).Should().ContainSingle().Which.Should().BeOfType<SeverityMetrics>();
		}
	}
}
