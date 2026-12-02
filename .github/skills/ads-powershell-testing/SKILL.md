---
name: ads-powershell-testing
description: "Install and use the TcXaeMgmt PowerShell module (successor name: Beckhoff.TwinCAT.Management) to test own ADS servers (AdsServer, AdsSymbolicServer) and the .NET router (AmsTcpIpRouter, AdsRouterConsoleApp) from the command line: Install-Module, versions, Test-AdsRoute, Get-AdsState, New-TcSession, Read-TcValue/Write-TcValue by IndexGroup/IndexOffset or by path, Send-TcReadWrite, Get-TcSymbol, Get-TcDataType, RPC calls, Get-AdsRoute (local, routes, broadcast), Get-AmsNetId, pointing PowerShell at a non-default router endpoint with AmsRouter__LoopbackIP/LoopbackPort/ChannelPortType. Use when the user wants to check that a server or router works, test it without writing a client, or when TcXaeMgmt reaches the wrong router or a test fails."
---

# Testing ADS servers and the .NET router with PowerShell (TcXaeMgmt)

The PowerShell module **TcXaeMgmt** ("ADS for PowerShell") talks ADS from the command line. It tests own ADS servers and the .NET router without a client program, using the same .NET ADS library as the samples.

**Module name:** the module is published today as `TcXaeMgmt`. A future version can be published under the successor name **`Beckhoff.TwinCAT.Management`**. Look for both and use whichever is installed; check the available cmdlets with `Get-Command -Module <name>`. The commands below use the current cmdlet names.

