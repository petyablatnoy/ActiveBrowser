# ActiveBrowser

Minimal Windows tray app that opens external `http`/`https` links in the last active browser.

## What v1 Does

- Tracks the last active Chrome, Edge, Firefox, Brave, or AdsPower/SunBrowser window.
- Registers as a per-user browser handler for Windows default-app selection.
- Routes links to the last active regular browser.
- Treats AdsPower as diagnostic-only in v1 and falls back to Chrome.
- Runs as a lightweight single-instance tray app without polling active windows.

## Build

```powershell
dotnet build
dotnet test
dotnet publish .\BrowserRouter.App\BrowserRouter.App.csproj -c Release -o .\publish
```

## Install For Current User

Run from the publish folder:

```powershell
.\ActiveBrowser.exe --install-user
```

Then choose ActiveBrowser for `http` and `https` in the Windows default apps screen that opens.

## Useful Commands

```powershell
.\ActiveBrowser.exe
.\ActiveBrowser.exe --diagnostics
.\ActiveBrowser.exe --dry-run "https://example.com"
.\ActiveBrowser.exe "https://example.com"
```

Config is stored in `%AppData%\ActiveBrowser\config.json`.
State is stored in `%AppData%\ActiveBrowser\state.json`.
Logs are stored in `%AppData%\ActiveBrowser\logs`.
