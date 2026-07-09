using BrowserRouter.Core.Browsers;
using BrowserRouter.Core.Config;

namespace BrowserRouter.Tests.Config;

[TestClass]
public sealed class ConfigRepositoryTests
{
    [TestMethod]
    public void LoadOrCreate_CreatesConfigWithDefaults()
    {
        var directory = Path.Combine(Path.GetTempPath(), "BrowserRouterTests", Guid.NewGuid().ToString("N"));
        var path = Path.Combine(directory, "config.json");
        var repository = new ConfigRepository(path);

        var config = repository.LoadOrCreate();

        Assert.AreEqual(BrowserId.Chrome, config.FallbackBrowser);
        Assert.IsTrue(File.Exists(path));
        Assert.IsTrue(config.EnabledBrowsers.Any(browser => browser.Id == BrowserId.AdsPower));
    }
}