Documentation: [TcXaeMgmt in the Beckhoff Information System](https://infosys.beckhoff.com/content/1033/tc3_ads_ps_tcxaemgmt/3972231819.html?id=8731138690123386389), package: [PowerShell Gallery](https://www.powershellgallery.com/packages/TcXaeMgmt).

## Installation

Install the module from the [PowerShell Gallery](https://www.powershellgallery.com/packages/TcXaeMgmt):

```powershell
Get-Module TcXaeMgmt, Beckhoff.TwinCAT.Management -ListAvailable   # installed versions
Install-Module TcXaeMgmt -Scope CurrentUser                         # newest version from the PowerShell Gallery
Update-Module TcXaeMgmt                                             # update an installed module
Import-Module TcXaeMgmt
```

- **Ask the user before installing or updating the module.**
- Runs in **PowerShell 7** (`pwsh`, Windows and Linux) and **Windows PowerShell 5.1**. Prefer PowerShell 7.
- Installing for all users (`-Scope AllUsers`) needs an elevated shell. Unattended installs, e.g. in a container, add `-Force -AcceptLicense`; see [DockerSamples/PwshClient/Dockerfile](../../../Sources/DockerSamples/PwshClient/Dockerfile).
- Several versions can be installed side by side; `Import-Module` loads the newest, and only one can be loaded per PowerShell session.
- Help per cmdlet: `Get-Help Test-AdsRoute -Examples`.

## Addressing

| Target | Parameters |
|---|---|
| Local system | `-NetId Local` or omit `-NetId` |
| Other system | `-NetId 5.1.2.3.1.1` (needs a route), or the route name (`-Address`; `-Name` for `Test-AdsRoute`) |
| Server port | `-Port 26000` |
| Session for several commands to the same target | `$s = New-TcSession -NetId Local -Port 25000`, then `$s \| Read-TcValue ...` or `-Session $s`; `$s \| Close-TcSession` at the end |

Repetitions: `-Count n -Delay s` (`Test-AdsRoute`, `Get-AdsState`); `-Delay` is in **seconds**.

## Testing an own `AdsServer` (IndexGroup/IndexOffset)

Start the server first, e.g. [BaseSamples/Server (S60)](../../../Sources/BaseSamples/Server/) on AmsPort 26000 or [AdsServerConsoleApp](../../../Sources/ServerSamples/AdsServerSample/AdsServerConsoleApp/) on 26000/26001 (skill `ads-custom-server`).

```powershell
Test-AdsRoute -NetId Local -Port 26000                  # Result: Ok
Get-AdsState  -NetId Local -Port 26000                  # State: Run  (-StateOnly returns only the state)

Write-TcValue -NetId Local -Port 26000 -IndexGroup 0x10000 -IndexOffset 0 -Value ([uint32]4711) -Force
Read-TcValue  -NetId Local -Port 26000 -IndexGroup 0x10000 -IndexOffset 0 -ValueType ([uint32]) -Size 4   # 4711
Read-TcValue  -NetId Local -Port 26000 -IndexGroup 0x10000 -IndexOffset 0 -Size 4                         # raw byte[]
Send-TcReadWrite -NetId Local -Port 26000 -IndexGroup 0x10000 -IndexOffset 0 -WriteValue ([uint32]1) -ReadLength 4 -ReadType ([uint32]) -Force
```

- `Test-AdsRoute` tests with an ADS **ReadState** (default `-Mode AdsGetState`), so it reports `Ok` only if the server answers ReadState (overrides `OnReadDeviceStateAsync`). `-Mode IP` tests only network reachability (ICMP).
- With `-NetId` or `-Address`, `-Size` is mandatory also for typed reads; with `-Session` it is optional.
- `Write-TcValue` and `Send-TcReadWrite` ask for confirmation; `-Force` suppresses it (needed in scripts).
- Errors show the ADS code, e.g. `IndexGroup is invalid. (AdsErrorCode: 1794, 0x702)` or `Parameter size is incorrect. (AdsErrorCode: 1797, 0x705)`.
- `Read-TcValue -Path ...` against such a server fails with `Target ... doesn't provide symbolic information!`: it has no symbols.

## Testing an `AdsSymbolicServer` (by name)

Start e.g. [AdsSymbolicServerSample](../../../Sources/ServerSamples/AdsSymbolicServerSample/) on AmsPort 25000 (skill `ads-symbolic-server`). Its [ReadMe.md](../../../Sources/ServerSamples/AdsSymbolicServerSample/ReadMe.md) shows the output of these commands.

```powershell
$s = New-TcSession -NetId Local -Port 25000
$s | Get-AdsState
$s | Get-TcSymbol -Recurse                       # InstancePath, DataType, Size, IG, IO
$s | Get-TcDataType                              # uploaded data types
$s | Read-TcValue  -Path Main.int1
$s | Write-TcValue -Path Main.int1 -Value 99 -Force
$s | Read-TcValue  -Path Main.myStruct1.b        # struct member
$rpc = $s | Get-TcSymbol -Path Main.rpcInvoke1; $rpc.Method1(4, 5)   # RPC method, returns 9
$s | Close-TcSession
```

An unknown path fails with `InstancePath '<path>' not found in InstanceCollection!`. If symbols or types change while the session is open, add `-ResetSymbols`.

## Testing the .NET router

[AdsRouterConsoleApp](../../../Sources/RouterSamples/AdsRouterConsoleApp/) (also [AdsRouterAndClientConsoleApp](../../../Sources/RouterSamples/AdsRouterAndClientConsoleApp/) and [AdsRouterWpfApp](../../../Sources/RouterSamples/AdsRouterWpfApp/)) host the router together with the router server (AmsPort 1) and the system service (AmsPort 10000). Their READMEs show the expected output.

```powershell
Get-AmsNetId                   # NetId of the router PowerShell talks to: must be the .NET router's NetId
Get-AdsRoute -Local            # local system
Test-AdsRoute -Port 1          # router server
Test-AdsRoute -Port 10000      # system service
Get-AdsRoute                   # configured routes (AmsRouter:RemoteConnections)
Get-AdsRoute -All              # broadcast search (UDP 48899)
Get-Help Add-AdsRoute -Examples
```

### Router without TwinCAT on the same system

The .NET router owns `127.0.0.1:48898`; PowerShell finds it without settings.

### Router beside an installed TwinCAT router, or on a non-default endpoint

The .NET router then listens on another loopback endpoint, e.g. `LoopbackIP` = host IP and `LoopbackPort` = 48900 ([run-beneath-TwinCATRouter.md](../../../Sources/RouterSamples/AdsRouterConsoleApp/docs/run-beneath-TwinCATRouter.md), skill `ads-router-configuration`). Point PowerShell at it **before** the module is loaded, in the process that starts `pwsh`:

```powershell
$env:AmsRouter__LoopbackIP      = '192.168.2.1'   # LoopbackIP of the .NET router
$env:AmsRouter__LoopbackPort    = '48900'         # LoopbackPort of the .NET router
$env:AmsRouter__ChannelPortType = 'Loopback'      # needed where TwinCAT is installed, see below
pwsh                                              # new session, then Import-Module TcXaeMgmt
```

- The settings apply to the whole process and to every ADS call in that session.
- On a system with TwinCAT, the library connects over TwinCAT's own channel (Unix socket or the TwinCAT DLL) and doesn't use the loopback endpoint. `AmsRouter__ChannelPortType=Loopback` forces the TCP loopback.
- Check with `Get-AmsNetId`. If it still shows the TwinCAT NetId, the session talks to the TwinCAT router.
- `Set-AmsRouterEndpoint` warns that it doesn't work properly; use the environment variables.
- The .NET router must accept the source IP of PowerShell (`LoopbackExternalSubnet` / `LoopbackExternals`).
- **Broadcast search beside TwinCAT:** TwinCAT owns UDP 48899, so the .NET router's system service runs without UDP discovery. Port 10000 answers (`Test-AdsRoute -Port 10000`, state `Config`), but `Get-AdsRoute -All` fails with `Service is not supported by server. (AdsErrorCode: 1793, 0x701)`. The router log shows `UdpDiscovery: cannot open UDP port '48899' (AccessDenied). The SystemService runs without UDP discovery ...`. The broadcast search works when the .NET router runs alone (or in a container).
- Older `Beckhoff.TwinCAT.Ads` packages stop the system service completely in this case. Port 10000 then doesn't answer, and the router log shows `AmsServer connection failed with error: An attempt was made to access a socket in a way forbidden by its access permissions.. Port 'SystemService' (10000)!`. Update the packages of the router application.

### Own servers behind the .NET router

Start the server with the same three environment variables; it then registers at the .NET router (log: `listening on <router NetId>:<port>`). Test it from a PowerShell session configured as above, e.g. `Test-AdsRoute -Port 26000`. In Docker the env file does this for all containers: the `pwshclient` container of [DockerSamples](../../../Sources/DockerSamples/) runs [init.ps1](../../../Sources/DockerSamples/PwshClient/init.ps1), which polls the server's state; attach with `docker exec -it <container> pwsh` (skill `ads-docker-deployment`).

## Troubleshooting

| Symptom | Cause |
|---|---|
| `Test-AdsRoute` reports `Failed` although the server runs | Server doesn't answer ReadState, wrong port, or PowerShell uses another router (`Get-AmsNetId`) |
| `Get-AdsRoute -All` fails with 0x701 against the .NET router | Another router (TwinCAT) owns UDP 48899, see above |
| `Get-AmsNetId` shows the TwinCAT NetId instead of the .NET router's | Environment variables missing, set after the module was loaded, or `AmsRouter__ChannelPortType=Loopback` missing |
| `The target system '...' is not connected/reachable` | No route to that NetId, or the request went to the wrong router |
| `Cannot process command because of one or more missing mandatory parameters: Size` | Typed `Read-TcValue` with `-NetId`: add `-Size` |
| `PowerShell is in NonInteractive mode. Read and Prompt functionality is not available.` | Confirmation prompt in a script: add `-Force` |
| `doesn't provide symbolic information` | `-Path` used against a server without symbols |
| Old values or symbols after a change on the server | Session caches symbols: `-ResetSymbols` or a new session |
