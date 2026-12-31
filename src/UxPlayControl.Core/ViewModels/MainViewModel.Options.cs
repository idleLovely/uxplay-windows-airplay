using UxPlayControl.Core.Localization;
using UxPlayControl.Core.Models;
using UxPlayControl.Core.Services;

namespace UxPlayControl.Core.ViewModels;

public sealed partial class MainViewModel
{
    private string _deviceName = "uxplay-windows";
    private bool _hideHostname = true;
    private string _resolution = string.Empty;
    private string _audioLatency = string.Empty;
    private string _maxFps = string.Empty;
    private bool _enableHevc4K;
    private bool _fullscreen;
    private bool _requirePin;
    private string _fixedPin = string.Empty;
    private bool _keepClientRegister;
    private string _clientRegisterPath = string.Empty;
    private string _rotation = string.Empty;
    private string _flip = string.Empty;
    private string _vsync = string.Empty;
    private bool _forceSoftwareDecode;
    private bool _noHold;
    private string _resetTimeout = string.Empty;
    private string _videoSink = string.Empty;
    private string _extraArguments = string.Empty;
    private string _preservedComments = string.Empty;

    private string _argumentsPathHint = "%APPDATA%\\leapbtw\\uxplay-windows\\arguments.txt";
    private string _argumentsPreview = string.Empty;
    private string? _activePresetId;

    /// <summary>Gets the identifier of the currently active preset, if options match one.</summary>
    public string? ActivePresetId => _activePresetId;

    /// <summary>Gets or sets the AirPlay receiver display name (<c>-n</c>).</summary>
    public string DeviceName { get => _deviceName; set { if (SetProperty(ref _deviceName, value)) OnFormOptionChanged(); } }

    /// <summary>Gets or sets whether <c>@hostname</c> is hidden (<c>-nh</c>).</summary>
    public bool HideHostname { get => _hideHostname; set { if (SetProperty(ref _hideHostname, value)) OnFormOptionChanged(); } }

    /// <summary>Gets or sets the requested resolution (<c>-s</c>).</summary>
    public string Resolution { get => _resolution; set { if (SetProperty(ref _resolution, NormalizeResolutionInput(value))) OnFormOptionChanged(); } }

    /// <summary>Gets or sets the audio latency in seconds (<c>-al</c>).</summary>
    public string AudioLatency { get => _audioLatency; set { if (SetProperty(ref _audioLatency, value)) OnFormOptionChanged(); } }

    /// <summary>Gets or sets the maximum streaming frame rate (<c>-fps</c>).</summary>
    public string MaxFps { get => _maxFps; set { if (SetProperty(ref _maxFps, value)) OnFormOptionChanged(); } }

    /// <summary>Gets or sets whether HEVC / 4K streaming is enabled (<c>-h265</c>).</summary>
    public bool EnableHevc4K { get => _enableHevc4K; set { if (SetProperty(ref _enableHevc4K, value)) OnFormOptionChanged(); } }

    /// <summary>Gets or sets whether fullscreen playback is enabled (<c>-fs</c>).</summary>
    public bool Fullscreen { get => _fullscreen; set { if (SetProperty(ref _fullscreen, value)) OnFormOptionChanged(); } }

    /// <summary>Gets or sets whether PIN authentication is required (<c>-pin</c>).</summary>
    public bool RequirePin { get => _requirePin; set { if (SetProperty(ref _requirePin, value)) OnFormOptionChanged(); } }

    /// <summary>Gets or sets an optional fixed 4-digit PIN (<c>-pinXXXX</c>).</summary>
    public string FixedPin { get => _fixedPin; set { if (SetProperty(ref _fixedPin, value)) OnFormOptionChanged(); } }

    /// <summary>Gets or sets whether verified PIN clients are remembered (<c>-reg</c>).</summary>
    public bool KeepClientRegister { get => _keepClientRegister; set { if (SetProperty(ref _keepClientRegister, value)) OnFormOptionChanged(); } }

    /// <summary>Gets or sets the 90-degree rotation (<c>""</c>, <c>"R"</c>, or <c>"L"</c>).</summary>
    public string Rotation { get => _rotation; set { if (SetProperty(ref _rotation, value)) OnFormOptionChanged(); } }

    /// <summary>Gets or sets the flip / 180-degree inversion mode (<c>""</c>, <c>"I"</c>, <c>"H"</c>, or <c>"V"</c>).</summary>
    public string Flip { get => _flip; set { if (SetProperty(ref _flip, value)) OnFormOptionChanged(); } }

    /// <summary>Gets or sets the A/V sync argument (<c>-vsync</c>).</summary>
    public string Vsync { get => _vsync; set { if (SetProperty(ref _vsync, value)) OnFormOptionChanged(); } }

    /// <summary>Gets or sets whether software H.264 decoding (<c>-avdec</c>) is forced.</summary>
    public bool ForceSoftwareDecode { get => _forceSoftwareDecode; set { if (SetProperty(ref _forceSoftwareDecode, value)) OnFormOptionChanged(); } }

    /// <summary>Gets or sets whether new clients take over immediately (<c>-nohold</c>).</summary>
    public bool NoHold { get => _noHold; set { if (SetProperty(ref _noHold, value)) OnFormOptionChanged(); } }

