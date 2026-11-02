# S20 PLCStartStop

Console sample (`net10.0`) that switches the PLC runtime between **Run** and **Stop**.

- **Target:** local PLC, `AmsNetId.Local`, AmsPort 851
- **APIs:** `AdsClient.WriteControl`, `ReadState`
- **Usage:** enter `r` (Run) or `s` (Stop).

Requires a local TwinCAT PLC runtime with a project on port 851, e.g. [TwinCAT_Demo_PLC](../TwinCAT_Demo_PLC).
