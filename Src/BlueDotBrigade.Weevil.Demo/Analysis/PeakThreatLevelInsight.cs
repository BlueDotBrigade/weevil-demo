namespace BlueDotBrigade.Weevil.Demo.Analysis
{
	using System;
	using System.Globalization;
	using BlueDotBrigade.Weevil.Analysis;
	using BlueDotBrigade.Weevil.Data;

	/// <summary>
	/// The highest threat level the droid reached, which needs attention at High or Critical.
	/// </summary>
	public sealed class PeakThreatLevelInsight : InsightBase
	{
		/// <summary>
		/// How the droid reports a change of threat level, such as <c>Changing system threat level... Level=High</c>.
		/// </summary>
		private const string LevelChange = "threat level... Level=";

		/// <summary>
		/// The lowest level that needs attention: High.
		/// </summary>
		private const int AttentionLevel = 1;

		/// <summary>
		/// The droid's threat levels, from lowest to highest.
		/// </summary>
		private static readonly string[] Levels = { "Elevated", "High", "Critical" };

		public PeakThreatLevelInsight() : base(
			"Peak Threat Level",
			string.Empty,
			"None",
			"The threat level was not raised.")
		{
			// nothing to do
		}

		protected override void OnRefresh(RecordList records)
		{
			ArgumentNullException.ThrowIfNull(records);

			var content = new ContentBuffer();
			var peak = -1;
			var peakAtPosition = -1;

			for (var position = 0; position < records.Count; position++)
			{
				var level = ReadLevel(records.ReadContent(position, content));

				// Only a higher level is a new peak, so the peak's time is when it was first reached.
				if (level > peak)
				{
					peak = level;
					peakAtPosition = position;
				}
			}

			if (peak < 0)
			{
				return;
			}

			this.MetricValue = Levels[peak];
			this.IsAttentionRequired = peak >= AttentionLevel;
			this.RelatedLineNumbers = new[] { records.GetLineNumber(peakAtPosition) };
			this.Details = string.Create(
				CultureInfo.InvariantCulture,
				$"The threat level reached {Levels[peak]} at {records.GetCreatedAt(peakAtPosition):HH:mm:ss}.");
		}

		/// <summary>
		/// Reads a change of threat level as its place in <see cref="Levels"/>, or -1.
		/// </summary>
		internal static int ReadLevel(ReadOnlySpan<char> content)
		{
			var start = content.IndexOf(LevelChange, StringComparison.Ordinal);
			if (start < 0)
			{
				return -1;
			}

			ReadOnlySpan<char> value = content[(start + LevelChange.Length)..];

			for (var level = Levels.Length - 1; level >= 0; level--)
			{
				// The whole word: Level=Higher is no level of the droid's.
				if (value.StartsWith(Levels[level], StringComparison.Ordinal) &&
					(value.Length == Levels[level].Length || !char.IsLetterOrDigit(value[Levels[level].Length])))
				{
					return level;
				}
			}

			return -1;
		}
	}
}
