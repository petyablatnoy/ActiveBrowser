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
    private readonly string _executablePath;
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
    private readonly SemaphoreSlim _routeGate = new(1, 1);
    private readonly NotifyIcon _notifyIcon;
    private readonly BrowserHistory _history;

    private RouterConfig _config;
    private UiText _uiText;
    private IReadOnlyList<BrowserDefinition> _availableBrowsers;
    private ForegroundWindowTracker _tracker;
    private ToolStripMenuItem? _statusMenuItem;
    private ToolStripMenuItem? _autostartMenuItem;
    private ToolStripMenuItem? _trayVisibilityMenuItem;
    private StatusForm? _statusForm;
    private DiagnosticsForm? _diagnosticsForm;
    private RestoreTrayForm? _restoreForm;

    public TrayApplicationContext(SingleInstanceMessage startupMessage)
    {
        _executablePath = Environment.ProcessPath ?? Application.ExecutablePath;
        _uiContext = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();
        _configRepository = new ConfigRepository(AppPaths.ConfigPath);
        _windowActivator = new WindowActivator(_windows, new BrowserWindowDetector(_windows, _processes));
        _config = _configRepository.LoadOrCreate();
        _uiText = new UiText(_config.Language);
        _availableBrowsers = _browserDiscovery.Discover(_config);

        var snapshot = _stateRepository.LoadSnapshot();
        _history = new BrowserHistory(snapshot?.LastBrowser, snapshot?.LastDirectBrowser);
        _tracker = CreateTracker();

        _notifyIcon = new NotifyIcon
        {
            Icon = Icon.ExtractAssociatedIcon(_executablePath) ?? SystemIcons.Application,
            Text = "ActiveBrowser",
            Visible = _config.ShowTrayIcon,
            ContextMenuStrip = BuildMenu()
        };

        _pipeServer.MessageReceived += (_, message) => _uiContext.Post(_ => HandleMessage(message), null);
        _pipeServer.Start();
        _tracker.Start();

        if (startupMessage.Command is SingleInstanceMessage.RouteCommand or SingleInstanceMessage.DiagnosticsCommand)
        {
            _uiContext.Post(_ => HandleMessage(startupMessage), null);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _statusForm?.Dispose();
            _diagnosticsForm?.Dispose();
            _restoreForm?.Dispose();
            _pipeServer.Dispose();
            _tracker.Dispose();
            _notifyIcon.Dispose();
            _routeGate.Dispose();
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
                var changed = _history.Record(state);
                UpdateDynamicMenuItems();
                if (changed)
                {
                    try
                    {
                        _stateRepository.Save(state, _history.LastDirectBrowser);
                    }
                    catch (Exception exception)
                    {
                        _logger.Error("failed to save foreground browser state", exception);
                    }
                }
            }, null);
        };
        return tracker;
    }

    private ContextMenuStrip BuildMenu()
    {
        var menu = new ContextMenuStrip();
        _statusMenuItem = new ToolStripMenuItem { Enabled = false };
        _autostartMenuItem = CreateAutostartItem();
        _trayVisibilityMenuItem = CreateTrayVisibilityItem();

        menu.Items.Add(_statusMenuItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(CreateFallbackMenu());
        menu.Items.Add(_autostartMenuItem);
        menu.Items.Add(_uiText["RegisterDefault"], null, (_, _) => RegisterDefaultBrowser());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(_uiText["ShowStatus"], null, (_, _) => ShowStatus());
        menu.Items.Add(_uiText["ShowDiagnostics"], null, (_, _) => ShowDiagnostics());
        menu.Items.Add(_trayVisibilityMenuItem);
        menu.Items.Add(CreateLanguageMenu());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(_uiText["Exit"], null, (_, _) => ExitApplication());

        menu.Opening += (_, _) => UpdateDynamicMenuItems();
        UpdateDynamicMenuItems();
        return menu;
    }

    private void UpdateDynamicMenuItems()
    {
        if (_statusMenuItem is not null)
        {
            var latest = _history.Latest;
            _statusMenuItem.Text = latest is null
                ? _uiText["LastBrowserNone"]
                : $"{_uiText["LastBrowser"]}: {latest.DisplayName}";
        }

        if (_autostartMenuItem is not null)
        {
            _autostartMenuItem.Checked = _autostartService.IsEnabled(_executablePath);
        }

        if (_trayVisibilityMenuItem is not null)
        {
            _trayVisibilityMenuItem.Checked = _config.ShowTrayIcon;
        }
    }

    private ToolStripMenuItem CreateFallbackMenu()
    {
        var item = new ToolStripMenuItem(_uiText["FallbackBrowser"]);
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
                RebuildMenu();
            };
            item.DropDownItems.Add(browserItem);
        }

        return item;
    }

    private ToolStripMenuItem CreateAutostartItem()
    {
        var item = new ToolStripMenuItem(_uiText["StartWithWindows"])
        {
            Checked = _autostartService.IsEnabled(_executablePath)
        };

        item.Click += (_, _) =>
        {
            var next = !_autostartService.IsEnabled(_executablePath);
            _config.StartWithWindows = next;
            _configRepository.Save(_config);
            _autostartService.SetEnabled(next, _executablePath);
            UpdateDynamicMenuItems();
        };

        return item;
    }

    private ToolStripMenuItem CreateTrayVisibilityItem()
    {
        var item = new ToolStripMenuItem(_uiText["ShowTrayIcon"])
        {
            Checked = _config.ShowTrayIcon
        };

        item.Click += (_, _) =>
        {
            _config.ShowTrayIcon = !_config.ShowTrayIcon;
            _configRepository.Save(_config);
            _notifyIcon.Visible = _config.ShowTrayIcon;
            UpdateDynamicMenuItems();
        };

        return item;
    }

    private ToolStripMenuItem CreateLanguageMenu()
    {
        var item = new ToolStripMenuItem(_uiText["Language"]);
        foreach (var language in new[] { AppLanguage.English, AppLanguage.Russian })
        {
            var languageItem = new ToolStripMenuItem(language == AppLanguage.English ? _uiText["English"] : _uiText["Russian"])
            {
                Checked = _config.Language == language
            };
            languageItem.Click += (_, _) =>
            {
                _config.Language = language;
                _uiText = new UiText(language);
                _configRepository.Save(_config);
                RebuildMenu();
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
                _ = RouteUrlSafeAsync(message.Url!);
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

    private async Task RouteUrlSafeAsync(string url)
    {
        await _routeGate.WaitAsync();
        try
        {
            await RouteUrlAsync(url);
        }
        catch (Exception exception)
        {
            var loggedUrl = UrlSanitizer.FormatForLog(url, _config.LogFullUrls);
            _logger.Error($"failed to route url=\"{loggedUrl}\"", exception);
            ShowErrorBalloon(exception.Message);
        }
        finally
        {
            _routeGate.Release();
        }
    }

    private async Task RouteUrlAsync(string url)
    {
        RefreshAvailableBrowsers();
        var loggedUrl = UrlSanitizer.FormatForLog(url, _config.LogFullUrls);
        var candidates = _routeDecisionService.DecideCandidates(
            _config,
            _history.Entries,
            _history.LastDirectBrowser,
            _availableBrowsers,
            entry => _windows.IsWindowAliveForProcess(entry.WindowHandle, entry.ProcessId));

        string? lastFailure = null;
        foreach (var candidate in candidates)
        {
            var result = await _urlLauncher.LaunchAsync(candidate, url);
            if (result.Succeeded)
            {
                _logger.Info($"route url=\"{loggedUrl}\" browser={candidate.DisplayName} method={result.Method} fallback={candidate.UsedFallback} reason={candidate.Reason}");
                await _windowActivator.ActivateAfterLaunchAsync(
                    candidate.TargetWindowHandle,
                    candidate.BrowserId,
                    result.Method,
                    _availableBrowsers);
                return;
            }

            lastFailure = result.FailureReason;
            _logger.Info($"route skip url=\"{loggedUrl}\" browser={candidate.DisplayName} method={result.Method} reason={candidate.Reason} failure={result.FailureReason}");
        }

        throw new InvalidOperationException(lastFailure ?? "No available browser could open the link.");
    }

    private void ShowErrorBalloon(string message)
    {
        if (_config.Notifications == NotificationMode.Never)
        {
            return;
        }

        _notifyIcon.Visible = true;
        _notifyIcon.ShowBalloonTip(5000, "ActiveBrowser", message, ToolTipIcon.Error);
    }

    private void RegisterDefaultBrowser()
    {
        try
        {
            _defaultBrowserRegistrar.RegisterCurrentUser(_executablePath);
            _defaultBrowserRegistrar.OpenDefaultAppsSettings();
        }
        catch (Exception exception)
        {
            _logger.Error("failed to register default browser", exception);
            ShowErrorBalloon(exception.Message);
        }
    }

    private void ShowStatus()
    {
        if (FocusExistingForm(_statusForm))
        {
            return;
        }

        RefreshAvailableBrowsers();
        _statusForm = new StatusForm(
            _history.Latest,
            _config,
            _autostartService.IsEnabled(_executablePath),
            _availableBrowsers,
            _defaultApps.Read(),
            _uiText);
        _statusForm.FormClosed += (_, _) => _statusForm = null;
        _statusForm.Show();
        _statusForm.Activate();
    }

    private void ShowRestoreWindow()
    {
        if (_restoreForm is not null && !_restoreForm.IsDisposed)
        {
            _restoreForm.RefreshState(_config, _uiText);
            FocusExistingForm(_restoreForm);
            return;
        }

        _restoreForm = new RestoreTrayForm(_config, _uiText, () =>
        {
            _config.ShowTrayIcon = true;
            _configRepository.Save(_config);
            _notifyIcon.Visible = true;
            UpdateDynamicMenuItems();
        });
        _restoreForm.FormClosed += (_, _) => _restoreForm = null;
        _restoreForm.Show();
        _restoreForm.Activate();
    }

    private void ShowDiagnostics()
    {
        if (FocusExistingForm(_diagnosticsForm))
        {
            return;
        }

        RefreshAvailableBrowsers();
        var detectedWindows = new BrowserWindowDetector(_windows, _processes).Detect(_availableBrowsers);
        _diagnosticsForm = new DiagnosticsForm(
            _history,
            _availableBrowsers,
            _defaultApps.Read(),
            detectedWindows,
            _config,
            _autostartService.IsEnabled(_executablePath),
            _uiText,
            isSingleInstance: true);
        _diagnosticsForm.FormClosed += (_, _) => _diagnosticsForm = null;
        _diagnosticsForm.Show();
        _diagnosticsForm.Activate();
    }

    private static bool FocusExistingForm(Form? form)
    {
        if (form is null || form.IsDisposed)
        {
            return false;
        }

        if (form.WindowState == FormWindowState.Minimized)
        {
            form.WindowState = FormWindowState.Normal;
        }

        form.BringToFront();
        form.Activate();
        return true;
    }

    private void RefreshAvailableBrowsers()
    {
        _availableBrowsers = _browserDiscovery.Discover(_config);
        _tracker.UpdateBrowsers(_availableBrowsers);
    }

    private void RebuildMenu()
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
