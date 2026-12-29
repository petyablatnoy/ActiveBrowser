using System.Runtime.InteropServices;

namespace BrowserRouter.App.Runtime;

public static class ConsoleReporter
{
    private const int AttachParentProcess = -1;
    private static bool _initialized;

    public static void WriteLine(string value)
    {
        EnsureConsole();
        Console.WriteLine(value);
    }

    private static void EnsureConsole()
    {
        if (_initialized)
        {
            return;
        }

        _initialized = true;
        if (!AttachConsole(AttachParentProcess))
        {
            AllocConsole();
        }

        var stdout = Console.OpenStandardOutput();
        var writer = new StreamWriter(stdout) { AutoFlush = true };
        Console.SetOut(writer);
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool AttachConsole(int dwProcessId);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool AllocConsole();
}
