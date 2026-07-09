using System.Diagnostics;
using BrowserRouter.Core.Browsers;
using BrowserRouter.Core.Routing;

namespace BrowserRouter.App.Services;

public sealed class BrowserWindowDetector
{
    private readonly Win32WindowService _windows;
    private readonly ProcessInspectionService _processes;

    public BrowserWindowDetector(Win32WindowService windows, ProcessInspectionService processes)
    {
        _windows = windows;
        _processes = processes;
    }

    public IReadOnlyList<DetectedBrowserWindow> Detect(IReadOnlyList<BrowserDefinition> browsers)
    {
        var detected = new List<DetectedBrowserWindow>();

        foreach (var hwnd in _windows.EnumerateTopLevelWindows())
        {
            var title = _windows.GetTitle(hwnd);
            if (string.IsNullOrWhiteSpace(title))
            {
                continue;
            }

            try
            {
                var processId = (int)_windows.GetProcessId(hwnd);
                using var process = Process.GetProcessById(processId);
                var browser = BrowserCatalog.FindByProcessName(browsers, process.ProcessName);
                if (browser is null)
                {
                    continue;
                }

                var details = _processes.Inspect(processId);
                var commandLine = details.CommandLine;
                detected.Add(new DetectedBrowserWindow(
                    browser.Id,
                    browser.DisplayName,
                    process.ProcessName,
                    processId,
                    details.ParentProcessId,
                    hwnd,
                    title,
                    _windows.GetClassName(hwnd),
                    details.ExecutablePath ?? TryGetProcessPath(process),
                    commandLine,
                    details.WorkingDirectory,
                    CommandLineFacts.GetUserDataDirectory(commandLine),
                    browser.Id == BrowserId.AdsPower ? CommandLineFacts.GetAdsPowerProfileId(commandLine) : null));
            }
            catch
            {
                // Windows can close a browser window while we enumerate it.
            }
        }

        return detected
            .OrderBy(window => window.DisplayName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(window => window.ProcessId)
            .ToList();
    }

    private static string? TryGetProcessPath(Process process)
    {
        try
        {
            return process.MainModule?.FileName;
        }
        catch
        {
            return null;
        }
    }
}
