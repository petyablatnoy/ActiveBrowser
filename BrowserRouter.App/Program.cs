namespace BrowserRouter.App;

using BrowserRouter.App.Runtime;
using BrowserRouter.App.Services;
using BrowserRouter.App.Tray;
using BrowserRouter.Core.Routing;
using BrowserRouter.Core.Runtime;

static class Program
{
    [STAThread]
    static async Task Main(string[] args)
    {
        if (args.Any(arg => string.Equals(arg, "--install-user", StringComparison.OrdinalIgnoreCase)))
        {
            UserInstaller.InstallCurrentBuild();
            return;
        }

        var url = UrlArgumentParser.FindUrl(args);
        var command = ResolveCommand(args, url);

        using var instance = new SingleInstanceManager();
        if (!instance.TryAcquire())
        {
            await instance.SendAsync(command);
            return;
        }

        ApplicationConfiguration.Initialize();
        Application.Run(new TrayApplicationContext(command));
    }

    private static SingleInstanceMessage ResolveCommand(string[] args, string? url)
    {
        if (url is not null)
        {
            return new SingleInstanceMessage(SingleInstanceMessage.RouteCommand, url);
        }

        if (args.Any(arg => string.Equals(arg, "--diagnostics", StringComparison.OrdinalIgnoreCase)))
        {
            return new SingleInstanceMessage(SingleInstanceMessage.DiagnosticsCommand);
        }

        return new SingleInstanceMessage(SingleInstanceMessage.ShowCommand);
    }
}
