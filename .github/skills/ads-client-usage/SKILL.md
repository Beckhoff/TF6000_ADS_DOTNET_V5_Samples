---
name: ads-client-usage
description: "Use the TwinCAT ADS .NET client (AdsClient, AdsSession; package Beckhoff.TwinCAT.Ads) to communicate with a TwinCAT PLC or any ADS device: connecting (AmsNetId, AmsPort 851, routes), reading/writing by name (ReadValueAsync/WriteValueAsync), by variable handle (CreateVariableHandleAsync, ReadAnyAsync, WriteAnyAsync), by IndexGroup/IndexOffset, PLC-to-.NET type mapping (STRING, TIME, DT, structs, arrays), the symbol loader (SymbolLoaderFactory, ISymbol, DynamicTree), sum commands (SumSymbolRead/Write), device notifications (AddDeviceNotificationExAsync, AdsNotificationEx), RPC method calls, PLC state and start/stop, Reactive extensions, AdsSession reconnect and connection state, result objects vs. exceptions, timeouts and ADS error codes. Use when writing or reviewing application code that reads or writes PLC variables, when choosing between access methods, or when a client call fails with an ADS error."
---

# Using the ADS client (`AdsClient`, `AdsSession`)

Package **`Beckhoff.TwinCAT.Ads`**; namespaces `TwinCAT`, `TwinCAT.Ads`, `TwinCAT.Ads.TypeSystem`, `TwinCAT.TypeSystem`, `TwinCAT.Ads.SumCommand`, `TwinCAT.PlcOpen`. Reactive extensions: `Beckhoff.TwinCAT.Ads.Reactive`.

Base new code on the samples below and point the user to them. Most BaseSamples need the PLC project [TwinCAT_Demo_PLC](../../../Sources/BaseSamples/TwinCAT_Demo_PLC/) running on the local system (AmsPort 851). Every BaseSample folder has a `README.md`.

## Where each topic is shown

