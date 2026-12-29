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
        Assert.IsFalse(decision.RequiresDevTools);
    }

    [TestMethod]
    public void Decide_UsesLastBrowser_WhenItSupportsDirectLaunch()
    {
        var edgePath = ExistingExecutablePath();
        var config = new RouterConfig { FallbackBrowser = BrowserId.Chrome };
        var browsers = AvailableBrowsers(edgePath: edgePath);
        var state = CreateState(BrowserId.Edge, "Edge", "msedge", 100, 200, edgePath);

        var decision = _service.Decide(config, state, browsers);

        Assert.AreEqual(BrowserId.Edge, decision.BrowserId);
        Assert.IsFalse(decision.UsedFallback);
        Assert.IsFalse(decision.RequiresDevTools);
        Assert.AreEqual((nint)200, decision.TargetWindowHandle);
    }

    [TestMethod]
    public void Decide_RoutesAdsPowerViaDevToolsOnly_WhenUserDataDirectoryIsKnown()
    {
        var config = new RouterConfig { FallbackBrowser = BrowserId.Chrome };
        var browsers = AvailableBrowsers();
        var state = CreateAdsPowerState(100, 200, "C:\\.ADSPOWER_GLOBAL\\cache\\k1coulqg_hqtgsr");

        var decision = _service.Decide(config, state, browsers);

        Assert.AreEqual(BrowserId.AdsPower, decision.BrowserId);
        Assert.IsFalse(decision.UsedFallback);
        Assert.IsTrue(decision.RequiresDevTools);
        Assert.AreEqual("adspower-devtools", decision.Reason);
        Assert.IsEmpty(decision.ExtraArguments);
        Assert.AreEqual("C:\\.ADSPOWER_GLOBAL\\cache\\k1coulqg_hqtgsr", decision.UserDataDirectory);
    }

    [TestMethod]
    public void Decide_UsesFallback_WhenAdsPowerUserDataDirectoryIsMissing()
    {
        var config = new RouterConfig { FallbackBrowser = BrowserId.Chrome };
        var browsers = AvailableBrowsers();
        var state = CreateAdsPowerState(100, 200, userDataDir: null);

        var decision = _service.Decide(config, state, browsers);

        Assert.AreEqual(BrowserId.Chrome, decision.BrowserId);
        Assert.IsTrue(decision.UsedFallback);
        Assert.AreEqual("adspower-missing-user-data-dir", decision.Reason);
    }

    [TestMethod]
    public void DecideCandidates_FallsBackToPreviousAliveBrowser_WhenAdsPowerIsFirst()
    {
        var edgePath = ExistingExecutablePath();
        var config = new RouterConfig { FallbackBrowser = BrowserId.Chrome };
        var browsers = AvailableBrowsers(edgePath: edgePath);
        var adsPower = CreateAdsPowerState(101, 201, "C:\\.ADSPOWER_GLOBAL\\cache\\k1coulqg_hqtgsr");
        var edge = CreateState(BrowserId.Edge, "Edge", "msedge", 102, 202, edgePath);

        var candidates = _service.DecideCandidates(config, [adsPower, edge], edge, browsers, _ => true);

        Assert.AreEqual(BrowserId.AdsPower, candidates[0].BrowserId);
        Assert.IsTrue(candidates[0].RequiresDevTools);
        Assert.AreEqual(BrowserId.Edge, candidates[1].BrowserId);
        Assert.AreEqual("previous-active-browser", candidates[1].Reason);
        Assert.AreEqual((nint)202, candidates[1].TargetWindowHandle);
        Assert.AreEqual(BrowserId.Chrome, candidates[2].BrowserId);
        Assert.IsTrue(candidates[2].UsedFallback);
    }

    [TestMethod]
    public void DecideCandidates_SkipsDeadTopWindow_AndUsesPreviousAliveWindow()
    {
        var edgePath = ExistingExecutablePath();
        var config = new RouterConfig { FallbackBrowser = BrowserId.Chrome };
        var browsers = AvailableBrowsers(edgePath: edgePath);
        var closedAdsPower = CreateAdsPowerState(101, 201, "C:\\.ADSPOWER_GLOBAL\\cache\\k1coulqg_hqtgsr");
        var aliveEdge = CreateState(BrowserId.Edge, "Edge", "msedge", 102, 202, edgePath);

        var candidates = _service.DecideCandidates(
            config,
            [closedAdsPower, aliveEdge],
            aliveEdge,
            browsers,
            entry => entry.WindowHandle == 202);

        Assert.AreEqual(BrowserId.Edge, candidates[0].BrowserId);
        Assert.IsFalse(candidates[0].UsedFallback);
        Assert.AreEqual((nint)202, candidates[0].TargetWindowHandle);
    }

    [TestMethod]
    public void DecideCandidates_UsesPersistedLastDirectBrowser_WhenNoWindowsAreAlive()
    {
        var edgePath = ExistingExecutablePath();
        var config = new RouterConfig { FallbackBrowser = BrowserId.Chrome };
        var browsers = AvailableBrowsers(edgePath: edgePath);
        var persistedEdge = CreateState(BrowserId.Edge, "Edge", "msedge", 102, 202, edgePath);

        var candidates = _service.DecideCandidates(
            config,
            [persistedEdge],
            persistedEdge,
            browsers,
            _ => false);

        Assert.AreEqual(BrowserId.Edge, candidates[0].BrowserId);
        Assert.AreEqual("last-direct-browser", candidates[0].Reason);
        Assert.IsFalse(candidates[0].UsedFallback);
        Assert.IsNull(candidates[0].TargetWindowHandle);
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

    private static ForegroundBrowserState CreateState(
        BrowserId browserId,
        string displayName,
        string processName,
        int pid,
        nint hwnd,
        string exePath)
    {
        return new ForegroundBrowserState(
            browserId,
            displayName,
            processName,
            pid,
            null,
            hwnd,
            displayName,
            "Chrome_WidgetWin_1",
            exePath,
            null,
            null,
            null,
            null,
            DateTimeOffset.Now);
    }

    private static ForegroundBrowserState CreateAdsPowerState(int pid, nint hwnd, string? userDataDir)
    {
        return new ForegroundBrowserState(
            BrowserId.AdsPower,
            "AdsPower",
            "SunBrowser",
            pid,
            null,
            hwnd,
            "AdsPower profile",
            "Chrome_WidgetWin_1",
            ExistingExecutablePath(),
            userDataDir is null ? null : $"--user-data-dir={userDataDir}",
            null,
            userDataDir,
            userDataDir is null ? null : "k1coulqg",
            DateTimeOffset.Now);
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
