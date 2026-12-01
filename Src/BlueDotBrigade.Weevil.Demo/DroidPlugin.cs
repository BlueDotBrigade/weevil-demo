namespace BlueDotBrigade.Weevil.Demo
{
	using System;
	using System.Collections.Generic;
	using System.ComponentModel.Composition;
	using System.IO;
	using System.Text;
	using BlueDotBrigade.Weevil.Analysis;
	using BlueDotBrigade.Weevil.Data;
	using BlueDotBrigade.Weevil.Demo.Data;
	using BlueDotBrigade.Weevil.IO;

	/// <summary>
	/// A Weevil plugin for an astromech droid's log.
	/// </summary>
	/// <remarks>
	/// Weevil finds the plugin through <see cref="ExportAttribute"/>, in the assemblies directly in its plugin folder,
	/// and asks each plugin, before its own, whether it reads a log.
	/// </remarks>
	[Export(typeof(IPlugin))]
	public sealed class DroidPlugin : IPlugin
	{
		/// <summary>
		/// How much of the log is read to recognise it: enough for its first line.
		/// </summary>
		internal const int CharactersToRead = 4096;

		/// <summary>
		/// The droid's components. A droid log's first line is written by one of them.
		/// </summary>
		private static readonly string[] Components =
		{
			"[Analysis]", "[Audio]", "[Core]", "[Databank]", "[Diagnostics]", "[Directives]", "[ScompLink]", "[Security]", "[StellarCartography]",
		};

		/// <inheritdoc />
		public string Name => GetType().Assembly.FullName ?? nameof(DroidPlugin);

		/// <inheritdoc />
		public bool CanShowDashboard => false;

		/// <inheritdoc />
		/// <remarks>
		/// Recognises a droid log from its first line, as Weevil's own TSV plugin does: the droid's format, written by one of its components.
		/// Reads only the start of the log, and keeps no state: Weevil may ask about many logs at once.
		/// </remarks>
		public bool CheckCompatibility(string sourceFilePath)
		{
			ArgumentException.ThrowIfNullOrWhiteSpace(sourceFilePath);

			string firstLine;

			try
			{
				firstLine = ReadFirstLine(sourceFilePath);
			}
			catch (Exception e) when (e is IOException or UnauthorizedAccessException)
			{
				// A log that can't be read is not recognised.
				return false;
			}

			return IsDroidLine(firstLine);
		}

		/// <inheritdoc />
		public void ShowDashboard(Version weevilVersion, IEngine engine, IInsight[] insights)
		{
			// Weevil's own dashboard shows the plugin's insights, so the plugin needs no window, and no WPF.
			throw new NotSupportedException("The droid plugin has no dashboard of its own: Weevil's dashboard shows its insights.");
		}

		/// <inheritdoc />
		public ICoreExtension GetExtension(string sourceFilePath)
		{
			return new DroidCoreExtension();
		}

		/// <inheritdoc />
		public IList<string> GetDefaultInclusiveHistory()
		{
			return new List<string>();
		}

		/// <inheritdoc />
		public IList<string> GetDefaultExclusiveHistory()
		{
			return new List<string>();
		}

		internal static bool IsDroidLine(string line)
		{
			if (DroidRecordParser.TryReadFields(line, out _, out _, out _, out Range message))
			{
				ReadOnlySpan<char> text = line.AsSpan()[message];

				foreach (var component in Components)
				{
					if (text.StartsWith(component, StringComparison.Ordinal))
					{
						return true;
					}
				}
			}

			return false;
		}

		private static string ReadFirstLine(string sourceFilePath)
		{
			// Opened as Weevil opens a log: the application writing it may go on writing, renaming or deleting it.
			using FileStream log = FileHelper.Open(sourceFilePath);
			using var reader = new StreamReader(log, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);

			var buffer = new char[CharactersToRead];
			var length = reader.ReadBlock(buffer, 0, buffer.Length);
			ReadOnlySpan<char> start = buffer.AsSpan(0, length);

			var end = start.IndexOfAny('\r', '\n');
			return (end >= 0 ? start[..end] : start).ToString();
		}
	}
}
