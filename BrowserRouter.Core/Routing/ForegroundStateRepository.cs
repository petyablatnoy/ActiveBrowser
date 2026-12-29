using System.Text.Json;
using System.Text.Json.Serialization;
using BrowserRouter.Core.Browsers;

namespace BrowserRouter.Core.Routing;

public sealed record PersistedBrowserSnapshot(
    ForegroundBrowserState? LastBrowser,
    ForegroundBrowserState? LastDirectBrowser);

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
        return LoadSnapshot()?.LastBrowser;
    }

    public PersistedBrowserSnapshot? LoadSnapshot()
    {
        if (!File.Exists(_path))
        {
            return null;
        }

        try
        {
            var raw = JsonSerializer.Deserialize<PersistedForegroundBrowserState>(File.ReadAllText(_path), _options);
            if (raw is null)
            {
                return null;
            }

            var last = raw.ToState();
            var lastDirect = raw.LastDirectBrowser?.ToState()
                ?? (last.BrowserId != BrowserId.AdsPower ? last : null);

            return new PersistedBrowserSnapshot(last, lastDirect);
        }
        catch
        {
            return null;
        }
    }

    public void Save(ForegroundBrowserState state, ForegroundBrowserState? lastDirectBrowser = null)
    {
        var directory = Path.GetDirectoryName(_path);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var direct = lastDirectBrowser ?? (state.BrowserId != BrowserId.AdsPower ? state : null);
        var payload = PersistedForegroundBrowserState.FromState(state, direct);
        var tempPath = $"{_path}.{Guid.NewGuid():N}.tmp";

        File.WriteAllText(tempPath, JsonSerializer.Serialize(payload, _options));
        File.Move(tempPath, _path, overwrite: true);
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
        public PersistedForegroundBrowserState? LastDirectBrowser { get; set; }

        public static PersistedForegroundBrowserState FromState(
            ForegroundBrowserState state,
            ForegroundBrowserState? lastDirectBrowser = null)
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
                LastSeenAt = state.LastSeenAt,
                LastDirectBrowser = lastDirectBrowser is not null
                    ? FromState(lastDirectBrowser)
                    : null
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
