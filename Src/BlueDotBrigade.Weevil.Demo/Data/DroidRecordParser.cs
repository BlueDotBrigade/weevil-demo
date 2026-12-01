namespace BlueDotBrigade.Weevil.Demo.Data
{
	using System;
	using System.Globalization;
	using BlueDotBrigade.Weevil.Data;

	/// <summary>
	/// Reads a record from a line of a droid's log: its time and its severity.
	/// </summary>
	/// <remarks>
	/// Each line is tab-separated: time, process, thread, severity, then <c>[Component] message</c>.
	/// A line that doesn't start with a time, such as a stack trace's, is not a record: Weevil joins it to the record above.
	/// As <see cref="IRecordParser"/> requires, what this returns depends only on the line, never on the culture, the time zone or the clock.
	/// </remarks>
	public sealed class DroidRecordParser : IRecordParser
	{
		// Up to five fractional digits, as Weevil's TSV parser reads them: a line written with fewer must not join the record above.
		internal const string TimeFormat = "yyyy-MM-dd HH:mm:ss.FFFFF";

		/// <summary>
		/// The droid's main thread, which plays the part of Weevil's UI thread, as for Weevil's own TSV logs.
		/// </summary>
		/// <remarks>
		/// Weevil's Time Gap insight and <c>@UiThread</c> filter look at the records the UI thread wrote.
		/// </remarks>
		internal const int MainThreadId = 1;

		private const char FieldDelimiter = '\t';
		private const int FieldCount = 5;
		private const int TimeField = 0;
		private const int ProcessField = 1;
		private const int ThreadField = 2;
		private const int SeverityField = 3;
		private const int MessageField = 4;

		private const NumberStyles IdStyles = NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite;

		/// <inheritdoc />
		public bool TryParse(int line, string content, out IRecord record)
		{
			ArgumentNullException.ThrowIfNull(content);

			if (TryReadFields(content, out DateTime createdAt, out var threadId, out SeverityType severity, out _))
			{
				// The line is kept as it is, so Weevil can keep the record's bytes rather than a copy of its text.
				record = new Record(line, createdAt, severity, content, isMultiLine: false, wasGeneratedByUi: threadId == MainThreadId);
				return true;
			}

			record = Record.Dummy;
			return false;
		}

		/// <summary>
		/// Reads a line's time, thread and severity, and finds its message, which starts with the component, such as <c>[Core]</c>.
		/// </summary>
		internal static bool TryReadFields(ReadOnlySpan<char> line, out DateTime createdAt, out int threadId, out SeverityType severity, out Range message)
		{
			createdAt = default;
			threadId = 0;
			severity = SeverityType.Information;
			message = default;

			// The fields are found as ranges, so no string is created for each one. The last range holds the rest of the line.
			Span<Range> fields = stackalloc Range[FieldCount];

			if (line.Split(fields, FieldDelimiter) < FieldCount)
			{
				return false;
			}

			var isRecord =
				DateTime.TryParseExact(line[fields[TimeField]], TimeFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out createdAt) &&
				int.TryParse(line[fields[ProcessField]], IdStyles, CultureInfo.InvariantCulture, out _) &&
				int.TryParse(line[fields[ThreadField]], IdStyles, CultureInfo.InvariantCulture, out threadId);

			if (isRecord)
			{
				// Weevil's own names for severities include the droid's: Trace, Debug, Info, Warn, Error and Fatal.
				// A name it doesn't know is read as Information: the line still starts a record.
				SeverityTypeHelpers.TryParse(line[fields[SeverityField]], out severity);
				message = fields[MessageField];
			}

			return isRecord;
		}
	}
}
