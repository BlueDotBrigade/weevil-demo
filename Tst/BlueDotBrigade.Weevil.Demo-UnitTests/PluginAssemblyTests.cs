namespace BlueDotBrigade.Weevil.Demo
{
	using System;
	using System.IO;
	using System.Linq;
	using System.Reflection;
	using System.Runtime.Versioning;
	using FluentAssertions;
	using Microsoft.VisualStudio.TestTools.UnitTesting;

	/// <summary>
	/// Checks the plugin's assembly as a whole: Weevil's CLI and PowerShell load plugins too, and they can't load WPF.
	/// </summary>
	[TestClass]
	public class PluginAssemblyTests
	{
		private static readonly string[] WpfAssemblies = { "PresentationCore", "PresentationFramework", "WindowsBase", "System.Xaml" };

		private static Assembly Plugin => Assembly.Load("BlueDotBrigade.Weevil.Demo");

		[TestMethod]
		public void GivenThePluginAssembly_WhenItsTargetIsRead_ThenItIsNet10WithoutAPlatform()
		{
			// WPF needs a Windows target, such as net10.0-windows, which adds a TargetPlatformAttribute.
			TargetFrameworkAttribute? target = Plugin.GetCustomAttribute<TargetFrameworkAttribute>();

			target.Should().NotBeNull();
			target!.FrameworkName.Should().Be(".NETCoreApp,Version=v10.0");
			Plugin.GetCustomAttribute<TargetPlatformAttribute>().Should().BeNull();
		}

		[TestMethod]
		public void GivenThePluginAssembly_WhenItsReferencesAreListed_ThenNoneIsWpf()
		{
			Plugin.GetReferencedAssemblies()
				.Select(reference => reference.Name)
				.Should().NotIntersectWith(WpfAssemblies);
		}

		[TestMethod]
		public void GivenTheWeevilPackage_WhenItsApiIsLoaded_ThenItIsVersion3()
		{
			Version? version = typeof(IPlugin).Assembly.GetName().Version;

			version.Should().NotBeNull();
			version!.Major.Should().Be(3);
		}

		[TestMethod]
		public void GivenTheTestData_WhenDroidLogIsRead_ThenItHas400Lines()
		{
			// 387 records, and 13 lines that continue the record above them.
			File.ReadAllLines(TestData.DroidLogPath).Should().HaveCount(400);
		}
	}
}
