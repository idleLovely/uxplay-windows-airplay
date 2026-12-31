using System.Text;
using UxPlayControl.Core.Localization;
using UxPlayControl.Core.Models;
using UxPlayControl.Core.Mvvm;
using UxPlayControl.Core.Services;

namespace UxPlayControl.Core.ViewModels;

public sealed partial class MainViewModel
{
    /// <summary>Gets the command to toggle English LTR and Arabic RTL instantaneously.</summary>
    public RelayCommand ToggleLanguageCommand { get; private set; } = null!;

    /// <summary>Gets the command to start or stop <c>uxplay-windows.exe</c>.</summary>
    public AsyncRelayCommand ToggleStartStopCommand { get; private set; } = null!;

    /// <summary>Gets the command to restart <c>uxplay-windows.exe</c>.</summary>
    public AsyncRelayCommand RestartCommand { get; private set; } = null!;

    /// <summary>Gets the command to refresh Windows prerequisite checks.</summary>
    public AsyncRelayCommand RefreshDiagnosticsCommand { get; private set; } = null!;

    /// <summary>Gets the command to launch elevated prerequisite repair.</summary>
    public AsyncRelayCommand AutoFixCommand { get; private set; } = null!;

    /// <summary>Gets the command to open Apple's Bonjour download page.</summary>
    public RelayCommand OpenBonjourDownloadCommand { get; private set; } = null!;

    /// <summary>Gets the command to apply a 1-click preset by ID.</summary>
    public RelayCommand<string> ApplyPresetCommand { get; private set; } = null!;

    /// <summary>Gets the command to locate <c>uxplay-windows.exe</c>.</summary>
    public AsyncRelayCommand LocateExecutableCommand { get; private set; } = null!;

    /// <summary>Gets the command to save <c>arguments.txt</c>.</summary>
    public AsyncRelayCommand SaveCommand { get; private set; } = null!;

    /// <summary>Gets the command to save <c>arguments.txt</c> and restart the receiver.</summary>
    public AsyncRelayCommand SaveAndRestartCommand { get; private set; } = null!;

    /// <summary>Gets the command to copy buffered logs to the clipboard.</summary>
    public RelayCommand CopyLogCommand { get; private set; } = null!;

    /// <summary>Gets the command to export buffered logs to a file.</summary>
    public AsyncRelayCommand SaveLogCommand { get; private set; } = null!;

    /// <summary>Gets the command to clear the live activity log buffer.</summary>
    public RelayCommand ClearLogCommand { get; private set; } = null!;

    /// <summary>Gets the command to open the latest GitHub Release in the default browser.</summary>
    public RelayCommand OpenUpdateReleaseCommand { get; private set; } = null!;

    /// <summary>
    /// Loads initial options, startup registration, system diagnostics, and kicks off a non-blocking update check.
    /// </summary>
    public async Task InitializeAsync()
    {
        _platform.ApplyLanguage(_language);

        _suppressPreferencePersistence = true;
        try
        {
            LaunchAtStartup = _startupService.IsEnabled();
        }
        finally
        {
            _suppressPreferencePersistence = false;
        }

        try
        {
            UxPlayOptions options = await _argumentsStore.LoadAsync().ConfigureAwait(true);
            PopulateFromOptions(options);
        }
        catch (Exception ex)
        {
            _suppressFormSync = false;
            UpdatePreviewAndPresetState();
            SetFeedback(ex.Message, isError: true);
        }

        await RefreshDiagnosticsCoreAsync().ConfigureAwait(true);
        _ = CheckUpdatesInBackgroundAsync();
    }

    /// <summary>
    /// Applies a preset, saves <c>arguments.txt</c>, and restarts the receiver if currently running (used by Tray menu).
    /// </summary>
    /// <param name="presetId">Preset identifier.</param>
    public async Task ApplyPresetFromTrayAsync(string presetId)
    {
        ApplyPresetById(presetId);
        await SaveOptionsCoreAsync(restartAfterSave: _isUxPlayRunning && HasExecutable).ConfigureAwait(true);
    }