| Topic | Sample | Where |
|---|---|---|
| Read/write by IndexGroup/IndexOffset (`%M` flags) | [S01 ReadWriteFlag](../../../Sources/BaseSamples/ReadWriteFlag/Form1.cs) | `ReadIndexGroupIndexOffset`, `ReadIndexGroupIndexOffsetAsync` |
| All access methods side by side: IndexGroup/Offset, handle, name, `ISymbol`, symbol loader, dynamic symbols, `ValueChanged` | [S01 ReadWriteFlag](../../../Sources/BaseSamples/ReadWriteFlag/Form1.cs) | `ReadAny`, `ReadAnyAsync` |
| Variable handle with raw bytes | [S02 AccessByVarName](../../../Sources/BaseSamples/AccessByVarName/AccessByVarName.cs) | `Main` |
| Notifications: raw (`AdsNotification`), sum notifications, `Symbol.ValueChanged` | [S03 EventReading](../../../Sources/BaseSamples/EventReading/Form1.cs) | `RegisterNotifications(Async)`, `RegisterSumNotificationsAsync`, `SymbolValueChanged` |
| Notifications with typed values (`AddDeviceNotificationEx(Async)`, `AdsNotificationEx`) | [S14 ReadWriteAnyType](../../../Sources/BaseSamples/ReadWriteAnyType/Form1.cs) | `ReadWriteAnyTypeAsync`, `ReceiveNotifications`, `btnAddNotifications_Click` |
| STRING / WSTRING | [S10 ReadWriteString](../../../Sources/BaseSamples/ReadWriteString/Form1.cs) | `CodeSampleReadString(Async)`, `CodeSampleReadWString(Async)`, `CodeSampleStringAny(Async)` |
| TIME, LTIME, DATE (`TwinCAT.PlcOpen`) | [S11 ReadWriteDateTime](../../../Sources/BaseSamples/ReadWriteDateTime/Form1.cs) | `ReadWritePlcOpenTypes(Async)`, `ReadWritePlcOpenTypesAny(Async)` |
| Arrays via the symbol loader | [S12 ReadArray](../../../Sources/BaseSamples/ReadArray/Form1.cs) | `btnRead_Click` |
| Writing a struct as raw bytes | [S13 WriteStruct](../../../Sources/BaseSamples/WriteStruct/Form1.cs) | `btnWrite_Click` |
| `ReadAny`/`WriteAny` with bool, float, string, arrays, structs (`StructLayout`) | [S14 ReadWriteAnyType](../../../Sources/BaseSamples/ReadWriteAnyType/Form1.cs) | `ReadWriteAnyType(Async)`, `PlcStruct`, `ComplexStruct` |
| PLC start/stop (`ReadState`, `WriteControl`) | [S20 PLCStartStop](../../../Sources/BaseSamples/PLCStartStop/PLCStartStop.cs) | `Main` |
| Browsing symbols and data types | [S21 ReadVariableDeclaration](../../../Sources/BaseSamples/ReadVariableDeclaration/Form1.cs) | `Form1_Load`, `CreateNewNode`, `SetSymbolInfo` |
| Sum commands (`SumSymbolRead`, `SumSymbolWrite`) | [S22 SumReadWrite](../../../Sources/BaseSamples/SumReadWrite/Form1.cs) | `readSymbolic_Click`, `writeSymbolic_Click` |
| Router and PLC state changes (`RouterStateChanged`, `AdsStateChanged`) | [S23 TcStateChange](../../../Sources/BaseSamples/TcStateChange/Form1.cs) | `Form1_Load` |
| RPC method call | [S30 MethodCall](../../../Sources/BaseSamples/MethodCall/Form1.cs) | `InvokeRpcMethod("MAIN.fbMath", "mAdd", ...)` |
| `AdsSession` connection state | [S40 WPFConnectionObserver](../../../Sources/BaseSamples/WPFConnectionObserver/MainWindow.xaml.cs) | `Window_Loaded`, `_session_ConnectionStateChanged` |
| Heartbeat, client and session timeouts | [S50 Heartbeat](../../../Sources/BaseSamples/Heartbeat/Program.cs) | `Main` |
| Reactive extensions (`WhenNotification`, `PollValues`, state observables) | [S80 Reactive](../../../Sources/BaseSamples/Reactive/Program.cs) | `SubscribeReactive*` |
| Hosted client: `AdsSession` with `IConfiguration` and `ILoggerFactory` | [DockerSamples/AdsClient](../../../Sources/DockerSamples/AdsClient/Worker.cs) | `ExecuteAsync` |
| Symbol browser with `AdsSession` | [ClientSamples/WpfAdsSession](../../../Sources/ClientSamples/WpfAdsSession/) | |
| Command line client, also as container | [ClientSamples/AdsCli](../../../Sources/ClientSamples/AdsCli/) | |
| Client via MQTT broker, no router | [ClientSamples/AdsOverMqttApp](../../../Sources/ClientSamples/AdsOverMqttApp/) | |

## Connecting

- `client.Connect(AmsNetId.Local, 851)` for the local PLC, `client.Connect(new AmsNetId("5.1.2.3.1.1"), 851)` for a remote one. `Connect` sends nothing; the first request shows whether the target is reachable.
- AmsPorts: 851 = first PLC runtime (852, ... further runtimes), 10000 = system service, 1 = router; own ADS servers use 25000–26999.
- A remote target needs a route on this system **and** a backroute on the target. `TargetMachineNotFound` (0x7) = no route.
- Keep **one client per target** open for the lifetime of the application and dispose it at the end. Don't connect per request. One client can run several requests concurrently.
- `client.Timeout` (default 5000 ms) is the timeout per request; `new AdsClient(new AdsClientSettings(timeout))` sets it at construction (S50).
- Pass an `ILoggerFactory` (`new AdsClient(loggerFactory)`) so connection, timeout and router messages are logged (skill `ads-logging-configuration`).

### `AdsClient` or `AdsSession`?

| | `AdsClient` | `AdsSession` |
|---|---|---|
| Use for | Tools, scripts, short-lived access | Long-running applications, services, HMIs |
| Connection loss | Each request fails until the target is back | Fails fast while the target is gone, then reconnects; `ConnectionStateChanged` event (S40) |
| API | `AdsClient` | `session.Connect()` returns the connection; `IAdsConnection` has the same read/write/notification API |

## Choosing an access method

