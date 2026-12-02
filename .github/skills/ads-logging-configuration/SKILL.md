---
name: ads-logging-configuration
description: "Configure logging for TwinCAT ADS .NET applications (AdsClient, AdsSession, AdsServer, AdsSymbolicServer, AmsTcpIpRouter, ADS-over-MQTT): passing an ILoggerFactory, Microsoft.Extensions.Logging console/simple console, the AdsLoggerProvider/AdsLoggerConfiguration from Beckhoff.TwinCAT.Ads.ConfigurationProviders, Logging:LogLevel in appsettings.json or Logging__LogLevel__Default env vars, ADS logger categories, Serilog/NLog file logging, logging in Docker, WPF/WinForms log windows, and collecting logs for Beckhoff support. Use when an ADS app logs nothing, logs too much or too little, when SetMinimumLevel seems ignored, or when preparing logs for a support case."
---

# Logging in TwinCAT ADS .NET applications

The `Beckhoff.TwinCAT.Ads*` packages log through **Microsoft.Extensions.Logging** (`ILogger`). They never write to a file or console on their own: **an ADS object only logs if it gets an `ILoggerFactory`**. A `new AdsClient()` without a factory is silent.

## 1. Pass the factory to every ADS object

| Object | Constructor with logging |
|---|---|
| `AdsClient` | `new AdsClient(loggerFactory)`, `new AdsClient(configuration, loggerFactory)`, `new AdsClient(session, settings, loggerFactory)` |
| `AdsSession` | `new AdsSession(address, settings, loggerFactory)`, `new AdsSession(address, settings, configuration, loggerFactory, owner)` — the session passes the factory on to its client |
| `AdsServer` (derived) | `base(port, portName, loggerFactory)` or `base(port, portName, configuration, loggerFactory)` |
| `AdsSymbolicServer` | `new AdsSymbolicServer(port, portName, loggerFactory)` |
| `AmsTcpIpRouter` | `new AmsTcpIpRouter(localNetId, loggerFactory)`, `new AmsTcpIpRouter(configuration, loggerFactory)` |
| `AdsRouterServer`, `SystemServiceServer` | `new AdsRouterServer(router, loggerFactory)`, `new SystemServiceServer(router, loggerFactory)` |

Use **one factory for the whole process**. In a generic host, inject `ILoggerFactory` (see [DockerSamples/AdsClient](../../../Sources/DockerSamples/AdsClient/) and [AdsRouterAndClientConsoleApp](../../../Sources/RouterSamples/AdsRouterAndClientConsoleApp/)) instead of creating a second one.

## 2. Choose a logging setup

### a) Console app without host (Microsoft console provider)

`LoggerFactory.Create(builder => builder.AddConsole().SetMinimumLevel(...))` and pass the factory to the router, servers and clients: `SimpleProgram.Main` in [AdsRouterAndClientConsoleApp/Program.cs](../../../Sources/RouterSamples/AdsRouterAndClientConsoleApp/AdsRouterAndClientConsoleApp/Program.cs). Needs the package `Microsoft.Extensions.Logging.Console`. `AddSimpleConsole(o => { o.SingleLine = true; o.TimestampFormat = "HH:mm:ss.fff "; })` gives one line per entry with timestamp; `AddFilter("TwinCAT", LogLevel.Debug)` raises only the ADS categories.

Dispose the factory at the end of `Main` (`using var`): the console provider writes from a background queue, and disposing flushes it.

### b) Generic host (`Host.CreateDefaultBuilder` / `Host.CreateApplicationBuilder`)

The host adds the console, debug and event-source providers and applies the `Logging` section of the configuration; inject `ILoggerFactory` into the hosted services ([S60 Server/Worker.cs](../../../Sources/BaseSamples/Server/Worker.cs), [DockerSamples/AdsClient](../../../Sources/DockerSamples/AdsClient/)). Levels per category in the `Logging` section of `appsettings.json` (sample: [AdsRouterConsoleApp/src/appSettings.json](../../../Sources/RouterSamples/AdsRouterConsoleApp/src/appSettings.json)); add e.g. `"TwinCAT": "Debug"` next to `"Default"` to raise only the ADS categories. Console format: `"Console": { "FormatterName": "simple", "FormatterOptions": { "SingleLine": true, "TimestampFormat": "HH:mm:ss.fff " } }`.

The same keys as environment variables: `Logging__LogLevel__Default=Debug`, `Logging__LogLevel__TwinCAT=Debug` ([config-routerconsole.env](../../../Sources/DockerSamples/config-routerconsole.env)). Always use `__` (the `:` form only works on Windows).
### c) `AdsLoggerProvider` (compact console format used by the samples)

