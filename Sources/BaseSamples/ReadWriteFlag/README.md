# S01 ReadWriteFlag

WinForms sample (`net10.0-windows`) that reads and resets a PLC flag by **IndexGroup/IndexOffset** (`0x4020` / `0x0`, the `%M` area).
In the demo PLC this address is `MAIN.nCounter AT %MD0`.

- **Target:** local PLC, `AmsNetId.Local`, AmsPort 851
- **APIs:** `AdsClient.ReadAny`, `AdsClient.WriteAny` (sync and async variants in `Form1.cs`)
- **Usage:** **Read** shows the current counter, **Reset** writes 0.

Requires the demo PLC project from [TwinCAT_Demo_PLC](../TwinCAT_Demo_PLC) running locally.
