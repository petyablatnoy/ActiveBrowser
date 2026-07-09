namespace BrowserRouter.App.Services;

public sealed record ProcessDetails(
    int ProcessId,
    int? ParentProcessId,
    string? ExecutablePath,
    string? CommandLine,
    string? WorkingDirectory);
