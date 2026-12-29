using System.Diagnostics;
using BrowserRouter.Core.Routing;

namespace BrowserRouter.App.Services;

public enum LaunchMethod
{
    Process,
    DevTools
}

public sealed record LaunchResult(bool Succeeded, LaunchMethod Method, string? FailureReason = null);

public sealed class UrlLauncher
{
    private readonly ChromiumDevToolsUrlOpener _devToolsUrlOpener = new();

    public async Task<LaunchResult> LaunchAsync(RouteDecision decision, string url)
    {
        if (decision.RequiresDevTools)
        {
            if (string.IsNullOrWhiteSpace(decision.UserDataDirectory))
            {
                return new LaunchResult(false, LaunchMethod.DevTools, "missing-user-data-dir");
            }

            var devToolsResult = await _devToolsUrlOpener.TryOpenAsync(decision.UserDataDirectory, url);
            return new LaunchResult(devToolsResult.Succeeded, LaunchMethod.DevTools, devToolsResult.FailureReason);
        }

        if (string.IsNullOrWhiteSpace(decision.ExecutablePath) || !File.Exists(decision.ExecutablePath))
        {
            return new LaunchResult(false, LaunchMethod.Process, $"Executable for {decision.DisplayName} was not found.");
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
        return new LaunchResult(true, LaunchMethod.Process);
    }
}
