using System.Globalization;

namespace UxPlayControl.Core.Models;

/// <summary>
/// Live AirPlay session state inferred from <c>uxplay-windows</c> process lifecycle and logs.
/// </summary>
public enum ReceiverConnectionState
{
    /// <summary>Receiver process is not running.</summary>
    Stopped,

    /// <summary>Receiver is running and advertising via Bonjour mDNS, waiting for an Apple device.</summary>
    IdleListening,

    /// <summary>An Apple client is negotiating an AirPlay session.</summary>
    Connecting,

    /// <summary>Active screen mirroring / video streaming session.</summary>
    StreamingMirror,

    /// <summary>Active audio-only (ALAC/AAC) streaming session.</summary>
    StreamingAudio,
}

/// <summary>
/// Represents a single timestamped output line captured from <c>uxplay-windows.exe</c>.
/// </summary>
/// <param name="Timestamp">Local timestamp when the line was captured.</param>
/// <param name="Stream">Origin stream label (<c>"stdout"</c>, <c>"stderr"</c>, or <c>"log"</c>).</param>
/// <param name="Message">Cleaned single-line message content.</param>
public sealed record UxPlayLogEntry(
    DateTimeOffset Timestamp,
    string Stream,
    string Message)
{
    /// <summary>
    /// Formats the log entry as a compact human-readable line (<c>[HH:mm:ss] Message</c>).
    /// </summary>
    /// <returns>Formatted log line.</returns>
    public string FormatLine() =>
        $"[{Timestamp.ToLocalTime().ToString("HH:mm:ss", CultureInfo.InvariantCulture)}] {Message}";
}

/// <summary>
/// Result of checking GitHub Releases for a newer version of UxPlay Control.
/// </summary>
/// <param name="IsUpdateAvailable">Whether a newer stable release exists on GitHub.</param>
/// <param name="CurrentVersion">Currently running application version string.</param>
/// <param name="LatestTag">Latest GitHub release tag when available.</param>
/// <param name="ReleaseUrl">Browser URL to the latest GitHub release page.</param>
/// <param name="ReleaseTitle">Display name of the latest release.</param>
public sealed record UpdateCheckResult(
    bool IsUpdateAvailable,
    string CurrentVersion,
    string? LatestTag,
    string? ReleaseUrl,
    string? ReleaseTitle)
{
    /// <summary>
    /// Creates a result representing no available update or an offline/skipped check.
    /// </summary>
    /// <param name="currentVersion">Current application version string.</param>
    /// <param name="latestTag">Optional latest checked tag.</param>
    /// <returns>A non-update <see cref="UpdateCheckResult"/>.</returns>
    public static UpdateCheckResult UpToDateOrUnavailable(string currentVersion, string? latestTag = null) =>
        new(false, currentVersion, latestTag, null, null);
}
