# S40 WPFConnectionObserver

WPF sample (`net10.0-windows`) that observes the **connection state** of an `AdsSession` and polls the ADS state of the local TwinCAT system.

- **Target:** `AmsNetId.Local`, AmsPort 10000 (System Service)
- **APIs:** `AdsSession.Connect`, `ConnectionStateChanged` event, `TryReadState`, `TryWriteControl`
- **Usage:** the window shows connection and ADS state. **Run** sends `AdsState.Reset` (restart TwinCAT in Run mode), **Config** sends `AdsState.Reconfig` (switch to Config mode).

Stop/start TwinCAT or unplug the network to see the connection state change.
