using BrowserRouter.Core.Browsers;
using BrowserRouter.Core.Routing;

namespace BrowserRouter.Tests.Routing;

[TestClass]
public sealed class ForegroundStateRepositoryTests
{
    [TestMethod]
    public void SaveAndLoadSnapshot_PreservesLastBrowserAndLastDirectBrowser()
    {
        var path = TempPath();
        var repository = new ForegroundStateRepository(path);
        var edge = CreateState(BrowserId.Edge, 100, 1000, null);
        var adsPower = CreateState(BrowserId.AdsPower, 200, 2000, @"C:\cache\profile1");

        repository.Save(adsPower, edge);
        var snapshot = repository.LoadSnapshot();

        Assert.IsNotNull(snapshot);
        Assert.AreEqual(BrowserId.AdsPower, snapshot.LastBrowser?.BrowserId);
        Assert.AreEqual(BrowserId.Edge, snapshot.LastDirectBrowser?.BrowserId);
    }

    [TestMethod]
    public void LoadSnapshot_ReadsLegacyV010StateFormat()
    {
        var path = TempPath();
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, """
            {
              "BrowserId": "Edge",
              "DisplayName": "Edge",
              "ProcessName": "msedge",
              "ProcessId": 1234,
              "WindowHandle": 5678,
              "WindowTitle": "Legacy Edge",
              "WindowClass": "Chrome_WidgetWin_1",
              "ExecutablePath": "C:\\msedge.exe",
              "LastSeenAt": "2026-12-29T10:00:00+00:00"
            }
            """);

        var repository = new ForegroundStateRepository(path);
        var snapshot = repository.LoadSnapshot();

        Assert.IsNotNull(snapshot);
        Assert.AreEqual(BrowserId.Edge, snapshot.LastBrowser?.BrowserId);
        Assert.AreEqual(BrowserId.Edge, snapshot.LastDirectBrowser?.BrowserId);
    }

    [TestMethod]
    public void LoadSnapshot_ReturnsNull_WhenJsonIsCorrupted()
    {
        var path = TempPath();
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, "{ broken json");

        var repository = new ForegroundStateRepository(path);

        Assert.IsNull(repository.LoadSnapshot());
    }

    private static string TempPath()
    {
        return Path.Combine(Path.GetTempPath(), "ActiveBrowserTests", Guid.NewGuid().ToString("N"), "state.json");
    }

    private static ForegroundBrowserState CreateState(BrowserId browserId, int pid, nint hwnd, string? userDataDir)
    {
        return new ForegroundBrowserState(
            browserId,
            browserId.ToString(),
            browserId.ToString().ToLowerInvariant(),
            pid,
            null,
            hwnd,
            "Title",
            "Chrome_WidgetWin_1",
            @"C:\browser.exe",
            null,
            null,
            userDataDir,
            null,
            DateTimeOffset.Now);
    }
}
