---
name: ads-symbolic-server
description: "Implement an own symbolic ADS server in .NET by deriving from TwinCAT.Ads.Server.AdsSymbolicServer (package Beckhoff.TwinCAT.Ads.SymbolicServer): defining data types (PrimitiveType, StringType, StructType, ArrayType, EnumType, AliasType, PointerType, ReferenceType), DataAreas and symbols in OnCreateSymbols, storing values and implementing OnGetValue/OnSetValue/OnReadRawValue/OnWriteRawValue with SymbolicAnyTypeMarshaler, publishing value changes with SetValue so OnChange notifications fire, struct value classes, sub-element access, RPC methods with OnRpcInvoke, hosting, and testing with AdsClient or TcXaeMgmt (New-TcSession, Read-TcValue). Use when clients should access the server's variables by name, browse its symbols, subscribe to notifications or call methods, like on a PLC."
---

# Implementing a symbolic ADS server (`AdsSymbolicServer`)

An `AdsSymbolicServer` behaves like a small PLC: clients upload its symbols and data types, read and write variables **by name or handle**, register notifications and call RPC methods. The base class implements these ADS services; the derived class provides the **symbol table** and the **values**. Package: `Beckhoff.TwinCAT.Ads.SymbolicServer`.

For a server that only answers raw IndexGroup/IndexOffset requests use `AdsServer` (skill `ads-custom-server`).

## Samples

Base new code on these samples and point the user to them.

| Sample | Shows |
|---|---|
| [ServerSamples/AdsSymbolicServerSample](../../../Sources/ServerSamples/AdsSymbolicServerSample/) | **Reference.** [AdsSymbolicServer.cs](../../../Sources/ServerSamples/AdsSymbolicServerSample/AdsSymbolicServer.cs): all type kinds, symbols on AmsPort 25000, value storage with member/element access, RPC methods, simulated value changes. [Program.cs](../../../Sources/ServerSamples/AdsSymbolicServerSample/Program.cs): starts the server and accesses it in-process with an `AdsSession` (by symbol, by name, by IndexGroup/IndexOffset, RPC, notifications). [ReadMe.md](../../../Sources/ServerSamples/AdsSymbolicServerSample/ReadMe.md): testing with TcXaeMgmt; [docs/run-as-container.md](../../../Sources/ServerSamples/AdsSymbolicServerSample/docs/run-as-container.md): Docker |
| [DockerSamples/AdsServer](../../../Sources/DockerSamples/AdsServer/) | The same server as hosted service: [Worker.cs](../../../Sources/DockerSamples/AdsServer/Worker.cs) (`BackgroundService`), constructor with `IConfiguration` and `ILoggerFactory` in [AdsServer.cs](../../../Sources/DockerSamples/AdsServer/AdsServer.cs) |

Method names below refer to `SymbolicTestServer` in `AdsSymbolicServerSample/AdsSymbolicServer.cs`.

## Prerequisites

As for every ADS server: a running ADS router on the same system (TwinCAT 3 or the .NET router) and a route for remote clients. AmsPort from **25000–25999** (product servers) or **26000–26999** (private/test servers). Pass the `ILoggerFactory` to the base constructor (skill `ads-logging-configuration`).

## Step by step

### 1. Symbol table: `OnCreateSymbols`

`OnCreateSymbols()` calls `AddSymbols()`, which builds everything on `symbolFactory`:

1. **Data types**, registered with `AddType`. Every type a symbol uses must be registered, including the member types of structs, the element types of arrays and the base types of enums, aliases, pointers and references (`BYTE` for `PCCH`). A missing type breaks the data-type upload; clients notice it when they browse or load symbols.
2. **DataAreas** (`new DataArea(name, indexGroup, indexOffset, size)`) with `AddDataArea`: virtual address ranges in which the factory places the symbols.
3. **Symbols** with `AddSymbol(instancePath, dataType, dataArea)`. PLC-like paths (`Main.x`, `Globals.y`); clients see the first segment as root node.
4. **Initial values** in the value storage (`_symbolValues`).

`OnCreateSymbols` runs before the port is announced, so no client request can arrive before the symbols exist.

Type construction as in `AddSymbols`:

| PLC type | Construction | Stored .NET value |
|---|---|---|
| BOOL, BYTE, INT, DINT, REAL, LREAL, ... | `new PrimitiveType("DINT", typeof(int))` | `bool`, `byte`, `short`, `int`, `float`, `double`, ... |
| STRING(n) / WSTRING(n) | `new StringType(n, Encoding.UTF8)` / `new StringType(n, Encoding.Unicode)` | `string` |
| STRUCT | `new StructType("MYSTRUCT").AddAligned(new Member("a", dtBool))...` | value class, see 3. |
| ARRAY | `new ArrayType(dtInt, new DimensionCollection().AddDimension(new Dimension(0, 4)))` | `short[]`, `short[,]`, `MyStruct[]` |
| ENUM | `new EnumType<int>("MYENUM", dtDInt, new EnumValueCollection<int>().AddValue("Red", 1))` | enum name as `string` |
| ALIAS | `new AliasType("MYALIAS", dtEnum)` | value of the base type |
| POINTER TO / REFERENCE TO | `new PointerType(dtInt, PlatformPointerSize)` / `new ReferenceType(...)` | address |
| Interop string pointer | `PCCHType.Create()` (needs `BYTE`) | `string` / `byte[]` |

