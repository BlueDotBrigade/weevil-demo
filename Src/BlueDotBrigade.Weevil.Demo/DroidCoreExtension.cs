namespace BlueDotBrigade.Weevil.Demo
{
	using System.Collections.Generic;
	using System.Collections.Immutable;
	using System.IO;
	using BlueDotBrigade.Weevil.Analysis;
	using BlueDotBrigade.Weevil.Data;
	using BlueDotBrigade.Weevil.Demo.Data;
	using BlueDotBrigade.Weevil.Filter.Expressions;
	using BlueDotBrigade.Weevil.Navigation;

	/// <summary>
	/// What the droid plugin adds to Weevil for a droid log: its record parser, and later its filter aliases and insights.
	/// </summary>
	public sealed class DroidCoreExtension : ICoreExtension
	{
		private readonly DroidRecordParser _recordParser = new DroidRecordParser();

		/// <summary>
		/// The aliases Weevil offers for every log. A core extension's aliases replace Weevil's, so the droid's keep them.
		/// </summary>
		/// <remarks>
		/// A copy of the list in Weevil's TsvCoreExtension and DefaultCoreExtension, which are internal to Weevil's Core.
		/// </remarks>
		internal static readonly IReadOnlyDictionary<string, string> WeevilAliases = new Dictionary<string, string>
		{
			{ "#AllRecords", @".*" },
			{ "#Trace", @"@Severity=Trace" },
			{ "#Debug", @"@Severity=Debug" },
			{ "#Information", @"@Severity=Information" },
			{ "#Warning", @"@Severity=Warning" },
			{ "#Error", @"@Severity=Error" },
			{ "#Critical", @"@Severity=Critical" },
			{ "#IPv4", @"\b(?<IpAddress>(?:25[0-5]|2[0-4]\d|1\d\d|[1-9]?\d)(?:\.(?:25[0-5]|2[0-4]\d|1\d\d|[1-9]?\d)){3})\b" },
			{ "#IPv6", @"(?<IPv6>(?:[0-9a-fA-F]{1,4}:){7}[0-9a-fA-F]{1,4})" },
		};

		/// <inheritdoc />
		public string Name => GetType().AssemblyQualifiedName ?? nameof(DroidCoreExtension);

		/// <inheritdoc />
		public IRecordParser GetRecordParser()
		{
			return _recordParser;
		}

		/// <inheritdoc />
		public ContextDictionary DetermineContext(RecordList allRecords)
		{
			return new ContextDictionary();
		}

		/// <inheritdoc />
		public IList<IRecordAnalyzer> GetAnalyzers(ContextDictionary context, ITableOfContents tableOfContents)
		{
			return new List<IRecordAnalyzer>();
		}

		/// <inheritdoc />
		public IList<IRecordAnalyzer> GetAnalyzers(ICoreEngine coreEngine, ContextDictionary context, ITableOfContents tableOfContents)
		{
			return new List<IRecordAnalyzer>();
		}

		/// <inheritdoc />
		public ImmutableArray<IInsight> GetInsights(ContextDictionary context, ITableOfContents tableOfContents, ImmutableArray<IInsight> defaultInsights)
		{
			return defaultInsights;
		}

		/// <inheritdoc />
		public IList<IMetricCollector> GetRecordCounters(ContextDictionary context)
		{
			// Counts the records of each severity, as Weevil does for its own logs.
			return new List<IMetricCollector> { new SeverityMetrics() };
		}

		/// <inheritdoc />
		public IList<MonikerActivator> GetMonikerActivators(ContextDictionary context)
		{
			return new List<MonikerActivator>();
		}

		/// <inheritdoc />
		public IDictionary<string, string> GetFilterAliases(ContextDictionary context)
		{
			return new Dictionary<string, string>(WeevilAliases);
		}

		/// <inheritdoc />
		public TableOfContents BuildTableOfContents(StreamReader logFileReader)
		{
			return new TableOfContents();
		}
	}
}
