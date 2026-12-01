namespace BlueDotBrigade.Weevil.Demo
{
	using System.IO;
	using FluentAssertions;
	using Microsoft.VisualStudio.TestTools.UnitTesting;

	/// <summary>
	/// Checks that Weevil's own <see cref="PluginFactory"/> chooses the droid plugin from its Plugins folder.
	/// </summary>
	/// <remarks>
	/// Weevil's built-in TSV plugin reads Droid.log too, and gives the same records: only the plugin Weevil chose tells them apart.
	/// </remarks>
	[TestClass]
	public class PluginFactoryTests
	{
		[TestMethod]
		public void GivenThePluginInWeevilsPluginsFolder_WhenDroidLogIsOpened_ThenWeevilChoosesTheDroidPlugin()
		{
			using var log = new TestLog();

			File.Exists(Path.Combine(PluginFactory.DirectoryPath, "BlueDotBrigade.Weevil.Demo.dll")).Should().BeTrue();

			new PluginFactory().Create(log.Path).GetType().FullName.Should().Be("BlueDotBrigade.Weevil.Demo.DroidPlugin");
		}

		[TestMethod]
		public void GivenThePluginInWeevilsPluginsFolder_WhenAnotherLogIsOpened_ThenWeevilChoosesItsOwnPlugin()
		{
			using var log = new TestLog();
			File.WriteAllText(log.Path, "2026-12-01 10:05:29.12345\t42\t7\tInfo\t[Network] Another application's log\n");

			new PluginFactory().Create(log.Path).GetType().FullName.Should().Be("BlueDotBrigade.Weevil.TsvPlugin");
		}
	}
}
