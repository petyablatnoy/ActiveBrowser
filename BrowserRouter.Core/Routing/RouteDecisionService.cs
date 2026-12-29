using BrowserRouter.Core.Browsers;
using BrowserRouter.Core.Config;

namespace BrowserRouter.Core.Routing;

public sealed class RouteDecisionService
{
    public RouteDecision Decide(
        RouterConfig config,
        ForegroundBrowserState? lastBrowser,
        IReadOnlyList<BrowserDefinition> availableBrowsers,
        Func<ForegroundBrowserState, bool>? isWindowAlive = null)
    {
        var recent = lastBrowser is null
            ? Array.Empty<ForegroundBrowserState>()
            : [lastBrowser];
        var lastDirect = lastBrowser is { BrowserId: not BrowserId.AdsPower }
            ? lastBrowser
            : null;

        return DecideCandidates(config, recent, lastDirect, availableBrowsers, isWindowAlive)[0];
    }

    public IReadOnlyList<RouteDecision> DecideCandidates(
        RouterConfig config,
        IReadOnlyList<ForegroundBrowserState> recentBrowsers,
        ForegroundBrowserState? lastDirectBrowser,
        IReadOnlyList<BrowserDefinition> availableBrowsers,
        Func<ForegroundBrowserState, bool>? isWindowAlive = null)
    {
        var aliveCheck = isWindowAlive ?? (_ => true);
        var candidates = new List<RouteDecision>();
        var sawAdsPowerMissingUserDataDir = false;

        for (var index = 0; index < recentBrowsers.Count; index++)
        {
            var entry = recentBrowsers[index];
            if (!aliveCheck(entry))
            {
                continue;
            }

            var definition = BrowserCatalog.FindById(availableBrowsers, entry.BrowserId);
            if (entry.BrowserId == BrowserId.AdsPower)
            {
                if (!string.IsNullOrWhiteSpace(entry.UserDataDirectory))
                {
                    AddUnique(
                        candidates,
                        new RouteDecision(
                            BrowserId.AdsPower,
                            "AdsPower",
                            FirstExistingPath(entry.ExecutablePath, definition?.ExecutablePath),
                            [],
                            entry.UserDataDirectory,
                            entry.WindowHandle,
                            UsedFallback: false,
                            index == 0 ? "adspower-devtools" : "previous-adspower-devtools",
                            RequiresDevTools: true));
                }
                else
                {
                    sawAdsPowerMissingUserDataDir = true;
                }

                continue;
            }

            if (definition is { SupportsDirectLaunch: true })
            {
                var executable = FirstExistingPath(entry.ExecutablePath, definition.ExecutablePath);
                if (executable is not null)
                {
                    AddUnique(
                        candidates,
                        new RouteDecision(
                            definition.Id,
                            definition.DisplayName,
                            executable,
                            [],
                            null,
                            entry.WindowHandle,
                            UsedFallback: false,
                            index == 0 ? "last-browser" : "previous-active-browser",
                            RequiresDevTools: false));
                }
            }
        }

        if (lastDirectBrowser is not null && lastDirectBrowser.BrowserId != BrowserId.AdsPower)
        {
            var directDefinition = BrowserCatalog.FindById(availableBrowsers, lastDirectBrowser.BrowserId);
            if (directDefinition is { SupportsDirectLaunch: true })
            {
                var executable = FirstExistingPath(lastDirectBrowser.ExecutablePath, directDefinition.ExecutablePath);
                if (executable is not null)
                {
                    var alreadyCovered = candidates.Any(candidate =>
                        !candidate.RequiresDevTools && candidate.BrowserId == directDefinition.Id);
                    if (!alreadyCovered)
                    {
                        AddUnique(
                            candidates,
                            new RouteDecision(
                                directDefinition.Id,
                                directDefinition.DisplayName,
                                executable,
                                [],
                                null,
                                null,
                                UsedFallback: false,
                                "last-direct-browser",
                                RequiresDevTools: false));
                    }
                }
            }
        }

        var fallbackReason = sawAdsPowerMissingUserDataDir
            ? "adspower-missing-user-data-dir"
            : recentBrowsers.Count == 0
                ? "no-direct-last-browser"
                : "fallback-browser";
        AddUnique(candidates, Fallback(config, availableBrowsers, fallbackReason));

        return candidates;
    }

    private static void AddUnique(List<RouteDecision> candidates, RouteDecision candidate)
    {
        var duplicate = candidates.Any(existing =>
            existing.BrowserId == candidate.BrowserId
            && existing.RequiresDevTools == candidate.RequiresDevTools
            && existing.TargetWindowHandle == candidate.TargetWindowHandle
            && string.Equals(existing.UserDataDirectory, candidate.UserDataDirectory, StringComparison.OrdinalIgnoreCase));

        if (!duplicate)
        {
            candidates.Add(candidate);
        }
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
            return new RouteDecision(
                config.FallbackBrowser,
                config.FallbackBrowser.ToString(),
                null,
                [],
                null,
                null,
                UsedFallback: true,
                reason,
                RequiresDevTools: false);
        }

        return new RouteDecision(
            fallback.Id,
            fallback.DisplayName,
            FirstExistingPath(fallback.ExecutablePath),
            [],
            null,
            null,
            UsedFallback: true,
            reason,
            RequiresDevTools: false);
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
