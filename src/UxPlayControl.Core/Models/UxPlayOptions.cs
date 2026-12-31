namespace UxPlayControl.Core.Models;

/// <summary>
/// Strongly-typed configuration options mapped to UxPlay's <c>arguments.txt</c> file.
/// </summary>
public sealed record UxPlayOptions
{
    /// <summary>
    /// Gets the AirPlay receiver display name (<c>-n</c>).
    /// </summary>
    public string DeviceName { get; init; } = "uxplay-windows";

    /// <summary>
    /// Gets a value indicating whether to omit the <c>@hostname</c> suffix (<c>-nh</c>).
    /// </summary>
    public bool HideHostname { get; init; } = true;

    /// <summary>
    /// Gets a value indicating whether fullscreen playback is requested (<c>-fs</c>).
    /// </summary>
    public bool Fullscreen { get; init; }

    /// <summary>
    /// Gets a value indicating whether HEVC / 4K streaming is enabled (<c>-h265</c>).
    /// </summary>
    public bool EnableHevc4K { get; init; }

    /// <summary>
    /// Gets a value indicating whether a PIN is required to connect (<c>-pin</c>).
    /// </summary>
    public bool RequirePin { get; init; }

    /// <summary>
    /// Gets an optional fixed 4-digit PIN code (<c>-pinXXXX</c>), or empty for random PIN per session.
    /// </summary>
    public string FixedPin { get; init; } = string.Empty;

    /// <summary>
    /// Gets a value indicating whether PIN-verified clients should be remembered (<c>-reg</c>).
    /// </summary>
    public bool KeepClientRegister { get; init; }

    /// <summary>
    /// Gets an optional custom register file path following <c>-reg</c>, or empty for UxPlay's default register.
    /// </summary>
    public string ClientRegisterPath { get; init; } = string.Empty;

    /// <summary>
    /// Gets the requested video resolution and refresh rate (<c>-s wxh[@r]</c>), or empty for default.
    /// </summary>
    public string Resolution { get; init; } = string.Empty;

    /// <summary>
    /// Gets the audio latency in seconds (<c>-al</c>), or empty for UxPlay default (0.25s).
    /// </summary>
    public string AudioLatency { get; init; } = string.Empty;

    /// <summary>
    /// Gets the maximum allowed streaming frame rate (<c>-fps n</c>), or empty for UxPlay default.
    /// </summary>
    public string MaxFps { get; init; } = string.Empty;

    /// <summary>
    /// Gets the 90-degree video rotation (<c>-r R</c> or <c>-r L</c>), or empty for no 90-degree rotation.
    /// </summary>
    public string Rotation { get; init; } = string.Empty;

    /// <summary>
    /// Gets the video flip or 180-degree inversion mode (<c>-f H</c>, <c>-f V</c>, or <c>-f I</c>), or empty for none.
    /// </summary>
    public string Flip { get; init; } = string.Empty;

    /// <summary>
    /// Gets the audio/video timestamp sync option (<c>-vsync</c>, <c>-vsync no</c>, or <c>-vsync ms</c>), or empty for default.
    /// </summary>
    public string Vsync { get; init; } = string.Empty;

    /// <summary>
    /// Gets a value indicating whether software H.264 decoding (<c>-avdec</c>) is forced.
    /// </summary>
    public bool ForceSoftwareDecode { get; init; }

    /// <summary>
    /// Gets a value indicating whether a new connecting client drops the active client (<c>-nohold</c>).
    /// </summary>
    public bool NoHold { get; init; }

    /// <summary>
    /// Gets the silence timeout in seconds (<c>-reset n</c>, <c>0</c> = never), or empty for default (15s).
    /// </summary>
    public string ResetTimeout { get; init; } = string.Empty;

    /// <summary>
    /// Gets the GStreamer video sink (<c>-vs sink</c>, or <c>0</c> for audio-only without video window), or empty for auto.
    /// </summary>
    public string VideoSink { get; init; } = string.Empty;

    /// <summary>
    /// Gets any additional custom UxPlay flags preserved verbatim across saves.
    /// </summary>
    public string ExtraArguments { get; init; } = string.Empty;

    /// <summary>
    /// Gets any <c>#</c> comment lines preserved from <c>arguments.txt</c>, joined with <c>\n</c>.
    /// </summary>
    public string PreservedComments { get; init; } = string.Empty;

    /// <summary>
    /// Returns a default instance matching upstream <c>uxplay-windows</c> defaults.
    /// </summary>
    public static UxPlayOptions Default => new();
}
