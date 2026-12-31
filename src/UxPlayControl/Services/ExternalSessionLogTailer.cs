using System.Diagnostics;
using System.IO;
using System.Text;

namespace UxPlayControl.Services;

/// <summary>
/// Tails the active <c>%LOCALAPPDATA%\uxplay-windows\logs\uxplay-*.log</c> session file
/// when <c>uxplay-windows.exe</c> was launched externally outside <see cref="UxPlayProcessService"/>.
/// </summary>
internal sealed class ExternalSessionLogTailer : IDisposable
{
    private readonly string _processName;
    private readonly Action<string> _onLogLine;
    private readonly Action _onProcessExited;
    private readonly Lock _sync = new();

    private CancellationTokenSource? _cts;
    private bool _disposed;

    public ExternalSessionLogTailer(
        string processName,
        Action<string> onLogLine,
        Action onProcessExited)
    {
        _processName = processName;
        _onLogLine = onLogLine;
        _onProcessExited = onProcessExited;
    }

    public void EnsureStarted()
    {
        lock (_sync)
        {
            if (_disposed || _cts is not null)
            {
                return;
            }

            _cts = new CancellationTokenSource();
            CancellationToken token = _cts.Token;
            _ = Task.Run(() => TailLoopAsync(token), token);
        }
    }

    public void Stop()
    {
        CancellationTokenSource? cts;
        lock (_sync)
        {
            cts = _cts;
            _cts = null;
        }

        if (cts is not null)
        {
            cts.Cancel();
            cts.Dispose();
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        Stop();
    }

    private async Task TailLoopAsync(CancellationToken cancellationToken)
    {
        try
        {
            string logDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "uxplay-windows",
                "logs");

            FileInfo? latestLog = Directory.Exists(logDir)
                ? new DirectoryInfo(logDir)
                    .EnumerateFiles("uxplay-*.log")
                    .OrderByDescending(f => f.LastWriteTimeUtc)
                    .FirstOrDefault()
                : null;

            FileStream? stream = null;
            StreamReader? reader = null;
            try
            {
                if (latestLog is not null)
                {
                    stream = new FileStream(
                        latestLog.FullName,
                        FileMode.Open,
                        FileAccess.Read,
                        FileShare.ReadWrite | FileShare.Delete);
                    if (stream.Length > 4096)
                    {
                        stream.Seek(-4096, SeekOrigin.End);
                    }

                    reader = new StreamReader(stream, Encoding.UTF8);
                    if (stream.Position > 0)
                    {
                        _ = await reader.ReadLineAsync(cancellationToken).ConfigureAwait(false);
                    }
                }

                while (!cancellationToken.IsCancellationRequested)
                {
                    if (reader is not null)
                    {
                        while (await reader.ReadLineAsync(cancellationToken).ConfigureAwait(false) is { } line)
                        {
                            _onLogLine(line);
                        }
                    }

                    Process[] running = Process.GetProcessesByName(_processName);
                    bool alive = running.Length > 0;
                    foreach (Process p in running)
                    {
                        p.Dispose();
                    }

                    if (!alive)
                    {
                        _onProcessExited();
                        break;
                    }

                    await Task.Delay(500, cancellationToken).ConfigureAwait(false);
                }
            }
            finally
            {
                reader?.Dispose();
                stream?.Dispose();
            }
        }
        catch (OperationCanceledException)
        {
            // Normal cancellation
        }
        catch
        {
            // Ignore transient IO issues on external session logs
        }
        finally
        {
            lock (_sync)
            {
                if (_cts?.IsCancellationRequested == false)
                {
                    _cts.Dispose();
                    _cts = null;
                }
            }
        }
    }
}
