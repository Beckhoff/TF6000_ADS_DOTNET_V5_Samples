# S13 WriteStruct

WinForms sample (`net10.0-windows`) that writes the PLC structure `MAIN.PLCStruct` by serializing its members into a binary buffer.

- **Target:** local PLC, `AmsNetId.Local`, AmsPort 851
- **APIs:** `AdsClient.CreateVariableHandle`, `WriteAny`, `DeleteVariableHandle`
- **Usage:** enter the member values (INT, DINT, BYTE, LREAL, REAL) and click **Write**.

Requires the demo PLC project from [TwinCAT_Demo_PLC](../TwinCAT_Demo_PLC) running locally.
