# S14 ReadWriteAnyType

WinForms sample (`net10.0-windows`) that reads and writes primitive types, strings, arrays and structures with `ReadAny`/`WriteAny`, and registers notifications for them.

- **Target:** local PLC, `AmsNetId.Local`, AmsPort 851
- **Symbols (UI):** `MAIN.bool1`, `MAIN.dint1`, `MAIN.usint1`, `MAIN.lreal1`, `MAIN.str1`, `MAIN.str2`, `MAIN.ComplexStruct1`
- **APIs:** `AdsClient.CreateVariableHandle`, `ReadAny`, `WriteAny`, `AddDeviceNotificationEx`, `DeleteDeviceNotification`
- `Form1.cs` also contains additional sync/async snippets (arrays, string arrays, `ReadValue`/`WriteValue`).
- **Usage:** buttons **Read**, **Write**, **Add Notifications**, **Delete Notifications**.

Requires the demo PLC project from [TwinCAT_Demo_PLC](../TwinCAT_Demo_PLC) running locally.
