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
        IReadOnlyList<BrowserDefinition> availableBrowsers,
        DefaultAppsStatus defaultAppsStatus)
    {
        Text = "ActiveBrowser Status";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Width = 460;
        Height = 280;

        var text = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ReadOnly = true,
            BorderStyle = BorderStyle.None,
            ScrollBars = ScrollBars.Vertical,
            Text = BuildStatus(lastBrowser, config, availableBrowsers, defaultAppsStatus)
        };

        var close = new Button
        {
            Text = "Close",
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
        IReadOnlyList<BrowserDefinition> availableBrowsers,
        DefaultAppsStatus defaultAppsStatus)
    {
        var lines = new List<string>
        {
            $"Fallback: {config.FallbackBrowser}",
            $"Tray icon: {(config.ShowTrayIcon ? "visible" : "hidden")}",
            $"Autostart: {(config.StartWithWindows ? "enabled" : "disabled")}",
            $"Registered as browser: {defaultAppsStatus.RegisteredAsBrowser}",
            $"HTTP handler: {defaultAppsStatus.HttpHandler ?? "none"}",
            $"HTTPS handler: {defaultAppsStatus.HttpsHandler ?? "none"}",
            "",
            lastBrowser is null
                ? "Last browser: none"
                : $"Last browser: {lastBrowser.DisplayName} pid={lastBrowser.ProcessId} title=\"{lastBrowser.WindowTitle}\"",
            "",
            "Available browsers:"
        };

        lines.AddRange(availableBrowsers.Select(browser =>
            $"- {browser.DisplayName}: {(File.Exists(browser.ExecutablePath) ? browser.ExecutablePath : "not found")}"));

        return string.Join(Environment.NewLine, lines);
    }
}
