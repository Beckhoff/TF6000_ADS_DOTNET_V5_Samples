# TF6000 ADS .NET Samples – Repository Overview

Official Beckhoff sample code for **TF6000 | TwinCAT ADS .NET** (NuGet `Beckhoff.TwinCAT.Ads`). Licensed 0BSD. Public on GitHub (`Beckhoff/TF6000_ADS_DOTNET_V5_Samples`), so never commit Beckhoff-internal URLs, credentials or PATs.

## Tech baseline

- All projects target **`net10.0`** (WinForms/WPF samples: `net10.0-windows`) and reference **`Beckhoff.TwinCAT.Ads` 7.\*** (plus `.Server`, `.TcpRouter`, `.SymbolicServer`, `.Reactive`, `.ConfigurationProviders` where needed).
- Container images use `mcr.microsoft.com/dotnet/sdk:10.0` / `runtime:10.0`.
- Hosted samples use `Host.CreateDefaultBuilder` + `IConfiguration` + `ILoggerFactory`; ADS settings live in the `AmsRouter` configuration section.

## Layout (`Sources/`)

| Folder | Content |
|---|---|
| `BaseSamples/` | Classic client samples (`S01`–`S80`: read/write by name, structs, arrays, notifications, sum commands, Rx, WPF connection observer) against a TwinCAT PLC. `TwinCAT_Demo_PLC/` and `SamplePlc/` hold the PLC projects. |
| `ClientSamples/` | `AdsCli` (CLI client + Dockerfile), `AdsOverMqttApp` (client via ADS-over-MQTT, no router), `WpfAdsSession`. |
| `ServerSamples/` | `AdsServerSample` (custom `AdsServer`, console + WinForms tester), `AdsSymbolicServerSample` (symbolic server, AmsPort 25000, Dockerfile + `docs/run-as-container.md`). |
| `RouterSamples/` | `AdsRouterConsoleApp` (standalone `AmsTcpIpRouter`, Dockerfile, `docs/`), `AdsRouterAndClientConsoleApp`, `AdsRouterWpfApp`. `ReadMe.md` documents router configuration. |
| `DockerSamples/` | Compose scenarios: `docker-compose.routerconsole.yml` (router + server + client + pwsh) and `docker-compose.mqtt.yml` (Mosquitto instead of router). Env in `config-*.env`. |
| `AdsSecureSamples/` | Secure ADS (TLS) console app with certificates. |
| `ProviderSamples/` | `CustomSessionProvider` (custom session / symbol provider). |
| `ManagementSamples/` | `PwshBroadcastSearch` (PowerShell binary module sample). |

Each area has its own `.sln`; there is no root solution. Build a single sample with `dotnet build <path-to-csproj>`.

## Key ADS facts

- AMS/TCP port **48898** (0xBF02), UDP broadcast/route management **48899**. Only one router may own 48898 per IP – when running beside TwinCAT, either stop `TcSysSrv`, or keep it running and move the .NET router's local endpoint via `AmsRouter:LoopbackIP` (e.g. `192.168.20.2`) and `AmsRouter:LoopbackPort` (e.g. `48900`) in the `AmsRouter` configuration section (env: `AmsRouter__LoopbackIP` / `AmsRouter__LoopbackPort`), so it does not collide with 48898 (`AmsRouter:TcpPort`).
- Custom AdsServers use AmsPorts in **25000–25999** (`AmsPortRange.CUSTOMER_FIRST..LAST`) or in the customer-private range **26000–26999** (`AmsPortRange.CUSTOMERPRIVATE_FIRST..LAST`, used by `AdsServerSample`). Never use AmsPorts outside these two ranges for custom servers.
- Routes need a **backroute** on the remote system.
- Test tooling: PowerShell module **TcXaeMgmt** (`Test-AdsRoute`, `Get-AdsState`, `New-TcSession`, `Read-TcValue`).

## Skills in this repo

- `ads-router-configuration` – configure `AdsRouterConsoleApp` / `AmsTcpIpRouter`.
- `ads-server-client-configuration` – connect AdsServers/AdsClients to a router, MQTT or loopback endpoint.
- `ads-docker-deployment` – build and run router/server/client containers (compose, host and bridged networks).

## Conventions

- Keep samples minimal and self-explanatory; samples are documentation.
- When changing configuration keys, ports or IPs, update the matching `ReadMe.md`, `.env` files, compose files and Dockerfiles together.
- Use the `#<workitem-id>` suffix on commit subjects for Azure DevOps linking.
