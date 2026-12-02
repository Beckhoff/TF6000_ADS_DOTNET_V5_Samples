---
name: ads-router-configuration
description: "Configure the .NET ADS router (AdsRouterConsoleApp, AmsTcpIpRouter, Beckhoff.TwinCAT.Ads.TcpRouter): AmsNetId, name, TCP port, static routes, LoopbackIP/LoopbackPort, LoopbackExternalSubnet, appsettings.json, StaticRoutes.xml, ENV_ environment variables, running beside an installed TwinCAT router. Use when adding routes, changing router settings, or debugging why a router does not start or route."
---

# ADS Router configuration

## Where things are

- [Sources/RouterSamples/ReadMe.md](../../../Sources/RouterSamples/ReadMe.md) – configuration overview (json, xml, env).
- [Sources/RouterSamples/AdsRouterConsoleApp/](../../../Sources/RouterSamples/AdsRouterConsoleApp/) – standalone router; `src/Program.cs` builds the host, `src/*.env` and `env.txt` are env-file examples, `docs/` has container and side-by-side guides.
- [Sources/RouterSamples/AdsRouterAndClientConsoleApp/](../../../Sources/RouterSamples/AdsRouterAndClientConsoleApp/) – router + clients in one process (`SimpleProgram` vs. `UseServices` entry points).
- [Sources/RouterSamples/AdsRouterWpfApp/](../../../Sources/RouterSamples/AdsRouterWpfApp/) – router with a WPF UI, configured in code.
- [Sources/DockerSamples/AdsRouterConsole/](../../../Sources/DockerSamples/AdsRouterConsole/) – router as compose service.

## Configuration source per app (check `Program.cs` of the app you run)

| App | Active sources (later wins) | Key format |
|---|---|---|
| `RouterSamples/AdsRouterConsoleApp` | `Host.CreateDefaultBuilder` defaults (`appsettings.json`, unprefixed env vars, command line) + `AddEnvironmentVariables("ENV_")` | `AmsRouter__NetId` or `ENV_AmsRouter__NetId` |
| `DockerSamples/AdsRouterConsole` | `config.Sources.Clear()` + `AddEnvironmentVariables()` only | `AmsRouter__NetId` |
| `RouterSamples/AdsRouterAndClientConsoleApp` | code / commented providers | – |

- The sample file in `AdsRouterConsoleApp/src` is `appSettings.json`; the default builder looks for `appsettings.json`. It is found on Windows only (case-insensitive). In Linux containers use env vars.
- `StaticRoutes.xml` needs `config.AddStaticRoutesXmlConfiguration()` uncommented in `Program.cs`.

## `AmsRouter` section

| Key | Meaning |
|---|---|
| `Name` | Local system name |
| `NetId` | Local AmsNetId (unique) |
| `TcpPort` | External AMS/TCP port, default 48898 (0xBF02) |
| `LoopbackIP` / `LoopbackPort` | Endpoint for "internal" clients/servers (default 127.0.0.1:48898) |
| `LoopbackExternalSubnet` or `LoopbackExternals[]` | Non-local source IPs allowed on the loopback channel (containers, other hosts) |
| `ChannelProtocol` | `Ads`, `AdsOverMqtt` or `All` |
| `RemoteConnections[i]` | `Name`, `Address` (host or IP), `NetId`, `Type` = `TCP_IP` |
| `Mqtt[i]` | `Address`, `Port`, `Topic`, optional `Tls` |

Env-var mapping: `:` -> `__`, list index as segment: `AmsRouter__RemoteConnections__0__NetId`. Always use `__` in docs; `:` in variable names only works on Windows.

## Procedure

1. Pick the NetId and name; make sure every remote system has a **backroute** to this NetId.
2. Ensure nothing else owns TCP 48898 on the bound IP (stop `TcSysSrv`), or shift `LoopbackIP`/`LoopbackPort` (see `docs/run-beneath-TwinCATRouter.md`).
3. Write the settings in the format the app actually reads (table above).
4. Run: `dotnet run --project Sources/RouterSamples/AdsRouterConsoleApp/src`.
5. Verify with TcXaeMgmt: `Test-AdsRoute -port 1`, `Test-AdsRoute -port 10000`, `Get-AdsRoute`, `Get-AdsRoute -all`. Beside TwinCAT, PowerShell must be pointed at the .NET router first, and the broadcast search (`-all`) is not available there because TwinCAT owns UDP 48899 (skill `ads-powershell-testing`).
6. If it still does not route, raise the log level (`Logging__LogLevel__Default=Debug`, or `ENV_Logging__LogLevel__Default` for AdsRouterConsoleApp) and read the `TwinCAT.Ads.TcpRouter.AmsTcpIpRouter` messages (see `ads-logging-configuration`).

In code: `new AmsTcpIpRouter(localNetId, externalPort, loopbackIP, loopbackPort, loopbackExternalSubnet, AmsConfiguration.UdpDiscoveryPort, loggerFactory)` (`IPNetwork` subnet; an `IPAddress[]` overload takes single allowed IPs; see `btnStart_Click` in [AdsRouterWpfApp/MainWindow.xaml.cs](../../../Sources/RouterSamples/AdsRouterWpfApp/MainWindow.xaml.cs)), or `new AmsTcpIpRouter(configuration, loggerFactory)` to read the `AmsRouter` section (see [AdsRouterConsoleApp/src/Worker.cs](../../../Sources/RouterSamples/AdsRouterConsoleApp/src/Worker.cs)).

## Side by side with an installed TwinCAT router

The TwinCAT router owns `127.0.0.1:48898` and `<host IP>:48898`. Give the .NET router another NetId, `LoopbackIP` = host IP, `LoopbackPort` = 48900, `TcpPort` = 48901 and restrict `LoopbackExternalSubnet` (details: `docs/run-beneath-TwinCATRouter.md`).