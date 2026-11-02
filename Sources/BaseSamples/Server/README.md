# S60 Server

Console sample (`net10.0`, hosted service) that implements a minimal custom **ADS server** by deriving from `AdsServer`.

- **AmsPort:** 26000 (customer-private range 26000–26999), see `ADS_PORT` in `AdsSampleServer.cs`
- **Handled requests:** Read, Write and ReadWrite on IndexGroup `0x10000` (4-byte buffer) and `0x20000`, ReadDeviceState, WriteControl, Add/DeleteDeviceNotification. All other requests return `DeviceServiceNotSupported`.
- **APIs:** `AdsServer.OnReadAsync`, `OnWriteAsync`, `OnReadWriteAsync`, `OnReadDeviceStateAsync`, `OnWriteControlAsync`, `OnAddDeviceNotificationAsync`, `OnDeleteDeviceNotificationAsync`

Needs a running local ADS router. Test with the [TcXaeMgmt](https://www.powershellgallery.com/packages/TcXaeMgmt) module:

```powershell
Test-AdsRoute -NetId 127.0.0.1.1.1 -Port 26000
Get-AdsState  -NetId 127.0.0.1.1.1 -Port 26000
```