    private void InitializeCommands()
    {
        ToggleLanguageCommand = new RelayCommand(ToggleLanguage);
        ToggleStartStopCommand = new AsyncRelayCommand(ToggleStartStopAsync, () => !IsBusy && (HasExecutable || _isUxPlayRunning));
        RestartCommand = new AsyncRelayCommand(RestartReceiverAsync, () => !IsBusy && HasExecutable);
        RefreshDiagnosticsCommand = new AsyncRelayCommand(RefreshWithFeedbackAsync, () => !IsBusy);
        AutoFixCommand = new AsyncRelayCommand(RunAutoFixAsync, () => !IsBusy && ShowAutoFix);
        OpenBonjourDownloadCommand = new RelayCommand(() => _platform.OpenExternalUrl(BonjourDownloadUrl));
        ApplyPresetCommand = new RelayCommand<string>(id => { if (!string.IsNullOrWhiteSpace(id)) ApplyPresetById(id); });
        LocateExecutableCommand = new AsyncRelayCommand(LocateExecutableAsync, () => !IsBusy);
        SaveCommand = new AsyncRelayCommand(() => SaveOptionsCoreAsync(restartAfterSave: false), () => !IsBusy);
        SaveAndRestartCommand = new AsyncRelayCommand(() => SaveOptionsCoreAsync(restartAfterSave: true), () => !IsBusy && HasExecutable);
        CopyLogCommand = new RelayCommand(CopyLog);
        SaveLogCommand = new AsyncRelayCommand(SaveLogAsync);
        ClearLogCommand = new RelayCommand(ClearLog);
        OpenUpdateReleaseCommand = new RelayCommand(() =>
        {
            if (!string.IsNullOrWhiteSpace(_updateReleaseUrl)) _platform.OpenExternalUrl(_updateReleaseUrl);
        });
    }

    private void ToggleLanguage()
    {
        _language = IsRtl ? "en" : "ar";
        _platform.ApplyLanguage(_language);
        PersistSettings();

        foreach (PresetItemViewModel presetVm in Presets) presetVm.UpdateLanguage(_language);

        if (_lastSnapshot is not null)
        {
            ApplySnapshotStrings(_lastSnapshot);
        }
        else
        {
            BonjourDetail = AppLocalizer.Get("Checking", _language);
            FirewallDetail = AppLocalizer.Get("Checking", _language);
            NetworkDetail = AppLocalizer.Get("Checking", _language);
        }

        if (_logBuffer.Count == 0) LogText = AppLocalizer.Get("LogEmpty", _language);

        OnPropertyChanged(nameof(Language));
        OnPropertyChanged(nameof(IsRtl));
        OnPropertyChanged(nameof(LanguageToggleLabel));
        OnPropertyChanged(nameof(StartStopButtonText));
        OnPropertyChanged(nameof(RuntimeStatusText));
        OnPropertyChanged(nameof(ConnectionBadgeText));
        OnPropertyChanged(nameof(ExecutableDisplayText));
        OnPropertyChanged(nameof(ExecutableTooltip));
        OnPropertyChanged(nameof(UpdateBadgeText));
        TrayStateChanged?.Invoke(this, EventArgs.Empty);
    }

    private async Task RefreshWithFeedbackAsync()
    {
        SetFeedback(AppLocalizer.Get("RefreshingChecks", _language));
        await RefreshDiagnosticsCoreAsync().ConfigureAwait(true);
        SetFeedback(AppLocalizer.Get("StatusUpdated", _language));
    }

