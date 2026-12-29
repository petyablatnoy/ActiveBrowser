namespace BrowserRouter.Core.Routing;

public static class UrlSanitizer
{
    public static string FormatForLog(string? url, bool logFullUrls)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return "";
        }

        if (logFullUrls)
        {
            return url;
        }

        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            return "[invalid-url]";
        }

        var authority = uri.IsDefaultPort ? uri.Host : $"{uri.Host}:{uri.Port}";
        var hasDetails = !string.IsNullOrEmpty(uri.Query)
            || !string.IsNullOrEmpty(uri.Fragment)
            || (uri.AbsolutePath.Length > 1);

        return hasDetails
            ? $"{uri.Scheme}://{authority}/..."
            : $"{uri.Scheme}://{authority}";
    }
}
