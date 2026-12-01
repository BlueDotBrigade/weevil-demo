namespace BlueDotBrigade.Weevil.Demo
{
	using System.Collections.Generic;
	using System.Linq;
	using System.Text.RegularExpressions;
	using BlueDotBrigade.Weevil.Data;
	using FluentAssertions;
	using Microsoft.VisualStudio.TestTools.UnitTesting;

	/// <summary>
	/// Checks the records each of <see cref="DroidCoreExtension"/>'s aliases keeps in Droid.log.
	/// </summary>
	/// <remarks>
	/// Weevil's filter is internal to its Core, so each expression is matched as Weevil's regular expression filter matches it:
	/// a case-sensitive <see cref="Regex"/> against each record's text.
	/// </remarks>
	[TestClass]
	public class DroidAliasesTests
	{
		private static IDictionary<string, string> Aliases => new DroidCoreExtension().GetFilterAliases(new ContextDictionary());

		[TestMethod]
		public void GivenDroidLog_WhenMissionIsApplied_ThenTheDirectivesAreKept()
		{
			LinesKeptBy("#Mission").Should().Equal(1, 8, 15, 20, 65, 66, 272);
		}

		[TestMethod]
		public void GivenDroidLog_WhenThreatLevelIsApplied_ThenEachChangeOfLevelIsKept()
		{
			LinesKeptBy("#ThreatLevel").Should().Equal(115, 192, 196);
			GroupValues("#ThreatLevel", "ThreatLevel").Should().Equal("Elevated", "High", "Critical");
		}

		[TestMethod]
		public void GivenDroidLog_WhenCpuVoltageIsApplied_ThenEachReadingIsKeptAsAValue()
		{
			LinesKeptBy("#CpuVoltage").Should().HaveCount(69);

			var readings = GroupValues("#CpuVoltage", "Cpu1Voltage").Select(value => double.Parse(value, System.Globalization.CultureInfo.InvariantCulture)).ToList();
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
			RecordList records = TestData.ReadDroidLog();
			var noise = new Regex(Aliases["#Noise"]);

			var kept = records.Where(record => !noise.IsMatch(record.Content)).ToList();

			kept.Should().HaveCount(387 - 340, "StellarCartography writes 238 records and Diagnostics 102");
			kept.Should().NotContain(record => record.Content.Contains("[StellarCartography]") || record.Content.Contains("[Diagnostics]"));
		}

		[TestMethod]
		[DataRow("#mission")]
		[DataRow("#THREATLEVEL")]
		public void GivenAnAliasInAnotherCase_WhenLookedUp_ThenItIsFound(string alias)
		{
			// Weevil compares aliases ignoring case.
			Aliases.Should().ContainKey(alias);
		}

		[TestMethod]
		public void GivenTheDroidsAliases_WhenTheirExpressionsAreRead_ThenNoneContainsWeevilsOrOperator()
		{
			// Weevil splits a filter at each || before it replaces aliases, and again when it applies the filter.
			DroidCoreExtension.DroidAliases.Values.Should().NotContain(expression => expression.Contains("||"));
		}

		[TestMethod]
		public void GivenTheExtension_WhenAliasesAreRequested_ThenWeevilsAndTheDroidsAreReturned()
		{
			Aliases.Keys.Should().BeEquivalentTo(DroidCoreExtension.WeevilAliases.Keys.Concat(DroidCoreExtension.DroidAliases.Keys));
		}

		private static IEnumerable<int> LinesKeptBy(string alias)
		{
			var expression = new Regex(Aliases[alias]);

			return TestData.ReadDroidLog().Where(record => expression.IsMatch(record.Content)).Select(record => record.LineNumber);
		}

		private static IEnumerable<string> GroupValues(string alias, string group)
		{
			var expression = new Regex(Aliases[alias]);

			return TestData.ReadDroidLog()
				.Select(record => expression.Match(record.Content))
				.Where(match => match.Success)
				.Select(match => match.Groups[group].Value);
		}
	}
}