    private async Task RefreshDiagnosticsCoreAsync()
    {
        IsBusy = true;
        try
        {
            DiagnosticSnapshot snapshot = await _diagnosticsService.InspectAsync().ConfigureAwait(true);
            _lastSnapshot = snapshot;
            ApplySnapshot(snapshot);
        }
        catch (Exception ex)
        {
            SetFeedback(ex.Message, isError: true);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void ApplySnapshot(DiagnosticSnapshot snapshot)
    {
        BonjourSeverity = snapshot.BonjourCheck.Severity;
        FirewallSeverity = snapshot.FirewallCheck.Severity;
        NetworkSeverity = snapshot.NetworkCheck.Severity;
        ShowGetBonjour = snapshot.Bonjour == BonjourState.NotInstalled;
        ShowAutoFix = snapshot.HasAutoFixableIssues;

        _executablePath = snapshot.ExecutablePath;
        _isUxPlayRunning = snapshot.IsUxPlayRunning;
        _connectionState = ConnectionStateParser.InferNextState(_connectionState, null, _isUxPlayRunning);

        ApplySnapshotStrings(snapshot);

        OnPropertyChanged(nameof(IsUxPlayRunning));
        OnPropertyChanged(nameof(HasExecutable));
        OnPropertyChanged(nameof(StartStopButtonText));
        OnPropertyChanged(nameof(RuntimeStatusText));
        OnPropertyChanged(nameof(ConnectionState));
        OnPropertyChanged(nameof(ConnectionBadgeText));
        OnPropertyChanged(nameof(ExecutableDisplayText));
        OnPropertyChanged(nameof(ExecutableTooltip));
        NotifyAllCommandsCanExecuteChanged();
        TrayStateChanged?.Invoke(this, EventArgs.Empty);
    }

    private void ApplySnapshotStrings(DiagnosticSnapshot snapshot)
    {
        BonjourDetail = AppLocalizer.FormatHealthDetail(snapshot.BonjourCheck, _language);
        FirewallDetail = AppLocalizer.FormatHealthDetail(snapshot.FirewallCheck, _language);
        NetworkDetail = AppLocalizer.FormatHealthDetail(snapshot.NetworkCheck, _language);
    }

    private async Task RunAutoFixAsync()
    {
        if (_lastSnapshot is null) return;

        IsBusy = true;
        SetFeedback(AppLocalizer.Get("RunningAutoFix", _language));
        try
        {
            (bool ok, string msg) = await _diagnosticsService.RunAutoFixAsync(_lastSnapshot).ConfigureAwait(true);
            SetFeedback(msg, isError: !ok);
            await RefreshDiagnosticsCoreAsync().ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            SetFeedback(ex.Message, isError: true);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task ToggleStartStopAsync()
    {
        IsBusy = true;
        try
        {
            if (_isUxPlayRunning)
            {
                await _processService.StopAsync().ConfigureAwait(true);
                SetFeedback(AppLocalizer.Get("ReceiverStopped", _language));
            }
            else if (!string.IsNullOrWhiteSpace(_executablePath))
            {
                _processService.Start(_executablePath);
                SetFeedback(AppLocalizer.Get("ReceiverStarted", _language));
            }

            await RefreshDiagnosticsCoreAsync().ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            SetFeedback(ex.Message, isError: true);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task RestartReceiverAsync()
    {
        if (string.IsNullOrWhiteSpace(_executablePath))
        {
            SetFeedback(AppLocalizer.Get("LocateFirst", _language), isError: true);
            return;
        }

        IsBusy = true;
        try
        {
            await _processService.RestartAsync(_executablePath).ConfigureAwait(true);
            SetFeedback(AppLocalizer.Get("ReceiverRestarted", _language));
            await RefreshDiagnosticsCoreAsync().ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            SetFeedback(ex.Message, isError: true);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task SaveOptionsCoreAsync(bool restartAfterSave)
    {
        UxPlayOptions options = BuildCurrentOptions();
        string? error = ArgumentsSerializer.Validate(options, _language);
        if (error is not null)
        {
            SetFeedback(error, isError: true);
            return;
        }

        IsBusy = true;
        try
        {
            string savedPath = await _argumentsStore.SaveAsync(options).ConfigureAwait(true);
            if (restartAfterSave && !string.IsNullOrWhiteSpace(_executablePath))
            {
                await _processService.RestartAsync(_executablePath).ConfigureAwait(true);
                SetFeedback(AppLocalizer.Get("SavedAndRestarted", _language));
                await RefreshDiagnosticsCoreAsync().ConfigureAwait(true);
            }
            else
            {
                SetFeedback(AppLocalizer.Get("SavedArgs", _language, Path.GetFileName(savedPath)));
            }
        }
        catch (UnauthorizedAccessException)
        {
            SetFeedback(AppLocalizer.Get("AdminDeniedProgramData", _language), isError: true);
        }
        catch (Exception ex)
        {
            SetFeedback(ex.Message, isError: true);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task LocateExecutableAsync()
    {
        string? selected = _platform.PromptLocateExecutable();
        if (string.IsNullOrWhiteSpace(selected)) return;

        _processService.SaveExecutablePath(selected);
        _appSettings = _appSettings with { UxPlayExecutablePath = selected };
        PersistSettings();
        SetFeedback(AppLocalizer.Get("SavedExeLocation", _language));
        await RefreshDiagnosticsCoreAsync().ConfigureAwait(true);
    }

    private void CopyLog()
    {
        _platform.CopyToClipboard(_logBuffer.FormatAll());
        SetFeedback(AppLocalizer.Get("LogCopied", _language));
    }

    private async Task SaveLogAsync()
    {
        string? targetPath = _platform.PromptSaveLogFile($"uxplay-activity-{DateTime.Now:yyyyMMdd-HHmmss}.log");
        if (string.IsNullOrWhiteSpace(targetPath)) return;

        await File.WriteAllTextAsync(targetPath, _logBuffer.FormatAll(), new UTF8Encoding(false)).ConfigureAwait(true);
        SetFeedback(AppLocalizer.Get("LogSaved", _language, Path.GetFileName(targetPath)));
    }

    private void ClearLog()
    {
        _logBuffer.Clear();
        LogLineCount = 0;
        LogText = AppLocalizer.Get("LogEmpty", _language);
        SetFeedback(AppLocalizer.Get("LogCleared", _language));
    }

    private void OnProcessLogReceived(object? sender, UxPlayLogEntry entry)
    {
        if (!_logBuffer.Append(entry)) return;

        string formatted = _logBuffer.FormatAll();
        int count = _logBuffer.Count;

        _uiDispatcher(() =>
        {
            LogLineCount = count;
            LogText = formatted;
            ReceiverConnectionState next = ConnectionStateParser.InferNextState(_connectionState, entry.Message, true);
            if (next != _connectionState)
            {
                _connectionState = next;
                OnPropertyChanged(nameof(ConnectionState));
                OnPropertyChanged(nameof(ConnectionBadgeText));
                OnPropertyChanged(nameof(RuntimeStatusText));
                TrayStateChanged?.Invoke(this, EventArgs.Empty);
            }
        });
    }

    private void OnProcessRunningStateChanged(object? sender, bool running)
    {
        _uiDispatcher(() =>
        {
            _isUxPlayRunning = running;
            _connectionState = ConnectionStateParser.InferNextState(_connectionState, null, running);
            OnPropertyChanged(nameof(IsUxPlayRunning));
            OnPropertyChanged(nameof(StartStopButtonText));
            OnPropertyChanged(nameof(RuntimeStatusText));
            OnPropertyChanged(nameof(ConnectionState));
            OnPropertyChanged(nameof(ConnectionBadgeText));
            NotifyAllCommandsCanExecuteChanged();
            TrayStateChanged?.Invoke(this, EventArgs.Empty);
        });
    }

    private async Task CheckUpdatesInBackgroundAsync()
    {
        UpdateCheckResult result = await _updateChecker.CheckForUpdatesAsync(CurrentAppVersion).ConfigureAwait(false);
        if (!result.IsUpdateAvailable) return;

        _uiDispatcher(() =>
        {
            _latestUpdateTag = result.LatestTag;
            _updateReleaseUrl = result.ReleaseUrl;
            HasUpdateAvailable = true;
            OnPropertyChanged(nameof(UpdateBadgeText));
        });
    }

    private void PersistSettings()
    {
        _appSettings = _appSettings with
        {
            Language = _language,
            MinimizeToTrayOnClose = _minimizeToTrayOnClose,
            IsLogDrawerOpen = _isLogDrawerOpen,
        };
        _settingsStore.Save(_appSettings);
    }

    private void SetFeedback(string message, bool isError = false)
    {
        FeedbackMessage = message;
        IsErrorFeedback = isError;
    }

    private void NotifyAllCommandsCanExecuteChanged()
    {
        ToggleStartStopCommand.NotifyCanExecuteChanged();
        RestartCommand.NotifyCanExecuteChanged();
        RefreshDiagnosticsCommand.NotifyCanExecuteChanged();
        AutoFixCommand.NotifyCanExecuteChanged();
        LocateExecutableCommand.NotifyCanExecuteChanged();
        SaveCommand.NotifyCanExecuteChanged();
        SaveAndRestartCommand.NotifyCanExecuteChanged();
    }
}
