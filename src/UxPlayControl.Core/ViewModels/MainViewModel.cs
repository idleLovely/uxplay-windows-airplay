using UxPlayControl.Core.Abstractions;
using UxPlayControl.Core.Localization;
using UxPlayControl.Core.Models;
using UxPlayControl.Core.Mvvm;
using UxPlayControl.Core.Services;

namespace UxPlayControl.Core.ViewModels;

/// <summary>
/// Primary MVVM view-model orchestrating receiver configuration, presets, Windows health checks,
/// desktop integration, live connection logging, and non-blocking GitHub update checks.
/// </summary>
public sealed partial class MainViewModel : ObservableObject, IDisposable
{
    /// <summary>
    /// Current UxPlay Control release version.
    /// </summary>
    public const string CurrentAppVersion = "3.0.0";

    private const string BonjourDownloadUrl = "https://bonjour.apple.com/download/";

    private readonly IArgumentsStore _argumentsStore;
    private readonly IUxPlayProcessService _processService;
    private readonly IDiagnosticsService _diagnosticsService;
    private readonly ISettingsStore _settingsStore;
    private readonly IStartupRegistrationService _startupService;
    private readonly IUpdateCheckerService _updateChecker;
    private readonly IPlatformInteractionService _platform;
    private readonly Action<Action> _uiDispatcher;
    private readonly LogRingBuffer _logBuffer;

    private DiagnosticSnapshot? _lastSnapshot;
    private AppSettings _appSettings = AppSettings.Default;
    private bool _suppressFormSync = true;
    private bool _suppressPreferencePersistence = true;
    private bool _disposed;

    private string _language = "en";
    private bool _isBusy;
    private bool _isUxPlayRunning;
    private string? _executablePath;
    private ReceiverConnectionState _connectionState = ReceiverConnectionState.Stopped;

    private CheckSeverity _bonjourSeverity = CheckSeverity.Warning;
    private string _bonjourDetail = "Checking...";
    private CheckSeverity _firewallSeverity = CheckSeverity.Warning;
    private string _firewallDetail = "Checking...";
    private CheckSeverity _networkSeverity = CheckSeverity.Warning;
    private string _networkDetail = "Checking...";
    private bool _showGetBonjour;
    private bool _showAutoFix;

    private bool _minimizeToTrayOnClose = true;
    private bool _launchAtStartup;

    private bool _isLogDrawerOpen;
    private string _logText = string.Empty;
    private int _logLineCount;

    private bool _hasUpdateAvailable;
    private string? _latestUpdateTag;
    private string? _updateReleaseUrl;

    private string _feedbackMessage = string.Empty;
    private bool _isErrorFeedback;

    /// <summary>
    /// Initializes a new instance of <see cref="MainViewModel"/> with injected services.
    /// </summary>
    public MainViewModel(
        IArgumentsStore argumentsStore,
        IUxPlayProcessService processService,
        IDiagnosticsService diagnosticsService,
        ISettingsStore settingsStore,
        IStartupRegistrationService startupService,
        IUpdateCheckerService updateChecker,
        IPlatformInteractionService platform,
        Action<Action>? uiDispatcher = null,
        int logCapacity = 500)
    {
        _argumentsStore = argumentsStore ?? throw new ArgumentNullException(nameof(argumentsStore));
        _processService = processService ?? throw new ArgumentNullException(nameof(processService));
        _diagnosticsService = diagnosticsService ?? throw new ArgumentNullException(nameof(diagnosticsService));
        _settingsStore = settingsStore ?? throw new ArgumentNullException(nameof(settingsStore));
        _startupService = startupService ?? throw new ArgumentNullException(nameof(startupService));
        _updateChecker = updateChecker ?? throw new ArgumentNullException(nameof(updateChecker));
        _platform = platform ?? throw new ArgumentNullException(nameof(platform));
        _uiDispatcher = uiDispatcher ?? (action => action());
        _logBuffer = new LogRingBuffer(logCapacity);

        _appSettings = _settingsStore.Load();
        _language = AppLocalizer.NormalizeLanguage(_appSettings.Language);
        _minimizeToTrayOnClose = _appSettings.MinimizeToTrayOnClose;
        _isLogDrawerOpen = _appSettings.IsLogDrawerOpen;

        Presets = UxPlayPresets.All
            .Select(p => new PresetItemViewModel(p, ApplyPresetById, _language))
            .ToList();

        InitializeCommands();

        _processService.LogReceived += OnProcessLogReceived;
        _processService.RunningStateChanged += OnProcessRunningStateChanged;

        _bonjourDetail = AppLocalizer.Get("Checking", _language);
        _firewallDetail = AppLocalizer.Get("Checking", _language);
        _networkDetail = AppLocalizer.Get("Checking", _language);
        _logText = AppLocalizer.Get("LogEmpty", _language);
    }

