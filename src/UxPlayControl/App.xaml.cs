using System.Windows;
using UxPlayControl.Core.Services;
using UxPlayControl.Core.ViewModels;
using UxPlayControl.Services;

namespace UxPlayControl;

/// <summary>
/// Application composition root handling single-instance enforcement, tray icon lifecycle,
/// dependency wiring, and clean shutdown.
/// </summary>
public partial class App : Application
{
    private SingleInstanceCoordinator? _singleInstance;
    private UxPlayProcessService? _processService;
    private GitHubUpdateChecker? _updateChecker;
    private MainViewModel? _mainViewModel;
    private TrayIconService? _trayIcon;
    private MainWindow? _mainWindow;
    private bool _isShuttingDown;

    /// <inheritdoc />
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _singleInstance = new SingleInstanceCoordinator();
        bool isPrimary = _singleInstance.TryAcquireOrSignalExisting(() =>
        {
            Dispatcher.BeginInvoke(ShowAndActivateMainWindow);
        });

        if (!isPrimary)
        {
            _singleInstance.Dispose();
            _singleInstance = null;
            Shutdown(0);
            return;
        }

        ArgumentsPathResolver pathResolver = new();
        JsonSettingsStore settingsStore = new();
        ArgumentsStore argumentsStore = new(pathResolver);
        _processService = new UxPlayProcessService(settingsStore);
        WindowsDiagnosticsService diagnosticsService = new(pathResolver, _processService);
        WindowsRegistryValueStore registryStore = new();
        StartupRegistrationService startupService = new(registryStore);
        _updateChecker = new GitHubUpdateChecker();
        WpfPlatformInteractionService platform = new();

        _mainViewModel = new MainViewModel(
            argumentsStore,
            _processService,
            diagnosticsService,
            settingsStore,
            startupService,
            _updateChecker,
            platform,
            action => Dispatcher.BeginInvoke(action));

        _mainWindow = new MainWindow(_mainViewModel, PerformExplicitShutdown);
        MainWindow = _mainWindow;

        _trayIcon = new TrayIconService(
            _mainViewModel,
            ShowAndActivateMainWindow,
            PerformExplicitShutdown);

        bool startMinimized = e.Args.Any(arg =>
            string.Equals(arg, StartupRegistrationService.MinimizedFlag, StringComparison.OrdinalIgnoreCase));

        if (!startMinimized)
        {
            _mainWindow.Show();
        }

        await _mainViewModel.InitializeAsync().ConfigureAwait(true);
    }

    /// <inheritdoc />
    protected override void OnExit(ExitEventArgs e)
    {
        CleanupResources();
        base.OnExit(e);
    }

    private void ShowAndActivateMainWindow()
    {
        if (_isShuttingDown || _mainWindow is null)
        {
            return;
        }

        if (!_mainWindow.IsVisible)
        {
            _mainWindow.Show();
        }

        if (_mainWindow.WindowState == WindowState.Minimized)
        {
            _mainWindow.WindowState = WindowState.Normal;
        }

        _mainWindow.Activate();
        _mainWindow.Topmost = true;
        _mainWindow.Topmost = false;
        _mainWindow.Focus();
    }

    private void PerformExplicitShutdown()
    {
        if (_isShuttingDown)
        {
            return;
        }

        _isShuttingDown = true;
        if (_mainWindow is not null)
        {
            _mainWindow.IsExplicitExit = true;
            _mainWindow.Close();
        }

        CleanupResources();
        Shutdown(0);
    }

    private void CleanupResources()
    {
        _trayIcon?.Dispose();
        _trayIcon = null;

        _mainViewModel?.Dispose();
        _mainViewModel = null;

        _processService?.Dispose();
        _processService = null;

        _updateChecker?.Dispose();
        _updateChecker = null;

        _singleInstance?.Dispose();
        _singleInstance = null;
    }
}
