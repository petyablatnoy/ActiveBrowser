namespace BrowserRouter.Core.Routing;

public static class UrlArgumentParser
{
    public static string? FindUrl(IEnumerable<string> args)
    {
        return args.FirstOrDefault(IsRoutableUrl);
    }

    public static bool IsRoutableUrl(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        return Uri.TryCreate(value, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
    }
}
