# S11 ReadWriteDateTime

WinForms sample (`net10.0-windows`) that reads and writes the PLC time types `TIME` (`MAIN.Time1`) and `DT` (`MAIN.Date1`).
`Form1.cs` also contains additional methods showing `TIME`, `LTIME` and `DATE` with the PLCopen types.

- **Target:** local PLC, `AmsNetId.Local`, AmsPort 851
- **APIs:** `AdsClient.CreateVariableHandle`, `ReadAny`, `WriteAny`, `DeleteVariableHandle`
- **Usage:** **Read** shows both values, **Write** writes the text box content.

Requires the demo PLC project from [TwinCAT_Demo_PLC](../TwinCAT_Demo_PLC) running locally.
