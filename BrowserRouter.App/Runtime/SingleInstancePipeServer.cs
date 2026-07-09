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
            await using var pipe = new NamedPipeServerStream(
                SingleInstanceManager.PipeName,
                PipeDirection.In,
                maxNumberOfServerInstances: 1,
                PipeTransmissionMode.Byte,
                PipeOptions.Asynchronous);

            try
            {
                await pipe.WaitForConnectionAsync(_stop.Token);
                using var reader = new StreamReader(pipe);
                var line = await reader.ReadLineAsync(_stop.Token);
                if (!string.IsNullOrWhiteSpace(line))
                {
                    var message = JsonSerializer.Deserialize<SingleInstanceMessage>(line);
                    if (message is not null)
                    {
                        MessageReceived?.Invoke(this, message);
                    }
                }
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch
            {
                await Task.Delay(250);
            }
        }
    }
}
