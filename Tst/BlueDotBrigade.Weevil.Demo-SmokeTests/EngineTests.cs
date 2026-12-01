namespace BlueDotBrigade.Weevil.Demo
{
	using System.Linq;
	using BlueDotBrigade.Weevil.Analysis;
	using BlueDotBrigade.Weevil.Data;
	using BlueDotBrigade.Weevil.Filter;
	using FluentAssertions;
	using Microsoft.VisualStudio.TestTools.UnitTesting;

	/// <summary>
	/// Opens Droid.log with Weevil's engine, as Weevil's window, CLI and PowerShell do, with the droid plugin in its Plugins folder.
	/// </summary>
	[TestClass]
	public class EngineTests
	{
		[TestMethod]
		public void GivenDroidLog_WhenOpened_ThenItHas387RecordsWithTimesAndSeverities()
		{
			using var log = new TestLog();
			using IEngine engine = Engine.UsingPath(log.Path).Open();

			engine.Records.Should().HaveCount(387);
			engine.Records.Should().OnlyContain(record => record.HasCreationTime);
			engine.Records.Count(record => record.Severity == SeverityType.Critical).Should().Be(1);
			engine.Records.Single(record => record.LineNumber == 201).IsMultiLine.Should().BeTrue();
		}

		[TestMethod]
		[DataRow("CPU Voltage Spike", "51.9", new[] { 220 })]
		[DataRow("Reboots", "1", new[] { 214, 223, 268 })]
		[DataRow("Peak Threat Level", "Critical", new[] { 196 })]
		[DataRow("Offline Peripherals", "3", new[] { 247, 255, 269 })]
		[DataRow("Critical Errors", "1", new[] { 214 })]
		public void GivenDroidLog_WhenOpened_ThenWeevilsDashboardHasTheInsight(string title, string value, int[] lines)
		{
			using var log = new TestLog();
			using IEngine engine = Engine.UsingPath(log.Path).Open();

			// As Weevil's window gets the dashboard's insights, and as its Refresh button refreshes them: with the filter's results, here all records.
			IInsight insight = engine.Analyzer.GetInsights().Single(candidate => candidate.Title == title);
			insight.Refresh(engine.Filter.Results);

			insight.MetricValue.Should().Be(value);
			insight.IsAttentionRequired.Should().BeTrue();
			insight.RelatedLineNumbers.Should().Equal(lines);
		}

		[TestMethod]
		[DataRow("#ThreatLevel", null, new[] { 115, 192, 196 })]
		[DataRow("#Reboot", null, new[] { 214, 223 })]
		[DataRow("#Critical", null, new[] { 214 })]
		[DataRow("#ThreatLevel||#Reboot", null, new[] { 115, 192, 196, 214, 223 })]
		[DataRow("#Mission", "#Noise", new[] { 1, 8, 15, 20, 65, 66, 272 })]
		public void GivenDroidLog_WhenFilteredWithAnAlias_ThenWeevilKeepsItsRecords(string include, string? exclude, int[] expected)
		{
			using var log = new TestLog();
			using IEngine engine = Engine.UsingPath(log.Path).Open();

			engine.Filter.Apply(FilterType.RegularExpression, new FilterCriteria(include, exclude));

			engine.Filter.Results.Select(record => record.LineNumber).Should().Equal(expected);
		}
	}
}
