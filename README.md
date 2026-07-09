# ActiveBrowser

Minimal Windows tray app that opens external `http`/`https` links in the last active browser.

## Supported Browsers

- Google Chrome
- Microsoft Edge
- Mozilla Firefox
- Brave
- AdsPower/SunBrowser

AdsPower/SunBrowser support uses the active profile's Chromium DevTools port when available, then falls back to the executable route.

## What v1 Does

- Tracks the last active Chrome, Edge, Firefox, Brave, or AdsPower/SunBrowser window.
- Registers as a per-user browser handler for Windows default-app selection.
- Routes links to the last active supported browser.
- Runs as a lightweight single-instance tray app without polling active windows.

## Build

```powershell
dotnet build
dotnet test
dotnet publish .\BrowserRouter.App\BrowserRouter.App.csproj -c Release -o .\publish
```

## Build Installer

Install NSIS first, then run:

```powershell
.\build-installer.ps1
```

The installer is created at:

```text
dist\ActiveBrowserSetup-0.1.0.exe
```

## Recommended Install

Run:

```powershell
.\dist\ActiveBrowserSetup-0.1.0.exe
```

The installer uses the fixed per-user path `%LocalAppData%\ActiveBrowser`, updates over existing versions, starts ActiveBrowser, and opens Windows Default Apps. Choose ActiveBrowser for `http` and `https`.

Installer UX:

- language selection: English or Russian;
- welcome page with a short explanation;
- confirmation page describing what will change;
- finish page with optional checkboxes to start ActiveBrowser and open Windows Default Apps.

The install path is fixed to `%LocalAppData%\ActiveBrowser` to keep updates, autostart, and Windows URL registration predictable.

After installation:

1. Keep `Open Windows Default Apps settings` checked on the finish page.
2. In Windows settings, search for `ActiveBrowser`.
3. Assign ActiveBrowser to both `http` and `https`.
4. ActiveBrowser will then route external links to the last active supported browser.

The app UI language can be changed later from the tray menu: `Language -> English/Russian`. English is the default.

If the tray icon is hidden, launch ActiveBrowser again from Start Menu. It will show a small restore window with a `Show tray icon` button instead of starting a second copy.

## Developer Install

From the publish folder:

```powershell
.\publish\ActiveBrowser.exe --install-user
```

## Useful Commands

- `.\publish\ActiveBrowser.exe`
- `.\publish\ActiveBrowser.exe --diagnostics`
- `.\publish\ActiveBrowser.exe --dry-run "https://example.com"`
- `.\publish\ActiveBrowser.exe "https://example.com"`
- `.\publish\ActiveBrowser.exe --quit`

Config is stored in `%AppData%\ActiveBrowser\config.json`.
State is stored in `%AppData%\ActiveBrowser\state.json`.
Logs are stored in `%AppData%\ActiveBrowser\logs`.
