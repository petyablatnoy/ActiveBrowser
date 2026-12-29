using System.Text.Json;

namespace BrowserRouter.App.Services;

public sealed record DevToolsOpenResult(bool Succeeded, string? FailureReason = null);

public sealed class ChromiumDevToolsUrlOpener
{
    private static readonly HttpClient HttpClient = new()
    {
        Timeout = TimeSpan.FromSeconds(3)
    };

    public async Task<DevToolsOpenResult> TryOpenAsync(string userDataDirectory, string url)
    {
        var port = ReadDevToolsPort(userDataDirectory);
        if (port is null)
        {
            return new DevToolsOpenResult(false, "devtools-port-missing");
        }

        var expectedBrowserPath = ReadDevToolsBrowserPath(userDataDirectory);
        if (!await VerifyTargetAsync(port.Value, expectedBrowserPath))
        {
            return new DevToolsOpenResult(false, "devtools-target-mismatch-or-unreachable");
        }

        var escapedUrl = Uri.EscapeDataString(url);
        var endpoint = $"http://127.0.0.1:{port}/json/new?{escapedUrl}";

        try
        {
            using var put = await HttpClient.PutAsync(endpoint, content: null);
            if (put.IsSuccessStatusCode)
            {
                return new DevToolsOpenResult(true);
            }

            using var get = await HttpClient.GetAsync(endpoint);
            return get.IsSuccessStatusCode
                ? new DevToolsOpenResult(true)
                : new DevToolsOpenResult(false, $"devtools-http-{(int)get.StatusCode}");
        }
        catch (Exception exception)
        {
            return new DevToolsOpenResult(false, $"devtools-error:{exception.GetType().Name}");
        }
    }

    public static int? ReadDevToolsPort(string? userDataDirectory)
    {
        var lines = ReadDevToolsPortLines(userDataDirectory);
        return lines.Length > 0 && int.TryParse(lines[0], out var port) ? port : null;
    }

    public static string? ReadDevToolsBrowserPath(string? userDataDirectory)
    {
        var lines = ReadDevToolsPortLines(userDataDirectory);
        return lines.Length > 1 && !string.IsNullOrWhiteSpace(lines[1]) ? lines[1].Trim() : null;
    }

    private static string[] ReadDevToolsPortLines(string? userDataDirectory)
    {
        if (string.IsNullOrWhiteSpace(userDataDirectory))
        {
            return [];
        }

        var path = Path.Combine(userDataDirectory, "DevToolsActivePort");
        if (!File.Exists(path))
        {
            return [];
        }

        try
        {
            return File.ReadAllLines(path);
        }
        catch
        {
            return [];
        }
    }

    private static async Task<bool> VerifyTargetAsync(int port, string? expectedBrowserPath)
    {
        try
        {
            using var response = await HttpClient.GetAsync($"http://127.0.0.1:{port}/json/version");
            if (!response.IsSuccessStatusCode)
            {
                return false;
            }

            var json = await response.Content.ReadAsStringAsync();
            using var document = JsonDocument.Parse(json);
            if (!document.RootElement.TryGetProperty("webSocketDebuggerUrl", out var wsProperty))
            {
                return false;
            }

            var wsUrl = wsProperty.GetString();
            if (string.IsNullOrWhiteSpace(wsUrl))
            {
                return false;
            }

            if (string.IsNullOrWhiteSpace(expectedBrowserPath))
            {
                return true;
            }

            return wsUrl.EndsWith(expectedBrowserPath, StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }
}
