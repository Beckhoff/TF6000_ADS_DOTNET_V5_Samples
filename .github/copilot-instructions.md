# TF6000 ADS .NET Samples – Copilot instructions

Official Beckhoff sample code for **TF6000 | TwinCAT ADS .NET** (NuGet `Beckhoff.TwinCAT.Ads`), licensed 0BSD. The people using this repository are **customers** who run the samples, learn the API from them and copy code into their own applications. Help them get a sample running, understand it and adapt it — answers should be practical, refer to the sample code and the official documentation, and work with the published NuGet packages.

## Prerequisites (check these first when something does not work)

- **.NET 10 SDK.** All projects target `net10.0` (WinForms/WPF samples: `net10.0-windows`, Windows only).
- **An ADS router.** Either a local **TwinCAT 3** installation (XAE or XAR; its router is used automatically), the .NET router from `RouterSamples/AdsRouterConsoleApp` (no TwinCAT needed), or an MQTT broker for ADS-over-MQTT.
- **A target.** Most `BaseSamples` need a running PLC on AmsPort **851** with the demo project [TwinCAT_Demo_PLC](../Sources/BaseSamples/TwinCAT_Demo_PLC) activated. Server samples are their own target.
- **Routes.** A remote target needs a route from this system **and a backroute** on the remote system.
- Packages come from **nuget.org**; no private feed or credentials are needed.

## Layout (`Sources/`)

| Folder | Content |
|---|---|
| `BaseSamples/` | Classic client samples `S01`–`S80` against a TwinCAT PLC: read/write by IndexGroup/Offset and by name, strings, DT/TIME, arrays, structs, `ReadAny`/`WriteAny`, PLC start/stop, symbol browsing, sum commands, state changes, RPC method calls, `AdsSession` (WPF), heartbeat and Reactive Extensions. `TwinCAT_Demo_PLC/` and `SamplePlc/` hold the PLC projects. |
| `ClientSamples/` | `AdsCli` (command line client, also as container), `AdsOverMqttApp` (client via MQTT broker, no router), `WpfAdsSession` (symbol browser). |
| `ServerSamples/` | `AdsServerSample` (custom `AdsServer`, console + WinForms tester), `AdsSymbolicServerSample` (symbolic server on AmsPort 25000, also as container). |
| `RouterSamples/` | `AdsRouterConsoleApp` (standalone .NET router, also as container), `AdsRouterAndClientConsoleApp`, `AdsRouterWpfApp`. |
| `DockerSamples/` | Compose setups: router + server + client + PowerShell, or Mosquitto MQTT broker instead of a router. |
| `AdsSecureSamples/` | Secure ADS (TLS) with certificates. |
| `ProviderSamples/` | `CustomSessionProvider` (custom session / symbol provider). |
| `ManagementSamples/` | `PwshBroadcastSearch` (hosting PowerShell and the TcXaeMgmt module from .NET). |

Each sample has a `README.md`/`ReadMe.md`; the [root README](../README.md) lists them all. Each area has its own `.sln`. Build or run one sample with `dotnet build <csproj>` / `dotnet run --project <csproj>`.

## Key ADS facts

- AMS/TCP port **48898**, UDP **48899** (broadcast search, route management). Only one router can own 48898 per IP address. To run the .NET router beside TwinCAT, either stop `TcSysSrv`, or move the .NET router's endpoints with `AmsRouter:LoopbackIP`/`LoopbackPort`/`TcpPort` (see `ads-router-configuration`).
- Well-known AmsPorts: router **1**, system service **10000**, first PLC runtime **851**.
- Custom ADS servers must use AmsPorts **25000–25999** (`AmsPortRange.CUSTOMER_FIRST..LAST`) or **26000–26999** (`AmsPortRange.CUSTOMERPRIVATE_FIRST..LAST`).
- Settings live in the `AmsRouter` configuration section (`appsettings.json`, env vars `AmsRouter__...`, command line). In env var names always use `__`; `:` only works on Windows.
- Test tooling: the PowerShell module **TcXaeMgmt** (`Test-AdsRoute`, `Get-AdsRoute`, `Get-AdsState`, `New-TcSession`, `Read-TcValue`). A future version can be published under the successor name **Beckhoff.TwinCAT.Management** (skill `ads-powershell-testing`).

## Guidance when helping with application code

- Prefer the **async API** (`ReadValueAsync`, `ReadStateAsync`, …) with a `CancellationToken`; do not block on `.Result`/`.Wait()`.
- Dispose `AdsClient`, `AdsSession` and notification registrations (`using`). Reuse one connected client per target instead of connecting per request.
- Accessing PLC variables by name: create a variable handle once and reuse it, or use the symbol loader once per connection. Uploading all symbols on every access is slow on large PLC projects.
- Keep notification handlers short; hand work over to another thread or queue instead of doing long-running work inside the handler.
- To check whether two `AmsNetId`s denote the same system, use `IsSameTarget`, not `==`: `127.0.0.1.1.1` and the local NetId are different values for the same system.
- Pass an `ILoggerFactory` to ADS objects so problems can be diagnosed (see `ads-logging-configuration`).
- Answer API questions from the published documentation ([Beckhoff Information System – ADS .NET](https://infosys.beckhoff.com/english.php?content=../content/1033/tc3_ads.net/index.html&id=3120360106606588270)) and the XML docs of the NuGet packages. Do not invent API members; if unsure, check the package or say so.
- For problems you cannot solve from the samples and the documentation, point the user to their local Beckhoff support (<https://www.beckhoff.com/contact/>).

## Skills in this repo

- `ads-router-configuration` – configure `AdsRouterConsoleApp` / `AmsTcpIpRouter`: NetId, routes, ports, side by side with TwinCAT.
- `ads-server-client-configuration` – connect AdsServers/AdsClients to a router, MQTT broker or non-default loopback endpoint.
- `ads-docker-deployment` – build and run router/server/client containers (compose, host and bridged networks).
- `ads-logging-configuration` – enable and tune logging of the ADS libraries, file logging, collecting logs for support.
- `ads-client-usage` – use `AdsClient`/`AdsSession`: access by name, handle, symbol loader, sum commands, notifications, RPC, type mapping, error codes.
- `ads-custom-server` – implement an own `AdsServer` for IndexGroup/IndexOffset services.
- `ads-symbolic-server` – implement an own `AdsSymbolicServer` with symbols, notifications and RPC methods.
- `ads-powershell-testing` – install TcXaeMgmt (successor name Beckhoff.TwinCAT.Management) and test own servers and the .NET router from PowerShell.

## When changing or adapting samples

- Keep the samples minimal and self-explanatory — they are documentation.
- Configuration keys, ports and IPs usually appear in several places (`ReadMe.md`, `appsettings.json`, `.env` files, compose files, Dockerfiles). Change them together, or the sample and its description no longer match.
- Never put credentials, tokens or customer-specific addresses into files that are committed.
