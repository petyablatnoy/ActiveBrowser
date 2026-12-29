using BrowserRouter.Core.Browsers;

namespace BrowserRouter.Core.Config;

public sealed class RouterConfig
{
    public BrowserId FallbackBrowser { get; set; } = BrowserId.Chrome;

    public bool ShowTrayIcon { get; set; } = true;

    public bool StartWithWindows { get; set; } = true;

    public NotificationMode Notifications { get; set; } = NotificationMode.ErrorsOnly;

    public bool LogFullUrls { get; set; } = false;

    public AppLanguage Language { get; set; } = AppLanguage.English;

    public List<BrowserConfig> EnabledBrowsers { get; set; } =
        BrowserCatalog.Defaults.Select(BrowserConfig.FromDefinition).ToList();
}
