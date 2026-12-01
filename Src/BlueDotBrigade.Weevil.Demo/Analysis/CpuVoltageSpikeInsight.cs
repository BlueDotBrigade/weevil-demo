namespace BlueDotBrigade.Weevil.Demo.Analysis
{
	using System;
	using System.Collections.Generic;
	using System.Globalization;
	using BlueDotBrigade.Weevil.Analysis;
	using BlueDotBrigade.Weevil.Data;

	/// <summary>
	/// The primary CPU's highest voltage, which needs attention above 10 V.
	/// </summary>
	public sealed class CpuVoltageSpikeInsight : InsightBase
	{
		/// <summary>
		/// A reading above this needs attention. The droid's CPU normally reads at most 5.8 V.
		/// </summary>
		internal const double LimitInVolts = 10.0;

		private const string Reading = "Cpu1Voltage=";

		public CpuVoltageSpikeInsight() : base(
			"CPU Voltage Spike",
			"V",
			"0",
			"No CPU voltage readings were found.")
		{
			// nothing to do
		}

		protected override void OnRefresh(RecordList records)
		{
			ArgumentNullException.ThrowIfNull(records);

			// Reads each record's text into one buffer, so no record or string is created (#1150 in Weevil).
			var content = new ContentBuffer();
			var spikes = new List<int>();
			var readings = 0;
			var peak = double.NegativeInfinity;
			var peakAt = DateTime.MinValue;
			var highestNormal = double.NegativeInfinity;

			for (var position = 0; position < records.Count; position++)
			{
				if (!TryReadVolts(records.ReadContent(position, content), out var volts))
				{
					continue;
				}

				readings++;

				if (volts > peak)
				{
					peak = volts;
					peakAt = records.GetCreatedAt(position);
				}

				if (volts > LimitInVolts)
				{
					spikes.Add(records.GetLineNumber(position));
				}
				else
				{
					highestNormal = Math.Max(highestNormal, volts);
				}
			}

			if (readings == 0)
			{
				return;
			}

			this.MetricValue = peak.ToString("0.0", CultureInfo.InvariantCulture);

			if (spikes.Count > 0)
			{
				this.IsAttentionRequired = true;
				this.RelatedLineNumbers = spikes;
				this.Details = string.Create(
					CultureInfo.InvariantCulture,
					$"The CPU's voltage reached {peak:0.0} V at {peakAt:HH:mm:ss}, above the {LimitInVolts:0} V limit.");

				if (!double.IsNegativeInfinity(highestNormal))
				{
					this.Details += string.Create(CultureInfo.InvariantCulture, $" The other readings were at most {highestNormal:0.0} V.");
				}
			}
			else
			{
				this.Details = string.Create(
					CultureInfo.InvariantCulture,
					$"The CPU's voltage stayed within the {LimitInVolts:0} V limit: at most {peak:0.0} V, at {peakAt:HH:mm:ss}.");
			}
		}

		/// <summary>
		/// Reads a reading such as <c>Cpu1Voltage=2.4V</c>.
		/// </summary>
		internal static bool TryReadVolts(ReadOnlySpan<char> content, out double volts)
		{
			volts = 0;

			var start = content.IndexOf(Reading, StringComparison.Ordinal);
			if (start < 0)
			{
				return false;
			}

			ReadOnlySpan<char> value = content[(start + Reading.Length)..];
			var end = value.IndexOf('V');

			return end > 0 && double.TryParse(value[..end], NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out volts);
		}
	}
}
