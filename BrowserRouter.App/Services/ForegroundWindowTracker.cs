using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading.Channels;
using BrowserRouter.Core.Browsers;
using BrowserRouter.Core.Routing;

namespace BrowserRouter.App.Services;

public sealed class ForegroundWindowTracker : IDisposable
{
    private const uint EventSystemForeground = 0x0003;
    private const uint WineventOutOfContext = 0x0000;

    private readonly FileLogger _logger;
    private readonly Win32WindowService _windows;
    private readonly ProcessInspectionService _processes;
    private readonly WinEventDelegate _callback;
    private readonly Channel<ForegroundEvent> _events = Channel.CreateBounded<ForegroundEvent>(
        new BoundedChannelOptions(1)
        {
            SingleReader = true,
            SingleWriter = false,
            FullMode = BoundedChannelFullMode.DropOldest
        });
    private readonly CancellationTokenSource _stop = new();

    private volatile IReadOnlyList<BrowserDefinition> _browsers;
    private nint _hook;
    private Task? _worker;
    private nint _lastLoggedHwnd;
    private int _lastLoggedPid;

    public ForegroundWindowTracker(
        IReadOnlyList<BrowserDefinition> browsers,
        FileLogger logger,
        Win32WindowService windows,
        ProcessInspectionService processes)
    {
        _browsers = browsers;
        _logger = logger;
        _windows = windows;
        _processes = processes;
        _callback = HandleForegroundChanged;
    }

    public event EventHandler<ForegroundBrowserState>? BrowserActivated;

    public void UpdateBrowsers(IReadOnlyList<BrowserDefinition> browsers)
    {
        _browsers = browsers;
    }

    public void Start()
    {
        _worker = Task.Run(ProcessEventsAsync);
        _hook = SetWinEventHook(
            EventSystemForeground,
            EventSystemForeground,
            0,
            _callback,
            0,
            0,
            WineventOutOfContext);
    }

    public void Dispose()
    {
        if (_hook != 0)
        {
            UnhookWinEvent(_hook);
            _hook = 0;
        }

        _events.Writer.TryComplete();
        _stop.Cancel();
        _stop.Dispose();
    }

    private void HandleForegroundChanged(
        nint hook,
        uint eventType,
        nint hwnd,
        int idObject,
        int idChild,
        uint eventThread,
        uint eventTime)
    {
        if (!_windows.IsTrackableBrowserWindow(hwnd))
        {
            return;
        }

        var processId = (int)_windows.GetProcessId(hwnd);
        if (processId <= 0)
        {
            return;
        }

        var title = _windows.GetTitle(hwnd);
        var windowClass = _windows.GetClassName(hwnd);
        _events.Writer.TryWrite(new ForegroundEvent(hwnd, processId, title, windowClass));
    }

    private async Task ProcessEventsAsync()
    {
        try
        {
            await foreach (var item in _events.Reader.ReadAllAsync(_stop.Token))
            {
                InspectAndPublish(item);
            }
        }
        catch (OperationCanceledException)
        {
            // Normal shutdown.
        }
    }

    private void InspectAndPublish(ForegroundEvent item)
    {
        try
        {
            using var process = Process.GetProcessById(item.ProcessId);
            var definition = BrowserCatalog.FindByProcessName(_browsers, process.ProcessName);
            if (definition is null)
            {
                return;
            }

            var details = _processes.Inspect(item.ProcessId);
            var commandLine = details.CommandLine;
            var state = new ForegroundBrowserState(
                definition.Id,
                definition.DisplayName,
                process.ProcessName,
                item.ProcessId,
                details.ParentProcessId,
                item.WindowHandle,
                item.Title,
                item.WindowClass,
                details.ExecutablePath ?? TryGetProcessPath(process),
                commandLine,
                details.WorkingDirectory,
                CommandLineFacts.GetUserDataDirectory(commandLine),
                definition.Id == BrowserId.AdsPower ? CommandLineFacts.GetAdsPowerProfileId(commandLine) : null,
                DateTimeOffset.Now);

            if (item.WindowHandle != _lastLoggedHwnd || item.ProcessId != _lastLoggedPid)
            {
                _lastLoggedHwnd = item.WindowHandle;
                _lastLoggedPid = item.ProcessId;
                _logger.Info($"foreground browser: {state.DisplayName}, pid={state.ProcessId}, parentPid={state.ParentProcessId}, hwnd=0x{state.WindowHandle:X}, class=\"{state.WindowClass}\", userDataDir=\"{state.UserDataDirectory}\", adspowerProfileId=\"{state.AdsPowerProfileId}\"");
            }

            BrowserActivated?.Invoke(this, state);
        }
        catch (ArgumentException)
        {
            // Process exited before inspection completed.
        }
        catch (Exception exception)
        {
            _logger.Error("failed to read foreground window", exception);
        }
    }

    private static string? TryGetProcessPath(Process process)
    {
        try
        {
            return process.MainModule?.FileName;
        }
        catch
        {
            return null;
        }
    }

    private readonly record struct ForegroundEvent(nint WindowHandle, int ProcessId, string Title, string WindowClass);

    private delegate void WinEventDelegate(
        nint hWinEventHook,
        uint eventType,
        nint hwnd,
        int idObject,
        int idChild,
        uint dwEventThread,
        uint dwmsEventTime);

    [DllImport("user32.dll")]
    private static extern nint SetWinEventHook(
        uint eventMin,
        uint eventMax,
        nint hmodWinEventProc,
        WinEventDelegate lpfnWinEventProc,
        uint idProcess,
        uint idThread,
        uint dwFlags);

    [DllImport("user32.dll")]
    private static extern bool UnhookWinEvent(nint hWinEventHook);
}
