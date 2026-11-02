# About this repository
This repository contains official sample code for the product TF6000 | TwinCAT ADS .NET offered by [Beckhoff Automation](https://www.beckhoff.com). The sample code is provided as-is under the Zero-Clause BSD license.

# Samples
All samples target .NET 10 (`CustomSessionProvider` additionally `netstandard2.0`) and use the NuGet package [Beckhoff.TwinCAT.Ads](https://www.nuget.org/packages/Beckhoff.TwinCAT.Ads/) 7.x. Each area has its own solution file.

## Base samples
Client samples for a local TwinCAT PLC (AmsPort 851). Most of them need the demo PLC project [TwinCAT_Demo_PLC](Sources/BaseSamples/TwinCAT_Demo_PLC). Solution: [TF6000_ADS_DOTNET_V5_BaseSamples.sln](Sources/BaseSamples/TF6000_ADS_DOTNET_V5_BaseSamples.sln).

| Sample | Topic |
|---|---|
| [S01 ReadWriteFlag](Sources/BaseSamples/ReadWriteFlag/README.md) | Read/write by IndexGroup/IndexOffset |
| [S02 AccessByVarName](Sources/BaseSamples/AccessByVarName/README.md) | Read/write by variable handle |
| [S03 EventReading](Sources/BaseSamples/EventReading/README.md) | Device notifications |
| [S10 ReadWriteString](Sources/BaseSamples/ReadWriteString/README.md) | Strings |
| [S11 ReadWriteDateTime](Sources/BaseSamples/ReadWriteDateTime/README.md) | TIME and DT types |
| [S12 ReadArray](Sources/BaseSamples/ReadArray/README.md) | Arrays via the symbol loader |
| [S13 WriteStruct](Sources/BaseSamples/WriteStruct/README.md) | Writing a structure |
| [S14 ReadWriteAnyType](Sources/BaseSamples/ReadWriteAnyType/README.md) | `ReadAny`/`WriteAny` with various types |
| [S20 PLCStartStop](Sources/BaseSamples/PLCStartStop/README.md) | Start/stop the PLC |
| [S21 ReadVariableDeclaration](Sources/BaseSamples/ReadVariableDeclaration/README.md) | Browse symbols and declarations |
| [S22 AdsSumReadWrite](Sources/BaseSamples/SumReadWrite/README.md) | Sum commands |
| [S23 TcStateChange](Sources/BaseSamples/TcStateChange/README.md) | Router and PLC state changes |
| [S30 MethodCall](Sources/BaseSamples/MethodCall/README.md) | PLC method call (RPC) |
| [S40 WPFConnectionObserver](Sources/BaseSamples/WPFConnectionObserver/README.md) | `AdsSession` connection state (WPF) |
| [S50 Heartbeat](Sources/BaseSamples/Heartbeat/README.md) | Heartbeat with Reactive Extensions |
| [S60 Server](Sources/BaseSamples/Server/README.md) | Minimal custom ADS server |
| [S80 Reactive](Sources/BaseSamples/Reactive/README.md) | Reactive Extensions for ADS |

## Client samples
| Sample | Topic |
|---|---|
| [AdsCli](Sources/ClientSamples/AdsCli/README.md) | Command line client, also as container |
| [AdsOverMqttApp](Sources/ClientSamples/AdsOverMqttApp/README.md) | Client via ADS-over-MQTT, no router |
| [WpfAdsSession](Sources/ClientSamples/WpfAdsSession/README.md) | Symbol browser with `AdsSession` (WPF) |

## Server samples
| Sample | Topic |
|---|---|
| [AdsServerSample](Sources/ServerSamples/AdsServerSample/ReadMe.md) | Custom `AdsServer` (console and WinForms tester) |
| [AdsSymbolicServerSample](Sources/ServerSamples/AdsSymbolicServerSample/ReadMe.md) | Symbolic ADS server, also as container |

## Router samples
Router configuration is described in [RouterSamples/ReadMe.md](Sources/RouterSamples/ReadMe.md).

| Sample | Topic |
|---|---|
| [AdsRouterConsoleApp](Sources/RouterSamples/AdsRouterConsoleApp/README.md) | Standalone .NET ADS router, also as container |
| [AdsRouterAndClientConsoleApp](Sources/RouterSamples/AdsRouterAndClientConsoleApp/ReadMe.md) | Router and client in one process |
| [AdsRouterWpfApp](Sources/RouterSamples/AdsRouterWpfApp/ReadMe.md) | Router hosted in a WPF app |

## Other samples
| Sample | Topic |
|---|---|
| [DockerSamples](Sources/DockerSamples/ReadMe.md) | Docker compose setups: router, server and clients, or MQTT broker |
| [AdsSecureConsoleApp](Sources/AdsSecureSamples/AdsSecureConsoleApp/README.md) | Secure ADS (TLS) with certificates |
| [CustomSessionProvider](Sources/ProviderSamples/CustomSessionProvider/ReadMe.md) | Custom session and symbol provider |
| [PwshBroadcastSearch](Sources/ManagementSamples/PwshBroadcastSearch/README.md) | Hosting PowerShell and TcXaeMgmt from .NET |

# How to get support
Should you have any questions regarding the provided sample code, please contact your local Beckhoff support team. Contact information can be found on the official Beckhoff website at https://www.beckhoff.com/contact/.

# Further information
Further information about this sample code can be found on the [Beckhoff Information System](https://infosys.beckhoff.com) in the [ADS .NET documentation](https://infosys.beckhoff.com/english.php?content=../content/1033/tc3_ads.net/index.html&id=3120360106606588270).
