using System.Net;
using System.Text.Json;

namespace BrowserRouter.App.Services;

public sealed class ChromiumDevToolsUrlOpener
{
    private static readonly HttpClient HttpClient = new()
    {
        Timeout = TimeSpan.FromSeconds(3)
    };

    public async Task<bool> TryOpenAsync(string userDataDirectory, string url)
    {
        var port = ReadDevToolsPort(userDataDirectory);
        if (port is null)
        {
            return false;
        }

        var escapedUrl = WebUtility.UrlEncode(url);
        var endpoint = $"http://127.0.0.1:{port}/json/new?{escapedUrl}";

        try
        {
            using var put = await HttpClient.PutAsync(endpoint, content: null);
            if (put.IsSuccessStatusCode)
            {
                return true;
            }

            using var get = await HttpClient.GetAsync(endpoint);
            return get.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }

    public static int? ReadDevToolsPort(string? userDataDirectory)
    {
        if (string.IsNullOrWhiteSpace(userDataDirectory))
        {
            return null;
        }

        var path = Path.Combine(userDataDirectory, "DevToolsActivePort");
        if (!File.Exists(path))
        {
            return null;
        }

        var firstLine = File.ReadLines(path).FirstOrDefault();
        return int.TryParse(firstLine, out var port) ? port : null;
    }

    public static string? ReadDevToolsBrowserPath(string? userDataDirectory)
    {
        if (string.IsNullOrWhiteSpace(userDataDirectory))
        {
            return null;
        }

        var path = Path.Combine(userDataDirectory, "DevToolsActivePort");
        if (!File.Exists(path))
        {
            return null;
        }

        return File.ReadLines(path).Skip(1).FirstOrDefault();
    }
}
