using BrowserRouter.Core.Browsers;

namespace BrowserRouter.Core.Routing;

public sealed record RouteDecision(
    BrowserId BrowserId,
    string DisplayName,
    string? ExecutablePath,
    IReadOnlyList<string> ExtraArguments,
    string? UserDataDirectory,
    nint? TargetWindowHandle,
    bool UsedFallback,
    string Reason,
    bool RequiresDevTools = false);
