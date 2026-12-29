using BrowserRouter.App.Localization;
using BrowserRouter.App.Services;
using BrowserRouter.Core.Browsers;
using BrowserRouter.Core.Config;
using BrowserRouter.Core.Routing;

namespace BrowserRouter.App.Tray;

public sealed class StatusForm : Form
{
    public StatusForm(
        ForegroundBrowserState? lastBrowser,
        RouterConfig config,
        bool autostartEnabled,
        IReadOnlyList<BrowserDefinition> availableBrowsers,
        DefaultAppsStatus defaultAppsStatus,
        UiText uiText)
    {
        Text = uiText["StatusTitle"];
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Width = 480;
        Height = 300;

        var text = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ReadOnly = true,
            BorderStyle = BorderStyle.None,
            ScrollBars = ScrollBars.Vertical,
            Text = BuildStatus(lastBrowser, config, autostartEnabled, availableBrowsers, defaultAppsStatus, uiText)
        };

        var close = new Button
        {
            Text = uiText["Close"],
            Dock = DockStyle.Bottom,
            Height = 36
        };
        close.Click += (_, _) => Close();

        Controls.Add(text);
        Controls.Add(close);
    }

    private static string BuildStatus(
        ForegroundBrowserState? lastBrowser,
        RouterConfig config,
        bool autostartEnabled,
        IReadOnlyList<BrowserDefinition> availableBrowsers,
        DefaultAppsStatus defaultAppsStatus,
        UiText uiText)
    {
        var lines = new List<string>
        {
            $"{uiText["Fallback"]}: {config.FallbackBrowser}",
            $"{uiText["TrayIcon"]}: {(config.ShowTrayIcon ? uiText["Visible"] : uiText["Hidden"])}",
            $"{uiText["Autostart"]}: {(autostartEnabled ? uiText["Enabled"] : uiText["Disabled"])}",
            $"{uiText["LogFullUrls"]}: {(config.LogFullUrls ? uiText["Enabled"] : uiText["Disabled"])}",
            $"{uiText["RegisteredAsBrowser"]}: {defaultAppsStatus.RegisteredAsBrowser}",
            $"{uiText["HttpHandler"]}: {defaultAppsStatus.HttpHandler ?? "none"}",
            $"{uiText["HttpsHandler"]}: {defaultAppsStatus.HttpsHandler ?? "none"}",
            "",
            lastBrowser is null
                ? uiText["LastBrowserNone"]
                : $"{uiText["LastBrowser"]}: {lastBrowser.DisplayName} pid={lastBrowser.ProcessId} title=\"{lastBrowser.WindowTitle}\"",
            "",
            $"{uiText["AvailableBrowsers"]}:"
        };

        lines.AddRange(availableBrowsers.Select(browser =>
            $"- {browser.DisplayName}: {(File.Exists(browser.ExecutablePath) ? browser.ExecutablePath : uiText["NotFound"])}"));

        return string.Join(Environment.NewLine, lines);
    }
}
