namespace BrowserRouter.Core.Runtime;

public sealed record SingleInstanceMessage(string Command, string? Url = null)
{
    public const string RouteCommand = "route";
    public const string ShowCommand = "show";
    public const string DiagnosticsCommand = "diagnostics";
    public const string QuitCommand = "quit";
}
