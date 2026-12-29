using System.IO.Pipes;
using System.Text.Json;
using BrowserRouter.Core.Runtime;

namespace BrowserRouter.App.Runtime;

public sealed class SingleInstancePipeServer : IDisposable
{
    private readonly CancellationTokenSource _stop = new();

    public event EventHandler<SingleInstanceMessage>? MessageReceived;

    public void Start()
    {
        _ = Task.Run(ListenAsync);
    }

    public void Dispose()
    {
        _stop.Cancel();
        _stop.Dispose();
    }

    private async Task ListenAsync()
    {
        while (!_stop.IsCancellationRequested)
        {
            NamedPipeServerStream? pipe = null;
            try
            {
                pipe = new NamedPipeServerStream(
                    SingleInstanceManager.PipeName,
                    PipeDirection.In,
                    NamedPipeServerStream.MaxAllowedServerInstances,
                    PipeTransmissionMode.Byte,
                    PipeOptions.Asynchronous);

                await pipe.WaitForConnectionAsync(_stop.Token);
                var connectedPipe = pipe;
                pipe = null;
                _ = Task.Run(() => HandleClientAsync(connectedPipe));
            }
            catch (OperationCanceledException)
            {
                pipe?.Dispose();
                return;
            }
            catch
            {
                pipe?.Dispose();
                try
                {
                    await Task.Delay(150, _stop.Token);
                }
                catch (OperationCanceledException)
                {
                    return;
                }
            }
        }
    }

    private async Task HandleClientAsync(NamedPipeServerStream pipe)
    {
        await using (pipe)
        {
            try
            {
                using var reader = new StreamReader(pipe);
                var line = await reader.ReadLineAsync(_stop.Token);
                if (string.IsNullOrWhiteSpace(line))
                {
                    return;
                }

                var message = JsonSerializer.Deserialize<SingleInstanceMessage>(line);
                if (message is not null)
                {
                    MessageReceived?.Invoke(this, message);
                }
            }
            catch
            {
                // Ignore malformed or prematurely closed client connections.
            }
        }
    }
}
