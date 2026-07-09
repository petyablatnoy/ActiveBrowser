using System.Text.Json;
using System.Text.Json.Serialization;
using BrowserRouter.Core.Browsers;

namespace BrowserRouter.Core.Routing;

public sealed class ForegroundStateRepository
{
    private readonly string _path;
    private readonly JsonSerializerOptions _options = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public ForegroundStateRepository(string path)
    {
        _path = path;
    }

    public ForegroundBrowserState? Load()
    {
        if (!File.Exists(_path))
        {
            return null;
        }

        var state = JsonSerializer.Deserialize<PersistedForegroundBrowserState>(File.ReadAllText(_path), _options);
        return state?.ToState();
    }

    public void Save(ForegroundBrowserState state)
    {
        var directory = Path.GetDirectoryName(_path);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        File.WriteAllText(_path, JsonSerializer.Serialize(PersistedForegroundBrowserState.FromState(state), _options));
    }

    private sealed class PersistedForegroundBrowserState
    {
        public BrowserId BrowserId { get; set; }
        public string DisplayName { get; set; } = "";
        public string ProcessName { get; set; } = "";
        public int ProcessId { get; set; }
        public int? ParentProcessId { get; set; }
        public long WindowHandle { get; set; }
        public string WindowTitle { get; set; } = "";
        public string WindowClass { get; set; } = "";
        public string? ExecutablePath { get; set; }
        public string? CommandLine { get; set; }
        public string? WorkingDirectory { get; set; }
        public string? UserDataDirectory { get; set; }
        public string? AdsPowerProfileId { get; set; }
        public DateTimeOffset LastSeenAt { get; set; }

        public static PersistedForegroundBrowserState FromState(ForegroundBrowserState state)
        {
            return new PersistedForegroundBrowserState
            {
                BrowserId = state.BrowserId,
                DisplayName = state.DisplayName,
                ProcessName = state.ProcessName,
                ProcessId = state.ProcessId,
                ParentProcessId = state.ParentProcessId,
                WindowHandle = state.WindowHandle,
                WindowTitle = state.WindowTitle,
                WindowClass = state.WindowClass,
                ExecutablePath = state.ExecutablePath,
                CommandLine = state.CommandLine,
                WorkingDirectory = state.WorkingDirectory,
                UserDataDirectory = state.UserDataDirectory,
                AdsPowerProfileId = state.AdsPowerProfileId,
                LastSeenAt = state.LastSeenAt
            };
        }

        public ForegroundBrowserState ToState()
        {
            return new ForegroundBrowserState(
                BrowserId,
                DisplayName,
                ProcessName,
                ProcessId,
                ParentProcessId,
                (nint)WindowHandle,
                WindowTitle,
                WindowClass,
                ExecutablePath,
                CommandLine,
                WorkingDirectory,
                UserDataDirectory,
                AdsPowerProfileId,
                LastSeenAt);
        }
    }
}
