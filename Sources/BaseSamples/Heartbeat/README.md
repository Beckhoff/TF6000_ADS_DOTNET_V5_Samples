# S50 Heartbeat

Console sample (`net10.0`) that implements an ADS **heartbeat** with Reactive Extensions: every 200 ms the ADS state of the target is read and printed.

- **Target:** `AmsNetId.Local`, AmsPort 10000 (System Service)
- **APIs:** `AdsClient` (or `AdsSession`, switch `useSessions` in `Program.cs`), `TryReadState`, `Observable.Interval`
- **Usage:** press Enter to stop.

Needs a running local ADS router (TwinCAT or the [.NET router](../../RouterSamples/AdsRouterConsoleApp)).
