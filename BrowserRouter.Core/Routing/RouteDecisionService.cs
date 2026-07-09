using BrowserRouter.Core.Browsers;
using BrowserRouter.Core.Config;

namespace BrowserRouter.Core.Routing;

public sealed class RouteDecisionService
{
    public RouteDecision Decide(
        RouterConfig config,
        ForegroundBrowserState? lastBrowser,
        IReadOnlyList<BrowserDefinition> availableBrowsers)
    {
        if (lastBrowser is not null)
        {
            var lastDefinition = BrowserCatalog.FindById(availableBrowsers, lastBrowser.BrowserId);
            if (lastBrowser.BrowserId == BrowserId.AdsPower)
            {
                var executable = FirstExistingPath(lastBrowser.ExecutablePath, lastDefinition?.ExecutablePath);
                if (executable is not null && !string.IsNullOrWhiteSpace(lastBrowser.UserDataDirectory))
                {
                    return new RouteDecision(
                        BrowserId.AdsPower,
                        "AdsPower",
                        executable,
                        [$"--user-data-dir={lastBrowser.UserDataDirectory}"],
                        lastBrowser.UserDataDirectory,
                        lastBrowser.WindowHandle,
                        UsedFallback: false,
                        "adspower-devtools-or-user-data-dir");
                }

                return Fallback(config, availableBrowsers, "adspower-missing-user-data-dir");
            }

            if (lastDefinition is { SupportsDirectLaunch: true })
            {
                var executable = FirstExistingPath(lastBrowser.ExecutablePath, lastDefinition.ExecutablePath);
                if (executable is not null)
                {
                    return new RouteDecision(
                        lastDefinition.Id,
                        lastDefinition.DisplayName,
                        executable,
                        [],
                        null,
                        lastBrowser.WindowHandle,
                        UsedFallback: false,
                        "last-browser");
                }
            }
        }

        return Fallback(config, availableBrowsers, "no-direct-last-browser");
    }

    private static RouteDecision Fallback(
        RouterConfig config,
        IReadOnlyList<BrowserDefinition> availableBrowsers,
        string reason)
    {
        var fallback = FirstLaunchable(
            BrowserCatalog.FindById(availableBrowsers, config.FallbackBrowser),
            BrowserCatalog.FindById(availableBrowsers, BrowserId.Chrome))
            ?? availableBrowsers.FirstOrDefault(browser =>
                browser.SupportsDirectLaunch && FirstExistingPath(browser.ExecutablePath) is not null);

        if (fallback is null)
        {
            return new RouteDecision(config.FallbackBrowser, config.FallbackBrowser.ToString(), null, [], null, null, true, reason);
        }

        return new RouteDecision(
            fallback.Id,
            fallback.DisplayName,
            FirstExistingPath(fallback.ExecutablePath),
            [],
            null,
            null,
            UsedFallback: true,
            reason);
    }

    private static BrowserDefinition? FirstLaunchable(params BrowserDefinition?[] browsers)
    {
        return browsers.FirstOrDefault(browser =>
            browser is { SupportsDirectLaunch: true } && FirstExistingPath(browser.ExecutablePath) is not null);
    }

    private static string? FirstExistingPath(params string?[] paths)
    {
        return paths.FirstOrDefault(path => !string.IsNullOrWhiteSpace(path) && File.Exists(path));
    }
}
