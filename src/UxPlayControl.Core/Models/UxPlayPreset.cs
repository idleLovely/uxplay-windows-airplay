namespace UxPlayControl.Core.Models;

/// <summary>
/// Canonical identifiers for built-in 1-click UxPlay receiver presets.
/// </summary>
public static class PresetIds
{
    /// <summary>Balanced 1080p60 everyday mirroring.</summary>
    public const string Balanced1080p = "balanced-1080p";

    /// <summary>4K 60fps HEVC high-resolution cinema streaming.</summary>
    public const string Cinema4K = "4k-cinema";

    /// <summary>Low-latency fullscreen 1080p60 setup for responsive gaming.</summary>
    public const string LowLatencyGaming = "low-latency-gaming";

    /// <summary>Headless audio-only ALAC AirPlay receiver (<c>-vs 0 -nohold -al 0.1</c>).</summary>
    public const string AudioOnlyAlac = "audio-only-alac";

    /// <summary>PIN-protected fullscreen presentation mode (<c>-pin -fs</c>).</summary>
    public const string SecurePresentation = "secure-presentation";
}

/// <summary>
/// Describes a 1-click UxPlay configuration preset.
/// </summary>
/// <param name="Id">Unique preset identifier.</param>
/// <param name="DisplayNameEn">English display title.</param>
/// <param name="DisplayNameAr">Arabic display title.</param>
/// <param name="SummaryEn">Short English description of applied flags.</param>
/// <param name="SummaryAr">Short Arabic description of applied flags.</param>
/// <param name="ApplyTransform">Function transforming existing options while preserving user identity and custom flags.</param>
public sealed record UxPlayPreset(
    string Id,
    string DisplayNameEn,
    string DisplayNameAr,
    string SummaryEn,
    string SummaryAr,
    Func<UxPlayOptions, UxPlayOptions> ApplyTransform)
{
    /// <summary>
    /// Applies this preset on top of <paramref name="current"/> while keeping the receiver name,
    /// <c>-nh</c> preference, preserved comments, and extra custom flags intact.
    /// </summary>
    /// <param name="current">Current receiver options.</param>
    /// <returns>Updated <see cref="UxPlayOptions"/> reflecting this preset.</returns>
    public UxPlayOptions ApplyTo(UxPlayOptions current)
    {
        ArgumentNullException.ThrowIfNull(current);
        return ApplyTransform(current);
    }
}

/// <summary>
/// Built-in catalog of verified 1-click UxPlay presets.
/// </summary>
public static class UxPlayPresets
{
    /// <summary>
    /// Ordered list of all built-in 1-click presets.
    /// </summary>
    public static IReadOnlyList<UxPlayPreset> All { get; } =
    [
        new UxPlayPreset(
            PresetIds.Balanced1080p,
            "Balanced 1080p",
            "متوازن 1080p",
            "1920x1080@60 Smooth everyday mirroring",
            "1920x1080@60 انعكاس شاشة يومي متوازن",
            current => ResetPresetManagedFields(current) with
            {
                Resolution = "1920x1080@60",
            }),

        new UxPlayPreset(
            PresetIds.Cinema4K,
            "4K Cinema (HEVC)",
            "سينما 4K (HEVC)",
            "3840x2160@60 + HEVC (-h265)",
            "3840x2160@60 مع بث HEVC فائق الوضوح (-h265)",
            current => ResetPresetManagedFields(current) with
            {
                Resolution = "3840x2160@60",
                EnableHevc4K = true,
            }),

        new UxPlayPreset(
            PresetIds.LowLatencyGaming,
            "Low-Latency Gaming",
            "ألعاب باستجابة سريعة",
            "1920x1080@60 + 0.1s latency (-al 0.1) + Fullscreen (-fs)",
            "1920x1080@60 مع زمن استجابة 0.1 ثانية وشاشة كاملة",
            current => ResetPresetManagedFields(current) with
            {
                Resolution = "1920x1080@60",
                AudioLatency = "0.1",
                Fullscreen = true,
            }),

        new UxPlayPreset(
            PresetIds.AudioOnlyAlac,
            "Audio Only (ALAC)",
            "صوت فقط (ALAC)",
            "Headless audio (-vs 0) + quick client switch (-nohold) + 0.1s latency",
            "بث صوتي بدون نافذة فيديو (-vs 0) مع تبديل سريع (-nohold)",
            current => ResetPresetManagedFields(current) with
            {
                VideoSink = "0",
                NoHold = true,
                AudioLatency = "0.1",
            }),

        new UxPlayPreset(
            PresetIds.SecurePresentation,
            "Secure Presentation",
            "عرض تقديمي آمن",
            "4-digit PIN protection (-pin) + Fullscreen (-fs)",
            "حماية برمز PIN (-pin) مع وضع الشاشة الكاملة (-fs)",
            current => ResetPresetManagedFields(current) with
            {
                RequirePin = true,
                Fullscreen = true,
            }),
    ];

    /// <summary>
    /// Finds a preset by its canonical identifier.
    /// </summary>
    /// <param name="presetId">Preset identifier.</param>
    /// <returns>Matching <see cref="UxPlayPreset"/>, or <see langword="null"/> if not found.</returns>
    public static UxPlayPreset? GetById(string? presetId)
    {
        if (string.IsNullOrWhiteSpace(presetId))
        {
            return null;
        }

        return All.FirstOrDefault(p => string.Equals(p.Id, presetId, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Applies the specified preset to <paramref name="current"/>.
    /// </summary>
    /// <param name="presetId">Preset identifier.</param>
    /// <param name="current">Existing options.</param>
    /// <returns>Transformed options.</returns>
    /// <exception cref="ArgumentException">Thrown when <paramref name="presetId"/> is unknown.</exception>
    public static UxPlayOptions Apply(string presetId, UxPlayOptions current)
    {
        ArgumentNullException.ThrowIfNull(current);
        UxPlayPreset preset = GetById(presetId)
            ?? throw new ArgumentException($"Unknown preset identifier '{presetId}'.", nameof(presetId));

        return preset.ApplyTo(current);
    }

    /// <summary>
    /// Determines whether <paramref name="options"/> currently matches one of the built-in presets.
    /// </summary>
    /// <param name="options">Options to inspect.</param>
    /// <returns>The matching preset ID, or <see langword="null"/> when custom-configured.</returns>
    public static string? DetectMatchingPresetId(UxPlayOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        foreach (UxPlayPreset preset in All)
        {
            if (preset.ApplyTo(options) == options)
            {
                return preset.Id;
            }
        }

        return null;
    }

    private static UxPlayOptions ResetPresetManagedFields(UxPlayOptions current) => new()
    {
        DeviceName = current.DeviceName,
        HideHostname = current.HideHostname,
        ExtraArguments = current.ExtraArguments,
        PreservedComments = current.PreservedComments,
    };
}