From the package `Beckhoff.TwinCAT.Ads.ConfigurationProviders`, namespace `TwinCAT.Ads.Logging`. It prints one line per entry with timestamp and managed thread id: `[2026-12-02 12:00:00.123] [Thread:7] Information: <category> <message>`. Set up in `ConfigureLogging` with `AdsLoggerConfiguration.CreateFromConfiguration(context.Configuration)`, `logging.ClearProviders()` and `logging.AddProvider(new AdsLoggerProvider(() => loggerConfig))`: see `CreateHostBuilder` in [AdsRouterConsoleApp/src/Program.cs](../../../Sources/RouterSamples/AdsRouterConsoleApp/src/Program.cs), [AdsOverMqttApp/src/Program.cs](../../../Sources/ClientSamples/AdsOverMqttApp/src/Program.cs), [AdsServerConsoleApp/Program.cs](../../../Sources/ServerSamples/AdsServerSample/AdsServerConsoleApp/Program.cs) and the [DockerSamples](../../../Sources/DockerSamples/) projects. Know its limits:
- It has **one global level**, `AdsLoggerConfiguration.LogLevel` (default `Information`). It does not evaluate categories.
- `CreateFromConfiguration` reads only `Logging:LogLevel:Default`. `CreateFromEnvironment` reads only the unprefixed env var `Logging__LogLevel__Default` — **not** `ENV_Logging__LogLevel__Default`.
- `AdsLoggerConfiguration.EventId` (≠ 0) keeps only entries with that event id. The ADS libraries log with event id 0, so a non-zero filter hides all ADS output; use it only for your own messages.
- The level is evaluated on every call, so changing `loggerConfig.LogLevel` at runtime takes effect immediately (within the limit of the factory filter, see 3.).
- No file output. For files use d).

### d) File logging (Serilog, NLog)

No sample in this repository writes log files. Microsoft.Extensions.Logging has no file provider. Use a third-party provider, e.g. Serilog (`Serilog.Extensions.Logging`, `Serilog.Sinks.File`, optionally `Serilog.Enrichers.Thread`) or NLog (`NLog.Extensions.Logging`). **Ask the user before adding a package and pin the exact version they approve.**

```csharp
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .MinimumLevel.Override("TwinCAT", LogEventLevel.Debug)
    .Enrich.WithThreadId()
    .WriteTo.File("logs/ads-.log",
        rollingInterval: RollingInterval.Day,
        retainedFileCountLimit: 14,
        outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] ({ThreadId}) {SourceContext}: {Message:lj}{NewLine}{Exception}")
    .CreateLogger();

using var loggerFactory = LoggerFactory.Create(builder => builder
    .SetMinimumLevel(LogLevel.Debug)   // let Debug through to Serilog, see 3.
    .AddSerilog(dispose: true));
```

NLog: `builder.AddNLog()` and a layout such as `${longdate} ${level:uppercase=true} ${threadid} ${logger} ${message} ${exception:format=tostring}` in `nlog.config`.

### e) WPF / WinForms log window

Implement an `ILoggerProvider` that forwards to the UI and marshal to the UI thread (`Dispatcher.BeginInvoke` / `Control.BeginInvoke`) — ADS log calls come from background threads. Examples: [AdsRouterWpfApp/MainWindow.xaml.cs](../../../Sources/RouterSamples/AdsRouterWpfApp/MainWindow.xaml.cs), [AdsServerTester/AdsSampleServerTester.cs](../../../Sources/ServerSamples/AdsServerSample/AdsServerTester/AdsSampleServerTester.cs).

## 3. Why a level setting seems to be ignored

An entry is written only if **every** stage lets it through:

1. **Factory filter** (`SetMinimumLevel`, `AddFilter`, the `Logging:LogLevel` section). Without any setting the minimum is `Information`.
2. **The provider's own check** — e.g. `AdsLoggerConfiguration.LogLevel`, Serilog's `MinimumLevel`, NLog rules.

Typical traps:

