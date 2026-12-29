using BrowserRouter.App.Runtime;
using BrowserRouter.Core.Runtime;
using System.Diagnostics;

namespace BrowserRouter.App.Services;

public static class UserInstaller
{
    public static void InstallCurrentBuild()
    {
        var currentExe = Environment.ProcessPath ?? Application.ExecutablePath;
        var source = Path.GetDirectoryName(currentExe) ?? AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar);
        var target = AppPaths.InstallDirectory;
        Directory.CreateDirectory(target);
        StopInstalledInstance();
        StopInstalledProcesses();

        var executableName = Path.GetFileName(currentExe);
        if (string.IsNullOrWhiteSpace(executableName))
        {
            executableName = "ActiveBrowser.exe";
        }

        var exePath = Path.Combine(target, executableName);
        if (!string.Equals(Path.GetFullPath(source), Path.GetFullPath(target), StringComparison.OrdinalIgnoreCase))
        {
            ClearInstallDirectory(target);
            var isSingleFile = !File.Exists(Path.Combine(source, "ActiveBrowser.dll"));
            if (isSingleFile)
            {
                File.Copy(currentExe, exePath, overwrite: true);
            }
            else
            {
                CopyDirectory(source, target);
            }
        }

        new AutostartService().SetEnabled(true, exePath);
        new DefaultBrowserRegistrar().RegisterCurrentUser(exePath);
        new DefaultBrowserRegistrar().OpenDefaultAppsSettings();
    }

    private static void StopInstalledInstance()
    {
        var quit = new SingleInstanceMessage(SingleInstanceMessage.QuitCommand);
        foreach (var pipeName in SingleInstanceManager.InstallPipeNames)
        {
            SingleInstanceManager.SendAsync(pipeName, quit, 500).GetAwaiter().GetResult();
        }

        Thread.Sleep(500);
    }

    private static void StopInstalledProcesses()
    {
        var installRoots = new[]
        {
            Path.GetFullPath(AppPaths.InstallDirectory),
            Path.GetFullPath(AppPaths.LegacyInstallDirectory)
        };

        foreach (var processName in new[] { "ActiveBrowser", "BrowserRouter" })
        {
            foreach (var process in Process.GetProcessesByName(processName))
            {
                using (process)
                {
                    try
                    {
                        var path = process.MainModule?.FileName;
                        if (path is null)
                        {
                            continue;
                        }

                        if (installRoots.Any(root => Path.GetFullPath(path).StartsWith(root, StringComparison.OrdinalIgnoreCase)))
                        {
                            process.Kill();
                            process.WaitForExit(3000);
                        }
                    }
                    catch
                    {
                        // A failed stop should not block install unless file copy later proves the file is locked.
                    }
                }
            }
        }
    }

    private static void CopyDirectory(string source, string target)
    {
        foreach (var directory in Directory.EnumerateDirectories(source, "*", SearchOption.AllDirectories))
        {
            Directory.CreateDirectory(directory.Replace(source, target, StringComparison.OrdinalIgnoreCase));
        }

        foreach (var file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
        {
            var destination = file.Replace(source, target, StringComparison.OrdinalIgnoreCase);
            Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
            File.Copy(file, destination, overwrite: true);
        }
    }

    private static void ClearInstallDirectory(string target)
    {
        var fullTarget = Path.GetFullPath(target);
        var expectedRoot = Path.GetFullPath(AppPaths.InstallDirectory);
        if (!string.Equals(fullTarget, expectedRoot, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException($"Refusing to clear unexpected install directory: {fullTarget}");
        }

        foreach (var file in Directory.EnumerateFiles(fullTarget))
        {
            File.Delete(file);
        }

        foreach (var directory in Directory.EnumerateDirectories(fullTarget))
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
