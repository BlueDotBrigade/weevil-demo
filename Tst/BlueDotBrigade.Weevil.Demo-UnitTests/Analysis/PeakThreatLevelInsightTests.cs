namespace BlueDotBrigade.Weevil.Demo.Analysis
{
	using FluentAssertions;
	using Microsoft.VisualStudio.TestTools.UnitTesting;

	[TestClass]
	public class PeakThreatLevelInsightTests
	{
		[TestMethod]
		public void GivenDroidLog_WhenRefreshed_ThenCriticalAt114625NeedsAttention()
		{
			var insight = new PeakThreatLevelInsight();

			insight.Refresh(TestData.ReadDroidLog());

			insight.MetricValue.Should().Be("Critical");
			insight.MetricUnit.Should().BeEmpty();
			insight.IsAttentionRequired.Should().BeTrue();
			insight.RelatedLineNumbers.Should().Equal(196);
			insight.Details.Should().Contain("11:46:25");
		}

		[TestMethod]
		[DataRow("Elevated", false)]
		[DataRow("High", true)]
		[DataRow("Critical", true)]
		public void GivenAPeakLevel_WhenRefreshed_ThenHighOrCriticalNeedsAttention(string level, bool expected)
		{
			var insight = new PeakThreatLevelInsight();

			insight.Refresh(TestData.Records("[Security] Changing system threat level... Level=Elevated", $"[Security] Changing system threat level... Level={level}"));

			insight.MetricValue.Should().Be(level);
			insight.IsAttentionRequired.Should().Be(expected);
		}

		[TestMethod]
		public void GivenTheLevelFallsAndRisesAgain_WhenRefreshed_ThenThePeakIsWhenItWasFirstReached()
		{
			var insight = new PeakThreatLevelInsight();

			insight.Refresh(TestData.Records(
				"[Security] Changing system threat level... Level=High",
				"[Security] Changing system threat level... Level=Elevated",
				"[Security] Changing system threat level... Level=High"));

			insight.RelatedLineNumbers.Should().Equal(1);
		}

		[TestMethod]
		public void GivenNoChangeOfLevel_WhenRefreshed_ThenNothingNeedsAttention()
		{
			var insight = new PeakThreatLevelInsight();

			insight.Refresh(TestData.Records(
				"[Core] A record",
				"[Security] Changing system threat level... Level=Unknown",
				"[Security] Changing system threat level... Level=Higher",
				"[Power] BatteryLevel=Critical",
				"[Core] Level=High"));

			insight.MetricValue.Should().Be("None");
			insight.IsAttentionRequired.Should().BeFalse();
			insight.RelatedLineNumbers.Should().BeEmpty();
		}
	}
}
