using BrowserRouter.Core.Browsers;
using BrowserRouter.Core.Routing;

namespace BrowserRouter.App.Tray;

public sealed class DiagnosticsForm : Form
{
    public DiagnosticsForm(
        ForegroundBrowserState? lastBrowser,
        IReadOnlyList<BrowserDefinition> availableBrowsers)
    {
        Text = "BrowserRouter Diagnostics";
        StartPosition = FormStartPosition.CenterScreen;
        Width = 640;
        Height = 420;

        var text = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Both,
            WordWrap = false,
            Text = BuildDiagnostics(lastBrowser, availableBrowsers)
        };

        Controls.Add(text);
    }

    private static string BuildDiagnostics(
        ForegroundBrowserState? lastBrowser,
        IReadOnlyList<BrowserDefinition> availableBrowsers)
    {
        var lines = new List<string>
        {
            $"Generated: {DateTimeOffset.Now:O}",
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
            lines.Add($"hwnd=0x{lastBrowser.WindowHandle:X}");
            lines.Add($"title={lastBrowser.WindowTitle}");
            lines.Add($"path={lastBrowser.ExecutablePath}");
            lines.Add($"lastSeenAt={lastBrowser.LastSeenAt:O}");
        }

        lines.Add("");
        lines.Add("Browser definitions:");
        lines.AddRange(availableBrowsers.Select(browser =>
            $"{browser.Id} process={browser.ProcessName} direct={browser.SupportsDirectLaunch} path={browser.ExecutablePath ?? "not found"}"));

        return string.Join(Environment.NewLine, lines);
    }
}
