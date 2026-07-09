namespace BrowserRouter.App.Services;

public sealed record DefaultAppsStatus(
    bool RegisteredAsBrowser,
    string? HttpHandler,
    string? HttpsHandler,
    bool HttpUsesActiveBrowser,
    bool HttpsUsesActiveBrowser);
