using System.Diagnostics;
using BrowserRouter.Core.Routing;

namespace BrowserRouter.App.Services;

public sealed class UrlLauncher
{
    private readonly ChromiumDevToolsUrlOpener _devToolsUrlOpener = new();

    public async Task LaunchAsync(RouteDecision decision, string url)
    {
        if (!string.IsNullOrWhiteSpace(decision.UserDataDirectory)
            && await _devToolsUrlOpener.TryOpenAsync(decision.UserDataDirectory, url))
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(decision.ExecutablePath) || !File.Exists(decision.ExecutablePath))
        {
            throw new InvalidOperationException($"Executable for {decision.DisplayName} was not found.");
        }

        var startInfo = new ProcessStartInfo
        {
            FileName = decision.ExecutablePath,
            UseShellExecute = false
        };
        foreach (var argument in decision.ExtraArguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        startInfo.ArgumentList.Add(url);
        Process.Start(startInfo);
    }
}
