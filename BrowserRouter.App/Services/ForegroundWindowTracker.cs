using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using BrowserRouter.Core.Browsers;
using BrowserRouter.Core.Routing;

namespace BrowserRouter.App.Services;

public sealed class ForegroundWindowTracker : IDisposable
{
    private const uint EventSystemForeground = 0x0003;
    private const uint WineventOutOfContext = 0x0000;

    private readonly IReadOnlyList<BrowserDefinition> _browsers;
    private readonly FileLogger _logger;
    private readonly WinEventDelegate _callback;
    private nint _hook;

    public ForegroundWindowTracker(IReadOnlyList<BrowserDefinition> browsers, FileLogger logger)
    {
        _browsers = browsers;
        _logger = logger;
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
            GetWindowThreadProcessId(hwnd, out var processId);
            using var process = Process.GetProcessById((int)processId);
            var definition = BrowserCatalog.FindByProcessName(_browsers, process.ProcessName);
            if (definition is null)
            {
                return;
            }

            var state = new ForegroundBrowserState(
                definition.Id,
                definition.DisplayName,
                process.ProcessName,
                process.Id,
                hwnd,
                ReadWindowTitle(hwnd),
                TryGetProcessPath(process),
                DateTimeOffset.Now);

            _logger.Info($"foreground browser: {state.DisplayName}, pid={state.ProcessId}, hwnd=0x{state.WindowHandle:X}, title=\"{state.WindowTitle}\"");
            BrowserActivated?.Invoke(this, state);
        }
        catch (Exception exception)
        {
            _logger.Error("failed to read foreground window", exception);
        }
    }

    private static string ReadWindowTitle(nint hwnd)
    {
        var length = GetWindowTextLength(hwnd);
        if (length <= 0)
        {
            return "";
        }

        var builder = new StringBuilder(length + 1);
        _ = GetWindowText(hwnd, builder, builder.Capacity);
        return builder.ToString();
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

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(nint hWnd, out uint lpdwProcessId);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(nint hWnd, StringBuilder lpString, int nMaxCount);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowTextLength(nint hWnd);
}
