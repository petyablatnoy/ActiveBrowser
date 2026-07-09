using BrowserRouter.Core.Browsers;

namespace BrowserRouter.Core.Routing;

public sealed record RouteDecision(
    BrowserId BrowserId,
    string DisplayName,
    string? ExecutablePath,
    bool UsedFallback,
    string Reason);
