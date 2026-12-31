using System.Diagnostics;
using System.IO;
using System.Text;
using UxPlayControl.Core.Abstractions;
using UxPlayControl.Core.Models;

namespace UxPlayControl.Services;

/// <summary>
/// Locates, manages, and captures live stdout/stderr and session logs from <c>uxplay-windows.exe</c>.
/// </summary>
public sealed class UxPlayProcessService : IUxPlayProcessService
{
    private const string ProcessName = "uxplay-windows";
    private const string ExeFileName = "uxplay-windows.exe";

    private readonly ISettingsStore _settingsStore;
    private readonly ExternalSessionLogTailer _externalTailer;
    private readonly Lock _processLock = new();

    private Process? _managedProcess;
    private bool _disposed;

    /// <summary>
    /// Initializes a new instance of <see cref="UxPlayProcessService"/>.
    /// </summary>
    /// <param name="settingsStore">Settings store used to persist custom executable paths.</param>
    public UxPlayProcessService(ISettingsStore settingsStore)
    {
        _settingsStore = settingsStore ?? throw new ArgumentNullException(nameof(settingsStore));
        _externalTailer = new ExternalSessionLogTailer(
            ProcessName,
            line => EmitLog("log", line),
            () => RunningStateChanged?.Invoke(this, false));

        if (IsAnyProcessRunning())
        {
            _externalTailer.EnsureStarted();
        }
    }

    /// <inheritdoc />
    public event EventHandler<UxPlayLogEntry>? LogReceived;

    /// <inheritdoc />
    public event EventHandler<bool>? RunningStateChanged;

    /// <inheritdoc />
    public bool IsRunning()
    {
        bool running = IsAnyProcessRunning();
        if (running && HasNoManagedProcess())
        {
            _externalTailer.EnsureStarted();
        }

        return running;
    }

    /// <inheritdoc />
    public string? FindExecutablePath()
    {
        string? saved = _settingsStore.Load().UxPlayExecutablePath;
        if (!string.IsNullOrWhiteSpace(saved) && File.Exists(saved))
        {
            return saved;
        }

        string[] candidates =
        [
            Path.Combine(AppContext.BaseDirectory, ExeFileName),
            Path.Combine(@"C:\UxPlay", ExeFileName),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "uxplay-windows", ExeFileName),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "uxplay-windows", ExeFileName),
        ];

        foreach (string candidate in candidates)
        {
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        Process[] procs = Process.GetProcessesByName(ProcessName);
        try
        {
            foreach (Process proc in procs)
            {
                try
                {
                    string? path = proc.MainModule?.FileName;
                    if (!string.IsNullOrWhiteSpace(path) && File.Exists(path))
                    {
                        return path;
                    }
                }
                catch
                {
                    // Process exited or access denied
                }
            }
        }
        finally
        {
            foreach (Process p in procs)
            {
                p.Dispose();
            }
        }

        return null;
    }

    /// <inheritdoc />
    public void SaveExecutablePath(string exePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(exePath);
        AppSettings current = _settingsStore.Load();
        _settingsStore.Save(current with { UxPlayExecutablePath = exePath.Trim() });
    }

    /// <inheritdoc />
    public void Start(string exePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(exePath);
        if (!File.Exists(exePath))
        {
            throw new FileNotFoundException("Could not find uxplay-windows.exe.", exePath);
        }

        _externalTailer.Stop();
        DetachManagedProcess();

        ProcessStartInfo psi = new()
        {
            FileName = exePath,
            WorkingDirectory = Path.GetDirectoryName(exePath) ?? AppContext.BaseDirectory,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
            CreateNoWindow = false,
        };

        Process proc = new()
        {
            StartInfo = psi,
            EnableRaisingEvents = true,
        };

        proc.OutputDataReceived += OnStdoutReceived;
        proc.ErrorDataReceived += OnStderrReceived;
        proc.Exited += OnManagedProcessExited;

        if (!proc.Start())
        {
            proc.Dispose();
            throw new InvalidOperationException("Failed to start uxplay-windows.exe.");
        }

        lock (_processLock)
        {
            _managedProcess = proc;
        }

        proc.BeginOutputReadLine();
        proc.BeginErrorReadLine();

        EmitLog("stdout", $"Started receiver: {exePath}");
        RunningStateChanged?.Invoke(this, true);
    }

    /// <inheritdoc />
    public async Task StopAsync(CancellationToken cancellationToken = default)
    {
        _externalTailer.Stop();
        DetachManagedProcess();

        Process[] procs = Process.GetProcessesByName(ProcessName);
        try
        {
            foreach (Process proc in procs)
            {
                try
                {
                    if (!proc.HasExited)
                    {
                        proc.Kill(entireProcessTree: true);
                        await proc.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
                    }
                }
                catch
                {
                    // Already exited
                }
            }
        }
        finally
        {
            foreach (Process p in procs)
            {
                p.Dispose();
            }
        }

        EmitLog("stdout", "Receiver stopped.");
        RunningStateChanged?.Invoke(this, false);
    }

    /// <inheritdoc />
    public async Task RestartAsync(string exePath, CancellationToken cancellationToken = default)
    {
        await StopAsync(cancellationToken).ConfigureAwait(false);
        await Task.Delay(350, cancellationToken).ConfigureAwait(false);
        Start(exePath);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _externalTailer.Dispose();
        DetachManagedProcess();
    }

    private static bool IsAnyProcessRunning()
    {
        Process[] procs = Process.GetProcessesByName(ProcessName);
        try
        {
            return procs.Length > 0;
        }
        finally
        {
            foreach (Process p in procs)
            {
                p.Dispose();
            }
        }
    }

    private bool HasNoManagedProcess()
    {
        lock (_processLock)
        {
            return _managedProcess is null;
        }
    }

    private void OnStdoutReceived(object sender, DataReceivedEventArgs e)
    {
        if (!string.IsNullOrWhiteSpace(e.Data)) EmitLog("stdout", e.Data);
    }

    private void OnStderrReceived(object sender, DataReceivedEventArgs e)
    {
        if (!string.IsNullOrWhiteSpace(e.Data)) EmitLog("stderr", e.Data);
    }

    private void OnManagedProcessExited(object? sender, EventArgs e)
    {
        EmitLog("stdout", "Receiver process exited.");
        DetachManagedProcess();
        RunningStateChanged?.Invoke(this, false);
    }

    private void EmitLog(string stream, string message)
    {
        if (!_disposed && !string.IsNullOrWhiteSpace(message))
        {
            LogReceived?.Invoke(this, new UxPlayLogEntry(DateTimeOffset.Now, stream, message.Trim()));
        }
    }

    private void DetachManagedProcess()
    {
        Process? old;
        lock (_processLock)
        {
            old = _managedProcess;
            _managedProcess = null;
        }

        if (old is null)
        {
            return;
        }

        try
        {
            old.OutputDataReceived -= OnStdoutReceived;
            old.ErrorDataReceived -= OnStderrReceived;
            old.Exited -= OnManagedProcessExited;
            old.CancelOutputRead();
            old.CancelErrorRead();
        }
        catch
        {
            // Streams may not have active async reads
        }
        finally
        {
            old.Dispose();
        }
    }
}
