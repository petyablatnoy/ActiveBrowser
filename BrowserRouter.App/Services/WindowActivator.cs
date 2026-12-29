using System.Diagnostics;
using BrowserRouter.Core.Browsers;

namespace BrowserRouter.App.Services;

public sealed class WindowActivator
{
    private readonly Win32WindowService _windows;
    private readonly BrowserWindowDetector _detector;

    public WindowActivator(Win32WindowService windows, BrowserWindowDetector detector)
    {
        _windows = windows;
        _detector = detector;
    }

    public async Task ActivateAfterLaunchAsync(
        nint? targetWindowHandle,
        BrowserId browserId,
        LaunchMethod launchMethod,
        IReadOnlyList<BrowserDefinition> browsers)
    {
        if (launchMethod == LaunchMethod.DevTools)
        {
            await Task.Delay(80);
            ActivateTargetOrDetected(targetWindowHandle, browserId, browsers);
            return;
        }

        await Task.Delay(250);

        if (IsBrowserAlreadyInForeground(browserId, browsers))
        {
            return;
        }

        ActivateTargetOrDetected(targetWindowHandle, browserId, browsers);
    }

    private void ActivateTargetOrDetected(
        nint? targetWindowHandle,
        BrowserId browserId,
        IReadOnlyList<BrowserDefinition> browsers)
    {
        if (targetWindowHandle is not null and not 0
            && _windows.RestoreAndActivate(targetWindowHandle.Value))
        {
            return;
        }

        var detected = _detector.Detect(browsers)
            .FirstOrDefault(window => window.BrowserId == browserId);
        if (detected is not null)
        {
            _windows.RestoreAndActivate(detected.WindowHandle);
        }
    }

    private bool IsBrowserAlreadyInForeground(BrowserId browserId, IReadOnlyList<BrowserDefinition> browsers)
    {
        var foreground = _windows.GetForegroundWindowHandle();
        if (foreground == 0 || _windows.IsMinimized(foreground))
        {
            return false;
        }

        try
        {
            var processId = (int)_windows.GetProcessId(foreground);
            if (processId <= 0)
            {
                return false;
            }

            using var process = Process.GetProcessById(processId);
            var definition = BrowserCatalog.FindByProcessName(browsers, process.ProcessName);
            return definition?.Id == browserId;
        }
        catch
        {
            return false;
        }
    }
}
