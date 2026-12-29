using BrowserRouter.Core.Browsers;

namespace BrowserRouter.Core.Routing;

public sealed class BrowserHistory
{
    private const int MaxEntries = 16;
    private readonly List<ForegroundBrowserState> _entries = [];

    public BrowserHistory(ForegroundBrowserState? lastBrowser = null, ForegroundBrowserState? lastDirectBrowser = null)
    {
        if (lastDirectBrowser is not null && lastDirectBrowser.BrowserId != BrowserId.AdsPower)
        {
            LastDirectBrowser = lastDirectBrowser;
        }

        if (lastBrowser is not null)
        {
            _entries.Add(lastBrowser);
            if (LastDirectBrowser is null && lastBrowser.BrowserId != BrowserId.AdsPower)
            {
                LastDirectBrowser = lastBrowser;
            }
        }
    }

    public ForegroundBrowserState? Latest => _entries.Count > 0 ? _entries[0] : null;

    public ForegroundBrowserState? LastDirectBrowser { get; private set; }

    public IReadOnlyList<ForegroundBrowserState> Entries => _entries;

    public bool Record(ForegroundBrowserState state)
    {
        var previousLatest = Latest;
        var previousDirect = LastDirectBrowser;

        _entries.RemoveAll(existing => IsSameTarget(existing, state));
        _entries.Insert(0, state);

        if (_entries.Count > MaxEntries)
        {
            _entries.RemoveRange(MaxEntries, _entries.Count - MaxEntries);
        }

        if (state.BrowserId != BrowserId.AdsPower)
        {
            LastDirectBrowser = state;
        }

        return !IsSameIdentity(previousLatest, state)
            || !IsSameIdentity(previousDirect, LastDirectBrowser);
    }

    private static bool IsSameTarget(ForegroundBrowserState left, ForegroundBrowserState right)
    {
        if (left.BrowserId != right.BrowserId)
        {
            return false;
        }

        if (left.BrowserId == BrowserId.AdsPower
            && !string.IsNullOrWhiteSpace(left.UserDataDirectory)
            && !string.IsNullOrWhiteSpace(right.UserDataDirectory))
        {
            return string.Equals(left.UserDataDirectory, right.UserDataDirectory, StringComparison.OrdinalIgnoreCase);
        }

        return left.WindowHandle == right.WindowHandle;
    }

    private static bool IsSameIdentity(ForegroundBrowserState? left, ForegroundBrowserState? right)
    {
        if (ReferenceEquals(left, right))
        {
            return true;
        }

        if (left is null || right is null)
        {
            return false;
        }

        return left.BrowserId == right.BrowserId
            && left.ProcessId == right.ProcessId
            && left.WindowHandle == right.WindowHandle
            && string.Equals(left.UserDataDirectory, right.UserDataDirectory, StringComparison.OrdinalIgnoreCase)
            && string.Equals(left.ExecutablePath, right.ExecutablePath, StringComparison.OrdinalIgnoreCase);
    }
}
