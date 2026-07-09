namespace BrowserRouter.Core.Browsers;

public sealed record BrowserDefinition(
    BrowserId Id,
    string DisplayName,
    string ProcessName,
    bool SupportsDirectLaunch,
    string? ExecutablePath = null);
