using BrowserRouter.Core.Routing;

namespace BrowserRouter.App.Services;

public static class DetectedBrowserWindowExtensions
{
    public static ForegroundBrowserState ToForegroundState(this DetectedBrowserWindow window)
    {
        return new ForegroundBrowserState(
            window.BrowserId,
            window.DisplayName,
            window.ProcessName,
            window.ProcessId,
            window.ParentProcessId,
            window.WindowHandle,
            window.WindowTitle,
            window.WindowClass,
            window.ExecutablePath,
            window.CommandLine,
            window.WorkingDirectory,
            window.UserDataDirectory,
            window.AdsPowerProfileId,
            DateTimeOffset.Now);
    }
}
