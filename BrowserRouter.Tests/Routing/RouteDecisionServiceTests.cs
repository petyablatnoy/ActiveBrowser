using BrowserRouter.Core.Browsers;
using BrowserRouter.Core.Config;
using BrowserRouter.Core.Routing;

namespace BrowserRouter.Tests.Routing;

[TestClass]
public sealed class RouteDecisionServiceTests
{
    private readonly RouteDecisionService _service = new();

    [TestMethod]
    public void Decide_UsesFallback_WhenLastBrowserIsMissing()
    {
        var config = new RouterConfig { FallbackBrowser = BrowserId.Chrome };
        var browsers = AvailableBrowsers();

        var decision = _service.Decide(config, null, browsers);

        Assert.AreEqual(BrowserId.Chrome, decision.BrowserId);
        Assert.IsTrue(decision.UsedFallback);
    }

    [TestMethod]
    public void Decide_UsesLastBrowser_WhenItSupportsDirectLaunch()
    {
        var edgePath = ExistingExecutablePath();
        var config = new RouterConfig { FallbackBrowser = BrowserId.Chrome };
        var browsers = AvailableBrowsers(edgePath: edgePath);
        var state = new ForegroundBrowserState(
            BrowserId.Edge,
            "Edge",
            "msedge",
            100,
            200,
            "Edge",
            edgePath,
            DateTimeOffset.Now);

        var decision = _service.Decide(config, state, browsers);

        Assert.AreEqual(BrowserId.Edge, decision.BrowserId);
        Assert.IsFalse(decision.UsedFallback);
    }

    [TestMethod]
    public void Decide_UsesFallback_WhenLastBrowserIsAdsPower()
    {
        var config = new RouterConfig { FallbackBrowser = BrowserId.Chrome };
        var browsers = AvailableBrowsers();
        var state = new ForegroundBrowserState(
            BrowserId.AdsPower,
            "AdsPower",
            "SunBrowser",
            100,
            200,
            "AdsPower profile",
            null,
            DateTimeOffset.Now);

        var decision = _service.Decide(config, state, browsers);

        Assert.AreEqual(BrowserId.Chrome, decision.BrowserId);
        Assert.IsTrue(decision.UsedFallback);
        Assert.AreEqual("adspower-diagnostic-only", decision.Reason);
    }

    [TestMethod]
    public void Decide_UsesAnotherLaunchableBrowser_WhenConfiguredFallbackIsMissing()
    {
        var config = new RouterConfig { FallbackBrowser = BrowserId.Chrome };
        var browsers = new[]
        {
            new BrowserDefinition(BrowserId.Chrome, "Chrome", "chrome", true, null),
            new BrowserDefinition(BrowserId.Edge, "Edge", "msedge", true, ExistingExecutablePath())
        };

        var decision = _service.Decide(config, null, browsers);

        Assert.AreEqual(BrowserId.Edge, decision.BrowserId);
        Assert.IsTrue(decision.UsedFallback);
    }

    private static IReadOnlyList<BrowserDefinition> AvailableBrowsers(string? edgePath = null)
    {
        var chromePath = ExistingExecutablePath();
        return
        [
            new(BrowserId.Chrome, "Chrome", "chrome", true, chromePath),
            new(BrowserId.Edge, "Edge", "msedge", true, edgePath ?? chromePath),
            new(BrowserId.AdsPower, "AdsPower", "SunBrowser", false)
        ];
    }

    private static string ExistingExecutablePath()
    {
        return Environment.ProcessPath ?? throw new InvalidOperationException("Test process path is unavailable.");
    }
}
