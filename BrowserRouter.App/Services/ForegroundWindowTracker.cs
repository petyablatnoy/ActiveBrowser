using System.Diagnostics;
using System.Runtime.InteropServices;
using BrowserRouter.Core.Browsers;
using BrowserRouter.Core.Routing;

namespace BrowserRouter.App.Services;

public sealed class ForegroundWindowTracker : IDisposable
{
    private const uint EventSystemForeground = 0x0003;
    private const uint WineventOutOfContext = 0x0000;

    private readonly IReadOnlyList<BrowserDefinition> _browsers;
    private readonly FileLogger _logger;
    private readonly Win32WindowService _windows;
    private readonly ProcessInspectionService _processes;
    private readonly WinEventDelegate _callback;
    private nint _hook;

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

    public void Start()
    {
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
        if (hwnd == 0)
        {
            return;
        }

        try
        {
            var processId = _windows.GetProcessId(hwnd);
            using var process = Process.GetProcessById((int)processId);
            var definition = BrowserCatalog.FindByProcessName(_browsers, process.ProcessName);
            if (definition is null)
            {
                return;
            }

            var details = _processes.Inspect(process.Id);
            var commandLine = details.CommandLine;
            var state = new ForegroundBrowserState(
                definition.Id,
                definition.DisplayName,
                process.ProcessName,
                process.Id,
                details.ParentProcessId,
                hwnd,
                _windows.GetTitle(hwnd),
                _windows.GetClassName(hwnd),
                details.ExecutablePath ?? TryGetProcessPath(process),
                commandLine,
                details.WorkingDirectory,
                CommandLineFacts.GetUserDataDirectory(commandLine),
                definition.Id == BrowserId.AdsPower ? CommandLineFacts.GetAdsPowerProfileId(commandLine) : null,
                DateTimeOffset.Now);

            _logger.Info($"foreground browser: {state.DisplayName}, pid={state.ProcessId}, parentPid={state.ParentProcessId}, hwnd=0x{state.WindowHandle:X}, class=\"{state.WindowClass}\", title=\"{state.WindowTitle}\", userDataDir=\"{state.UserDataDirectory}\", adspowerProfileId=\"{state.AdsPowerProfileId}\", commandLine=\"{state.CommandLine}\"");
            BrowserActivated?.Invoke(this, state);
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