| Method | Use when | Sample |
|---|---|---|
| **By name** (`ReadValueAsync<T>(path)`, `WriteValueAsync(path, value)`) | Occasional access to single variables. The client resolves the symbol once and caches it | S01 `ReadAny(Async)` |
| **By handle** (`CreateVariableHandleAsync` → `ReadAnyAsync<T>` / `WriteAnyAsync` → `DeleteVariableHandleAsync`) | The same variable is accessed often; fastest per call. Delete handles that are no longer needed | S01, S02, S10, S11, S14 |
| **Symbol loader** (`SymbolLoaderFactory.Create(client, SymbolLoaderSettings.Default)`) | Browsing, generic tools, structs/arrays without own .NET types. **Uploads all symbols and types of the PLC**: create it once per connection, not per access | S01, S12, S21, S22 |
| **Dynamic symbols** (`SymbolLoaderSettings.DefaultDynamic`) | C# `dynamic` access (`main.nCounter`). Uploads the complete tables as well | S01 `ReadAny` |
| **Sum commands** | Many variables in one round trip | S22 |
| **Notifications** | Values that change; avoids polling | S03, S14, S80 |
| **IndexGroup/IndexOffset** (`ReadAsync(ig, io, length)`, `WriteAsync(ig, io, data)`) | Devices without symbols (I/O, CoE, own servers), `%M` flags | S01 |

Raw reads return the data: `ReadAsync(handle or ig/io, length, cancel)` (`ResultReadBytes.Data`) and `ReadAsResult(...)` for the synchronous API. The overloads that take a caller-supplied `Memory<byte>` buffer are obsolete.

## Notifications

- `OnChange` sends when the value changes, `Cyclic` every cycle; `NotificationSettings(mode, cycleTime, maxDelay)` in ms.
- Handlers run on the client's notification thread. Keep them short; marshal to the UI thread (S03 comments show `SynchronizationContext`) or hand work to a queue. A slow handler delays all later notifications of this client.
- Delete notifications that are no longer needed; every registration costs resources on the target. For many values prefer a few structures, sum notifications (S03) or polling with sum commands.

## PLC types in .NET

| PLC | .NET |
|---|---|
| BOOL | `bool` |
| BYTE, USINT / SINT | `byte` / `sbyte` |
| WORD, UINT / INT | `ushort` / `short` |
| DWORD, UDINT / DINT | `uint` / `int` |
| LWORD, ULINT / LINT | `ulong` / `long` |
| REAL / LREAL | `float` / `double` |
| STRING(n) / WSTRING(n) | `string`; by handle pass the length `n` (S10, S14) |
| TIME, LTIME, TOD, DATE, DT | `TwinCAT.PlcOpen.TIME`, `LTIME`, `TOD`, `DATE`, `DT` (S11) |
| ENUM | underlying integer type |
| ARRAY [0..n] OF T | `T[]`; by handle pass the element count (S14) |
| STRUCT | class/struct whose layout matches the PLC: TwinCAT 3 aligns members (`Pack = 8`) unless the PLC type has `{attribute 'pack_mode' := '1'}`; see the comments above `PlcStruct` in S14. Or use the symbol loader without own types |

By handle, a .NET type that doesn't match the PLC type throws `MarshalException` (e.g. `Marshalling size is '4' bytes, but read data is '2' bytes` for an `INT` read as `int`). By name, the client converts to the requested type. Check the PLC declaration first.

## Results and errors

- **Async methods** return result objects (`ResultValue<T>`, `ResultWrite`, `ResultHandle`, ...) with `ErrorCode` and `Succeeded`. They don't throw for ADS errors; check `Succeeded` or call `ThrowOnError()`.
- **Sync methods** throw `AdsErrorException` (`ErrorCode`). The `Try*` variants return the error code.
- Prefer the async API in applications; don't block on `.Result` / `.Wait()`.

| Error | Meaning | Typical fix |
|---|---|---|
| `TargetMachineNotFound` (0x7) | No route to the AmsNetId | Add a route (and the backroute on the target) |
| `TargetPortNotFound` (0x6) | Target reachable, port not registered | PLC not started / no PLC project, wrong port |
| `ClientSyncTimeOut` (0x745) | No answer within `Timeout` | Target down, network or overload; retry, it is not necessarily permanent |
| `DeviceSymbolNotFound` (0x710) | Variable doesn't exist | Typo, missing `MAIN.` prefix, variable optimised away, PLC project changed |
| `DeviceSymbolVersionInvalid` (0x711) | PLC project downloaded again | Create handles / reload symbols again |
| `DeviceInvalidState` (0x712) | PLC not in Run | Start the PLC (S20) |
| `DeviceInvalidSize` (0x705) | Requested length doesn't match the variable | Fix length or type mapping |
| `DeviceServiceNotSupported` (0x701) | The target doesn't implement this service | Use another access method |
