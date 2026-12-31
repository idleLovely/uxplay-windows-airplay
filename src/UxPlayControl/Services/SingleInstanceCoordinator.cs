using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Text;

namespace UxPlayControl.Services;

/// <summary>
/// Enforces single-instance execution per Windows user session and notifies the primary instance
/// to restore and focus its main window when a second launch occurs.
/// </summary>
public sealed class SingleInstanceCoordinator : IDisposable
{
    private const string ActivateSignal = "ACTIVATE";

    private readonly string _mutexName;
    private readonly string _pipeName;
    private Mutex? _mutex;
    private bool _ownsMutex;
    private CancellationTokenSource? _listenerCts;
    private bool _disposed;

    /// <summary>
    /// Initializes a new instance of <see cref="SingleInstanceCoordinator"/> scoped to the current user session.
    /// </summary>
    public SingleInstanceCoordinator()
    {
        int sessionId = Process.GetCurrentProcess().SessionId;
        string user = Environment.UserName;
        _mutexName = $@"Local\idleLovely.UxPlayControl.v3.{sessionId}.{user}";
        _pipeName = $"idleLovely.UxPlayControl.v3.Pipe.{sessionId}.{user}";
    }

    /// <summary>
    /// Attempts to claim primary-instance ownership. If another instance is already running,
    /// signals it via named pipe to activate its main window.
    /// </summary>
    /// <param name="onActivationRequested">Callback invoked when a secondary launch signals activation.</param>
    /// <returns><see langword="true"/> if this process is the primary instance; <see langword="false"/> if a running instance was signaled.</returns>
    public bool TryAcquireOrSignalExisting(Action onActivationRequested)
    {
        ArgumentNullException.ThrowIfNull(onActivationRequested);

        _mutex = new Mutex(initiallyOwned: true, _mutexName, out bool createdNew);
        if (!createdNew)
        {
            try
            {
                // Handle abandoned mutex gracefully if a previous process crashed
                _ownsMutex = _mutex.WaitOne(0);
            }
            catch (AbandonedMutexException)
            {
                _ownsMutex = true;
            }
        }
        else
        {
            _ownsMutex = true;
        }

        if (!_ownsMutex)
        {
            SignalRunningInstance();
            return false;
        }

        _listenerCts = new CancellationTokenSource();
        CancellationToken token = _listenerCts.Token;
        _ = Task.Run(() => ListenForActivationsAsync(onActivationRequested, token), token);
        return true;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;

        if (_listenerCts is not null)
        {
            _listenerCts.Cancel();
            _listenerCts.Dispose();
            _listenerCts = null;
        }

        if (_mutex is not null)
        {
            if (_ownsMutex)
            {
                try
                {
                    _mutex.ReleaseMutex();
                }
                catch (ApplicationException)
                {
                    // Called from a non-owning finalizer/shutdown thread
                }
            }

            _mutex.Dispose();
            _mutex = null;
        }
    }

    private void SignalRunningInstance()
    {
        try
        {
            using NamedPipeClientStream client = new(".", _pipeName, PipeDirection.Out);
            client.Connect(timeout: 1500);
            byte[] payload = Encoding.UTF8.GetBytes(ActivateSignal);
            client.Write(payload, 0, payload.Length);
            client.Flush();
        }
        catch
        {
            // Best-effort activation signal
        }
    }

    private async Task ListenForActivationsAsync(Action onActivationRequested, CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                await using NamedPipeServerStream server = new(
                    _pipeName,
                    PipeDirection.In,
                    maxNumberOfServerInstances: 1,
                    PipeTransmissionMode.Byte,
                    PipeOptions.Asynchronous);

                await server.WaitForConnectionAsync(cancellationToken).ConfigureAwait(false);
                using StreamReader reader = new(server, Encoding.UTF8);
                string message = await reader.ReadToEndAsync(cancellationToken).ConfigureAwait(false);
                if (message.Contains(ActivateSignal, StringComparison.Ordinal))
                {
                    onActivationRequested();
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch
            {
                await Task.Delay(200, cancellationToken).ConfigureAwait(false);
            }
        }
    }
}
