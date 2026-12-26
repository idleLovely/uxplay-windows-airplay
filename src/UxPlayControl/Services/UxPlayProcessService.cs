using System.Diagnostics;
using System.IO;
using System.Text.Json;

namespace UxPlayControl.Services;

/// <summary>
/// Locates and manages the <c>uxplay-windows.exe</c> process lifecycle.
/// </summary>
public sealed class UxPlayProcessService
{
    private const string ProcessName = "uxplay-windows";
    private const string ExeFileName = "uxplay-windows.exe";

    private static readonly string SettingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "idleLovely",
        "UxPlayControl",
        "settings.json");

    /// <summary>
    /// Checks whether any <c>uxplay-windows</c> process is currently running.
    /// </summary>
    public bool IsRunning()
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

    /// <summary>
    /// Attempts to locate <c>uxplay-windows.exe</c> from saved settings or standard directories.
    /// </summary>
    public string? FindExecutablePath()
    {
        string? saved = LoadSavedPath();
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

        // Check running process executable path if active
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
                    // Access denied or exited process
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

    /// <summary>
    /// Saves a user-selected <c>uxplay-windows.exe</c> path for future launches.
    /// </summary>
    public void SaveExecutablePath(string exePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(exePath);

        string? dir = Path.GetDirectoryName(SettingsPath);
        if (!string.IsNullOrEmpty(dir))
        {
            Directory.CreateDirectory(dir);
        }

        string json = JsonSerializer.Serialize(new CompanionSettings(exePath));
        File.WriteAllText(SettingsPath, json);
    }

    /// <summary>
    /// Starts <c>uxplay-windows.exe</c> using its directory as working directory.
    /// </summary>
    public void Start(string exePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(exePath);
        if (!File.Exists(exePath))
        {
            throw new FileNotFoundException("Could not find uxplay-windows.exe.", exePath);
        }

        ProcessStartInfo psi = new()
        {
            FileName = exePath,
            WorkingDirectory = Path.GetDirectoryName(exePath) ?? AppContext.BaseDirectory,
            UseShellExecute = true,
        };
        Process.Start(psi);
    }

    /// <summary>
    /// Stops all running <c>uxplay-windows</c> instances cleanly.
    /// </summary>
    public async Task StopAsync(CancellationToken cancellationToken = default)
    {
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
                    // Process already exited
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
    }

    /// <summary>
    /// Stops any running <c>uxplay-windows</c> instance and starts a fresh one.
    /// </summary>
    public async Task RestartAsync(string exePath, CancellationToken cancellationToken = default)
    {
        await StopAsync(cancellationToken).ConfigureAwait(false);
        await Task.Delay(350, cancellationToken).ConfigureAwait(false);
        Start(exePath);
    }

    private static string? LoadSavedPath()
    {
        try
        {
            if (!File.Exists(SettingsPath))
            {
                return null;
            }

            string json = File.ReadAllText(SettingsPath);
            return JsonSerializer.Deserialize<CompanionSettings>(json)?.UxPlayExecutablePath;
        }
        catch
        {
            return null;
        }
    }

    private sealed record CompanionSettings(string? UxPlayExecutablePath);
}
