namespace BrowserRouter.Core.Browsers;

public static class BrowserCatalog
{
    public static IReadOnlyList<BrowserDefinition> Defaults { get; } =
    [
        new(BrowserId.Chrome, "Chrome", "chrome", true),
        new(BrowserId.Edge, "Edge", "msedge", true),
        new(BrowserId.Firefox, "Firefox", "firefox", true),
        new(BrowserId.Brave, "Brave", "brave", true),
        new(BrowserId.AdsPower, "AdsPower", "SunBrowser", false)
    ];

    public static BrowserDefinition? FindByProcessName(
        IEnumerable<BrowserDefinition> browsers,
        string processName)
    {
        var normalized = NormalizeProcessName(processName);
        return browsers.FirstOrDefault(browser =>
            string.Equals(browser.ProcessName, normalized, StringComparison.OrdinalIgnoreCase));
    }

    public static BrowserDefinition? FindById(
        IEnumerable<BrowserDefinition> browsers,
        BrowserId id)
    {
        return browsers.FirstOrDefault(browser => browser.Id == id);
    }

    public static string NormalizeProcessName(string processName)
    {
        return processName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
            ? processName[..^4]
            : processName;
    }
}
