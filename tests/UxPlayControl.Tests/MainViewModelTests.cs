using UxPlayControl.Core.Abstractions;
using UxPlayControl.Core.Models;
using UxPlayControl.Core.ViewModels;
using Xunit;

namespace UxPlayControl.Tests;

public sealed class MainViewModelTests : IDisposable
{
    private readonly string _tempDir;
    private readonly FakeArgumentsStore _argumentsStore = new();
    private readonly FakeProcessService _processService = new();
    private readonly FakeDiagnosticsService _diagnosticsService = new();
    private readonly FakeSettingsStore _settingsStore = new();
    private readonly FakeStartupService _startupService = new();
    private readonly FakeUpdateChecker _updateChecker = new();
    private readonly FakePlatformService _platform = new();

    public MainViewModelTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "UxPlayVmTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
        _processService.Dispose();
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }

    private MainViewModel CreateViewModel() => new(
        _argumentsStore,
        _processService,
        _diagnosticsService,
        _settingsStore,
        _startupService,
        _updateChecker,
        _platform);

    [Fact]
    public async Task InitializeAsync_LoadsOptionsDiagnosticsStartupAndUpdateNotification()
    {
        _startupService.Enabled = true;
        _argumentsStore.StoredOptions = new UxPlayOptions
        {
            DeviceName = "HomeTheater",
            HideHostname = true,
            EnableHevc4K = true,
            Resolution = "3840x2160@60",
        };
        _updateChecker.NextResult = new UpdateCheckResult(
            true,
            "3.0.0",
            "v3.1.0",
            "https://github.com/idleLovely/uxplay-windows-airplay/releases/tag/v3.1.0",
            "v3.1.0");

        using MainViewModel vm = CreateViewModel();
        await vm.InitializeAsync();
        await Task.Delay(30); // Allow background update task to complete

        Assert.Equal("HomeTheater", vm.DeviceName);
        Assert.True(vm.EnableHevc4K);
        Assert.Equal(PresetIds.Cinema4K, vm.ActivePresetId);
        Assert.True(vm.LaunchAtStartup);
        Assert.True(vm.HasUpdateAvailable);
        Assert.Contains("v3.1.0", vm.UpdateBadgeText, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ToggleLanguageCommand_SwitchesBetweenEnglishLtrAndArabicRtlAndPersists()
    {
        using MainViewModel vm = CreateViewModel();
        await vm.InitializeAsync();

        Assert.Equal("en", vm.Language);
        Assert.False(vm.IsRtl);

        vm.ToggleLanguageCommand.Execute(null);

        Assert.Equal("ar", vm.Language);
        Assert.True(vm.IsRtl);
        Assert.Equal("ar", _platform.LastAppliedLanguage);
        Assert.Equal("ar", _settingsStore.Current.Language);
        Assert.Equal("English", vm.LanguageToggleLabel);

        vm.ToggleLanguageCommand.Execute(null);

        Assert.Equal("en", vm.Language);
        Assert.False(vm.IsRtl);
        Assert.Equal("العربية", vm.LanguageToggleLabel);
    }

    [Fact]
    public async Task ApplyPresetCommand_UpdatesFormFieldsPreviewAndActiveChip()
    {
        using MainViewModel vm = CreateViewModel();
        await vm.InitializeAsync();
        vm.DeviceName = "MyGamingPC";

        vm.ApplyPresetCommand.Execute(PresetIds.LowLatencyGaming);

        Assert.Equal("MyGamingPC", vm.DeviceName);
        Assert.Equal("1920x1080@60", vm.Resolution);
        Assert.Equal("0.1", vm.AudioLatency);
        Assert.True(vm.Fullscreen);
        Assert.Equal(PresetIds.LowLatencyGaming, vm.ActivePresetId);
        Assert.Contains("-al 0.1", vm.ArgumentsPreview, StringComparison.Ordinal);
        Assert.True(vm.Presets.Single(p => p.Id == PresetIds.LowLatencyGaming).IsActive);
    }

    [Fact]
    public async Task SaveCommand_ValidOptions_PersistsToArgumentsStore()
    {
        using MainViewModel vm = CreateViewModel();
        await vm.InitializeAsync();
        vm.DeviceName = "StudioReceiver";
        vm.Rotation = "R";
        vm.MaxFps = "60";

        await vm.SaveCommand.ExecuteAsync();

        Assert.False(vm.IsErrorFeedback);
        Assert.Equal("StudioReceiver", _argumentsStore.StoredOptions.DeviceName);
        Assert.Equal("R", _argumentsStore.StoredOptions.Rotation);
        Assert.Equal("60", _argumentsStore.StoredOptions.MaxFps);
    }

    [Fact]
    public async Task SaveCommand_InvalidOptions_BlocksSaveAndShowsError()
    {
        using MainViewModel vm = CreateViewModel();
        await vm.InitializeAsync();
        vm.Resolution = "bad-res";

        await vm.SaveCommand.ExecuteAsync();

        Assert.True(vm.IsErrorFeedback);
        Assert.Equal(0, _argumentsStore.SaveCallCount);
    }

    [Fact]
    public async Task SaveAndRestartCommand_SavesOptionsAndRestartsProcess()
    {
        using MainViewModel vm = CreateViewModel();
        await vm.InitializeAsync();
        vm.Fullscreen = true;

        await vm.SaveAndRestartCommand.ExecuteAsync();

        Assert.Equal(1, _argumentsStore.SaveCallCount);
        Assert.Equal(1, _processService.RestartCount);
        Assert.False(vm.IsErrorFeedback);
    }

    [Fact]
    public async Task ToggleStartStopCommand_StartsWhenStoppedAndStopsWhenRunning()
    {
        _diagnosticsService.IsRunning = false;
        using MainViewModel vm = CreateViewModel();
        await vm.InitializeAsync();

        Assert.False(vm.IsUxPlayRunning);
        _diagnosticsService.IsRunning = true;
        await vm.ToggleStartStopCommand.ExecuteAsync();
        Assert.Equal(1, _processService.StartCount);
        Assert.True(vm.IsUxPlayRunning);

        _diagnosticsService.IsRunning = false;
        await vm.ToggleStartStopCommand.ExecuteAsync();
        Assert.Equal(1, _processService.StopCount);
        Assert.False(vm.IsUxPlayRunning);
    }

    [Fact]
    public async Task LaunchAtStartupAndMinimizeToTray_UpdateServicesImmediately()
    {
        using MainViewModel vm = CreateViewModel();
        await vm.InitializeAsync();

        vm.LaunchAtStartup = true;
        Assert.True(_startupService.Enabled);

        vm.MinimizeToTrayOnClose = false;
        Assert.False(_settingsStore.Current.MinimizeToTrayOnClose);
    }

    [Fact]
    public async Task LiveLogEvents_UpdateConnectionStateAndSupportCopySaveClear()
    {
        string exportedLogPath = Path.Combine(_tempDir, "exported.log");
        _platform.NextSaveLogPath = exportedLogPath;

        using MainViewModel vm = CreateViewModel();
        await vm.InitializeAsync();

        _processService.EmitRunning(true);
        _processService.EmitLog("Accepted IPv4 client");
        Assert.Equal(ReceiverConnectionState.Connecting, vm.ConnectionState);

        _processService.EmitLog("raop_rtp_mirror starting mirroring");
        Assert.Equal(ReceiverConnectionState.StreamingMirror, vm.ConnectionState);
        Assert.Equal(2, vm.LogLineCount);

        vm.CopyLogCommand.Execute(null);
        Assert.Contains("raop_rtp_mirror starting mirroring", _platform.CopiedClipboardText, StringComparison.Ordinal);

        await vm.SaveLogCommand.ExecuteAsync();
        Assert.True(File.Exists(exportedLogPath));
        Assert.Contains("Accepted IPv4 client", await File.ReadAllTextAsync(exportedLogPath), StringComparison.Ordinal);

        vm.ClearLogCommand.Execute(null);
        Assert.Equal(0, vm.LogLineCount);
    }

    [Fact]
    public async Task AutoFixCommand_RepairsIssuesAndRefreshesDiagnostics()
    {
        _diagnosticsService.HasFixableIssue = true;
        using MainViewModel vm = CreateViewModel();
        await vm.InitializeAsync();

        Assert.True(vm.ShowAutoFix);
        _diagnosticsService.HasFixableIssue = false;

        await vm.AutoFixCommand.ExecuteAsync();

        Assert.Equal(1, _diagnosticsService.AutoFixCount);
        Assert.False(vm.ShowAutoFix);
    }

    private sealed class FakeArgumentsStore : IArgumentsStore
    {
        public UxPlayOptions StoredOptions { get; set; } = UxPlayOptions.Default;
        public int SaveCallCount { get; private set; }

        public (string Path, bool IsMachineScoped) GetActivePath() => (@"C:\AppData\arguments.txt", false);

        public Task<UxPlayOptions> LoadAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(StoredOptions);

        public Task<string> SaveAsync(UxPlayOptions options, CancellationToken cancellationToken = default)
        {
            StoredOptions = options;
            SaveCallCount++;
            return Task.FromResult(@"C:\AppData\arguments.txt");
        }
    }

    private sealed class FakeProcessService : IUxPlayProcessService
    {
        public event EventHandler<UxPlayLogEntry>? LogReceived;
        public event EventHandler<bool>? RunningStateChanged;

        public int StartCount { get; private set; }
        public int StopCount { get; private set; }
        public int RestartCount { get; private set; }

        public bool IsRunning() => false;
        public string? FindExecutablePath() => @"C:\UxPlay\uxplay-windows.exe";
        public void SaveExecutablePath(string exePath) { }
        public void Start(string exePath) => StartCount++;
        public Task StopAsync(CancellationToken cancellationToken = default) { StopCount++; return Task.CompletedTask; }
        public Task RestartAsync(string exePath, CancellationToken cancellationToken = default) { RestartCount++; return Task.CompletedTask; }
        public void EmitLog(string msg) => LogReceived?.Invoke(this, new UxPlayLogEntry(DateTimeOffset.Now, "stdout", msg));
        public void EmitRunning(bool running) => RunningStateChanged?.Invoke(this, running);
        public void Dispose() { }
    }

    private sealed class FakeDiagnosticsService : IDiagnosticsService
    {
        public bool IsRunning { get; set; }
        public bool HasFixableIssue { get; set; }
        public int AutoFixCount { get; private set; }

        public Task<DiagnosticSnapshot> InspectAsync(CancellationToken cancellationToken = default)
        {
            HealthCheckResult ok = new("Check", "OK", CheckSeverity.Ok, CanAutoFix: false, HealthStatusCode.BonjourRunning);
            HealthCheckResult firewall = HasFixableIssue
                ? new("Firewall", "Missing", CheckSeverity.Warning, CanAutoFix: true, HealthStatusCode.FirewallMissing)
                : new("Firewall", "Allowed", CheckSeverity.Ok, CanAutoFix: false, HealthStatusCode.FirewallAllowed);

            return Task.FromResult(new DiagnosticSnapshot(
                BonjourState.Running,
                ok,
                firewall,
                new HealthCheckResult("Network", "Wi-Fi (Private)", CheckSeverity.Ok, false, HealthStatusCode.NetworkPrivateOrDomain, "Wi-Fi"),
                IsRunning,
                @"C:\UxPlay\uxplay-windows.exe",
                @"C:\AppData\arguments.txt"));
        }

        public Task<(bool Succeeded, string Message)> RunAutoFixAsync(DiagnosticSnapshot snapshot, CancellationToken cancellationToken = default)
        {
            AutoFixCount++;
            return Task.FromResult((true, "Prerequisites repaired."));
        }
    }

    private sealed class FakeSettingsStore : ISettingsStore
    {
        public AppSettings Current { get; private set; } = AppSettings.Default;
        public string SettingsFilePath => @"C:\AppData\UxPlayControl\settings.json";
        public AppSettings Load() => Current;
        public void Save(AppSettings settings) => Current = settings;
    }

    private sealed class FakeStartupService : IStartupRegistrationService
    {
        public bool Enabled { get; set; }
        public bool IsEnabled() => Enabled;
        public void SetEnabled(bool enabled, string? executablePath = null) => Enabled = enabled;
    }

    private sealed class FakeUpdateChecker : IUpdateCheckerService
    {
        public UpdateCheckResult NextResult { get; set; } = UpdateCheckResult.UpToDateOrUnavailable("3.0.0");
        public Task<UpdateCheckResult> CheckForUpdatesAsync(string currentVersion, CancellationToken cancellationToken = default) =>
            Task.FromResult(NextResult);
    }

    private sealed class FakePlatformService : IPlatformInteractionService
    {
        public string? LastAppliedLanguage { get; private set; }
        public string? CopiedClipboardText { get; private set; }
        public string? NextSaveLogPath { get; set; }
        public string? OpenedUrl { get; private set; }

        public void ApplyLanguage(string languageCode) => LastAppliedLanguage = languageCode;
        public string? PromptLocateExecutable() => @"C:\UxPlay\uxplay-windows.exe";
        public string? PromptSaveLogFile(string defaultFileName) => NextSaveLogPath;
        public void CopyToClipboard(string text) => CopiedClipboardText = text;
        public void OpenExternalUrl(string url) => OpenedUrl = url;
    }
}
