namespace BlueDotBrigade.Weevil.Demo.Data
{
	using System;
	using System.Globalization;
	using System.Linq;
	using BlueDotBrigade.Weevil.Analysis;
	using BlueDotBrigade.Weevil.Data;
	using FluentAssertions;
	using Microsoft.VisualStudio.TestTools.UnitTesting;

	[TestClass]
	public class DroidRecordParserTests
	{
		private const string RecordLine = "3050-09-30 11:26:12.10230\t1977\t1\tInfo\t[Directives] Receiving new mission parameters…";

		[TestMethod]
		public void GivenARecordLine_WhenParsed_ThenItsTimeIsRead()
		{
			new DroidRecordParser().TryParse(1, RecordLine, out IRecord record).Should().BeTrue();

			record.CreatedAt.Should().Be(new DateTime(3050, 9, 30, 11, 26, 12, DateTimeKind.Unspecified).AddTicks(1_023_000));

			// Not local or UTC: the time is the droid's, whatever the analyst's time zone.
			record.CreatedAt.Kind.Should().Be(DateTimeKind.Unspecified);
		}

		[TestMethod]
		[DataRow("3050-09-30 11:26:12.1", 1_000_000)]
		[DataRow("3050-09-30 11:26:12", 0)]
		public void GivenATimeWithFewerFractionalDigits_WhenParsed_ThenItIsStillARecord(string time, long fractionTicks)
		{
			// As Weevil's TSV parser reads them: such a line must not join the record above.
			var line = $"{time}\t1977\t1\tError\t[Core] A message";

			new DroidRecordParser().TryParse(1, line, out IRecord record).Should().BeTrue();

			record.CreatedAt.Should().Be(new DateTime(3050, 9, 30, 11, 26, 12).AddTicks(fractionTicks));
		}

		[TestMethod]
		public void GivenARecordLine_WhenParsed_ThenItKeepsTheLineAndItsNumber()
		{
			new DroidRecordParser().TryParse(42, RecordLine, out IRecord record).Should().BeTrue();

			record.LineNumber.Should().Be(42);
			record.Content.Should().Be(RecordLine);
		}

		[TestMethod]
		[DataRow("Trace", SeverityType.Verbose)]
		[DataRow("Debug", SeverityType.Debug)]
		[DataRow("Info", SeverityType.Information)]
		[DataRow("Warn", SeverityType.Warning)]
		[DataRow("Error", SeverityType.Error)]
		[DataRow("Fatal", SeverityType.Critical)]
		[DataRow("Warning", SeverityType.Warning)]
		[DataRow("Chatter", SeverityType.Information)]
		public void GivenASeverity_WhenParsed_ThenItIsWeevilsSeverity(string droidSeverity, SeverityType expected)
		{
			var line = $"3050-09-30 11:26:12.10230\t1977\t6940\t{droidSeverity}\t[Core] A message";

			new DroidRecordParser().TryParse(1, line, out IRecord record).Should().BeTrue();

			record.Severity.Should().Be(expected);
		}

		[TestMethod]
		[DataRow("1", true)]
		[DataRow("6940", false)]
		public void GivenAThread_WhenParsed_ThenOnlyTheMainThreadPlaysTheUiThread(string thread, bool expected)
		{
			var line = $"3050-09-30 11:26:12.10230\t1977\t{thread}\tInfo\t[Core] A message";

			new DroidRecordParser().TryParse(1, line, out IRecord record).Should().BeTrue();

			record.WasGeneratedByUi.Should().Be(expected);
		}

		[TestMethod]
		[DataRow("\tat IndustrialAutomation.AstroMechOs.Core.CpuManagement.Switch(Priority priority, Cpu primaryCpu)")]
		[DataRow("\t--- End of stack trace from previous location where exception was thrown ---")]
		[DataRow("\tFastCacheSize=4098TB,")]
		[DataRow("")]
		[DataRow("3050-09-30 11:26:12.10230\t1977\t1\tInfo")]
		[DataRow("11:26:12.10230\t1977\t1\tInfo\t[Core] The time has no date")]
		[DataRow("3050-13-30 11:26:12.10230\t1977\t1\tInfo\t[Core] There is no 13th month")]
		[DataRow("3050-09-30 11:26:12.10230\tR2\t1\tInfo\t[Core] The process is not a number")]
		[DataRow("3050-09-30 11:26:12.10230\t1977\t-1\tInfo\t[Core] The thread is not a number")]
		public void GivenALineThatIsNotARecord_WhenParsed_ThenItIsRejected(string line)
		{
			new DroidRecordParser().TryParse(1, line, out IRecord record).Should().BeFalse();

			Record.IsGenuine(record).Should().BeFalse();
		}

