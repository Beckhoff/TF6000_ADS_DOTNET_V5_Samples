# WpfAdsSession

WPF sample (`net10.0-windows`) that connects an `AdsSession` to any target, browses its symbols and data types, and reads/writes values. It also shows the session's connection state and how it recovers from communication errors.

- **Target:** AmsNetId and AmsPort are entered in the UI (default port 851).
- **APIs:** `AdsSession`, `SessionSettings`, `SymbolLoaderFactory.Create`, connection state observables
- **Usage:** enter NetId/Port, **Connect**, then select symbols in the tree to read or write them.

Open `WpfAdsSession.sln` and start the project. Remote targets need an ADS route.
