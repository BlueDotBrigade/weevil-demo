namespace BlueDotBrigade.Weevil.Demo
{
	using System;
	using System.IO;

	/// <summary>
	/// A copy of Droid.log in a folder of its own, because Weevil saves an index and a sidecar beside a log it opens.
	/// </summary>
	internal sealed class TestLog : IDisposable
	{
		private readonly string _folder;

		public TestLog()
		{
			_folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"WeevilDemo-{Guid.NewGuid():N}");
			Directory.CreateDirectory(_folder);
			this.Path = System.IO.Path.Combine(_folder, "Droid.log");
			File.Copy(System.IO.Path.Combine(AppContext.BaseDirectory, "Data", "Droid.log"), this.Path);
		}

		public string Path { get; }

		public void Dispose()
		{
			Directory.Delete(_folder, recursive: true);
		}
	}
}