		[TestMethod]
		[DataRow("ar-SA")]
		[DataRow("th-TH")]
		[DataRow("fr-FR")]
		public void GivenAnotherCulture_WhenParsed_ThenTheTimeIsTheSame(string cultureName)
		{
			CultureInfo original = CultureInfo.CurrentCulture;

			try
			{
				CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(cultureName);

				new DroidRecordParser().TryParse(1, RecordLine, out IRecord record).Should().BeTrue();

				record.CreatedAt.Should().Be(new DateTime(3050, 9, 30, 11, 26, 12).AddTicks(1_023_000));
			}
			finally
			{
				CultureInfo.CurrentCulture = original;
			}
		}

		[TestMethod]
		public void GivenNoContent_WhenParsed_ThenItIsRefused()
		{
			Action parse = () => new DroidRecordParser().TryParse(1, null!, out _);

			parse.Should().Throw<ArgumentNullException>();
		}

		[TestMethod]
		public void GivenDroidLog_WhenRead_ThenItHas387RecordsWithTimes()
		{
			RecordList records = TestData.ReadDroidLog();

			records.Should().HaveCount(387);
			records.Should().OnlyContain(record => record.HasCreationTime);
		}

		[TestMethod]
		public void GivenDroidLog_WhenRead_ThenItsSeveritiesAreCounted()
		{
			TestData.ReadDroidLog()
				.GroupBy(record => record.Severity)
				.ToDictionary(group => group.Key, group => group.Count())
				.Should().BeEquivalentTo(new System.Collections.Generic.Dictionary<SeverityType, int>
				{
					[SeverityType.Verbose] = 338,
					[SeverityType.Debug] = 6,
					[SeverityType.Information] = 37,
					[SeverityType.Warning] = 1,
					[SeverityType.Error] = 4,
					[SeverityType.Critical] = 1,
				});
		}

		[TestMethod]
		public void GivenDroidLog_WhenRead_ThenTheStackTraceIsPartOfTheFailoverExceptionRecord()
		{
			RecordList records = TestData.ReadDroidLog();

			IRecord failover = records.Single(record => record.Content.Contains("FailoverException", StringComparison.Ordinal));

			failover.LineNumber.Should().Be(201);
			failover.IsMultiLine.Should().BeTrue();
			failover.Content.Split("\r\n").Should().HaveCount(11, "the record's line is followed by 10 lines of its stack trace");
			failover.Content.Should().EndWith("at IndustrialAutomation.AstroMechOs.Core.CpuManagement.Switch(Priority priority, Cpu primaryCpu) in C:\\392f781bc6d0907\\CpuManagement.cs:line 143");
			records[records.IndexOf(failover) + 1].LineNumber.Should().Be(212);
		}

		[TestMethod]
		public void GivenDroidLog_WhenRead_ThenTheDatabanksIndentedLinesArePartOfItsRecord()
		{
			IRecord databank = TestData.ReadDroidLog().Single(record => record.LineNumber == 226);

			databank.IsMultiLine.Should().BeTrue();
			databank.Content.Split("\r\n").Should().HaveCount(4);
			databank.Content.Should().EndWith("LongTermMemory=2048PB");
		}

		[TestMethod]
		public void GivenDroidLog_WhenRead_Then13LinesContinueTheRecordAboveThem()
		{
			TestData.ReadDroidLog().Sum(record => record.Content.Split("\r\n").Length - 1).Should().Be(13);
		}

		[TestMethod]
		public void GivenDroidLog_WhenCriticalErrorsRefreshes_ThenItReportsTheFatalErrorAt114631()
		{
			var insight = new CriticalErrorsInsight();

			insight.Refresh(TestData.ReadDroidLog());

			insight.IsAttentionRequired.Should().BeTrue();
			insight.MetricValue.Should().Be("1");
			insight.Details.Should().Contain("11:46:31");
			insight.RelatedLineNumbers.Should().Equal(214);
		}
	}
}
