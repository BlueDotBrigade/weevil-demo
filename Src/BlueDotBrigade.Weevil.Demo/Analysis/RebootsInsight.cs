namespace BlueDotBrigade.Weevil.Demo.Analysis
{
	using System;
	using System.Collections.Generic;
	using System.Globalization;
	using BlueDotBrigade.Weevil.Analysis;
	using BlueDotBrigade.Weevil.Data;

	/// <summary>
	/// How often the droid rebooted, and how long it took to recover: from the error that rebooted it until its peripherals were found.
	/// </summary>
	/// <remarks>
	/// The log's first line is the droid starting, not rebooting. Without an error before it, a reboot is timed from the operating system loading.
	/// </remarks>
	public sealed class RebootsInsight : InsightBase
	{
		private const string RebootRequested = "Performing system reboot";
		private const string OperatingSystemLoading = "Droid OS loading";
		private const string Recovered = "Peripheral discovery process complete";
		private const int FirstLine = 1;

		// Not "the droid never recovered": the dashboard's Refresh button passes the filter's results, which may hide the recovery.
		private const string NoRecovery = "No recovery record appears in the selected records.";

		public RebootsInsight() : base(
			"Reboots",
			"Σ",
			"0",
			"The droid did not reboot.")
		{
			// nothing to do
		}

		protected override void OnRefresh(RecordList records)
		{
			ArgumentNullException.ThrowIfNull(records);

			var content = new ContentBuffer();
			var lineNumbers = new List<int>();
			var reboots = 0;

			// The record that asked for the latest reboot, and whether the droid has yet to recover from it.
			int? requestedAtPosition = null;
			int? rebootedAtPosition = null;
			string? recovery = null;

			for (var position = 0; position < records.Count; position++)
			{
				ReadOnlySpan<char> text = records.ReadContent(position, content);

				if (text.Contains(RebootRequested, StringComparison.Ordinal))
				{
					requestedAtPosition = position;
				}
				else if (text.Contains(OperatingSystemLoading, StringComparison.Ordinal) && records.GetLineNumber(position) > FirstLine)
				{
					// By line, not position: the dashboard's Refresh button passes the filter's results, which needn't start with the log's first line.
					reboots++;
					rebootedAtPosition = requestedAtPosition ?? position;
					requestedAtPosition = null;
					recovery = null;

					if (rebootedAtPosition != position)
					{
						lineNumbers.Add(records.GetLineNumber(rebootedAtPosition.Value));
					}

					lineNumbers.Add(records.GetLineNumber(position));
				}
				else if (rebootedAtPosition.HasValue && text.Contains(Recovered, StringComparison.Ordinal))
				{
					DateTime from = records.GetCreatedAt(rebootedAtPosition.Value);
					DateTime to = records.GetCreatedAt(position);

					// The latest reboot's recovery, which the details describe.
					recovery = string.Create(
						CultureInfo.InvariantCulture,
						$"The latest took {(to - from).ToHumanReadable()} to recover: from {from:HH:mm:ss} until its peripherals were found at {to:HH:mm:ss}.");

					lineNumbers.Add(records.GetLineNumber(position));
					rebootedAtPosition = null;
				}
			}

			if (reboots > 0)
			{
				this.IsAttentionRequired = true;
				this.MetricValue = reboots.ToString("#,##0", CultureInfo.InvariantCulture);
				this.RelatedLineNumbers = lineNumbers;
				this.Details = string.Create(CultureInfo.InvariantCulture, $"The droid rebooted {reboots} time(s). ")
					+ (recovery ?? NoRecovery);
			}
		}
	}
}