    /// <summary>
    /// Raised whenever tray-relevant state (language, running status, active preset) changes.
    /// </summary>
    public event EventHandler? TrayStateChanged;

    /// <summary>Gets the version badge text shown in the header.</summary>
    public string VersionBadgeText => "v3.0";

    /// <summary>Gets the active two-letter language code (<c>"en"</c> or <c>"ar"</c>).</summary>
    public string Language => _language;

    /// <summary>Gets a value indicating whether Right-To-Left layout direction is active.</summary>
    public bool IsRtl => AppLocalizer.IsArabic(_language);

    /// <summary>Gets the label for the header language toggle button.</summary>
    public string LanguageToggleLabel => IsRtl ? "English" : "العربية";

    /// <summary>Gets a value indicating whether an async operation is currently busy.</summary>
    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (SetProperty(ref _isBusy, value))
            {
                NotifyAllCommandsCanExecuteChanged();
            }
        }
    }

    /// <summary>Gets a value indicating whether <c>uxplay-windows.exe</c> is currently running.</summary>
    public bool IsUxPlayRunning => _isUxPlayRunning;

    /// <summary>Gets a value indicating whether <c>uxplay-windows.exe</c> has been located.</summary>
    public bool HasExecutable => !string.IsNullOrWhiteSpace(_executablePath);

    /// <summary>Gets the localized Start / Stop primary action button text.</summary>
    public string StartStopButtonText =>
        AppLocalizer.Get(_isUxPlayRunning ? "Stop" : "Start", _language);

    /// <summary>Gets the localized header runtime and connection summary.</summary>
    public string RuntimeStatusText =>
        AppLocalizer.FormatRuntimeStatus(_isUxPlayRunning, _connectionState, _language);

    /// <summary>Gets the display text for the executable path in the footer.</summary>
    public string ExecutableDisplayText =>
        HasExecutable ? _executablePath! : AppLocalizer.Get("ExeNotLocated", _language);

    /// <summary>Gets the tooltip for the executable path in the footer.</summary>
    public string ExecutableTooltip =>
        HasExecutable ? _executablePath! : AppLocalizer.Get("ExeLocateHint", _language);

    /// <summary>Gets the Bonjour health severity.</summary>
    public CheckSeverity BonjourSeverity { get => _bonjourSeverity; private set => SetProperty(ref _bonjourSeverity, value); }

    /// <summary>Gets the localized Bonjour health detail.</summary>
    public string BonjourDetail { get => _bonjourDetail; private set => SetProperty(ref _bonjourDetail, value); }

    /// <summary>Gets the Windows Firewall health severity.</summary>
    public CheckSeverity FirewallSeverity { get => _firewallSeverity; private set => SetProperty(ref _firewallSeverity, value); }

    /// <summary>Gets the localized Windows Firewall health detail.</summary>
    public string FirewallDetail { get => _firewallDetail; private set => SetProperty(ref _firewallDetail, value); }

    /// <summary>Gets the Network Profile health severity.</summary>
    public CheckSeverity NetworkSeverity { get => _networkSeverity; private set => SetProperty(ref _networkSeverity, value); }

    /// <summary>Gets the localized Network Profile health detail.</summary>
    public string NetworkDetail { get => _networkDetail; private set => SetProperty(ref _networkDetail, value); }

    /// <summary>Gets a value indicating whether the Get Bonjour download button should be shown.</summary>
    public bool ShowGetBonjour { get => _showGetBonjour; private set => SetProperty(ref _showGetBonjour, value); }

    /// <summary>Gets a value indicating whether the Auto-Fix (Admin) button should be shown.</summary>
    public bool ShowAutoFix { get => _showAutoFix; private set => SetProperty(ref _showAutoFix, value); }

    /// <summary>Gets or sets whether closing the main window hides to the system tray.</summary>
    public bool MinimizeToTrayOnClose
    {
        get => _minimizeToTrayOnClose;
        set
        {
            if (SetProperty(ref _minimizeToTrayOnClose, value) && !_suppressPreferencePersistence)
            {
                PersistSettings();
            }
        }
    }

    /// <summary>Gets or sets whether UxPlay Control starts automatically with Windows.</summary>
    public bool LaunchAtStartup
    {
        get => _launchAtStartup;
        set
        {
            if (SetProperty(ref _launchAtStartup, value) && !_suppressPreferencePersistence)
            {
                try
                {
                    _startupService.SetEnabled(value);
                }
                catch (Exception ex)
                {
                    _launchAtStartup = !value;
                    OnPropertyChanged();
                    SetFeedback(ex.Message, isError: true);
                }
            }
        }
    }

    /// <summary>Gets the built-in 1-click preset chips.</summary>
    public IReadOnlyList<PresetItemViewModel> Presets { get; }

    /// <summary>Gets or sets whether the collapsible live activity log drawer is open.</summary>
    public bool IsLogDrawerOpen
    {
        get => _isLogDrawerOpen;
        set
        {
            if (SetProperty(ref _isLogDrawerOpen, value) && !_suppressPreferencePersistence)
            {
                PersistSettings();
            }
        }
    }

    /// <summary>Gets the live AirPlay session state.</summary>
    public ReceiverConnectionState ConnectionState => _connectionState;

    /// <summary>Gets the localized short connection badge text for the log drawer header.</summary>
    public string ConnectionBadgeText => AppLocalizer.FormatConnectionBadge(_connectionState, _language);

    /// <summary>Gets the formatted log text shown inside the activity drawer.</summary>
    public string LogText { get => _logText; private set => SetProperty(ref _logText, value); }

    /// <summary>Gets the count of buffered log lines.</summary>
    public int LogLineCount { get => _logLineCount; private set => SetProperty(ref _logLineCount, value); }

    /// <summary>Gets a value indicating whether a newer GitHub release is available.</summary>
    public bool HasUpdateAvailable { get => _hasUpdateAvailable; private set => SetProperty(ref _hasUpdateAvailable, value); }

    /// <summary>Gets the localized update badge text.</summary>
    public string UpdateBadgeText =>
        _hasUpdateAvailable && !string.IsNullOrWhiteSpace(_latestUpdateTag)
            ? AppLocalizer.Get("UpdateAvailableBadge", _language, _latestUpdateTag)
            : string.Empty;

    /// <summary>Gets the current footer feedback message.</summary>
    public string FeedbackMessage { get => _feedbackMessage; private set => SetProperty(ref _feedbackMessage, value); }

    /// <summary>Gets a value indicating whether <see cref="FeedbackMessage"/> represents an error.</summary>
    public bool IsErrorFeedback { get => _isErrorFeedback; private set => SetProperty(ref _isErrorFeedback, value); }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _processService.LogReceived -= OnProcessLogReceived;
        _processService.RunningStateChanged -= OnProcessRunningStateChanged;
    }
}
