# S21 ReadVariableDeclaration

WinForms sample (`net10.0-windows`) that loads the PLC symbol table, shows it as a tree and displays the declaration (type, size, IndexGroup/Offset) of the selected symbol.

- **Target:** local PLC, `AmsNetId.Local`, AmsPort 851
- **APIs:** `SymbolLoaderFactory.Create`, symbol/data type enumeration
- **Usage:** **Load Symbols**, select or find a symbol, then read or write its value.

Requires the demo PLC project from [TwinCAT_Demo_PLC](../TwinCAT_Demo_PLC) running locally.
