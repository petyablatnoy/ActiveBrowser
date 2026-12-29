using BrowserRouter.App.Localization;
using BrowserRouter.App.Services;
using BrowserRouter.Core.Browsers;
using BrowserRouter.Core.Config;
using BrowserRouter.Core.Routing;

namespace BrowserRouter.App.Tray;

public sealed class DiagnosticsForm : Form
{
    public DiagnosticsForm(
        BrowserHistory history,
        IReadOnlyList<BrowserDefinition> availableBrowsers,
        DefaultAppsStatus defaultAppsStatus,
        IReadOnlyList<DetectedBrowserWindow> detectedWindows,
        RouterConfig config,
        bool autostartEnabled,
        UiText uiText,
        bool isSingleInstance)
    {
        Text = uiText["DiagnosticsTitle"];
        StartPosition = FormStartPosition.CenterScreen;
        Width = 680;
        Height = 460;

        var text = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Both,
            WordWrap = false,
            Text = BuildDiagnostics(history, availableBrowsers, defaultAppsStatus, detectedWindows, config, autostartEnabled, isSingleInstance)
        };

        Controls.Add(text);
    }

    private static string BuildDiagnostics(
        BrowserHistory history,
        IReadOnlyList<BrowserDefinition> availableBrowsers,
        DefaultAppsStatus defaultAppsStatus,
        IReadOnlyList<DetectedBrowserWindow> detectedWindows,
        RouterConfig config,
        bool autostartEnabled,
        bool isSingleInstance)
    {
        var lastBrowser = history.Latest;
        var lines = new List<string>
        {
            $"Generated: {DateTimeOffset.Now:O}",
            "",
            "Default Apps status:",
            $"RegisteredAsBrowser={defaultAppsStatus.RegisteredAsBrowser}",
            $"HttpHandler={defaultAppsStatus.HttpHandler ?? "none"}",
            $"HttpsHandler={defaultAppsStatus.HttpsHandler ?? "none"}",
            $"HttpUsesActiveBrowser={defaultAppsStatus.HttpUsesActiveBrowser}",
            $"HttpsUsesActiveBrowser={defaultAppsStatus.HttpsUsesActiveBrowser}",
            "",
            "Runtime mode:",
            "Mode=LastActiveBrowserMRU",
            $"TrayIconVisible={config.ShowTrayIcon}",
            $"Autostart={autostartEnabled}",
            $"LogFullUrls={config.LogFullUrls}",
            $"SingleInstance={isSingleInstance}",
            $"LastDirectBrowser={history.LastDirectBrowser?.DisplayName ?? "none"}",
            "",
            "Last foreground browser:"
        };

        if (lastBrowser is null)
        {
            lines.Add("none");
        }
        else
        {
            lines.Add($"browser={lastBrowser.DisplayName}");
            lines.Add($"process={lastBrowser.ProcessName}");
            lines.Add($"pid={lastBrowser.ProcessId}");
            lines.Add($"parentPid={lastBrowser.ParentProcessId?.ToString() ?? "unknown"}");
            lines.Add($"hwnd=0x{lastBrowser.WindowHandle:X}");
            lines.Add($"windowClass={lastBrowser.WindowClass}");
            lines.Add($"title={lastBrowser.WindowTitle}");
            lines.Add($"path={lastBrowser.ExecutablePath}");
            lines.Add($"userDataDir={lastBrowser.UserDataDirectory ?? "none"}");
            lines.Add($"devToolsPort={ChromiumDevToolsUrlOpener.ReadDevToolsPort(lastBrowser.UserDataDirectory)?.ToString() ?? "none"}");
            lines.Add($"devToolsBrowserPath={ChromiumDevToolsUrlOpener.ReadDevToolsBrowserPath(lastBrowser.UserDataDirectory) ?? "none"}");
            lines.Add($"adsPowerProfileId={lastBrowser.AdsPowerProfileId ?? "none"}");
            lines.Add($"commandLine={lastBrowser.CommandLine ?? "unavailable"}");
            lines.Add($"lastSeenAt={lastBrowser.LastSeenAt:O}");
        }

        lines.Add("");
        lines.Add("Recent browser history (MRU):");
        if (history.Entries.Count == 0)
        {
            lines.Add("none");
        }
        else
        {
            for (var i = 0; i < history.Entries.Count; i++)
            {
                var entry = history.Entries[i];
                lines.Add($"  {i + 1}. {entry.DisplayName} pid={entry.ProcessId} hwnd=0x{entry.WindowHandle:X} profile=\"{entry.AdsPowerProfileId ?? ""}\" seen={entry.LastSeenAt:HH:mm:ss}");
            }
        }

        lines.Add("");
        lines.Add("Browser definitions:");
        lines.AddRange(availableBrowsers.Select(browser =>
            $"{browser.Id} process={browser.ProcessName} direct={browser.SupportsDirectLaunch} path={browser.ExecutablePath ?? "not found"}"));

        lines.Add("");
        lines.Add("Currently detected browser windows:");
        if (detectedWindows.Count == 0)
        {
            lines.Add("none");
        }
        else
        {
            lines.AddRange(detectedWindows.Select(window =>
                $"{window.DisplayName} pid={window.ProcessId} parentPid={window.ParentProcessId?.ToString() ?? "unknown"} hwnd=0x{window.WindowHandle:X} class={window.WindowClass} title=\"{window.WindowTitle}\" path=\"{window.ExecutablePath}\" userDataDir=\"{window.UserDataDirectory}\" devToolsPort=\"{ChromiumDevToolsUrlOpener.ReadDevToolsPort(window.UserDataDirectory)?.ToString() ?? "none"}\" adspowerProfileId=\"{window.AdsPowerProfileId}\""));
        }

        return string.Join(Environment.NewLine, lines);
    }
}
