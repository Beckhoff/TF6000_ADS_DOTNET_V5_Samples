# S10 ReadWriteString

WinForms sample (`net10.0-windows`) that reads and writes the PLC string `MAIN.text` (`STRING[30]`) via a variable handle.

- **Target:** local PLC, `AmsNetId.Local`, AmsPort 851
- **APIs:** `AdsClient.CreateVariableHandle`, `Read`, `WriteAny`, `DeleteVariableHandle`, `PrimitiveTypeMarshaler`
- **Usage:** **Read** shows the string, **Write** writes the text box content.

Requires the demo PLC project from [TwinCAT_Demo_PLC](../TwinCAT_Demo_PLC) running locally.
