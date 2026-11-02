# S22 AdsSumReadWrite

WinForms sample (`net10.0-windows`) that reads and writes several symbols with **one** ADS sum command instead of one request per symbol.

- **Target:** local PLC, `AmsNetId.Local`, AmsPort 851
- **Symbols:** `MAIN.uintValue`, `MAIN.dintValue`, `MAIN.boolValue`
- **APIs:** `SymbolLoaderFactory.Create`, `SumSymbolRead`, `SumSymbolWrite`
- **Usage:** **Read** fills the upper text boxes, **Write** writes the lower ones.

Requires the demo PLC project from [TwinCAT_Demo_PLC](../TwinCAT_Demo_PLC) running locally.
