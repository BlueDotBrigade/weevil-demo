namespace BlueDotBrigade.Weevil.Demo
{
	using System;
	using System.Collections.Generic;
	using System.Collections.Immutable;
	using System.IO;
	using BlueDotBrigade.Weevil.Analysis;
	using BlueDotBrigade.Weevil.Data;
	using BlueDotBrigade.Weevil.Demo.Analysis;
	using BlueDotBrigade.Weevil.Demo.Data;
	using BlueDotBrigade.Weevil.Filter.Expressions;
	using BlueDotBrigade.Weevil.Navigation;

	/// <summary>
	/// What the droid plugin adds to Weevil for a droid log: its record parser, filter aliases and insights.
	/// </summary>
	public sealed class DroidCoreExtension : ICoreExtension
	{
		private readonly DroidRecordParser _recordParser = new DroidRecordParser();

		/// <summary>
		/// The droid's own aliases. An analyst types one in the Include or Exclude box, and Weevil filters with its expression instead.
		/// </summary>
		/// <remarks>
		/// They are regular expressions, for Weevil's default filter mode.
		/// An alias replaces a whole part of a filter, between <c>||</c>s, so an expression never contains <c>||</c>.
		/// A named group, such as <c>Cpu1Voltage</c>, is a value Weevil's analyzers read, such as its statistics.
		/// Weevil's graph doesn't expand aliases: to graph the voltage, give it the expression rather than <c>#CpuVoltage</c>.
		/// </remarks>
		internal static readonly IReadOnlyDictionary<string, string> DroidAliases = new Dictionary<string, string>
		{
			// The mission's directives.
			{ "#Mission", @"\[Directives\]" },

			// Each change of threat level.
			{ "#ThreatLevel", @"Level=(?<ThreatLevel>Elevated|High|Critical)" },

			// The primary CPU's voltage.
			{ "#CpuVoltage", @"Cpu1Voltage=(?<Cpu1Voltage>[\d.]+)V" },

			// The reboot: the fatal error that starts it, and the operating system loading again.
			{ "#Reboot", @"Droid OS loading|Performing system reboot" },

			// The busy components, for the exclude box.
			{ "#Noise", @"\[(StellarCartography|Diagnostics)\]" },
		};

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
			// Weevil's dashboard shows these beside its own, so the plugin needs no window of its own.
			// New instances for each log: an insight keeps the values it last found.
			return defaultInsights.AddRange(
				new CpuVoltageSpikeInsight(),
				new RebootsInsight(),
				new PeakThreatLevelInsight(),
				new OfflinePeripheralsInsight());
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
			// Weevil matches an alias's name ignoring case, so a droid alias whose name clashed with one of Weevil's, in any case, throws here.
			var aliases = new Dictionary<string, string>(WeevilAliases, StringComparer.OrdinalIgnoreCase);

			foreach (KeyValuePair<string, string> alias in DroidAliases)
			{
				aliases.Add(alias.Key, alias.Value);
			}

			return aliases;
		}

		/// <inheritdoc />
		public TableOfContents BuildTableOfContents(StreamReader logFileReader)
		{
			return new TableOfContents();
		}
	}
}
