using BrowserRouter.Core.Runtime;

namespace BrowserRouter.App.Services;

public sealed class FileLogger
{
    private const long MaxBytes = 1024 * 1024;
    private const int MaxArchives = 5;
    private readonly object _gate = new();
    private readonly string _path;

    public FileLogger()
    {
        Directory.CreateDirectory(AppPaths.LogDirectory);
        _path = Path.Combine(AppPaths.LogDirectory, "browser-router.log");
    }

    public void Info(string message) => Write("INFO", message);

    public void Error(string message, Exception? exception = null)
    {
        Write("ERROR", exception is null ? message : $"{message} | {exception}");
    }

    private void Write(string level, string message)
    {
        lock (_gate)
        {
            RotateIfNeeded();
            File.AppendAllText(_path, $"{DateTimeOffset.Now:O} [{level}] {message}{Environment.NewLine}");
        }
    }

    private void RotateIfNeeded()
    {
        var file = new FileInfo(_path);
        if (!file.Exists || file.Length < MaxBytes)
        {
            return;
        }

        for (var index = MaxArchives - 1; index >= 1; index--)
        {
            var source = $"{_path}.{index}";
            var target = $"{_path}.{index + 1}";
            if (File.Exists(source))
            {
                File.Move(source, target, overwrite: true);
            }
        }

        File.Move(_path, $"{_path}.1", overwrite: true);
    }
}
