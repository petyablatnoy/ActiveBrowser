using System.Collections.Concurrent;
using System.Runtime.InteropServices;

namespace BrowserRouter.App.Services;

public sealed class ProcessInspectionService
{
    private const uint ProcessQueryLimitedInformation = 0x1000;
    private const int ProcessBasicInformationClass = 0;
    private const int ProcessCommandLineInformationClass = 60;
    private const int MaxCacheEntries = 256;

    private const int StatusInfoLengthMismatch = unchecked((int)0xC0000004);
    private const int StatusBufferOverflow = unchecked((int)0x80000005);
    private const int StatusBufferTooSmall = unchecked((int)0xC0000023);

    private readonly ConcurrentDictionary<(int ProcessId, long CreationTime), ProcessDetails> _cache = new();

    public ProcessDetails Inspect(int processId)
    {
        if (processId <= 0)
        {
            return new ProcessDetails(processId, null, null, null, null);
        }

        var handle = OpenProcess(ProcessQueryLimitedInformation, false, (uint)processId);
        if (handle == 0)
        {
            return new ProcessDetails(processId, null, null, null, null);
        }

        try
        {
            var hasCreationTime = TryGetCreationTime(handle, out var creationTime);
            if (hasCreationTime && _cache.TryGetValue((processId, creationTime), out var cached))
            {
                return cached;
            }

            var details = new ProcessDetails(
                processId,
                ReadParentProcessId(handle),
                ReadExecutablePath(handle),
                ReadCommandLine(handle),
                null);

            if (hasCreationTime)
            {
                if (_cache.Count >= MaxCacheEntries)
                {
                    _cache.Clear();
                }

                _cache[(processId, creationTime)] = details;
            }

            return details;
        }
        catch
        {
            return new ProcessDetails(processId, null, null, null, null);
        }
        finally
        {
            CloseHandle(handle);
        }
    }

    private static bool TryGetCreationTime(nint processHandle, out long creationTime)
    {
        if (GetProcessTimes(processHandle, out var created, out _, out _, out _))
        {
            creationTime = ((long)created.HighDateTime << 32) | created.LowDateTime;
            return true;
        }

        creationTime = 0;
        return false;
    }

    private static string? ReadExecutablePath(nint processHandle)
    {
        var capacity = 512u;
        for (var attempt = 0; attempt < 3; attempt++)
        {
            var buffer = new char[capacity];
            var size = capacity;
            if (QueryFullProcessImageName(processHandle, 0, buffer, ref size))
            {
                return new string(buffer, 0, (int)size);
            }

            if (Marshal.GetLastWin32Error() != 122) // ERROR_INSUFFICIENT_BUFFER
            {
                return null;
            }

            capacity *= 2;
        }

        return null;
    }

    private static int? ReadParentProcessId(nint processHandle)
    {
        var info = new ProcessBasicInformation();
        var size = (uint)Marshal.SizeOf<ProcessBasicInformation>();
        var status = NtQueryInformationProcess(processHandle, ProcessBasicInformationClass, ref info, size, out _);
        if (status < 0)
        {
            return null;
        }

        return checked((int)info.InheritedFromUniqueProcessId);
    }

    private static string? ReadCommandLine(nint processHandle)
    {
        var bufferLength = 2048u;
        for (var attempt = 0; attempt < 2; attempt++)
        {
            var buffer = Marshal.AllocHGlobal((int)bufferLength);
            try
            {
                var status = NtQueryInformationProcess(
                    processHandle,
                    ProcessCommandLineInformationClass,
                    buffer,
                    bufferLength,
                    out var requiredLength);

                if (status >= 0)
                {
                    var unicode = Marshal.PtrToStructure<UnicodeString>(buffer);
                    if (unicode.Buffer == 0 || unicode.Length == 0)
                    {
                        return null;
                    }

                    return Marshal.PtrToStringUni(unicode.Buffer, unicode.Length / 2);
                }

                if ((status == StatusInfoLengthMismatch
                        || status == StatusBufferOverflow
                        || status == StatusBufferTooSmall)
                    && requiredLength > bufferLength
                    && requiredLength <= 1024 * 1024)
                {
                    bufferLength = requiredLength;
                    continue;
                }

                return null;
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }

        return null;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct FileTime
    {
        public uint LowDateTime;
        public uint HighDateTime;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ProcessBasicInformation
    {
        public nint ExitStatus;
        public nint PebBaseAddress;
        public nuint AffinityMask;
        public nint BasePriority;
        public nuint UniqueProcessId;
        public nuint InheritedFromUniqueProcessId;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct UnicodeString
    {
        public ushort Length;
        public ushort MaximumLength;
        public nint Buffer;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern nint OpenProcess(uint dwDesiredAccess, bool bInheritHandle, uint dwProcessId);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool CloseHandle(nint hObject);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetProcessTimes(
        nint hProcess,
        out FileTime lpCreationTime,
        out FileTime lpExitTime,
        out FileTime lpKernelTime,
        out FileTime lpUserTime);

    [DllImport("kernel32.dll", EntryPoint = "QueryFullProcessImageNameW", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool QueryFullProcessImageName(
        nint hProcess,
        uint dwFlags,
        [Out] char[] lpExeName,
        ref uint lpdwSize);

    [DllImport("ntdll.dll")]
    private static extern int NtQueryInformationProcess(
        nint processHandle,
        int processInformationClass,
        ref ProcessBasicInformation processInformation,
        uint processInformationLength,
        out uint returnLength);

    [DllImport("ntdll.dll")]
    private static extern int NtQueryInformationProcess(
        nint processHandle,
        int processInformationClass,
        nint processInformation,
        uint processInformationLength,
        out uint returnLength);
}
