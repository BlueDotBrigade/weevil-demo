# Weevil Extension Demo

This repository shows how to extend [Weevil](https://github.com/BlueDotBrigade/weevil), a log analysis tool, with a plugin.

The plugin is for the log of an astromech droid that is given a mission, suffers a voltage spike, reboots and comes back with some peripherals offline. The log, [`Droid.log`](Tst/BlueDotBrigade.Weevil.Demo-UnitTests/Data/Droid.log), is a copy of one in Weevil's own tests.

The plugin teaches Weevil three things about the droid's log:

- **how to read it:** each record's time and severity, with a stack trace kept as part of its record;
- **shortcuts for searching it:** filter aliases such as `#ThreatLevel`;
- **what matters in it:** four insights on Weevil's dashboard, such as the CPU's voltage spike.

## What a Plugin Is

A plugin is a .NET class library that you put in Weevil's `Plugins` folder.

- **How Weevil finds it:** when a log is opened, Weevil looks at the assemblies directly in that folder. It looks for classes marked `[Export(typeof(IPlugin))]`, using .NET's MEF (`System.ComponentModel.Composition`).
- **How a plugin claims a log:** when a log is opened, Weevil asks each plugin, in turn, whether it reads the log. The first that says yes reads it. If none does, Weevil's own plugins read it.
- **What it builds against:** of Weevil's assemblies, a plugin references only `BlueDotBrigade.Weevil.Common`, the package that holds Weevil's interfaces. It never references Weevil itself.

## The Three Parts

| Part | Weevil's interface | The demo's class | What it does |
|---|---|---|---|
| The plugin | `IPlugin` | [`DroidPlugin`](Src/BlueDotBrigade.Weevil.Demo/DroidPlugin.cs) | Recognises a droid's log, from its first line. |
| The record parser | `IRecordParser` | [`DroidRecordParser`](Src/BlueDotBrigade.Weevil.Demo/Data/DroidRecordParser.cs) | Reads each record's time and severity. |
| The core extension | `ICoreExtension` | [`DroidCoreExtension`](Src/BlueDotBrigade.Weevil.Demo/DroidCoreExtension.cs) | Supplies the parser, the filter aliases and the insights. |

### The Plugin

`DroidPlugin.CheckCompatibility` reads only the start of the log, and says yes when the first line looks like this:

```
3050-09-30 11:26:12.10230 ⇥ 1977 ⇥ 1 ⇥ Info ⇥ [Directives] Receiving new mission parameters…
time                        process  thread  severity  [component] message
```

(⇥ is a tab.) That is the droid's tab-separated format, with a message from one of its components, such as `[Directives]` or `[Core]`. A log from another application in the same format is left to Weevil.

### The Record Parser

Weevil gives `DroidRecordParser.TryParse` one line at a time.

- **A record:** the parser returns its time and severity. `Info` becomes Information, `Warn` becomes Warning and `Fatal` becomes Critical.
- **Not a record:** a line that doesn't start with a time, such as a stack trace's, returns `false`, and Weevil adds it to the record above.

### The Core Extension

`DroidCoreExtension` supplies what Weevil uses once the log is read.

- **Filter aliases:** type one in the Include box, and Weevil filters with its regular expression instead.

  | Alias | Finds |
  |---|---|
  | `#Mission` | the mission's directives |
  | `#ThreatLevel` | each change of threat level |
  | `#CpuVoltage` | the primary CPU's voltage readings |
  | `#Reboot` | the reboot |
  | `#Noise` | the busy components: put it in the Exclude box |

  Weevil's own aliases, such as `#Critical`, still work.
- **Insights:** Weevil's dashboard shows these beside its own, such as Critical Errors.

  | Insight | In `Droid.log` | Needs attention when |
  |---|---|---|
  | CPU Voltage Spike | 51.9 V at 11:47:12; otherwise at most 5.8 V | a reading is above 10 V |
  | Reboots | 1, taking 4 min 20 s from the fatal error until its peripherals were found | the droid rebooted |
  | Peak Threat Level | Critical, at 11:46:25 | the level is High or Critical |
  | Offline Peripherals | 3: buzz saw, Fusioncutter, Holoprojector | a peripheral is offline |

  Each insight derives from Weevil's `InsightBase` and keeps the line numbers of the records behind it, so the dashboard can take you to them.

## Try It

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download) and [PowerShell 7](https://learn.microsoft.com/powershell/scripting/install/installing-powershell). Steps 1 and 2 work on any computer. Steps 3 to 6 use Weevil's window, which runs only on Windows.

1. **Get Weevil's API.** Weevil 3.0 isn't on NuGet yet, so pack it from a clone of Weevil beside this repository. From this repository's folder:

   ```
   git clone https://github.com/BlueDotBrigade/weevil ../weevil
   pwsh ./Scripts/Pack-Weevil.ps1
   ```

   For a clone elsewhere, add `-WeevilPath <folder>`.

2. **Build the plugin.** First set the `WEEVIL_PLUGINS_PATH` environment variable to a folder for plugins. Weevil's own instructions use its `Src/BlueDotBrigade.Weevil.Plugins` folder. Then build:

   ```
   dotnet build
   ```

   After each build, the plugin copies itself, `BlueDotBrigade.Weevil.Demo.dll`, to that folder.
3. **Build Weevil 3.0 from source,** in Visual Studio, started after the variable was set. Weevil's build copies the plugins from `WEEVIL_PLUGINS_PATH` into its own `Plugins` folder. Rebuild Weevil each time you rebuild the plugin. An installed Weevil is 2.x until Weevil 3.0 is released, and can't load this plugin.
4. **Open `Droid.log` in Weevil:** [`Tst/BlueDotBrigade.Weevil.Demo-UnitTests/Data/Droid.log`](Tst/BlueDotBrigade.Weevil.Demo-UnitTests/Data/Droid.log). It shows 387 records, each with its time and severity.
5. **Type `#ThreatLevel` in the Include box and press Enter.** Weevil keeps the 3 records where the threat level rose: Elevated, High, then Critical.
6. **Open the dashboard:** press <kbd>Ctrl</kbd>+<kbd>D</kbd>, or right-click the records and choose **Dashboard**. The light bulb in the status bar shows that insights need attention, and the four droid insights do. Each one's **Go to Record** button takes you to its records.

## Rules a Plugin Follows

- **No WPF in the plugin's assembly.** Weevil's command line and PowerShell load plugins too, and they can't load WPF. So the plugin targets `net10.0`, not `net10.0-windows`, and its insights use Weevil's dashboard rather than a window of their own.
- **`CheckCompatibility` keeps no state.** Weevil may ask one plugin about several logs at once, on several threads.
- **`CheckCompatibility` reads only the start of the log.** For a log in a zip, Weevil's Open As dialog passes a copy of just its first 64 KB.
- **A parser depends only on the line,** not on the culture, the time zone, the clock, settings or the log's path. Weevil saves the records in an index beside the log, such as `Droid.log.idx`, and reopens the log from it without calling the parser. So a parser that gave different answers would show different records.

## Good to Know

- **Weevil already reads this format.** Its built-in TSV plugin reads tab-separated logs like this one, times and severities included. The demo's plugin still has its own parser, because aliases and insights come from a plugin's core extension, and a core extension supplies the parser too. Weevil asks the plugins in its `Plugins` folder before its own.
- **A core extension replaces Weevil's aliases.** So `DroidCoreExtension` keeps a copy of Weevil's own, such as `#Critical` and `#IPv4`.
- **Aliases work in Weevil's graph too,** in a Weevil build that includes [BlueDotBrigade/weevil#1422](https://github.com/BlueDotBrigade/weevil/pull/1422). To plot the CPU's voltage, filter with `#CpuVoltage`, select the records, and graph them: the graph offers `#CpuVoltage`, which it expands as the filter does. An older Weevil needs the alias's expression instead.

## Building and Testing

```
pwsh ./Scripts/Pack-Weevil.ps1
dotnet build
dotnet test
```

- **Unit tests** (`Tst/BlueDotBrigade.Weevil.Demo-UnitTests`) check each part against `Droid.log`. They use MSTest and FluentAssertions, as Weevil's do.
- **Smoke tests** (`Tst/BlueDotBrigade.Weevil.Demo-SmokeTests`) run the plugin in Weevil itself. They build Weevil's Core from the Weevil clone beside this repository, put the plugin in its `Plugins` folder, and check that Weevil chooses the plugin for `Droid.log`, applies its aliases and shows its insights. For a clone elsewhere, add `-p:WeevilPath=<folder>` to `dotnet build`, the same folder you gave `Pack-Weevil.ps1`.
- **CI:** [GitHub Actions](.github/workflows/ci.yml) builds and tests on Linux against Weevil's `main`.

Until Weevil 3.0 is on NuGet ([BlueDotBrigade/weevil#1412](https://github.com/BlueDotBrigade/weevil/issues/1412)), `nuget.config` takes Weevil's package from the git-ignored `packages/` folder. When it is published, the demo will take it from NuGet.
