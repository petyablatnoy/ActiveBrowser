using BrowserRouter.App.Localization;
using BrowserRouter.App.Runtime;
using BrowserRouter.App.Services;
using BrowserRouter.Core.Browsers;
using BrowserRouter.Core.Config;
using BrowserRouter.Core.Routing;
using BrowserRouter.Core.Runtime;

namespace BrowserRouter.App.Tray;

public sealed class TrayApplicationContext : ApplicationContext
{
    private readonly SynchronizationContext _uiContext;
    private readonly ConfigRepository _configRepository;
    private readonly FileLogger _logger = new();
    private readonly BrowserDiscovery _browserDiscovery = new();
    private readonly Win32WindowService _windows = new();
    private readonly ProcessInspectionService _processes = new();
    private readonly RouteDecisionService _routeDecisionService = new();
    private readonly UrlLauncher _urlLauncher = new();
    private readonly WindowActivator _windowActivator;
    private readonly AutostartService _autostartService = new();
    private readonly DefaultBrowserRegistrar _defaultBrowserRegistrar = new();
    private readonly DefaultAppsStatusService _defaultApps = new();
    private readonly ForegroundStateRepository _stateRepository = new(AppPaths.StatePath);
    private readonly SingleInstancePipeServer _pipeServer = new();
    private readonly NotifyIcon _notifyIcon;
    private RouterConfig _config;
    private IReadOnlyList<BrowserDefinition> _availableBrowsers;
    private ForegroundWindowTracker _tracker;
    private ForegroundBrowserState? _lastBrowser;
    private UiText T => new(_config.Language);

    public TrayApplicationContext(SingleInstanceMessage startupMessage)
    {
        _uiContext = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();
        _configRepository = new ConfigRepository(AppPaths.ConfigPath);
        _windowActivator = new WindowActivator(_windows, new BrowserWindowDetector(_windows, _processes));
        _config = _configRepository.LoadOrCreate();
        _availableBrowsers = _browserDiscovery.Discover(_config);
        _tracker = CreateTracker();

        _notifyIcon = new NotifyIcon
        {
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? SystemIcons.Application,
            Text = "ActiveBrowser",
            Visible = _config.ShowTrayIcon,
            ContextMenuStrip = BuildMenu()
        };

        _pipeServer.MessageReceived += (_, message) => _uiContext.Post(_ => HandleMessage(message), null);
        _pipeServer.Start();
        _tracker.Start();

        if (startupMessage.Command == SingleInstanceMessage.RouteCommand)
        {
            HandleMessage(startupMessage);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _pipeServer.Dispose();
            _tracker.Dispose();
            _notifyIcon.Dispose();
        }

        base.Dispose(disposing);
    }

    private ForegroundWindowTracker CreateTracker()
    {
        var tracker = new ForegroundWindowTracker(_availableBrowsers, _logger, _windows, _processes);
        tracker.BrowserActivated += (_, state) =>
        {
            _uiContext.Post(_ =>
            {
                _lastBrowser = state;
                _stateRepository.Save(state);
                RefreshMenu();
            }, null);
        };
        return tracker;
    }

    private ContextMenuStrip BuildMenu()
    {
        var menu = new ContextMenuStrip();
        menu.Items.Add(CreateStatusItem());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(CreateFallbackMenu());
        menu.Items.Add(CreateAutostartItem());
        menu.Items.Add(T["RegisterDefault"], null, (_, _) => RegisterDefaultBrowser());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(T["ShowStatus"], null, (_, _) => ShowStatus());
        menu.Items.Add(T["ShowDiagnostics"], null, (_, _) => ShowDiagnostics());
        menu.Items.Add(CreateTrayVisibilityItem());
        menu.Items.Add(CreateLanguageMenu());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(T["Exit"], null, (_, _) => ExitApplication());
        return menu;
    }

    private ToolStripMenuItem CreateStatusItem()
    {
        var text = _lastBrowser is null
            ? T["LastBrowserNone"]
            : $"{T["LastBrowser"]}: {_lastBrowser.DisplayName}";
        return new ToolStripMenuItem(text) { Enabled = false };
    }

    private ToolStripMenuItem CreateFallbackMenu()
    {
        var item = new ToolStripMenuItem(T["FallbackBrowser"]);
        foreach (var browser in _availableBrowsers.Where(browser => browser.SupportsDirectLaunch))
        {
            var browserItem = new ToolStripMenuItem(browser.DisplayName)
            {
                Checked = browser.Id == _config.FallbackBrowser
            };
            browserItem.Click += (_, _) =>
            {
                _config.FallbackBrowser = browser.Id;
                _configRepository.Save(_config);
                RefreshAvailableBrowsers();
                RefreshMenu();
            };
            item.DropDownItems.Add(browserItem);
        }

        return item;
    }

