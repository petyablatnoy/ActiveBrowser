using System.Runtime.InteropServices;
using System.Text;

namespace BrowserRouter.App.Services;

public sealed class Win32WindowService
{
    private const int SwShow = 5;
    private const int SwRestore = 9;
    private const uint GaRoot = 2;
    private const uint GwOwner = 4;
    private const int GwlExStyle = -20;
    private const long WsExToolWindow = 0x00000080L;
    private static readonly nint HwndTop = 0;
    private const uint SwpNoSize = 0x0001;
    private const uint SwpNoMove = 0x0002;

    public IReadOnlyList<nint> EnumerateTopLevelWindows()
    {
        var windows = new List<nint>();
        EnumWindows((hwnd, _) =>
        {
            if (IsTrackableBrowserWindow(hwnd))
            {
                windows.Add(hwnd);
            }

            return true;
        }, 0);

        return windows;
    }

    public bool IsTrackableBrowserWindow(nint hwnd)
    {
        if (hwnd == 0 || !IsWindow(hwnd) || !IsWindowVisible(hwnd))
        {
            return false;
        }

        if (GetAncestor(hwnd, GaRoot) != hwnd)
        {
            return false;
        }

        if (GetWindow(hwnd, GwOwner) != 0)
        {
            return false;
        }

        if ((GetExtendedStyle(hwnd) & WsExToolWindow) != 0)
        {
            return false;
        }

        return !string.IsNullOrWhiteSpace(GetTitle(hwnd));
    }

    public bool IsWindowAliveForProcess(nint hwnd, int expectedProcessId)
    {
        if (hwnd == 0 || expectedProcessId <= 0 || !IsWindow(hwnd) || !IsWindowVisible(hwnd))
        {
            return false;
        }

        return GetProcessId(hwnd) == (uint)expectedProcessId;
    }

    public nint GetForegroundWindowHandle()
    {
        return GetForegroundWindow();
    }

    public bool IsMinimized(nint hwnd)
    {
        return hwnd != 0 && IsWindow(hwnd) && IsIconic(hwnd);
    }

    public uint GetProcessId(nint hwnd)
    {
        _ = GetWindowThreadProcessId(hwnd, out var processId);
        return processId;
    }

    public string GetTitle(nint hwnd)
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

    public string GetClassName(nint hwnd)
    {
        var builder = new StringBuilder(256);
        _ = GetClassName(hwnd, builder, builder.Capacity);
        return builder.ToString();
    }

    public bool RestoreAndActivate(nint hwnd)
    {
        if (hwnd == 0 || !IsWindow(hwnd))
        {
            return false;
        }

        if (IsIconic(hwnd))
        {
            ShowWindow(hwnd, SwRestore);
        }
        else if (!IsWindowVisible(hwnd))
        {
            ShowWindow(hwnd, SwShow);
        }

        BringWindowToTop(hwnd);
        SetWindowPos(hwnd, HwndTop, 0, 0, 0, 0, SwpNoMove | SwpNoSize);

        var foreground = GetForegroundWindow();
        if (foreground == hwnd)
        {
            return true;
        }

        var targetThread = GetWindowThreadProcessId(hwnd, out _);
        var foregroundThread = foreground == 0 ? 0 : GetWindowThreadProcessId(foreground, out _);
        var currentThread = GetCurrentThreadId();

        var attachedForeground = false;
        var attachedTarget = false;

        if (foregroundThread != 0 && foregroundThread != currentThread)
        {
            attachedForeground = AttachThreadInput(currentThread, foregroundThread, true);
        }

        if (targetThread != 0 && targetThread != currentThread && targetThread != foregroundThread)
        {
            attachedTarget = AttachThreadInput(currentThread, targetThread, true);
        }

        try
        {
            SetForegroundWindow(hwnd);
            SetActiveWindow(hwnd);
            SetFocus(hwnd);
        }
        finally
        {
            if (attachedTarget)
            {
                AttachThreadInput(currentThread, targetThread, false);
            }

            if (attachedForeground)
            {
                AttachThreadInput(currentThread, foregroundThread, false);
            }
        }

        return true;
    }

    private static long GetExtendedStyle(nint hwnd)
    {
        return nint.Size == 8
            ? GetWindowLongPtr(hwnd, GwlExStyle)
            : GetWindowLong(hwnd, GwlExStyle);
    }

    private delegate bool EnumWindowsProc(nint hwnd, nint lParam);

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, nint lParam);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(nint hWnd);

    [DllImport("user32.dll")]
    private static extern bool IsWindow(nint hWnd);

    [DllImport("user32.dll")]
    private static extern bool IsIconic(nint hWnd);

    [DllImport("user32.dll")]
    private static extern nint GetAncestor(nint hWnd, uint gaFlags);

    [DllImport("user32.dll")]
    private static extern nint GetWindow(nint hWnd, uint uCmd);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
    private static extern int GetWindowLong(nint hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    private static extern nint GetWindowLongPtr(nint hWnd, int nIndex);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(nint hWnd, int nCmdShow);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(nint hWnd);

    [DllImport("user32.dll")]
    private static extern bool BringWindowToTop(nint hWnd);

    [DllImport("user32.dll")]
    private static extern nint SetActiveWindow(nint hWnd);

    [DllImport("user32.dll")]
    private static extern nint SetFocus(nint hWnd);

    [DllImport("user32.dll")]
    private static extern nint GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern bool AttachThreadInput(uint idAttach, uint idAttachTo, bool fAttach);

    [DllImport("kernel32.dll")]
    private static extern uint GetCurrentThreadId();

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(nint hWnd, nint hWndInsertAfter, int x, int y, int cx, int cy, uint uFlags);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(nint hWnd, out uint lpdwProcessId);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(nint hWnd, StringBuilder lpString, int nMaxCount);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowTextLength(nint hWnd);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(nint hWnd, StringBuilder lpClassName, int nMaxCount);
}
