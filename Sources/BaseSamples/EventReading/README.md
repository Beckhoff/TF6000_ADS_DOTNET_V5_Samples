# S03 EventReading

WinForms sample (`net10.0-windows`) that registers **ADS device notifications** and shows each value change in a text box.

- **Target:** local PLC, `AmsNetId.Local`, AmsPort 851
- **Symbols:** `MAIN.boolVal`, `MAIN.intVal`, `MAIN.dintVal`, `MAIN.sintVal`, `MAIN.lrealVal`, `MAIN.realVal`, `MAIN.stringVal`
- **APIs:** `AdsClient.AddDeviceNotification`, `AdsClient.AdsNotification` event, `DeleteDeviceNotification`

Requires the demo PLC project from [TwinCAT_Demo_PLC](../TwinCAT_Demo_PLC) running locally.
