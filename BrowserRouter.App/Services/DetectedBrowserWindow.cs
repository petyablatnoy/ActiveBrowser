using BrowserRouter.Core.Browsers;

namespace BrowserRouter.App.Services;

public sealed record DetectedBrowserWindow(
    BrowserId BrowserId,
    string DisplayName,
    string ProcessName,
    int ProcessId,
    int? ParentProcessId,
    nint WindowHandle,
    string WindowTitle,
    string WindowClass,
    string? ExecutablePath,
    string? CommandLine,
    string? WorkingDirectory,
    string? UserDataDirectory,
    string? AdsPowerProfileId);
