namespace BrowserRouter.App.Services;

using BrowserRouter.Core.Browsers;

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
        IReadOnlyList<BrowserDefinition> browsers)
    {
        await Task.Delay(350);

        if (targetWindowHandle is null or 0)
        {
            var detected = _detector.Detect(browsers)
                .FirstOrDefault(window => window.BrowserId == browserId);
            if (detected is not null)
            {
                _windows.RestoreAndActivate(detected.WindowHandle);
            }

            return;
        }

        _windows.RestoreAndActivate(targetWindowHandle.Value);
    }
}
