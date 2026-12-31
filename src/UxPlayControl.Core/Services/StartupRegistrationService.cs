using UxPlayControl.Core.Abstractions;

namespace UxPlayControl.Core.Services;

/// <summary>
/// Abstraction over a key-value registry hive enabling cross-platform unit testing
/// of Windows <c>HKCU\...\Run</c> startup registration.
/// </summary>
public interface IRegistryValueStore
{
    /// <summary>
    /// Reads a string value from the specified registry subkey.
    /// </summary>
    /// <param name="subKeyPath">Subkey path relative to <c>HKEY_CURRENT_USER</c>.</param>
    /// <param name="valueName">Value name.</param>
    /// <returns>Stored string data, or <see langword="null"/> if absent.</returns>
    string? GetValue(string subKeyPath, string valueName);

    /// <summary>
    /// Writes a string value under the specified registry subkey.
    /// </summary>
    /// <param name="subKeyPath">Subkey path relative to <c>HKEY_CURRENT_USER</c>.</param>
    /// <param name="valueName">Value name.</param>
    /// <param name="valueData">Value data to write.</param>
    void SetValue(string subKeyPath, string valueName, string valueData);

    /// <summary>
    /// Removes a value from the specified registry subkey if it exists.
    /// </summary>
    /// <param name="subKeyPath">Subkey path relative to <c>HKEY_CURRENT_USER</c>.</param>
    /// <param name="valueName">Value name to delete.</param>
    void DeleteValue(string subKeyPath, string valueName);
}

/// <summary>
/// Manages per-user Windows login startup registration via
/// <c>HKCU\Software\Microsoft\Windows\CurrentVersion\Run</c> without administrator privileges.
/// </summary>
public sealed class StartupRegistrationService : IStartupRegistrationService
{
    /// <summary>
    /// Standard per-user Windows startup registry subkey path.
    /// </summary>
    public const string RunSubKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";

    /// <summary>
    /// Registry value name used for UxPlay Control.
    /// </summary>
    public const string RunValueName = "UxPlayControl";

    /// <summary>
    /// Command-line flag passed on automatic Windows login launch to start cleanly in the tray.
    /// </summary>
    public const string MinimizedFlag = "--minimized";

    private readonly IRegistryValueStore _registryStore;
    private readonly Func<string?> _processPathProvider;

    /// <summary>
    /// Initializes a new instance of <see cref="StartupRegistrationService"/>.
    /// </summary>
    /// <param name="registryStore">Underlying registry value store.</param>
    /// <param name="processPathProvider">Optional provider for the current executable path.</param>
    public StartupRegistrationService(
        IRegistryValueStore registryStore,
        Func<string?>? processPathProvider = null)
    {
        _registryStore = registryStore ?? throw new ArgumentNullException(nameof(registryStore));
        _processPathProvider = processPathProvider ?? (() => Environment.ProcessPath);
    }

    /// <summary>
    /// Formats a properly quoted <c>Run</c> registry command line for <paramref name="executablePath"/>.
    /// </summary>
    /// <param name="executablePath">Full path to <c>UxPlayControl.exe</c>.</param>
    /// <returns>Quoted startup command including <c>--minimized</c>.</returns>
    public static string BuildStartupCommand(string executablePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(executablePath);
        string clean = executablePath.Trim().Trim('"');
        return $"\"{clean}\" {MinimizedFlag}";
    }

    /// <inheritdoc />
    public bool IsEnabled()
    {
        string? existing = _registryStore.GetValue(RunSubKeyPath, RunValueName);
        return !string.IsNullOrWhiteSpace(existing);
    }

    /// <inheritdoc />
    public void SetEnabled(bool enabled, string? executablePath = null)
    {
        if (!enabled)
        {
            _registryStore.DeleteValue(RunSubKeyPath, RunValueName);
            return;
        }

        string? resolvedExe = string.IsNullOrWhiteSpace(executablePath)
            ? _processPathProvider()
            : executablePath;

        if (string.IsNullOrWhiteSpace(resolvedExe))
        {
            throw new InvalidOperationException("Unable to determine UxPlayControl executable path for startup registration.");
        }

        string command = BuildStartupCommand(resolvedExe);
        _registryStore.SetValue(RunSubKeyPath, RunValueName, command);
    }
}
