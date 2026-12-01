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
			return new Dictionary<string, string>();
		}

		/// <inheritdoc />
		public TableOfContents BuildTableOfContents(StreamReader logFileReader)
		{
			return new TableOfContents();
		}
	}
}
