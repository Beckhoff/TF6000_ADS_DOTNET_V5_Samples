# S80 Reactive

Console sample (`net10.0`) that uses **Reactive Extensions** (package `Beckhoff.TwinCAT.Ads.Reactive`) with ADS.
`Main` runs four demos in sequence: value changes, state changes, symbol changes and any-type values.

- **Target:** local PLC, `AmsNetId.Local`, AmsPort 851
- **Symbols:** e.g. `TwinCAT_SystemInfoVarList._TaskInfo.CycleCount`, `TwinCAT_SystemInfoVarList._TaskInfo.LastExecTime`, `GVL.i`
- **APIs:** `WhenNotification`, `PollValues`, `WriteValues`, symbol loader observables
- **Usage:** each demo prints values to the console; press a key to go on to the next one.

Requires a PLC project running on port 851, e.g. [TwinCAT_Demo_PLC](../TwinCAT_Demo_PLC).