The table can be changed at runtime (`RemoveSymbol`, `ClearSymbols`, `RemoveType`, ...).

### 2. Values: the four abstract methods

| Method | Called for | In the sample |
|---|---|---|
| `OnGetValue(symbol, out value)` | Every read and notification check | Looks up `_symbolValues`; for members/elements (`Main.myStruct1.b`, `Main.myArray1[1,0]`) it finds the root symbol (`getValueRoot`) and resolves the rest of the path (`GetSubValue`) |
| `OnSetValue(symbol, value, out valueChanged)` | Every write | Replaces the value or a member/element (`SetSubValue`) and reports `valueChanged` |
| `OnReadRawValue(symbol, span)` | Read requests | `OnGetValue` + `SymbolicAnyTypeMarshaler.TryMarshal` |
| `OnWriteRawValue(symbol, span)` | Write requests | `SymbolicAnyTypeMarshaler.Unmarshal` + `SetValue` |

- Clients can access any member or element, not only the root symbols. A storage keyed by instance path must resolve sub-paths as the sample does.
- `valueChanged` drives OnChange notifications: compare by **value** (`Equals`), not by reference. Value classes need an `Equals` override.
- The stored .NET type must match the data type (`short` for `INT`, not `int`).
- Handlers can be called concurrently; protect the storage if values are changed from other threads.

### 3. Struct values

`SymbolicAnyTypeMarshaler` converts structs with the .NET interop marshaler, so the value class must match the `StructType` byte for byte. `MyStruct` at the end of the sample: `[StructLayout(LayoutKind.Explicit, Pack = 1)]`, one `[FieldOffset]` per member, strings as `[MarshalAs(UnmanagedType.ByValTStr, SizeConst = n + 1)]`, `bool` as `[MarshalAs(UnmanagedType.U1)]`, a parameterless constructor. Take the offsets from the uploaded type (`Get-TcSymbol -Recurse` shows them).

### 4. Value changes and notifications

Notifications are handled by the base class: for each registration the server checks the value every `BaseTick` (default 10 ms; set before connecting) and sends it according to the client's settings.

A change is detected only if it goes through **`SetValue(...)`**, which calls `OnSetValue`. `OnConnected` starts a timer that calls `toggleValues`, which changes `Globals.bool1` with `SetValue`. Changing the storage directly bypasses change detection. Call `base.OnConnected()` and `base.OnDisconnect()` in overrides; they start and stop the notification handling.

### 5. RPC methods

Methods belong to a struct type: `new RpcMethod("Method1").AddParameter(...).SetReturnType(...)` and `StructType.AddMethod(...)` (type `MYRPCSTRUCT`, symbols `*.rpcInvoke1` in `AddSymbols`). `OnRpcInvoke` gets the instance, the method and the parameter values, and dispatches to `MyStruct.Method1`...`Method5`. `[out]` parameters are returned by assigning `parameterValues[i]`. The client side is `CallRpcMethods` in `Program.cs`.

### 6. Device state

The base class doesn't answer `ReadDeviceState`. Override `OnReadDeviceStateAsync` (the sample reports `Run`), otherwise `Get-AdsState` and `ReadStateAsync` get `DeviceServiceNotSupported` (0x701).

### 7. Hosting

Like an `AdsServer`: `ConnectServerAndWaitAsync(cancel)` in `Program.Main` (console) or in a `BackgroundService` (`DockerSamples/AdsServer/Worker.cs`). Details: skill `ads-custom-server`.

## What the base class provides

Symbol and data-type upload, single symbol lookup (`SymbolInfoByNameEx`), handle by name and value by handle, value by name, handle release, notifications, RPC and `ReadDeviceInfo`.

Sum commands (IndexGroups 0xF080–0xF082) are not implemented. Sum reads, sum writes and the client's handle cache still work: the `AdsClient` falls back to single requests and logs `The device rejected the sum command with IndexGroup 0xF08x (DeviceServiceNotSupported), falling back to discrete sub commands.` This warning is expected.

If `OnReadAsync`, `OnWriteAsync` or `OnReadWriteAsync` are overridden, the base implementation must be called for all IndexGroups the override doesn't handle, or symbol access stops working.

## Testing

As in the sample's ReadMe (installation and more commands: skill `ads-powershell-testing`):

```powershell
$s = New-TcSession -NetId Local -Port 25000
$s | Get-AdsState
$s | Get-TcSymbol -Recurse
$s | Read-TcValue -Path Main.string1
$s | Write-TcValue -Path Main.string1 -Value 'New value' -Force
```

From .NET see the `Call*` methods in `Program.cs`, or skill `ads-client-usage`.

| Symptom | Cause |
|---|---|
| `DeviceSymbolNotFound` (0x710) | Symbol not added, path misspelled, or `OnGetValue` doesn't resolve this (sub-)path |
| `DeviceServiceNotSupported` (0x701) on `Get-AdsState` | `OnReadDeviceStateAsync` not overridden |
| `DeviceInvalidSize` (0x705) on read | Stored .NET value doesn't match the data type |
| Struct values garbled | Value class layout doesn't match the `StructType` offsets |
| Strings garbled | Bytes written with another encoding than the `StringType` (e.g. single-byte text into a `WSTRING`) |
| Browsing / loading symbols fails, single reads work | A used data type isn't registered with `AddType` |
| No notifications after a change | Value changed without `SetValue`, `valueChanged` wrong, or `base.OnConnected()` not called |