    private ToolStripMenuItem CreateAutostartItem()
    {
        var item = new ToolStripMenuItem(T["StartWithWindows"])
        {
            Checked = _config.StartWithWindows
        };

        item.Click += (_, _) =>
        {
            _config.StartWithWindows = !_config.StartWithWindows;
            _configRepository.Save(_config);
            _autostartService.SetEnabled(_config.StartWithWindows, Application.ExecutablePath);
            RefreshMenu();
        };

        return item;
    }

    private ToolStripMenuItem CreateTrayVisibilityItem()
    {
        var item = new ToolStripMenuItem(T["ShowTrayIcon"])
        {
            Checked = _config.ShowTrayIcon
        };

        item.Click += (_, _) =>
        {
            _config.ShowTrayIcon = !_config.ShowTrayIcon;
            _configRepository.Save(_config);
            _notifyIcon.Visible = _config.ShowTrayIcon;
            RefreshMenu();
        };

        return item;
    }

    private ToolStripMenuItem CreateLanguageMenu()
    {
        var item = new ToolStripMenuItem(T["Language"]);
        foreach (var language in new[] { AppLanguage.English, AppLanguage.Russian })
        {
            var languageItem = new ToolStripMenuItem(language == AppLanguage.English ? T["English"] : T["Russian"])
            {
                Checked = _config.Language == language
            };
            languageItem.Click += (_, _) =>
            {
                _config.Language = language;
                _configRepository.Save(_config);
                RefreshMenu();
            };
            item.DropDownItems.Add(languageItem);
        }

        return item;
    }

    private void HandleMessage(SingleInstanceMessage message)
    {
        switch (message.Command)
        {
            case SingleInstanceMessage.RouteCommand when UrlArgumentParser.IsRoutableUrl(message.Url):
                RouteUrl(message.Url!);
                break;
            case SingleInstanceMessage.DiagnosticsCommand:
                ShowDiagnostics();
                break;
            case SingleInstanceMessage.QuitCommand:
                ExitApplication();
                break;
            default:
                ShowRestoreWindow();
                break;
        }
    }

    private async void RouteUrl(string url)
    {
        RefreshAvailableBrowsers();
        var decision = _routeDecisionService.Decide(_config, _lastBrowser, _availableBrowsers);
        _logger.Info($"route url=\"{url}\" browser={decision.DisplayName} fallback={decision.UsedFallback} reason={decision.Reason} args=\"{string.Join(" ", decision.ExtraArguments)}\"");

        try
        {
            await _urlLauncher.LaunchAsync(decision, url);
            await _windowActivator.ActivateAfterLaunchAsync(decision.TargetWindowHandle, decision.BrowserId, _availableBrowsers);
        }
        catch (Exception exception)
        {
            _logger.Error($"failed to route url=\"{url}\"", exception);
            if (_config.Notifications != NotificationMode.Never)
            {
                _notifyIcon.Visible = true;
                _notifyIcon.ShowBalloonTip(5000, "ActiveBrowser", exception.Message, ToolTipIcon.Error);
            }
        }
    }

    private void RegisterDefaultBrowser()
    {
        try
        {
            _defaultBrowserRegistrar.RegisterCurrentUser(Application.ExecutablePath);
            _defaultBrowserRegistrar.OpenDefaultAppsSettings();
        }
        catch (Exception exception)
        {
            _logger.Error("failed to register default browser", exception);
            _notifyIcon.ShowBalloonTip(5000, "ActiveBrowser", exception.Message, ToolTipIcon.Error);
        }
    }

    private void ShowStatus()
    {
        using var form = new StatusForm(_lastBrowser, _config, _availableBrowsers, _defaultApps.Read(), T);
        form.ShowDialog();
    }

    private void ShowRestoreWindow()
    {
        using var form = new RestoreTrayForm(_config, T);
        if (form.ShowDialog() == DialogResult.Yes)
        {
            _config.ShowTrayIcon = true;
            _configRepository.Save(_config);
            _notifyIcon.Visible = true;
            RefreshMenu();
        }
    }

    private void ShowDiagnostics()
    {
        var detectedWindows = new BrowserWindowDetector(_windows, _processes).Detect(_availableBrowsers);
        using var form = new DiagnosticsForm(
            _lastBrowser,
            _availableBrowsers,
            _defaultApps.Read(),
            detectedWindows,
            _config,
            T,
            isSingleInstance: true);
        form.ShowDialog();
    }

    private void RefreshAvailableBrowsers()
    {
        _availableBrowsers = _browserDiscovery.Discover(_config);
    }

    private void RefreshMenu()
    {
        var oldMenu = _notifyIcon.ContextMenuStrip;
        _notifyIcon.ContextMenuStrip = BuildMenu();
        oldMenu?.Dispose();
    }

    private void ExitApplication()
    {
        _notifyIcon.Visible = false;
        ExitThread();
    }
}
