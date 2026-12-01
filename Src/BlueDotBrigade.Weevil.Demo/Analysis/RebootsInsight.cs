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
	public sealed class RebootsInsight : InsightBase
	{
		private const string RebootRequested = "Performing system reboot";
		private const string OperatingSystemLoading = "Droid OS loading";
		private const string Recovered = "Peripheral discovery process complete";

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
				else if (text.Contains(OperatingSystemLoading, StringComparison.Ordinal) && position > 0)
				{
					// The log's first record is the droid starting, not rebooting.
					reboots++;
					rebootedAtPosition = requestedAtPosition ?? position;
					requestedAtPosition = null;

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
						$"The latest took {to - from:mm\\:ss} to recover: from {from:HH:mm:ss} until its peripherals were found at {to:HH:mm:ss}.");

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
					+ (recovery ?? "It had not found its peripherals again when the log ended.");
			}
		}
	}
}
