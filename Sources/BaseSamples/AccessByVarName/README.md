# S02 AccessByVarName

Console sample (`net10.0`) that accesses a PLC variable **by name** via a variable handle.
It reads `MAIN.nCounter` five times and then writes 0 to it.

- **Target:** local PLC, `AmsNetId.Local`, AmsPort 851
- **APIs:** `AdsClient.CreateVariableHandle`, `Read`, `WriteAny`, `DeleteVariableHandle`
- **Usage:** press Enter for each read.

Requires the demo PLC project from [TwinCAT_Demo_PLC](../TwinCAT_Demo_PLC) running locally.
