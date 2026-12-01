namespace BlueDotBrigade.Weevil.Demo.Analysis
{
	using System;
	using System.Collections.Generic;
	using System.Globalization;
	using System.Linq;
	using BlueDotBrigade.Weevil.Analysis;
	using BlueDotBrigade.Weevil.Data;

	/// <summary>
	/// The peripherals the droid last found offline, which need attention.
	/// </summary>
	/// <remarks>
	/// The droid reports each peripheral it finds, such as: <c>Peripheral detected. Type=`buzz saw`, S/N=IA-1A963F95, Status=Offline</c>.
	/// Only the latest report of each type of peripheral counts, so one found offline and later online is not offline.
	/// A droid has one peripheral of each type: the serial number is no help, since two of Droid.log's peripherals share one.
	/// </remarks>
	public sealed class OfflinePeripheralsInsight : InsightBase
	{
		private const string Detected = "Peripheral detected.";
		private const string TypeStart = "Type=`";
		private const string Status = "Status=";
		private const string Offline = "Offline";

		public OfflinePeripheralsInsight() : base(
			"Offline Peripherals",
			"Σ",
			"0",
			"No peripheral is offline.")
		{
			// nothing to do
		}

		protected override void OnRefresh(RecordList records)
		{
			ArgumentNullException.ThrowIfNull(records);

			var content = new ContentBuffer();

			// Each peripheral's latest report: the line it is on, or null when the peripheral is not offline. In the order first found.
			var latest = new Dictionary<string, int?>(StringComparer.Ordinal);
			var order = new List<string>();

			for (var position = 0; position < records.Count; position++)
			{
				ReadOnlySpan<char> text = records.ReadContent(position, content);

				if (TryReadReport(text, out var peripheral, out var isOffline))
				{
					if (!latest.ContainsKey(peripheral))
					{
						order.Add(peripheral);
					}

					latest[peripheral] = isOffline ? records.GetLineNumber(position) : null;
				}
			}

			var offline = order.Where(peripheral => latest[peripheral].HasValue).ToList();

			if (offline.Count > 0)
			{
				this.IsAttentionRequired = true;
				this.MetricValue = offline.Count.ToString("#,##0", CultureInfo.InvariantCulture);
				this.RelatedLineNumbers = offline.Select(peripheral => latest[peripheral].GetValueOrDefault()).ToList();
				this.Details = $"Offline: {string.Join(", ", offline)}.";
			}
		}

		/// <summary>
		/// Reads a report of a peripheral: its type, and whether it is offline.
		/// </summary>
		internal static bool TryReadReport(ReadOnlySpan<char> content, out string peripheral, out bool isOffline)
		{
			peripheral = string.Empty;
			isOffline = false;

			var detected = content.IndexOf(Detected, StringComparison.Ordinal);
			if (detected < 0)
			{
				return false;
			}

			ReadOnlySpan<char> report = content[(detected + Detected.Length)..];

			var typeStart = report.IndexOf(TypeStart, StringComparison.Ordinal);
			if (typeStart < 0)
			{
				return false;
			}

			ReadOnlySpan<char> type = report[(typeStart + TypeStart.Length)..];
			var typeEnd = type.IndexOf('`');
			if (typeEnd <= 0)
			{
				return false;
			}

			peripheral = type[..typeEnd].ToString();

			var status = report.IndexOf(Status, StringComparison.Ordinal);
			if (status >= 0)
			{
				ReadOnlySpan<char> value = report[(status + Status.Length)..];
				isOffline = value.StartsWith(Offline, StringComparison.Ordinal) && (value.Length == Offline.Length || !char.IsLetterOrDigit(value[Offline.Length]));
			}

			return true;
		}
	}
}
