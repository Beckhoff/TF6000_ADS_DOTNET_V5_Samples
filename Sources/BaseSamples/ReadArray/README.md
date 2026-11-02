# S12 ReadArray

WinForms sample (`net10.0-windows`) that reads the PLC array `MAIN.PLCArray` (`ARRAY [0..99] OF INT`) via the symbol loader and lists its elements.

- **Target:** local PLC, `AmsNetId.Local`, AmsPort 851
- **APIs:** `SymbolLoaderFactory.Create`, dynamic symbol `ReadValue`
- **Usage:** **Read** fills the list box.

Requires the demo PLC project from [TwinCAT_Demo_PLC](../TwinCAT_Demo_PLC) running locally.
