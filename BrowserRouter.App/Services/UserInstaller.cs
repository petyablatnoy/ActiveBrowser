using BrowserRouter.Core.Runtime;

namespace BrowserRouter.App.Services;

public static class UserInstaller
{
    public static void InstallCurrentBuild()
    {
        var source = AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar);
        var target = AppPaths.InstallDirectory;
        Directory.CreateDirectory(target);

        if (!string.Equals(Path.GetFullPath(source), Path.GetFullPath(target), StringComparison.OrdinalIgnoreCase))
        {
            CopyDirectory(source, target);
        }

        var executableName = Path.GetFileName(Environment.ProcessPath) ?? "BrowserRouter.exe";
        var exePath = Path.Combine(target, executableName);
        new AutostartService().SetEnabled(true, exePath);
        new DefaultBrowserRegistrar().RegisterCurrentUser(exePath);
        new DefaultBrowserRegistrar().OpenDefaultAppsSettings();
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
}
