---
name: ads-server-client-configuration
description: "Configure .NET AdsServer, AdsSymbolicServer and AdsClient/AdsSession samples to reach an ADS router: AmsNetId.Local, AmsPort selection, AmsRouter__LoopbackIP/LoopbackPort, AmsConfiguration:LoopbackAddress, ChannelProtocol, ADS-over-MQTT, testing with TcXaeMgmt. Use when a server/client cannot connect, when pointing samples or an own application at a non-default router endpoint, or when choosing an AmsPort for an own ADS server."
---

# ADS server / client configuration

## Where things are

- [Sources/ServerSamples/AdsServerSample/](../../../Sources/ServerSamples/AdsServerSample/) – custom `AdsServer` (console: AmsPorts 26000/26001 in `Worker.cs`; WinForms tester: AmsPort 25000).
- [Sources/ServerSamples/AdsSymbolicServerSample/](../../../Sources/ServerSamples/AdsSymbolicServerSample/) – symbolic server on AmsPort 25000, `MAIN.*` symbols, RPC methods.
- [Sources/DockerSamples/AdsServer/](../../../Sources/DockerSamples/AdsServer/), [AdsClient/](../../../Sources/DockerSamples/AdsClient/) – hosted services reading `AmsRouter` config from env vars (no prefix).
- [Sources/ClientSamples/AdsCli/](../../../Sources/ClientSamples/AdsCli/) – CLI client: `<NetId>:<Port> <Type> <Symbol> [value]`.
- [Sources/ClientSamples/AdsOverMqttApp/](../../../Sources/ClientSamples/AdsOverMqttApp/) – client over MQTT broker, no router; `src/appSettings.json`, `src/settings.env`.

## How a server/client finds the router

Servers and clients do not route; they connect to the router's **loopback endpoint** (default `127.0.0.1:48898`). Ways to change it:

| Mechanism | Used by |
|---|---|
| Env `AmsRouter__LoopbackIP` + `AmsRouter__LoopbackPort` (evaluated by `Beckhoff.TwinCAT.Ads` >= 7.0.415) | AdsSymbolicServerSample, DockerSamples |
| Env `AmsConfiguration:LoopbackAddress` + `AmsConfiguration:LoopbackPort`, applied to `AmsConfiguration.RouterLoopbackEndPoint` in code | AdsCli |
| `AmsRouter__ChannelProtocol=AdsOverMqtt` + `AmsRouter__Mqtt__0__Address/Port/Topic` | MQTT compose, AdsOverMqttApp |
| `AmsRouter` section in `IConfiguration` passed to `AdsSession(address, settings, configuration, loggerFactory, ...)` | DockerSamples AdsClient |

`AmsNetId.Local` is the router's NetId (or `AmsRouter:NetId` in MQTT mode). It must be resolvable before a session connects.

On a system with TwinCAT installed, servers and clients connect over TwinCAT's own channel (Unix socket or the TwinCAT DLL) and don't use the loopback endpoint. To reach a .NET router there, also set `AmsRouter__ChannelPortType=Loopback`. Check the NetId a process actually uses (e.g. `Get-AmsNetId` in PowerShell, skill `ads-powershell-testing`).

The router must accept the client's source IP: same host, or `LoopbackExternalSubnet` / `LoopbackExternals` on the router.

## Ports

- Custom servers: AmsPort 25000–25999 (`AmsPortRange.CUSTOMER_FIRST..LAST`), private 26000–26999.
- Router: AmsPort 1. System service: AmsPort 10000. PLC runtime: 851.

## Procedure

1. Start the router (see `ads-router-configuration`) or MQTT broker first.
2. Set the loopback/MQTT settings for the server, then start it and check the logged `ServerAddress`.
3. Configure the client the same way and target `<router NetId>:<server port>`.
4. Verify with TcXaeMgmt (skill `ads-powershell-testing`):
   ```powershell
   Test-AdsRoute -NetId <netid> -Port 25000
   $s = New-TcSession -NetId Local -Port 25000; $s | Get-AdsState; $s | Read-TcValue -Path MAIN.int1
   ```
5. Still failing: pass an `ILoggerFactory` to the server/client and check the connect and channel messages (see `ads-logging-configuration`).

## Notes

- With a local TwinCAT installation, servers/clients connect to the TwinCAT router automatically (no settings needed).
- AdsOverMqttApp: stop a local TwinCAT router (`Stop-Service TcSysSrv`) before running.
