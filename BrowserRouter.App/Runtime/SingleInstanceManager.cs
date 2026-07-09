using System.IO.Pipes;
using System.Text.Json;
using BrowserRouter.Core.Runtime;

namespace BrowserRouter.App.Runtime;

public sealed class SingleInstanceManager : IDisposable
{
    public const string PipeName = "ActiveBrowser.SingleInstance";
    public static readonly string[] InstallPipeNames = [PipeName, "BrowserRouter.SingleInstance"];

    private const string MutexName = @"Local\ActiveBrowser.SingleInstance";
    private readonly Mutex _mutex = new(false, MutexName);
    private bool _ownsMutex;

    public bool TryAcquire()
    {
        _ownsMutex = _mutex.WaitOne(0);
        return _ownsMutex;
    }

    public Task SendAsync(SingleInstanceMessage message)
    {
        return SendAsync(PipeName, message, 1000);
    }

    public static async Task SendAsync(string pipeName, SingleInstanceMessage message, int timeoutMs)
    {
        try
        {
            await using var pipe = new NamedPipeClientStream(".", pipeName, PipeDirection.Out, PipeOptions.Asynchronous);
            await pipe.ConnectAsync(timeoutMs);
            await using var writer = new StreamWriter(pipe) { AutoFlush = true };
            await writer.WriteLineAsync(JsonSerializer.Serialize(message));
        }
        catch
        {
            // The active instance may still be starting. URL launches should fail silently here.
        }
    }

    public void Dispose()
    {
        if (_ownsMutex)
        {
            _mutex.ReleaseMutex();
        }

        _mutex.Dispose();
    }
}
