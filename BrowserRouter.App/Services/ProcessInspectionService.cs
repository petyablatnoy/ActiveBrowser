using System.Management;

namespace BrowserRouter.App.Services;

public sealed class ProcessInspectionService
{
    public ProcessDetails Inspect(int processId)
    {
        try
        {
            using var searcher = new ManagementObjectSearcher(
                "root\\CIMV2",
                $"SELECT ProcessId, ParentProcessId, ExecutablePath, CommandLine FROM Win32_Process WHERE ProcessId = {processId}");

            using var results = searcher.Get();
            var process = results.Cast<ManagementObject>().FirstOrDefault();
            if (process is null)
            {
                return new ProcessDetails(processId, null, null, null, null);
            }

            return new ProcessDetails(
                processId,
                ConvertNullableInt(process["ParentProcessId"]),
                process["ExecutablePath"] as string,
                process["CommandLine"] as string,
                null);
        }
        catch
        {
            return new ProcessDetails(processId, null, null, null, null);
        }
    }

    private static int? ConvertNullableInt(object? value)
    {
        return value is null ? null : Convert.ToInt32(value);
    }
}
