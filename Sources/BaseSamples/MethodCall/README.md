# S30 MethodCall

WinForms sample (`net10.0-windows`) that calls a PLC method via **RPC**: `MAIN.fbMath.mAdd` adds two values and returns the sum.

- **Target:** local PLC, `AmsNetId.Local`, AmsPort 851
- **APIs:** `AdsClient.InvokeRpcMethod`
- **Usage:** enter A and B, click the call button, the sum is shown.

The method must be marked with `{attribute 'TcRpcEnable'}` in the PLC. Requires the demo PLC project from [TwinCAT_Demo_PLC](../TwinCAT_Demo_PLC) running locally.
