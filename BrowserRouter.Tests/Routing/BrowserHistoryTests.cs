using BrowserRouter.Core.Browsers;
using BrowserRouter.Core.Routing;

namespace BrowserRouter.Tests.Routing;

[TestClass]
public sealed class BrowserHistoryTests
{
    [TestMethod]
    public void Record_MaintainsMruOrderAndSeparateLastDirectBrowser()
    {
        var history = new BrowserHistory();
        var edge = CreateState(BrowserId.Edge, 100, 1000, "Edge tab 1");
        var adsPower = CreateState(BrowserId.AdsPower, 200, 2000, "AdsPower", userDataDir: @"C:\cache\profile1");

        Assert.IsTrue(history.Record(edge));
        Assert.IsTrue(history.Record(adsPower));

        Assert.AreEqual(BrowserId.AdsPower, history.Latest?.BrowserId);
        Assert.AreEqual(BrowserId.Edge, history.LastDirectBrowser?.BrowserId);
        Assert.HasCount(2, history.Entries);
        Assert.AreEqual(BrowserId.Edge, history.Entries[1].BrowserId);
    }

    [TestMethod]
    public void Record_ReturnsFalse_WhenOnlyWindowTitleChangesOnSameWindow()
    {
        var history = new BrowserHistory();
        var first = CreateState(BrowserId.Edge, 100, 1000, "Tab A");
        var second = CreateState(BrowserId.Edge, 100, 1000, "Tab B");

        Assert.IsTrue(history.Record(first));
        Assert.IsFalse(history.Record(second));
        Assert.AreEqual("Tab B", history.Latest?.WindowTitle);
        Assert.HasCount(1, history.Entries);
    }

    private static ForegroundBrowserState CreateState(
        BrowserId browserId,
        int pid,
        nint hwnd,
        string title,
        string? userDataDir = null)
    {
        return new ForegroundBrowserState(
            browserId,
            browserId.ToString(),
            browserId.ToString().ToLowerInvariant(),
            pid,
            null,
            hwnd,
            title,
            "Chrome_WidgetWin_1",
            @"C:\browser.exe",
            null,
            null,
            userDataDir,
            null,
            DateTimeOffset.Now);
    }
}
