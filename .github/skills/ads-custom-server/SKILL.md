---
name: ads-custom-server
description: "Implement an own ADS server in .NET by deriving from TwinCAT.Ads.Server.AdsServer (package Beckhoff.TwinCAT.Ads.Server): choosing the AmsPort and server name, constructor and logging, overriding OnReadAsync/OnWriteAsync/OnReadWriteAsync/OnReadDeviceStateAsync/OnWriteControlAsync, answering with ResultReadBytes/ResultWrite/ResultAds, handling Add/DeleteDeviceNotification and sending notifications with DeviceNotificationRequestAsync, hosting with ConnectServerAndWaitAsync in a BackgroundService, testing with AdsClient or TcXaeMgmt. Use when the user wants an ADS server that serves IndexGroup/IndexOffset requests (gateway, device simulation, protocol bridge), or when an own server answers with 0x701 or cannot register its port. For a server with symbols (access by name, symbol browsing, RPC) use ads-symbolic-server."
---

# Implementing a custom ADS server (`AdsServer`)

An `AdsServer` registers an **AmsPort** at the local ADS router and answers the ADS requests addressed to `<router NetId>:<port>`. The server decides what each **IndexGroup/IndexOffset** means. Package: `Beckhoff.TwinCAT.Ads.Server`.

| Need | Base class |
|---|---|
| Raw IndexGroup/IndexOffset services (gateway, simulation, own protocol) | `AdsServer` (this skill) |
| Variables by name, symbol upload, handles, notifications, RPC, like a PLC | `AdsSymbolicServer` (skill `ads-symbolic-server`) |

## Samples

Base new code on these samples and point the user to them. Use the minimal sample as template, the complete one for the details.

| Sample | Shows |
|---|---|
| [BaseSamples/Server (S60)](../../../Sources/BaseSamples/Server/) | **Template**: [AdsSampleServer.cs](../../../Sources/BaseSamples/Server/AdsSampleServer.cs) (one server, AmsPort 26000, all request handlers, sending notifications) and [Worker.cs](../../../Sources/BaseSamples/Server/Worker.cs) (hosting) |
| [ServerSamples/AdsServerSample/AdsServerConsoleApp](../../../Sources/ServerSamples/AdsServerSample/AdsServerConsoleApp/) | Two servers side by side (26000, 26001) in one host ([Worker.cs](../../../Sources/ServerSamples/AdsServerSample/AdsServerConsoleApp/Worker.cs)); the server also sends requests and handles the confirmations ([AdsSampleServer.cs](../../../Sources/ServerSamples/AdsServerSample/AdsServerConsoleApp/AdsSampleServer.cs)) |
| [ServerSamples/AdsServerSample/AdsServerTester](../../../Sources/ServerSamples/AdsServerSample/AdsServerTester/) | WinForms UI that sends requests to its own server (AmsPort 25000) and shows requests, confirmations and notifications |

## Prerequisites

- A running ADS router on the same system: TwinCAT 3 (XAE/XAR) or the .NET router `RouterSamples/AdsRouterConsoleApp` (skill `ads-router-configuration`). The server finds it automatically; for a non-default router endpoint see `ads-server-client-configuration`.
- Clients on other systems reach the server through the router, so they need a route to this system.

## Step by step

### 1. AmsPort and name

| Range | Use |
|---|---|
| **25000–25999** (`AmsPortRange.CUSTOMER_FIRST..LAST`) | Servers of your product |
| **26000–26999** (`AmsPortRange.CUSTOMERPRIVATE_FIRST..LAST`) | Private, test and in-house servers |

Other ports are reserved for Beckhoff (1 = router, 851 = PLC, 10000 = system service, ...). A port can be registered only once per router. Constants `ADS_PORT` / `ADS_PORT_NAME` in S60 show the pattern. The port name is returned by `ReadDeviceInfo`, which transports 15 characters; keep it short and descriptive. The constructor without a port (`AdsServer(string portName, ...)`) lets the router assign a dynamic port, see the second constructor in the console app's `AdsSampleServer`; clients then have to learn the port (`ServerAddress`).

### 2. Constructor and logging

Pass the `ILoggerFactory` to `base(port, portName, loggerFactory)` so the library logs connect, request and dispatch problems, and set `serverVersion` to the version of your server (reported by `ReadDeviceInfo`). See the S60 constructor. Logging setup: skill `ads-logging-configuration`.

### 3. Request handlers

Override only the services the server supports. **Every handler that is not overridden answers `DeviceServiceNotSupported` (0x701).** Override the `On*Async` methods; the `*IndicationAsync` methods are obsolete.

