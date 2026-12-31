namespace UxPlayControl.Core.Models;

/// <summary>
/// Persisted user preferences for the UxPlay Control companion application
/// stored in <c>%APPDATA%\UxPlayControl\settings.json</c>.
/// </summary>
public sealed record AppSettings
{
    /// <summary>
    /// Gets the UI language code (<c>"en"</c> or <c>"ar"</c>).
    /// </summary>
    public string Language { get; init; } = "en";

    /// <summary>
    /// Gets a value indicating whether closing the main window hides the app to the system tray.
    /// </summary>
    public bool MinimizeToTrayOnClose { get; init; } = true;

    /// <summary>
    /// Gets the user-selected path to <c>uxplay-windows.exe</c>, if manually located.
    /// </summary>
    public string? UxPlayExecutablePath { get; init; }

    /// <summary>
    /// Gets a value indicating whether the live activity log drawer is expanded.
    /// </summary>
    public bool IsLogDrawerOpen { get; init; }

    /// <summary>
    /// Gets default application preferences.
    /// </summary>
    public static AppSettings Default => new();
}
