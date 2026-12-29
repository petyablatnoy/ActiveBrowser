using BrowserRouter.Core.Browsers;
using BrowserRouter.Core.Config;

namespace BrowserRouter.Tests.Config;

[TestClass]
public sealed class ConfigRepositoryTests
{
    [TestMethod]
    public void LoadOrCreate_CreatesConfigWithSafeDefaults()
    {
        var directory = Path.Combine(Path.GetTempPath(), "BrowserRouterTests", Guid.NewGuid().ToString("N"));
        var path = Path.Combine(directory, "config.json");
        var repository = new ConfigRepository(path);

        var config = repository.LoadOrCreate();

        Assert.AreEqual(BrowserId.Chrome, config.FallbackBrowser);
        Assert.IsFalse(config.LogFullUrls);
        Assert.IsTrue(File.Exists(path));
        Assert.IsTrue(config.EnabledBrowsers.Any(browser => browser.Id == BrowserId.AdsPower));
    }

    [TestMethod]
    public void LoadOrCreate_RecoversGracefully_WhenConfigJsonIsCorrupted()
    {
        var directory = Path.Combine(Path.GetTempPath(), "BrowserRouterTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, "config.json");
        File.WriteAllText(path, "{ corrupted");
        var repository = new ConfigRepository(path);

        var config = repository.LoadOrCreate();

        Assert.AreEqual(BrowserId.Chrome, config.FallbackBrowser);
        Assert.IsFalse(config.LogFullUrls);
    }
}
