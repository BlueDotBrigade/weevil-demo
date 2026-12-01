namespace BlueDotBrigade.Weevil.Demo.Analysis
{
	using FluentAssertions;
	using Microsoft.VisualStudio.TestTools.UnitTesting;

	[TestClass]
	public class RebootsInsightTests
	{
		[TestMethod]
		public void GivenDroidLog_WhenRefreshed_ThenOneRebootThatTookAbout4MinutesNeedsAttention()
		{
			var insight = new RebootsInsight();

			insight.Refresh(TestData.ReadDroidLog());

			insight.MetricValue.Should().Be("1");
			insight.IsAttentionRequired.Should().BeTrue();

			// The fatal error that rebooted it, the operating system loading, and its peripherals found again.
			insight.RelatedLineNumbers.Should().Equal(214, 223, 268);
			insight.Details.Should().Contain("04:20").And.Contain("11:46:31").And.Contain("11:50:51");
		}

		[TestMethod]
		public void GivenNoReboot_WhenRefreshed_ThenNothingNeedsAttention()
		{
			var insight = new RebootsInsight();

			insight.Refresh(TestData.Records("[Directives] Receiving new mission parameters", "[Core] Peripheral discovery process complete. Peripherals=7"));

			insight.MetricValue.Should().Be("0");
			insight.IsAttentionRequired.Should().BeFalse();
			insight.RelatedLineNumbers.Should().BeEmpty();
		}

		[TestMethod]
		public void GivenALogThatStartsWithTheDroidStarting_WhenRefreshed_ThenThatIsNotAReboot()
		{
			var insight = new RebootsInsight();

			insight.Refresh(TestData.Records("[Core] Droid OS loading... Version=32.16.8.12864", "[Core] Peripheral discovery process complete. Peripherals=7"));

			insight.MetricValue.Should().Be("0");
		}

		[TestMethod]
		public void GivenARebootWithoutRecovery_WhenRefreshed_ThenItSaysThePeripheralsWereNotFound()
		{
			var insight = new RebootsInsight();

			insight.Refresh(TestData.Records("[Core] A record", "[Core] Droid OS loading... Version=32.16.8.12864"));

			insight.MetricValue.Should().Be("1");
			insight.RelatedLineNumbers.Should().Equal(2);
			insight.Details.Should().Contain("had not found its peripherals again");
		}
	}
}
