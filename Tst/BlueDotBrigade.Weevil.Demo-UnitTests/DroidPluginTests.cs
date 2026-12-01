namespace BlueDotBrigade.Weevil.Demo
{
	using System;
	using System.ComponentModel.Composition.Hosting;
	using System.IO;
	using System.Linq;
	using System.Text;
	using System.Threading.Tasks;
	using BlueDotBrigade.Weevil.Demo.Data;
	using FluentAssertions;
	using Microsoft.VisualStudio.TestTools.UnitTesting;

	[TestClass]
	public class DroidPluginTests
	{
		[TestMethod]
		public void GivenThePluginAssembly_WhenMefComposesIt_ThenItExportsTheDroidPlugin()
		{
			// As Weevil's PluginFactory finds plugins: an AssemblyCatalog per assembly in its plugin folder.
			using var catalog = new AssemblyCatalog(typeof(DroidPlugin).Assembly);
			using var container = new CompositionContainer(catalog);

			container.GetExportedValues<IPlugin>().Should().ContainSingle().Which.Should().BeOfType<DroidPlugin>();
		}

		[TestMethod]
		public void GivenDroidLog_WhenCompatibilityIsChecked_ThenThePluginReadsIt()
		{
			new DroidPlugin().CheckCompatibility(TestData.DroidLogPath).Should().BeTrue();
		}

		[TestMethod]
		public void GivenTheFirst64KbOfDroidLog_WhenCompatibilityIsChecked_ThenThePluginReadsIt()
		{
			// For a log in a zip, Weevil's Open As dialog checks a copy of only its first 64 KB.
			var start = File.ReadAllBytes(TestData.DroidLogPath).Take(64 * 1024).ToArray();
			using TempFile log = TempFile.WithBytes(start);

			new DroidPlugin().CheckCompatibility(log.Path).Should().BeTrue();
		}

		[TestMethod]
		public void GivenDroidLogWithAByteOrderMark_WhenCompatibilityIsChecked_ThenThePluginReadsIt()
		{
			var content = Encoding.UTF8.GetPreamble().Concat(File.ReadAllBytes(TestData.DroidLogPath)).ToArray();
			using TempFile log = TempFile.WithBytes(content);

			new DroidPlugin().CheckCompatibility(log.Path).Should().BeTrue();
		}

		[TestMethod]
		[DataRow("3050-09-30 11:26:12.10230\t1977\t1\tInfo\t[Network] Another application's log, in the same format\n", DisplayName = "Another application's component")]
		[DataRow("2026-12-01 10:05:29.12345\t42\t7\tInfo\tNo component\n", DisplayName = "No component")]
		[DataRow("2026-12-01 10:05:29,123 INFO [Core] A log4net line\n", DisplayName = "Another format")]
		[DataRow("Plain text, then a droid line\n3050-09-30 11:26:12.10230\t1977\t1\tInfo\t[Directives] Receiving new mission parameters\n", DisplayName = "Droid line after the first")]
		[DataRow("", DisplayName = "Empty file")]
		public void GivenAnotherLog_WhenCompatibilityIsChecked_ThenThePluginLeavesIt(string content)
		{
			using TempFile log = TempFile.WithText(content);

			new DroidPlugin().CheckCompatibility(log.Path).Should().BeFalse();
		}

		[TestMethod]
		public void GivenABinaryFile_WhenCompatibilityIsChecked_ThenThePluginLeavesIt()
		{
			var bytes = new byte[100_000];
			new Random(1977).NextBytes(bytes);
			using TempFile log = TempFile.WithBytes(bytes);

			new DroidPlugin().CheckCompatibility(log.Path).Should().BeFalse();
		}

		[TestMethod]
		public void GivenAMissingFile_WhenCompatibilityIsChecked_ThenThePluginLeavesIt()
		{
			// Takes about 2 s: Weevil's FileHelper.Open, which the plugin opens logs with as Weevil does, retries for that long.
			var missing = Path.Combine(Path.GetTempPath(), $"WeevilDemo-{Guid.NewGuid():N}.log");

			new DroidPlugin().CheckCompatibility(missing).Should().BeFalse();
		}

		[TestMethod]
		public void GivenAFirstLineLongerThanWhatIsRead_WhenCompatibilityIsChecked_ThenThePluginReadsItsStart()
		{
			var line = "3050-09-30 11:26:12.10230\t1977\t1\tInfo\t[Core] " + new string('x', DroidPlugin.CharactersToRead * 4) + "\n";
			using TempFile log = TempFile.WithText(line);

			new DroidPlugin().CheckCompatibility(log.Path).Should().BeTrue();
		}

		[TestMethod]
		public void GivenManyLogsAtOnce_WhenCompatibilityIsChecked_ThenEachAnswerIsTheSame()
		{
			// Weevil may ask one plugin about several logs on several threads at once, so it keeps no state between calls.
			var plugin = new DroidPlugin();
			using TempFile other = TempFile.WithText("Not a droid log\n");

			var answers = new bool[200];
			Parallel.For(0, answers.Length, i =>
			{
				var path = i % 2 == 0 ? TestData.DroidLogPath : other.Path;
				answers[i] = plugin.CheckCompatibility(path) == (i % 2 == 0);
			});

			answers.Should().OnlyContain(isExpected => isExpected);
		}

		[TestMethod]
		public void GivenDroidLog_WhenTheExtensionIsRequested_ThenItUsesTheDroidParser()
		{
			ICoreExtension extension = new DroidPlugin().GetExtension(TestData.DroidLogPath);

			extension.Should().BeOfType<DroidCoreExtension>();
			extension.GetRecordParser().Should().BeOfType<DroidRecordParser>();
		}

		[TestMethod]
		public void GivenThePlugin_WhenItsDashboardIsChecked_ThenWeevilsOwnDashboardIsUsed()
		{
			new DroidPlugin().CanShowDashboard.Should().BeFalse();
		}

		[TestMethod]
		[DataRow(null)]
		[DataRow("")]
		[DataRow("   ")]
		public void GivenNoPath_WhenCompatibilityIsChecked_ThenItIsRefused(string? path)
		{
			Action check = () => new DroidPlugin().CheckCompatibility(path!);

			check.Should().Throw<ArgumentException>();
		}

		[TestMethod]
		public void GivenDroidLogInUtf16_WhenCompatibilityIsChecked_ThenThePluginReadsIt()
		{
			var content = Encoding.Unicode.GetPreamble().Concat(Encoding.Unicode.GetBytes(File.ReadAllText(TestData.DroidLogPath))).ToArray();
			using TempFile log = TempFile.WithBytes(content);

			new DroidPlugin().CheckCompatibility(log.Path).Should().BeTrue();
		}
	}
}
