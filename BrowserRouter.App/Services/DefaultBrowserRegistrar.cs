using System.Diagnostics;
using Microsoft.Win32;

namespace BrowserRouter.App.Services;

public sealed class DefaultBrowserRegistrar
{
    private const string AppKey = @"Software\Clients\StartMenuInternet\ActiveBrowser";
    private const string ProgId = DefaultAppsStatusService.ProgId;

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

    public void OpenDefaultAppsSettings()
    {
        Process.Start(new ProcessStartInfo("ms-settings:defaultapps") { UseShellExecute = true });
    }
}
