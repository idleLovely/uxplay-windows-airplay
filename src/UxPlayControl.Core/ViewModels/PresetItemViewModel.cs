using System.Windows.Input;
using UxPlayControl.Core.Localization;
using UxPlayControl.Core.Models;
using UxPlayControl.Core.Mvvm;

namespace UxPlayControl.Core.ViewModels;

/// <summary>
/// Observable view-model representing a 1-click preset chip in the UI and tray menu.
/// </summary>
public sealed class PresetItemViewModel : ObservableObject
{
    private readonly UxPlayPreset _preset;
    private string _title = string.Empty;
    private string _summary = string.Empty;
    private bool _isActive;

    /// <summary>
    /// Initializes a new instance of <see cref="PresetItemViewModel"/>.
    /// </summary>
    /// <param name="preset">Underlying preset definition.</param>
    /// <param name="applyAction">Callback invoked when the preset chip is clicked.</param>
    /// <param name="initialLanguage">Initial UI language code.</param>
    public PresetItemViewModel(
        UxPlayPreset preset,
        Action<string> applyAction,
        string initialLanguage = "en")
    {
        _preset = preset ?? throw new ArgumentNullException(nameof(preset));
        ArgumentNullException.ThrowIfNull(applyAction);

        ApplyCommand = new RelayCommand(() => applyAction(_preset.Id));
        UpdateLanguage(initialLanguage);
    }

    /// <summary>
    /// Gets the canonical preset identifier.
    /// </summary>
    public string Id => _preset.Id;

    /// <summary>
    /// Gets the localized preset title.
    /// </summary>
    public string Title
    {
        get => _title;
        private set => SetProperty(ref _title, value);
    }

    /// <summary>
    /// Gets the localized preset summary tooltip.
    /// </summary>
    public string Summary
    {
        get => _summary;
        private set => SetProperty(ref _summary, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether current options match this preset.
    /// </summary>
    public bool IsActive
    {
        get => _isActive;
        set => SetProperty(ref _isActive, value);
    }

    /// <summary>
    /// Gets the command that applies this preset.
    /// </summary>
    public ICommand ApplyCommand { get; }

    /// <summary>
    /// Refreshes localized title and summary strings for <paramref name="languageCode"/>.
    /// </summary>
    /// <param name="languageCode">Language code (<c>"en"</c> or <c>"ar"</c>).</param>
    public void UpdateLanguage(string languageCode)
    {
        bool ar = AppLocalizer.IsArabic(languageCode);
        Title = ar ? _preset.DisplayNameAr : _preset.DisplayNameEn;
        Summary = ar ? _preset.SummaryAr : _preset.SummaryEn;
    }
}
