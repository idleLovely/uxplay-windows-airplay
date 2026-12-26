namespace UxPlayControl.Core.Services;

/// <summary>
/// Resolves the active <c>arguments.txt</c> file path using the exact precedence rules
/// implemented by upstream <c>leapbtw/uxplay-windows</c>.
/// </summary>
public sealed class ArgumentsPathResolver
{
    private readonly string _appDataDir;
    private readonly string _programDataDir;
    private readonly Func<string, bool> _fileExists;

    /// <summary>
    /// Initializes a new instance using standard Windows environment folders.
    /// </summary>
    public ArgumentsPathResolver()
        : this(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            File.Exists)
    {
    }

    /// <summary>
    /// Initializes a new instance with explicit directories for unit testing.
    /// </summary>
    /// <param name="appDataDir">Roaming AppData root directory.</param>
    /// <param name="programDataDir">ProgramData root directory.</param>
    /// <param name="fileExists">Predicate checking whether a file exists.</param>
    public ArgumentsPathResolver(
        string appDataDir,
        string programDataDir,
        Func<string, bool> fileExists)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(appDataDir);
        ArgumentException.ThrowIfNullOrWhiteSpace(programDataDir);
        ArgumentNullException.ThrowIfNull(fileExists);

        _appDataDir = appDataDir;
        _programDataDir = programDataDir;
        _fileExists = fileExists;
    }

    /// <summary>
    /// Gets the per-user <c>arguments.txt</c> path (<c>%APPDATA%\leapbtw\uxplay-windows\arguments.txt</c>).
    /// </summary>
    public string UserArgumentsPath =>
        Path.Combine(_appDataDir, "leapbtw", "uxplay-windows", "arguments.txt");

    /// <summary>
    /// Gets the machine-wide <c>arguments.txt</c> path (<c>%ProgramData%\uxplay-windows\arguments.txt</c>).
    /// </summary>
    public string MachineArgumentsPath =>
        Path.Combine(_programDataDir, "uxplay-windows", "arguments.txt");

    /// <summary>
    /// Returns the active <c>arguments.txt</c> path. Upstream checks machine-wide first,
    /// then falls back to the per-user path.
    /// </summary>
    /// <returns>The resolved file path and whether it is machine-scoped.</returns>
    public (string Path, bool IsMachineScoped) ResolveActivePath()
    {
        if (_fileExists(MachineArgumentsPath))
        {
            return (MachineArgumentsPath, true);
        }

        return (UserArgumentsPath, false);
    }
}