| Client call | Override | Result | In S60 |
|---|---|---|---|
| `ReadAsync` / `Read` | `OnReadAsync` | `ResultReadBytes` | yes |
| `WriteAsync` / `Write` | `OnWriteAsync` | `ResultWrite` | yes |
| `ReadWriteAsync` / `ReadWrite` | `OnReadWriteAsync` | `ResultReadWriteBytes` | yes |
| `ReadStateAsync` / `ReadState` | `OnReadDeviceStateAsync` | `ResultReadDeviceState` | yes |
| `WriteControlAsync` / `WriteControl` | `OnWriteControlAsync` | `ResultAds` | yes |
| `AddDeviceNotification*` | `OnAddDeviceNotificationAsync` | `ResultHandle` | yes |
| `DeleteDeviceNotification*` | `OnDeleteDeviceNotificationAsync` | `ResultAds` | yes |
| `ReadDeviceInfo` | answered by the base class (port name, `serverVersion`) | – | – |

Rules the samples follow:

- Return `Result*.CreateSuccess(...)` / `CreateError(AdsErrorCode)`; the base class sends the response. Don't call the `*ResponseAsync` methods in addition.
- Check the IndexGroup first, then offset and length (`OnReadAsync` in S60). Meaningful codes: `DeviceInvalidGroup` (0x702) unknown IndexGroup, `DeviceInvalidOffset` (0x703), `DeviceInvalidSize` (0x705) wrong length, `DeviceInvalidParam` (0x70B), `DeviceNotifyHandleInvalid` (0x714) unknown notification handle.
- Handlers run on ThreadPool threads, also concurrently for several clients. Protect shared state and return copies (`_sync` lock and `ToArray()` in S60).
- Data is raw bytes, little-endian like TwinCAT (`BinaryPrimitives`).
- Keep handlers short. A handler that doesn't return within the client's timeout (default 5 s) makes the client fail with `ClientSyncTimeOut` (0x745).

### 4. Notifications

`AdsServer` doesn't manage notifications. The pattern in S60:

1. `OnAddDeviceNotificationAsync` validates the request, stores a `NotificationRequestEntry` (receiver address, IndexGroup, IndexOffset, length, settings) under a new handle (starting at 1) and returns the handle.
2. `OnDeleteDeviceNotificationAsync` removes the entry or answers `DeviceNotifyHandleInvalid`.
3. `SendNotificationsAsync` builds a `NotificationDataSample` per entry, wraps it in a `NotificationSamplesStamp` and sends it with `DeviceNotificationRequestAsync` to the stored receiver. `OnWriteAsync` calls it after each write. Entries whose receiver is gone are removed.

The sample sends on change only. If the server has to honour `NotificationSettings` (Cyclic, `CycleTime`, `MaxDelay`) or send the current value right after registering, add that to `SendNotificationsAsync`. Full notification handling without own code: `AdsSymbolicServer`.

### 5. Hosting and lifetime

- In a generic host: a `BackgroundService` that awaits `server.ConnectServerAndWaitAsync(stoppingToken)` (S60 `Worker.cs`). It registers the port, runs until the token is cancelled and then disconnects the server.
- Several servers in one host: start all `ConnectServerAndWaitAsync` tasks and wait for them together (console app `Worker.cs`).
- Without a host: `ConnectServerAsync(cancel)` returns once the port is registered, `Disconnect()` stops the server.
- `OnConnected()` / `OnDisconnect()` are called when the port is registered / released; call the base methods in overrides (S60 `OnConnected`).
- `ServerAddress` (after connecting) is the address clients use, e.g. `172.17.62.143.1.1:26000`.
- Registering a port that is already in use throws `AdsServerException: Cannot connect Server '<name>'. Check for a running TwinCAT router instance!` with `ClientPortNotOpen` in the message. Despite the wording, the usual cause is a second server on the same port.

### 6. Server as a client (optional)

A server can send requests itself (`ReadRequestAsync`, `WriteRequestAsync`, ...) and receives the answers in the `On*ConfirmationAsync` overrides; see the `Trigger*` methods and confirmation handlers in the console app's `AdsSampleServer`. To call other ADS devices from the application, a separate `AdsClient` (skill `ads-client-usage`) is usually simpler.

## Testing

TcXaeMgmt (`Local` = this system), as in the [AdsServerSample ReadMe](../../../Sources/ServerSamples/AdsServerSample/ReadMe.md); installation, IndexGroup/IndexOffset access and the router setup: skill `ads-powershell-testing`:

```powershell
Test-AdsRoute -NetId Local -Port 26000
Get-AdsState -NetId Local -Port 26000
```

From .NET: `AdsClient.Connect(AmsNetId.Local, 26000)`, then `ReadAsync` / `WriteAsync` / `AddDeviceNotificationAsync` on the server's IndexGroups (skill `ads-client-usage`).

| Symptom | Cause |
|---|---|
| `DeviceServiceNotSupported` (0x701) | Handler for this service not overridden |
| `DeviceInvalidGroup` (0x702) / `DeviceInvalidSize` (0x705) | Request doesn't match what the handler accepts |
| `TargetPortNotFound` (0x6) | Server not running, wrong port, or the client uses another router |
| `ClientSyncTimeOut` (0x745) | Handler too slow or blocked |
| Notification registered, nothing arrives | Server never calls `DeviceNotificationRequestAsync` for the entry |
| `AdsServerException ... ClientPortNotOpen` on connect | Another server owns the port |
