namespace BlueDotBrigade.Weevil.Demo
{
	using System.IO;
	using System.Linq;
	using System.Reflection;
	using FluentAssertions;
	using Microsoft.VisualStudio.TestTools.UnitTesting;

	[TestClass]
	public class PluginAssemblyTests
	{
		private static readonly string[] WpfAssemblies = { "PresentationCore", "PresentationFramework", "WindowsBase", "System.Xaml" };

		[TestMethod]
		public void GivenThePluginAssembly_WhenItsReferencesAreListed_ThenNoneIsWpf()
		{
			// Weevil's CLI and PowerShell load plugins too, and they can't load WPF.
			Assembly plugin = Assembly.Load("BlueDotBrigade.Weevil.Demo");

			plugin.GetReferencedAssemblies()
				.Select(reference => reference.Name)
				.Should().NotIntersectWith(WpfAssemblies);
		}

		[TestMethod]
		public void GivenTheLocalPackage_WhenWeevilsApiIsLoaded_ThenItIsVersion3()
		{
			Assembly weevilCommon = typeof(IPlugin).Assembly;

			weevilCommon.GetName().Version!.Major.Should().Be(3);
		}

		[TestMethod]
		public void GivenTheTestData_WhenDroidLogIsRead_ThenItHas400Lines()
		{
			// 387 records, and 13 lines that continue the record above them.
			File.ReadAllLines(TestData.DroidLogPath).Should().HaveCount(400);
		}
	}
}
