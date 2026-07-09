namespace BrowserRouter.App;

using BrowserRouter.App.Runtime;
using BrowserRouter.App.Services;
using BrowserRouter.App.Tray;
using BrowserRouter.Core.Config;
using BrowserRouter.Core.Routing;
using BrowserRouter.Core.Runtime;
using System.Reflection;

static class Program
{
    [STAThread]
    static async Task Main(string[] args)
    {
        if (args.Any(arg => string.Equals(arg, "--quit", StringComparison.OrdinalIgnoreCase)))
        {
            await SingleInstanceManager.SendAsync(
                SingleInstanceManager.PipeName,
                new SingleInstanceMessage(SingleInstanceMessage.QuitCommand),
                1000);
            return;
        }

        if (args.Any(arg => string.Equals(arg, "--version", StringComparison.OrdinalIgnoreCase)))
        {
            ConsoleReporter.WriteLine($"ActiveBrowser {Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "0.1.0"}");
            return;
        }

        if (args.Any(arg => string.Equals(arg, "--register-default-browser", StringComparison.OrdinalIgnoreCase)))
        {
            new DefaultBrowserRegistrar().RegisterCurrentUser(Environment.ProcessPath ?? Application.ExecutablePath);
            return;
        }

        if (args.Any(arg => string.Equals(arg, "--open-default-apps", StringComparison.OrdinalIgnoreCase)))
        {
            new DefaultBrowserRegistrar().OpenDefaultAppsSettings();
            return;
        }

        if (args.Any(arg => string.Equals(arg, "--install-user", StringComparison.OrdinalIgnoreCase)))
        {
            UserInstaller.InstallCurrentBuild();
            return;
        }

        var url = UrlArgumentParser.FindUrl(args);
        if (args.Any(arg => string.Equals(arg, "--dry-run", StringComparison.OrdinalIgnoreCase)))
        {
            DryRun(url);
            return;
        }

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

    private static void DryRun(string? url)
    {
        if (!UrlArgumentParser.IsRoutableUrl(url))
        {
            ConsoleReporter.WriteLine("Provide an http/https URL for --dry-run.");
            return;
        }

        var config = new ConfigRepository(AppPaths.ConfigPath).LoadOrCreate();
        var browsers = new BrowserDiscovery().Discover(config);
        var processes = new ProcessInspectionService();
        var windows = new Win32WindowService();
        var detected = new BrowserWindowDetector(windows, processes).Detect(browsers);
        var last = new ForegroundStateRepository(AppPaths.StatePath).Load();
        var decision = new RouteDecisionService().Decide(config, last, browsers);

        ConsoleReporter.WriteLine($"Would route to: {decision.DisplayName}");
        ConsoleReporter.WriteLine($"Executable: {decision.ExecutablePath ?? "not found"}");
        ConsoleReporter.WriteLine($"Reason: {decision.Reason}");
        ConsoleReporter.WriteLine($"Arguments: {string.Join(" ", decision.ExtraArguments.Append(url!))}");
        ConsoleReporter.WriteLine("");
        ConsoleReporter.WriteLine("Currently detected browser windows:");
        foreach (var window in detected)
        {
            ConsoleReporter.WriteLine($"{window.DisplayName} pid={window.ProcessId} parentPid={window.ParentProcessId} hwnd=0x{window.WindowHandle:X} class={window.WindowClass} title=\"{window.WindowTitle}\" userDataDir=\"{window.UserDataDirectory}\" adspowerProfileId=\"{window.AdsPowerProfileId}\"");
        }
    }
}
