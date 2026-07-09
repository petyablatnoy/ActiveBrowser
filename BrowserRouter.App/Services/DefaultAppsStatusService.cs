using Microsoft.Win32;

namespace BrowserRouter.App.Services;

public sealed class DefaultAppsStatusService
{
    public const string RegisteredApplicationName = "ActiveBrowser";
    public const string ProgId = "ActiveBrowserURL";

    public DefaultAppsStatus Read()
    {
        return new DefaultAppsStatus(
            IsRegistered(),
            ReadUrlHandler("http"),
            ReadUrlHandler("https"),
            string.Equals(ReadUrlHandler("http"), ProgId, StringComparison.OrdinalIgnoreCase),
            string.Equals(ReadUrlHandler("https"), ProgId, StringComparison.OrdinalIgnoreCase));
    }

    private static bool IsRegistered()
    {
        using var key = Registry.CurrentUser.OpenSubKey(@"Software\RegisteredApplications");
        return key?.GetValue(RegisteredApplicationName) is string;
    }

    private static string? ReadUrlHandler(string scheme)
    {
        using var key = Registry.CurrentUser.OpenSubKey($@"Software\Microsoft\Windows\Shell\Associations\UrlAssociations\{scheme}\UserChoice");
        return key?.GetValue("ProgId") as string;
    }
}
