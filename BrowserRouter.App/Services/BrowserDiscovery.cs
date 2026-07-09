using BrowserRouter.Core.Browsers;
using BrowserRouter.Core.Config;
using Microsoft.Win32;
using System.Diagnostics;

namespace BrowserRouter.App.Services;

public sealed class BrowserDiscovery
{
    public IReadOnlyList<BrowserDefinition> Discover(RouterConfig config)
    {
        return config.EnabledBrowsers
            .Select(browser => browser.ToDefinition() with
            {
                ExecutablePath = ResolveExecutablePath(browser)
            })
            .ToList();
    }

    private static string? ResolveExecutablePath(BrowserConfig browser)
    {
        if (!string.IsNullOrWhiteSpace(browser.ExecutablePath) && File.Exists(browser.ExecutablePath))
        {
            return browser.ExecutablePath;
        }

        var appPath = ReadAppPath($"{BrowserCatalog.NormalizeProcessName(browser.ProcessName)}.exe");
        if (appPath is not null)
        {
            return appPath;
        }

        var runningPath = ReadRunningProcessPath(browser.ProcessName);
        if (runningPath is not null)
        {
            return runningPath;
        }

        return CommonPaths(browser.Id).FirstOrDefault(File.Exists);
    }

    private static string? ReadRunningProcessPath(string processName)
    {
        try
        {
            return Process.GetProcessesByName(BrowserCatalog.NormalizeProcessName(processName))
                .Select(process =>
                {
                    using (process)
                    {
                        try
                        {
                            return process.MainModule?.FileName;
                        }
                        catch
                        {
                            return null;
                        }
                    }
                })
                .FirstOrDefault(path => !string.IsNullOrWhiteSpace(path) && File.Exists(path));
        }
        catch
        {
            return null;
        }
    }

    private static string? ReadAppPath(string exeName)
    {
        var subKey = $@"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\{exeName}";
        foreach (var root in new[] { Registry.CurrentUser, Registry.LocalMachine })
        {
            using var key = root.OpenSubKey(subKey);
            var value = key?.GetValue(null) as string;
            if (!string.IsNullOrWhiteSpace(value) && File.Exists(value))
            {
                return value;
            }
        }

        return null;
    }

    private static IEnumerable<string> CommonPaths(BrowserId id)
    {
        var programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        var programFilesX86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

        return id switch
        {
            BrowserId.Chrome =>
            [
                Path.Combine(programFiles, "Google", "Chrome", "Application", "chrome.exe"),
                Path.Combine(programFilesX86, "Google", "Chrome", "Application", "chrome.exe")
            ],
            BrowserId.Edge =>
            [
                Path.Combine(programFilesX86, "Microsoft", "Edge", "Application", "msedge.exe"),
                Path.Combine(programFiles, "Microsoft", "Edge", "Application", "msedge.exe")
            ],
            BrowserId.Firefox =>
            [
                Path.Combine(programFiles, "Mozilla Firefox", "firefox.exe"),
                Path.Combine(programFilesX86, "Mozilla Firefox", "firefox.exe")
            ],
            BrowserId.Brave =>
            [
                Path.Combine(programFiles, "BraveSoftware", "Brave-Browser", "Application", "brave.exe"),
                Path.Combine(programFilesX86, "BraveSoftware", "Brave-Browser", "Application", "brave.exe"),
                Path.Combine(localAppData, "BraveSoftware", "Brave-Browser", "Application", "brave.exe")
            ],
            _ => []
        };
    }
}
