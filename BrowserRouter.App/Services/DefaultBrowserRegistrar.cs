using System.Diagnostics;
using Microsoft.Win32;

namespace BrowserRouter.App.Services;

public sealed class DefaultBrowserRegistrar
{
    private const string AppKey = @"Software\Clients\StartMenuInternet\ActiveBrowser";
    private const string LegacyAppKey = @"Software\Clients\StartMenuInternet\BrowserRouter";
    private const string ProgId = DefaultAppsStatusService.ProgId;
    private const string LegacyProgId = "BrowserRouterURL";

    public void RegisterCurrentUser(string executablePath)
    {
        var command = $"\"{executablePath}\" \"%1\"";

        using (var app = Registry.CurrentUser.CreateSubKey(AppKey))
        {
            app.SetValue(null, "ActiveBrowser");
            app.SetValue("LocalizedString", "ActiveBrowser");
        }

        using (var capabilities = Registry.CurrentUser.CreateSubKey($@"{AppKey}\Capabilities"))
        {
            capabilities.SetValue("ApplicationName", "ActiveBrowser");
            capabilities.SetValue("ApplicationDescription", "Routes links to the last active browser.");
        }

        using (var associations = Registry.CurrentUser.CreateSubKey($@"{AppKey}\Capabilities\URLAssociations"))
        {
            associations.SetValue("http", ProgId);
            associations.SetValue("https", ProgId);
        }

        using (var openCommand = Registry.CurrentUser.CreateSubKey($@"{AppKey}\shell\open\command"))
        {
            openCommand.SetValue(null, $"\"{executablePath}\"");
        }

        using (var progId = Registry.CurrentUser.CreateSubKey($@"Software\Classes\{ProgId}"))
        {
            progId.SetValue(null, "ActiveBrowser URL");
            progId.SetValue("URL Protocol", "");
        }

        using (var defaultIcon = Registry.CurrentUser.CreateSubKey($@"Software\Classes\{ProgId}\DefaultIcon"))
        {
            defaultIcon.SetValue(null, $"{executablePath},0");
        }

        using (var shell = Registry.CurrentUser.CreateSubKey($@"Software\Classes\{ProgId}\shell\open\command"))
        {
            shell.SetValue(null, command);
        }

        using var registeredApps = Registry.CurrentUser.CreateSubKey(@"Software\RegisteredApplications");
        registeredApps.SetValue(DefaultAppsStatusService.RegisteredApplicationName, $@"{AppKey}\Capabilities");
    }

    public void UnregisterCurrentUser()
    {
        Registry.CurrentUser.DeleteSubKeyTree(AppKey, throwOnMissingSubKey: false);
        Registry.CurrentUser.DeleteSubKeyTree(LegacyAppKey, throwOnMissingSubKey: false);
        Registry.CurrentUser.DeleteSubKeyTree($@"Software\Classes\{ProgId}", throwOnMissingSubKey: false);
        Registry.CurrentUser.DeleteSubKeyTree($@"Software\Classes\{LegacyProgId}", throwOnMissingSubKey: false);

        using var registeredApps = Registry.CurrentUser.OpenSubKey(@"Software\RegisteredApplications", writable: true);
        registeredApps?.DeleteValue(DefaultAppsStatusService.RegisteredApplicationName, throwOnMissingValue: false);
        registeredApps?.DeleteValue("BrowserRouter", throwOnMissingValue: false);
    }

    public void OpenDefaultAppsSettings()
    {
        Process.Start(new ProcessStartInfo("ms-settings:defaultapps") { UseShellExecute = true });
    }
}