    /// <summary>Gets or sets the silence reset timeout in seconds (<c>-reset</c>).</summary>
    public string ResetTimeout { get => _resetTimeout; set { if (SetProperty(ref _resetTimeout, value)) OnFormOptionChanged(); } }

    /// <summary>Gets or sets the GStreamer video sink (<c>-vs</c>).</summary>
    public string VideoSink { get => _videoSink; set { if (SetProperty(ref _videoSink, value)) OnFormOptionChanged(); } }

    /// <summary>Gets or sets custom extra UxPlay arguments preserved verbatim.</summary>
    public string ExtraArguments { get => _extraArguments; set { if (SetProperty(ref _extraArguments, value)) OnFormOptionChanged(); } }

    /// <summary>Gets the active <c>arguments.txt</c> scope display hint.</summary>
    public string ArgumentsPathHint { get => _argumentsPathHint; private set => SetProperty(ref _argumentsPathHint, value); }

    /// <summary>Gets the live serialized <c>arguments.txt</c> preview.</summary>
    public string ArgumentsPreview { get => _argumentsPreview; private set => SetProperty(ref _argumentsPreview, value); }

    /// <summary>
    /// Builds a <see cref="UxPlayOptions"/> snapshot from the current form properties.
    /// </summary>
    /// <returns>Current <see cref="UxPlayOptions"/>.</returns>
    public UxPlayOptions BuildCurrentOptions() => new()
    {
        DeviceName = _deviceName.Trim(),
        HideHostname = _hideHostname,
        Fullscreen = _fullscreen,
        EnableHevc4K = _enableHevc4K,
        RequirePin = _requirePin,
        FixedPin = _fixedPin.Trim(),
        KeepClientRegister = _keepClientRegister,
        ClientRegisterPath = _clientRegisterPath.Trim(),
        Resolution = NormalizeResolutionInput(_resolution),
        AudioLatency = _audioLatency.Trim(),
        MaxFps = _maxFps.Trim(),
        Rotation = _rotation.Trim(),
        Flip = _flip.Trim(),
        Vsync = _vsync.Trim(),
        ForceSoftwareDecode = _forceSoftwareDecode,
        NoHold = _noHold,
        ResetTimeout = _resetTimeout.Trim(),
        VideoSink = _videoSink.Trim(),
        ExtraArguments = _extraArguments.Trim(),
        PreservedComments = _preservedComments,
    };

    private void ApplyPresetById(string presetId)
    {
        UxPlayPreset? preset = UxPlayPresets.GetById(presetId);
        if (preset is null)
        {
            return;
        }

        UxPlayOptions updated = preset.ApplyTo(BuildCurrentOptions());
        PopulateFromOptions(updated);
        string title = IsRtl ? preset.DisplayNameAr : preset.DisplayNameEn;
        SetFeedback(AppLocalizer.Get("PresetApplied", _language, title));
    }

    private void PopulateFromOptions(UxPlayOptions options)
    {
        _suppressFormSync = true;
        try
        {
            DeviceName = options.DeviceName;
            HideHostname = options.HideHostname;
            Resolution = options.Resolution;
            AudioLatency = options.AudioLatency;
            MaxFps = options.MaxFps;
            EnableHevc4K = options.EnableHevc4K;
            Fullscreen = options.Fullscreen;
            RequirePin = options.RequirePin;
            FixedPin = options.FixedPin;
            KeepClientRegister = options.KeepClientRegister;
            _clientRegisterPath = options.ClientRegisterPath;
            Rotation = options.Rotation;
            Flip = options.Flip;
            Vsync = options.Vsync;
            ForceSoftwareDecode = options.ForceSoftwareDecode;
            NoHold = options.NoHold;
            ResetTimeout = options.ResetTimeout;
            VideoSink = options.VideoSink;
            ExtraArguments = options.ExtraArguments;
            _preservedComments = options.PreservedComments;

            (_, bool isMachine) = _argumentsStore.GetActivePath();
            ArgumentsPathHint = isMachine
                ? "ProgramData\\uxplay-windows\\arguments.txt"
                : "%APPDATA%\\leapbtw\\uxplay-windows\\arguments.txt";
        }
        finally
        {
            _suppressFormSync = false;
        }

        UpdatePreviewAndPresetState();
    }

    private void OnFormOptionChanged()
    {
        if (!_suppressFormSync)
        {
            UpdatePreviewAndPresetState();
        }
    }

    private void UpdatePreviewAndPresetState()
    {
        UxPlayOptions current = BuildCurrentOptions();
        ArgumentsPreview = ArgumentsSerializer.Serialize(current);

        string? matched = UxPlayPresets.DetectMatchingPresetId(current);
        _activePresetId = matched;
        foreach (PresetItemViewModel presetVm in Presets)
        {
            presetVm.IsActive = string.Equals(presetVm.Id, matched, StringComparison.OrdinalIgnoreCase);
        }

        OnPropertyChanged(nameof(ActivePresetId));
        TrayStateChanged?.Invoke(this, EventArgs.Empty);
    }

    private static string NormalizeResolutionInput(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return string.Empty;
        }

        string trimmed = raw.Trim();
        if (trimmed.StartsWith("Default", StringComparison.OrdinalIgnoreCase) ||
            trimmed.StartsWith("الافتراضي", StringComparison.OrdinalIgnoreCase))
        {
            return string.Empty;
        }

        return trimmed;
    }
}
