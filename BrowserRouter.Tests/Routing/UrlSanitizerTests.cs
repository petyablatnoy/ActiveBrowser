using BrowserRouter.Core.Routing;

namespace BrowserRouter.Tests.Routing;

[TestClass]
public sealed class UrlSanitizerTests
{
    [TestMethod]
    public void FormatForLog_RedactsPathAndQuery_WhenFullLoggingDisabled()
    {
        var sanitized = UrlSanitizer.FormatForLog(
            "https://accounts.google.ru/accounts/SetSID?ssdc=1&sidt=SECRET_TOKEN",
            logFullUrls: false);

        Assert.AreEqual("https://accounts.google.ru/...", sanitized);
    }

    [TestMethod]
    public void FormatForLog_PreservesNonDefaultPort_WhenFullLoggingDisabled()
    {
        var sanitized = UrlSanitizer.FormatForLog(
            "http://localhost:50395/simplex/call/?token=SECRET",
            logFullUrls: false);

        Assert.AreEqual("http://localhost:50395/...", sanitized);
    }

    [TestMethod]
    public void FormatForLog_ReturnsFullUrl_WhenFullLoggingEnabled()
    {
        const string url = "https://example.com/path?token=123";

        Assert.AreEqual(url, UrlSanitizer.FormatForLog(url, logFullUrls: true));
    }

    [TestMethod]
    public void FormatForLog_HandlesRootUrlWithoutEllipsis()
    {
        Assert.AreEqual("https://example.com", UrlSanitizer.FormatForLog("https://example.com/", logFullUrls: false));
    }
}
