using BrowserRouter.Core.Routing;

namespace BrowserRouter.Tests.Routing;

[TestClass]
public sealed class CommandLineFactsTests
{
    [TestMethod]
    public void GetUserDataDirectory_ReturnsQuotedValue()
    {
        var commandLine = "\"SunBrowser.exe\" --type=gpu-process --user-data-dir=\"C:\\.ADSPOWER_GLOBAL\\cache\\k1coulqg_hqtgsr\"";

        var userDataDir = CommandLineFacts.GetUserDataDirectory(commandLine);

        Assert.AreEqual("C:\\.ADSPOWER_GLOBAL\\cache\\k1coulqg_hqtgsr", userDataDir);
    }

    [TestMethod]
    public void GetAdsPowerProfileId_ReturnsIdFromStartUrl()
    {
        var commandLine = "SunBrowser.exe https://start.adspower.net/?id=k1coulqg&host=127.0.0.1:20725";

        var profileId = CommandLineFacts.GetAdsPowerProfileId(commandLine);

        Assert.AreEqual("k1coulqg", profileId);
    }
}
