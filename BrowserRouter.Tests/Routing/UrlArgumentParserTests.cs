using BrowserRouter.Core.Routing;

namespace BrowserRouter.Tests.Routing;

[TestClass]
public sealed class UrlArgumentParserTests
{
    [TestMethod]
    public void FindUrl_ReturnsFirstHttpUrl()
    {
        var url = UrlArgumentParser.FindUrl(["--flag", "https://example.com/path"]);

        Assert.AreEqual("https://example.com/path", url);
    }

    [TestMethod]
    public void FindUrl_IgnoresNonHttpSchemes()
    {
        var url = UrlArgumentParser.FindUrl(["file:///C:/test.txt", "mailto:test@example.com"]);

        Assert.IsNull(url);
    }
}
