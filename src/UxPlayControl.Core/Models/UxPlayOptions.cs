namespace UxPlayControl.Core.Models;

/// <summary>
/// Strongly-typed configuration options mapped to UxPlay's <c>arguments.txt</c> file.
/// </summary>
public sealed record UxPlayOptions
{
    /// <summary>
    /// Gets or sets the AirPlay receiver display name (<c>-n</c>).
    /// </summary>
    public string DeviceName { get; init; } = "uxplay-windows";

    /// <summary>
    /// Gets or sets whether to omit the <c>@hostname</c> suffix (<c>-nh</c>).
    /// </summary>
    public bool HideHostname { get; init; } = true;

    /// <summary>
    /// Gets or sets whether fullscreen playback is requested (<c>-fs</c>).
    /// </summary>
    public bool Fullscreen { get; init; }

    /// <summary>
    /// Gets or sets whether HEVC / 4K streaming is enabled (<c>-h265</c>).
    /// </summary>
    public bool EnableHevc4K { get; init; }

    /// <summary>
    /// Gets or sets whether a PIN is required to connect (<c>-pin</c>).
    /// </summary>
    public bool RequirePin { get; init; }

    /// <summary>
    /// Gets or sets the requested video resolution and refresh rate (<c>-s wxh[@r]</c>), or empty for default.
    /// </summary>
    public string Resolution { get; init; } = string.Empty;

    /// <summary>
    /// Gets or sets the audio latency in seconds (<c>-al</c>), or empty for UxPlay default (0.25s).
    /// </summary>
    public string AudioLatency { get; init; } = string.Empty;

    /// <summary>
    /// Gets or sets any additional custom UxPlay flags preserved verbatim across saves.
    /// </summary>
    public string ExtraArguments { get; init; } = string.Empty;

    /// <summary>
    /// Returns a default instance matching upstream <c>uxplay-windows</c> defaults.
    /// </summary>
    public static UxPlayOptions Default => new();
}
