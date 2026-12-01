namespace BlueDotBrigade.Weevil.Demo
{
	using System;
	using System.Collections.Immutable;
	using System.Globalization;
	using System.IO;
	using BlueDotBrigade.Weevil.Data;
	using BlueDotBrigade.Weevil.Demo.Data;
	using FluentAssertions;

	/// <summary>
	/// The logs the tests read, copied to the test's output folder.
	/// </summary>
	internal static class TestData
	{
		/// <summary>
		/// A copy of Weevil's Tst/BlueDotBrigade.Weevil.Core-FeatureTests/.Daten/.Global/Droid.log.
		/// </summary>
		public static string DroidLogPath { get; } = Path.Combine(AppContext.BaseDirectory, "Data", "Droid.log");

		private static readonly Lazy<ImmutableArray<IRecord>> DroidRecords = new Lazy<ImmutableArray<IRecord>>(() => ReadWithDroidParser(DroidLogPath));

		/// <summary>
		/// Droid.log's records, as Weevil reads them with the droid plugin's parser.
		/// </summary>
		public static RecordList ReadDroidLog() => DroidRecords.Value;

		/// <summary>
		/// Records made from droid log lines, each given only its message: the time is a second after the one before.
		/// </summary>
		public static RecordList Records(params string[] messages)
		{
			var parser = new DroidRecordParser();
			ImmutableArray<IRecord>.Builder records = ImmutableArray.CreateBuilder<IRecord>();
			var time = new DateTime(3050, 9, 30, 12, 0, 0);

			for (var i = 0; i < messages.Length; i++)
			{
				var line = $"{time.AddSeconds(i).ToString(DroidRecordParser.TimeFormat, CultureInfo.InvariantCulture)}\t1977\t2\tInfo\t{messages[i]}";
				parser.TryParse(i + 1, line, out IRecord record).Should().BeTrue();
				records.Add(record);
			}

			return records.ToImmutable();
		}

		/// <summary>
		/// Reads a log with the droid's parser, as Weevil does: a line the parser doesn't accept as a record is joined to the record above it.
		/// </summary>
		/// <remarks>
		/// Weevil's own reader, MultilineRecordParser, is internal to Weevil's Core, which is not packaged for plugins.
		/// So the tests follow the rule it applies. The records keep their text as strings, as Weevil's do in memory mode.
		/// Unlike Weevil, which gives up when none of a log's first 256 lines is a record, it reads on: Droid.log's first line is a record.
		/// </remarks>
		public static ImmutableArray<IRecord> ReadWithDroidParser(string path)
		{
			var parser = new DroidRecordParser();
			ImmutableArray<IRecord>.Builder records = ImmutableArray.CreateBuilder<IRecord>();
			IRecord? current = null;
			var lineNumber = 0;

			foreach (var line in File.ReadLines(path))
			{
				lineNumber++;

				if (parser.TryParse(lineNumber, line, out IRecord record))
				{
					if (current != null)
					{
						records.Add(current);
					}

					current = record;
				}
				else if (current != null)
				{
					// As Weevil joins a continuation line to the record above.
					current = new Record(current.LineNumber, current.CreatedAt, current.Severity, current.Content + "\r\n" + line, isMultiLine: true, current.WasGeneratedByUi);
				}
			}

			if (current != null)
			{
				records.Add(current);
			}

			return records.ToImmutable();
		}
	}
}
