namespace BlueDotBrigade.Weevil.Demo.Analysis
{
	using System;
	using System.Collections.Immutable;
	using System.Linq;
	using BlueDotBrigade.Weevil.Data;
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
			insight.MetricUnit.Should().Be("Σ");
			insight.IsAttentionRequired.Should().BeTrue();

			// The fatal error that rebooted it, the operating system loading, and its peripherals found again.
			insight.RelatedLineNumbers.Should().Equal(214, 223, 268);
			insight.Details.Should().Contain("04:20").And.Contain("11:46:31").And.Contain("11:50:51");
		}

		[TestMethod]
		public void GivenFilterResultsThatStartWithTheOperatingSystemLoading_WhenRefreshed_ThenTheRebootIsCounted()
		{
			// The dashboard's Refresh button passes the filter's results, not the whole log.
			var results = TestData.ReadDroidLog().Where(record => record.LineNumber is 223 or 268).ToImmutableArray();
			var insight = new RebootsInsight();

			insight.Refresh(results);

			insight.MetricValue.Should().Be("1");
			insight.RelatedLineNumbers.Should().Equal(223, 268);
		}

		[TestMethod]
		public void GivenFilterResultsThatHideTheRecovery_WhenRefreshed_ThenItSaysNoRecoveryRecordAppears()
		{
			// A filter that keeps the reboot (lines 214, 223) but hides its recovery (line 268).
			var results = TestData.ReadDroidLog().Where(record => record.LineNumber is 214 or 223).ToImmutableArray();
			var insight = new RebootsInsight();

			insight.Refresh(results);

			insight.MetricValue.Should().Be("1");
			insight.RelatedLineNumbers.Should().Equal(214, 223);
			insight.Details.Should().Be("The droid rebooted 1 time(s). No recovery record appears in the selected records.");
		}

		[TestMethod]
		public void GivenARecoveryOfMoreThanAnHour_WhenRefreshed_ThenItsHoursAreShown()
		{
			ImmutableArray<IRecord> records = ImmutableArray.Create(
				Record(1, "12:00:00", "[Core] A record"),
				Record(2, "12:00:01", "[Core] Performing system reboot."),
				Record(3, "12:00:05", "[Core] Droid OS loading..."),
				Record(4, "13:05:31", "[Core] Peripheral discovery process complete. Peripherals=7"));
			var insight = new RebootsInsight();

			insight.Refresh(records);

			insight.Details.Should().Contain("took 01:05:30 to recover");
		}

		[TestMethod]
		public void GivenASecondRebootWithoutRecovery_WhenRefreshed_ThenTheFirstsRecoveryIsNotDescribed()
		{
			var insight = new RebootsInsight();

			insight.Refresh(TestData.Records(
				"[Core] A record",
				"[Core] Performing system reboot.",
				"[Core] Droid OS loading...",
				"[Core] Peripheral discovery process complete. Peripherals=7",
				"[Core] Performing system reboot.",
				"[Core] Droid OS loading..."));

			insight.MetricValue.Should().Be("2");
			insight.Details.Should().Contain("No recovery record appears in the selected records").And.NotContain("took");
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
		public void GivenARebootWithoutRecovery_WhenRefreshed_ThenItSaysNoRecoveryRecordAppears()
		{
			var insight = new RebootsInsight();

			insight.Refresh(TestData.Records("[Core] A record", "[Core] Droid OS loading... Version=32.16.8.12864"));

			insight.MetricValue.Should().Be("1");
			insight.RelatedLineNumbers.Should().Equal(2);
			insight.Details.Should().Contain("No recovery record appears in the selected records");
		}
	
		private static IRecord Record(int line, string time, string message)
		{
			var created = DateTime.ParseExact($"3050-09-30 {time}", "yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture);
			return new Record(line, created, SeverityType.Information, message);
		}
	}
}
