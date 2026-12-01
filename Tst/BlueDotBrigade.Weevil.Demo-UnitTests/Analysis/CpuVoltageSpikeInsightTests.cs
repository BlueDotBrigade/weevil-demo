namespace BlueDotBrigade.Weevil.Demo.Analysis
{
	using BlueDotBrigade.Weevil.Data;
	using FluentAssertions;
	using Microsoft.VisualStudio.TestTools.UnitTesting;

	[TestClass]
	public class CpuVoltageSpikeInsightTests
	{
		[TestMethod]
		public void GivenDroidLog_WhenRefreshed_ThenTheSpikeAt114712NeedsAttention()
		{
			var insight = new CpuVoltageSpikeInsight();

			insight.Refresh(TestData.ReadDroidLog());

			insight.MetricValue.Should().Be("51.9");
			insight.MetricUnit.Should().Be("V");
			insight.IsAttentionRequired.Should().BeTrue();
			insight.RelatedLineNumbers.Should().Equal(220);
			insight.Details.Should().Contain("51.9 V at 11:47:12").And.Contain("at most 5.8 V");
		}

		[TestMethod]
		public void GivenReadingsWithinTheLimit_WhenRefreshed_ThenNothingNeedsAttention()
		{
			var insight = new CpuVoltageSpikeInsight();

			insight.Refresh(TestData.Records("[Diagnostics] Cpu1=15.8% Cpu1Voltage=2.4V", "[Diagnostics] Cpu1Voltage=10.0V, Cpu2=0.8%"));

			insight.MetricValue.Should().Be("10.0");
			insight.IsAttentionRequired.Should().BeFalse();
			insight.RelatedLineNumbers.Should().BeEmpty();
		}

		[TestMethod]
		public void GivenOnlySpikes_WhenRefreshed_ThenNoOtherReadingsAreDescribed()
		{
			var insight = new CpuVoltageSpikeInsight();

			insight.Refresh(TestData.Records("[Diagnostics] Cpu1Voltage=51.9V"));

			insight.IsAttentionRequired.Should().BeTrue();
			insight.Details.Should().NotContain("other readings");
		}

		[TestMethod]
		public void GivenOnlyZeroVolts_WhenRefreshed_ThenThePeaksTimeIsTheFirstReadings()
		{
			var insight = new CpuVoltageSpikeInsight();

			insight.Refresh(TestData.Records("[Diagnostics] Cpu1Voltage=0.0V", "[Diagnostics] Cpu1Voltage=0.0V"));

			insight.MetricValue.Should().Be("0.0");
			insight.Details.Should().Contain("at 12:00:00");
		}

		[TestMethod]
		public void GivenNoReadings_WhenRefreshed_ThenItSaysSo()
		{
			var insight = new CpuVoltageSpikeInsight();

			insight.Refresh(TestData.Records("[Core] Nothing to measure"));

			insight.MetricValue.Should().Be("0");
			insight.IsAttentionRequired.Should().BeFalse();
			insight.Details.Should().Be("No CPU voltage readings were found.");
		}

		[TestMethod]
		[DataRow("Cpu1Voltage=2.4V", true, 2.4)]
		[DataRow("x Cpu1Voltage=51.9V, Cpu2=0.8%", true, 51.9)]
		[DataRow("Cpu1Voltage=V", false, 0.0)]
		[DataRow("Cpu1Voltage=2.4", false, 0.0)]
		[DataRow("Cpu2Voltage=2.4V", false, 0.0)]
		public void GivenAReading_WhenRead_ThenItsVoltsAreFound(string content, bool isReading, double expected)
		{
			CpuVoltageSpikeInsight.TryReadVolts(content, out var volts).Should().Be(isReading);
			volts.Should().Be(expected);
		}

		[TestMethod]
		public void GivenAnInsightThatFoundASpike_WhenRefreshedWithoutOne_ThenItForgetsIt()
		{
			var insight = new CpuVoltageSpikeInsight();
			insight.Refresh(TestData.ReadDroidLog());

			insight.Refresh(RecordList.Empty);

			insight.IsAttentionRequired.Should().BeFalse();
			insight.RelatedLineNumbers.Should().BeEmpty();
		}
	}
}
