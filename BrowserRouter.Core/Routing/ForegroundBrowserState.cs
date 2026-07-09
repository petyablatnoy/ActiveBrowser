using BrowserRouter.Core.Browsers;

namespace BrowserRouter.Core.Routing;

public sealed record ForegroundBrowserState(
    BrowserId BrowserId,
    string DisplayName,
    string ProcessName,
    int ProcessId,
    nint WindowHandle,
    string WindowTitle,
    string? ExecutablePath,
    DateTimeOffset LastSeenAt);
