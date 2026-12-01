namespace BlueDotBrigade.Weevil.Demo
{
	using System;
	using System.IO;

	/// <summary>
	/// The logs the tests read, copied to the test's output folder.
	/// </summary>
	internal static class TestData
	{
		/// <summary>
		/// A copy of Weevil's Tst/BlueDotBrigade.Weevil.Core-FeatureTests/.Daten/.Global/Droid.log.
		/// </summary>
		public static string DroidLogPath { get; } = Path.Combine(AppContext.BaseDirectory, "Data", "Droid.log");
	}
}
