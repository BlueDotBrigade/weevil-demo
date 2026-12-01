namespace BlueDotBrigade.Weevil.Demo
{
	using System;
	using System.IO;

	/// <summary>
	/// A file that exists for one test.
	/// </summary>
	internal sealed class TempFile : IDisposable
	{
		private TempFile(string path)
		{
			this.Path = path;
		}

		public string Path { get; }

		public static TempFile WithText(string text) => WithBytes(System.Text.Encoding.UTF8.GetBytes(text));

		public static TempFile WithBytes(byte[] content)
		{
			var path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"WeevilDemo-{Guid.NewGuid():N}.log");
			File.WriteAllBytes(path, content);
			return new TempFile(path);
		}

		public void Dispose()
		{
			File.Delete(this.Path);
		}
	}
}
