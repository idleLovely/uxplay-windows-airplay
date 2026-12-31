using UxPlayControl.Core.Models;

namespace UxPlayControl.Core.Abstractions;

/// <summary>
/// Reads and writes UxPlay's <c>arguments.txt</c> configuration file.
/// </summary>
public interface IArgumentsStore
{
    /// <summary>
    /// Gets the active <c>arguments.txt</c> path and whether it is machine-scoped (<c>ProgramData</c>).
    /// </summary>
    /// <returns>Tuple of resolved path and machine-scope flag.</returns>
    (string Path, bool IsMachineScoped) GetActivePath();

    /// <summary>
    /// Loads current options from <c>arguments.txt</c>, or defaults when the file is absent.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Parsed <see cref="UxPlayOptions"/>.</returns>
    Task<UxPlayOptions> LoadAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Validates and saves <paramref name="options"/> to the active <c>arguments.txt</c> path.
    /// </summary>
    /// <param name="options">Options to persist.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Full path written on disk.</returns>
    Task<string> SaveAsync(UxPlayOptions options, CancellationToken cancellationToken = default);
}

/// <summary>
/// Locates, starts, stops, and captures live logs from <c>uxplay-windows.exe</c>.
/// </summary>
public interface IUxPlayProcessService : IDisposable
{
    /// <summary>
    /// Raised whenever a new stdout/stderr/session log line is emitted by <c>uxplay-windows.exe</c>.
    /// </summary>
    event EventHandler<UxPlayLogEntry>? LogReceived;

    /// <summary>
    /// Raised when the running state of <c>uxplay-windows.exe</c> changes.
    /// </summary>
    event EventHandler<bool>? RunningStateChanged;

    /// <summary>
    /// Checks whether <c>uxplay-windows.exe</c> is currently running.
    /// </summary>
    /// <returns><see langword="true"/> if running; otherwise <see langword="false"/>.</returns>
    bool IsRunning();

    /// <summary>
    /// Attempts to locate <c>uxplay-windows.exe</c> from saved settings, standard folders, or running processes.
    /// </summary>
    /// <returns>Full path if found; otherwise <see langword="null"/>.</returns>
    string? FindExecutablePath();

    /// <summary>
    /// Persists a user-selected <c>uxplay-windows.exe</c> path.
    /// </summary>
    /// <param name="exePath">Full path to <c>uxplay-windows.exe</c>.</param>
    void SaveExecutablePath(string exePath);

    /// <summary>
    /// Starts <c>uxplay-windows.exe</c> and begins capturing live output.
    /// </summary>
    /// <param name="exePath">Full path to <c>uxplay-windows.exe</c>.</param>
    void Start(string exePath);

    /// <summary>
    /// Stops all running <c>uxplay-windows.exe</c> instances cleanly.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task that completes when instances have exited.</returns>
    Task StopAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Stops any active <c>uxplay-windows.exe</c> process and starts a fresh instance.
    /// </summary>
    /// <param name="exePath">Full path to <c>uxplay-windows.exe</c>.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task that completes after the new process starts.</returns>
    Task RestartAsync(string exePath, CancellationToken cancellationToken = default);
}

/// <summary>
/// Inspects and repairs Windows prerequisites (Bonjour Service, Firewall, Network Profile).
/// </summary>
public interface IDiagnosticsService
{
    /// <summary>
    /// Captures a diagnostic snapshot of prerequisites and receiver runtime status.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Captured <see cref="DiagnosticSnapshot"/>.</returns>
    Task<DiagnosticSnapshot> InspectAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes an elevated repair script for auto-fixable issues in <paramref name="snapshot"/>.
    /// </summary>
    /// <param name="snapshot">Snapshot whose fixable checks should be repaired.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Success flag and status message.</returns>
    Task<(bool Succeeded, string Message)> RunAutoFixAsync(
        DiagnosticSnapshot snapshot,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Persists application preferences in <c>%APPDATA%\UxPlayControl\settings.json</c>.
/// </summary>
public interface ISettingsStore
{
    /// <summary>
    /// Gets the resolved <c>settings.json</c> file path.
    /// </summary>
    string SettingsFilePath { get; }

    /// <summary>
    /// Loads saved preferences, returning <see cref="AppSettings.Default"/> when missing or corrupt.
    /// </summary>
    /// <returns>Loaded <see cref="AppSettings"/>.</returns>
    AppSettings Load();

    /// <summary>
    /// Saves <paramref name="settings"/> atomically to disk.
    /// </summary>
    /// <param name="settings">Settings to persist.</param>
    void Save(AppSettings settings);
}

/// <summary>
/// Manages per-user Windows login auto-start registration under <c>HKCU\...\Run</c>.
/// </summary>
public interface IStartupRegistrationService
{
    /// <summary>
    /// Checks whether UxPlay Control is registered to launch at Windows sign-in.
    /// </summary>
    /// <returns><see langword="true"/> when enabled; otherwise <see langword="false"/>.</returns>
    bool IsEnabled();

    /// <summary>
    /// Enables or disables launching UxPlay Control at Windows sign-in without admin rights.
    /// </summary>
    /// <param name="enabled">Desired startup registration state.</param>
    /// <param name="executablePath">Optional explicit executable path; uses current process path when omitted.</param>
    void SetEnabled(bool enabled, string? executablePath = null);
}

/// <summary>
/// Checks GitHub Releases asynchronously for newer versions of UxPlay Control.
/// </summary>
public interface IUpdateCheckerService
{
    /// <summary>
    /// Queries the latest GitHub release without throwing on offline or rate-limited responses.
    /// </summary>
    /// <param name="currentVersion">Current application version string (e.g., <c>"3.0.0"</c>).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Update check outcome.</returns>
    Task<UpdateCheckResult> CheckForUpdatesAsync(
        string currentVersion,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Abstracts UI-specific dialogs, clipboard, browser navigation, and resource dictionary switching.
/// </summary>
public interface IPlatformInteractionService
{
    /// <summary>
    /// Applies the specified UI language (<c>"en"</c> or <c>"ar"</c>) to the presentation layer.
    /// </summary>
    /// <param name="languageCode">Two-letter language code.</param>
    void ApplyLanguage(string languageCode);

    /// <summary>
    /// Prompts the user to pick <c>uxplay-windows.exe</c>.
    /// </summary>
    /// <returns>Selected file path, or <see langword="null"/> if canceled.</returns>
    string? PromptLocateExecutable();

    /// <summary>
    /// Prompts the user for a destination path to save the activity log.
    /// </summary>
    /// <param name="defaultFileName">Suggested file name.</param>
    /// <returns>Selected save path, or <see langword="null"/> if canceled.</returns>
    string? PromptSaveLogFile(string defaultFileName);

    /// <summary>
    /// Copies text to the system clipboard.
    /// </summary>
    /// <param name="text">Text to copy.</param>
    void CopyToClipboard(string text);

    /// <summary>
    /// Opens an external HTTP/HTTPS URL using the default system browser.
    /// </summary>
    /// <param name="url">Target URL.</param>
    void OpenExternalUrl(string url);
}