| Symptom | Cause | Fix |
|---|---|---|
| `SetMinimumLevel(LogLevel.Debug)` has no effect | A `Logging:LogLevel:Default` value (appsettings.json or env var) overrides `SetMinimumLevel` | Change the configuration value, or remove it |
| Debug in the Serilog/NLog config, but no Debug lines | The factory minimum is still `Information` | Add `SetMinimumLevel(LogLevel.Debug)` or `AddFilter("TwinCAT", LogLevel.Debug)` |
| `"TwinCAT": "Debug"` set, still no Debug with `AdsLoggerProvider` | `AdsLoggerProvider` only knows its single global level | Raise `Logging:LogLevel:Default` or set `loggerConfig.LogLevel` |
| `appsettings.json` values ignored | The app calls `config.Sources.Clear()` (DockerSamples, `UseServices` in AdsRouterAndClientConsoleApp), or the file is named `appSettings.json` and the app runs on Linux (case-sensitive) | Use env vars, add the json source back, or rename the file |
| `ENV_Logging__LogLevel__Default` ignored | Only apps that call `AddEnvironmentVariables("ENV_")` read the prefix (AdsRouterConsoleApp), and `AdsLoggerConfiguration.CreateFromEnvironment()` never does | Use the prefix the app reads; prefer `CreateFromConfiguration` |
| No output from the ADS objects at all | No `ILoggerFactory` passed, or `ClearProviders()` without adding a provider | See 1. |
| Last entries missing at exit | Factory not disposed / `Log.CloseAndFlush()` not called | Dispose the factory (`using var`) |

## 4. Logger categories

Most categories are the full type name, so the prefix `TwinCAT` covers them:

| Category | Component |
|---|---|
| `TwinCAT.Ads.AdsClient` | Client connect, state changes, reaction to router stop/start |
| `TwinCAT.Ads.AdsSessionBase`, `TwinCAT.Ads.AdsConnection` | `AdsSession` connection state, reconnect |
| `TwinCAT.Ads.FailFastHandlerInterceptor` | Fail-fast / reconnect state machine of a session |
| `TwinCAT.Ads.Server.AdsServer`, `TwinCAT.Ads.Server.AmsServer`, `TwinCAT.Ads.Server.AmsServerImplBase`, `TwinCAT.Ads.AmsServerComposition` | Transport and request/response handling (also used inside every client) |
| `TwinCAT.Ads.TcpRouter.AmsTcpIpRouter` | .NET router |
| `TwinCAT.Ads.Mqtt.MqttRouter` | ADS over MQTT |
| `TwinCAT.Ads.SystemService.UdpDiscoveryServer` | Broadcast search / route discovery |
| `TwinCAT.Tls.TlsConnect` | Secure ADS (TLS) |
| `TwinCAT.TypeSystem.SymbolFactoryServices` | Symbol loader |

Some categories are **short names without namespace** and are not matched by a `TwinCAT` filter: `HandleCache`, `ValueAccessor`, `ValueFactory`, `SymbolFactory`, `DynamicValue`, `StaticRoutesLoader`, plus the bare class names of notification receivers and handle bags. Filter on `Default` or add these names explicitly when you need them.

## 5. Which level to use

| Level | Content | Use |
|---|---|---|
| `Warning` | Request timeouts, late responses, slow frame dispatch, rejected frames, failed handle releases | Minimum for production |
| `Information` | Client creation with timeout (recent versions add library version and runtime), connection state changes, TwinCAT router Stop/Start signals, symbol upload counts, session disposal | Recommended default for production and support cases |
| `Debug` | Details of handles, notifications, reconnects, routing | Short reproductions |
| `Trace` | Every frame sent/received including **data dumps** | Only short, targeted reproductions — very high volume, slows down communication |

Log text can change between library versions; do not parse it in application logic.

## 6. Logging in Docker

- Log to the console and read it with `docker logs <container>` / `docker compose logs -f`.
- Set the level in the env file: `Logging__LogLevel__Default=Information` ([config-routerconsole.env](../../../Sources/DockerSamples/config-routerconsole.env), [config-mqtt.env](../../../Sources/DockerSamples/config-mqtt.env)). The AdsRouterConsoleApp env files use `ENV_Logging__LogLevel__Default` ([AdsRouterConsoleApp/src](../../../Sources/RouterSamples/AdsRouterConsoleApp/src/)).
- The DockerSamples `AdsClient` and `AdsServer` programs set `loggerConfig.LogLevel = LogLevel.Debug` in code, so for them the env-file value is the effective limit.
- For log files, mount a volume (`-v ./logs:/app/logs`) and write there with d).

## 7. Collecting logs for Beckhoff support

1. Log the ADS categories at `Information` (better `Debug` during a reproduction) for the whole run, not only around the error.
2. Include timestamps with milliseconds and time zone, the thread id, the category and full exceptions (`{Exception}` / `exception.ToString()`, not only the message).
3. Note the exact package version (`dotnet list package`), the TwinCAT version of the target and the local time of the incident.
4. **Review the logs before sending.** They contain AmsNetIds, IP addresses, host and symbol names, and `Trace` logs contain process data.
