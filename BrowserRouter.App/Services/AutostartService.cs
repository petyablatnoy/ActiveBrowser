using Microsoft.Win32;

namespace BrowserRouter.App.Services;

public sealed class AutostartService
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "ActiveBrowser";
    private const string LegacyValueName = "BrowserRouter";

    public bool IsEnabled(string? expectedExecutablePath = null)
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath);
        if (key?.GetValue(ValueName) is not string value || string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(expectedExecutablePath))
        {
            return true;
        }

        var registeredPath = value.Trim().Trim('"');
        return string.Equals(
            Path.GetFullPath(registeredPath),
            Path.GetFullPath(expectedExecutablePath),
            StringComparison.OrdinalIgnoreCase);
    }

    public void SetEnabled(bool enabled, string executablePath)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKeyPath);
        if (enabled)
        {
            key.SetValue(ValueName, $"\"{executablePath}\"");
            key.DeleteValue(LegacyValueName, throwOnMissingValue: false);
        }
        else
        {
            key.DeleteValue(ValueName, throwOnMissingValue: false);
            key.DeleteValue(LegacyValueName, throwOnMissingValue: false);
        }
    }
}
