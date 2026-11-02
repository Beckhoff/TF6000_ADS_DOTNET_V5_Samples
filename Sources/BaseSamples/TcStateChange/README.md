# S23 TcStateChange

WinForms sample (`net10.0-windows`) that shows the current **AMS router state** and **PLC ADS state** and updates both on change.

- **Target:** local PLC, `AmsNetId.Local`, AmsPort 851
- **APIs:** `AdsClient.RouterStateChanged` event, `AddDeviceNotification` on `AdsReservedIndexGroup.DeviceData`, `AdsNotification` event

Start/stop the PLC or TwinCAT to see the labels change.
