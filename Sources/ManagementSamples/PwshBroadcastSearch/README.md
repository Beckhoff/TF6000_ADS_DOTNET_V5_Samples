# PwshBroadcastSearch

Console sample (`net10.0`) that hosts **PowerShell** via the PowerShell SDK, imports the [TcXaeMgmt](https://www.powershellgallery.com/packages/TcXaeMgmt) module and runs an ADS broadcast search (`Get-AdsRoute -All`). Each target found is printed to the console.

Prerequisite: install the module once, or change `Program.cs` to import it from a local folder:

```powershell
Install-Module TcXaeMgmt -Scope CurrentUser
```

Run:

```powershell
dotnet run --project PwshBroadcastSearch.csproj
```
