using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.Win32;
using UxPlayControl.Core.Models;
using UxPlayControl.Core.Services;
using UxPlayControl.Services;

namespace UxPlayControl;

/// <summary>
/// Main window for UxPlay Control.
/// </summary>
public partial class MainWindow : Window
{
    private const int DwmwaUseImmersiveDarkMode = 20;
    private const string BonjourDownloadUrl = "https://bonjour.apple.com/download/";

    private readonly ArgumentsStore _argumentsStore;
    private readonly UxPlayProcessService _processService;
    private readonly WindowsDiagnosticsService _diagnosticsService;

    private DiagnosticSnapshot? _lastSnapshot;
    private bool _isInitializing = true;

    /// <summary>
    /// Initializes a new instance of <see cref="MainWindow"/>.
    /// </summary>
    public MainWindow()
    {
        InitializeComponent();

        ArgumentsPathResolver resolver = new();
        _argumentsStore = new ArgumentsStore(resolver);
        _processService = new UxPlayProcessService();
        _diagnosticsService = new WindowsDiagnosticsService(resolver, _processService);

        SourceInitialized += OnSourceInitialized;
        Loaded += OnLoaded;
    }

    [DllImport("dwmapi.dll", PreserveSig = true)]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        IntPtr hwnd = new WindowInteropHelper(this).Handle;
        int dark = 1;
        _ = DwmSetWindowAttribute(hwnd, DwmwaUseImmersiveDarkMode, ref dark, sizeof(int));
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        try
        {
            UxPlayOptions options = await _argumentsStore.LoadAsync();
            PopulateForm(options);
            _isInitializing = false;
            UpdatePreview();
            await RefreshDiagnosticsAsync();
        }
        catch (Exception ex)
        {
            _isInitializing = false;
            SetFeedback($"Failed to load settings: {ex.Message}", isError: true);
        }
    }

    private void PopulateForm(UxPlayOptions options)
    {
        DeviceNameBox.Text = options.DeviceName;
        HideHostnameCheck.IsChecked = options.HideHostname;
        HevcCheck.IsChecked = options.EnableHevc4K;
        FullscreenCheck.IsChecked = options.Fullscreen;
        PinCheck.IsChecked = options.RequirePin;
        LatencyBox.Text = options.AudioLatency;
        ExtraArgsBox.Text = options.ExtraArguments;

        if (string.IsNullOrWhiteSpace(options.Resolution))
        {
            ResolutionCombo.SelectedIndex = 0;
        }
        else
        {
            ResolutionCombo.Text = options.Resolution;
        }

        (_, bool isMachine) = _argumentsStore.GetActivePath();
        ArgsPathHint.Text = isMachine ? "ProgramData\\uxplay-windows\\arguments.txt" : "%APPDATA%\\leapbtw\\uxplay-windows\\arguments.txt";
    }

    private UxPlayOptions ReadFormOptions()
    {
        string rawResolution = ResolutionCombo.Text.Trim();
        if (rawResolution.StartsWith("Default", StringComparison.OrdinalIgnoreCase))
        {
            rawResolution = string.Empty;
        }

        return new UxPlayOptions
        {
            DeviceName = DeviceNameBox.Text.Trim(),
            HideHostname = HideHostnameCheck.IsChecked == true,
            EnableHevc4K = HevcCheck.IsChecked == true,
            Fullscreen = FullscreenCheck.IsChecked == true,
            RequirePin = PinCheck.IsChecked == true,
            Resolution = rawResolution,
            AudioLatency = LatencyBox.Text.Trim(),
            ExtraArguments = ExtraArgsBox.Text.Trim(),
        };
    }

    private void SettingChanged(object sender, EventArgs e)
    {
        if (_isInitializing)
        {
            return;
        }

        UpdatePreview();
    }

    private void UpdatePreview()
    {
        UxPlayOptions options = ReadFormOptions();
        PreviewText.Text = ArgumentsSerializer.Serialize(options);
    }

    private async Task RefreshDiagnosticsAsync()
    {
        SetBusy(true);
        try
        {
            DiagnosticSnapshot snapshot = await _diagnosticsService.InspectAsync();
            _lastSnapshot = snapshot;
            ApplySnapshot(snapshot);
        }
        catch (Exception ex)
        {
            SetFeedback($"Diagnostics failed: {ex.Message}", isError: true);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void ApplySnapshot(DiagnosticSnapshot snapshot)
    {
        BonjourDot.Fill = BrushForSeverity(snapshot.BonjourCheck.Severity);
        BonjourDetailText.Text = snapshot.BonjourCheck.Detail;

        FirewallDot.Fill = BrushForSeverity(snapshot.FirewallCheck.Severity);
        FirewallDetailText.Text = snapshot.FirewallCheck.Detail;

        NetworkDot.Fill = BrushForSeverity(snapshot.NetworkCheck.Severity);
        NetworkDetailText.Text = snapshot.NetworkCheck.Detail;

        BonjourLinkButton.Visibility = snapshot.Bonjour == BonjourState.NotInstalled
            ? Visibility.Visible
            : Visibility.Collapsed;

        AutoFixButton.Visibility = snapshot.HasAutoFixableIssues
            ? Visibility.Visible
            : Visibility.Collapsed;

        if (snapshot.IsUxPlayRunning)
        {
            RuntimeDot.Fill = (Brush)FindResource("OkBrush");
            RuntimeStatusText.Text = "Receiver running";
            StartStopButton.Content = "Stop";
        }
        else
        {
            RuntimeDot.Fill = (Brush)FindResource("TextMutedBrush");
            RuntimeStatusText.Text = "Receiver stopped";
            StartStopButton.Content = "Start";
        }

        if (!string.IsNullOrWhiteSpace(snapshot.ExecutablePath))
        {
            ExePathText.Text = snapshot.ExecutablePath;
            ExePathText.ToolTip = snapshot.ExecutablePath;
        }
        else
        {
            ExePathText.Text = "uxplay-windows.exe not located";
            ExePathText.ToolTip = "Place UxPlayControl.exe beside uxplay-windows.exe or click Locate...";
        }

        bool hasExe = !string.IsNullOrWhiteSpace(snapshot.ExecutablePath);
        StartStopButton.IsEnabled = hasExe || snapshot.IsUxPlayRunning;
        RestartButton.IsEnabled = hasExe;
        SaveRestartButton.IsEnabled = hasExe;
    }

    private Brush BrushForSeverity(CheckSeverity severity) => severity switch
    {
        CheckSeverity.Ok => (Brush)FindResource("OkBrush"),
        CheckSeverity.Warning => (Brush)FindResource("WarnBrush"),
        CheckSeverity.Error => (Brush)FindResource("ErrBrush"),
        _ => (Brush)FindResource("TextMutedBrush"),
    };

    private async void RefreshButton_Click(object sender, RoutedEventArgs e)
    {
        SetFeedback("Refreshing system checks...");
        await RefreshDiagnosticsAsync();
        SetFeedback("Status updated.");
    }

    private async void AutoFixButton_Click(object sender, RoutedEventArgs e)
    {
        if (_lastSnapshot is null)
        {
            return;
        }

        SetBusy(true);
        SetFeedback("Running elevated repair...");
        try
        {
            (bool ok, string msg) = await _diagnosticsService.RunAutoFixAsync(_lastSnapshot);
            SetFeedback(msg, isError: !ok);
            await RefreshDiagnosticsAsync();
        }
        catch (Exception ex)
        {
            SetFeedback($"Auto-Fix error: {ex.Message}", isError: true);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void BonjourLinkButton_Click(object sender, RoutedEventArgs e)
    {
        Process.Start(new ProcessStartInfo(BonjourDownloadUrl) { UseShellExecute = true });
    }

    private async void StartStopButton_Click(object sender, RoutedEventArgs e)
    {
        if (_lastSnapshot is null)
        {
            return;
        }

        SetBusy(true);
        try
        {
            if (_lastSnapshot.IsUxPlayRunning)
            {
                await _processService.StopAsync();
                SetFeedback("UxPlay stopped.");
            }
            else if (!string.IsNullOrWhiteSpace(_lastSnapshot.ExecutablePath))
            {
                _processService.Start(_lastSnapshot.ExecutablePath);
                await Task.Delay(500);
                SetFeedback("UxPlay started.");
            }

            await RefreshDiagnosticsAsync();
        }
        catch (Exception ex)
        {
            SetFeedback($"Process error: {ex.Message}", isError: true);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async void RestartButton_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_lastSnapshot?.ExecutablePath))
        {
            SetFeedback("Locate uxplay-windows.exe first.", isError: true);
            return;
        }

        SetBusy(true);
        try
        {
            await _processService.RestartAsync(_lastSnapshot.ExecutablePath);
            await Task.Delay(500);
            SetFeedback("UxPlay restarted.");
            await RefreshDiagnosticsAsync();
        }
        catch (Exception ex)
        {
            SetFeedback($"Restart failed: {ex.Message}", isError: true);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        await SaveOptionsAsync(restartAfterSave: false);
    }

    private async void SaveRestartButton_Click(object sender, RoutedEventArgs e)
    {
        await SaveOptionsAsync(restartAfterSave: true);
    }

    private async Task SaveOptionsAsync(bool restartAfterSave)
    {
        UxPlayOptions options = ReadFormOptions();
        string? error = ArgumentsSerializer.Validate(options);
        if (error is not null)
        {
            SetFeedback(error, isError: true);
            return;
        }

        SetBusy(true);
        try
        {
            string savedPath = await _argumentsStore.SaveAsync(options);
            if (restartAfterSave && !string.IsNullOrWhiteSpace(_lastSnapshot?.ExecutablePath))
            {
                await _processService.RestartAsync(_lastSnapshot.ExecutablePath);
                await Task.Delay(500);
                SetFeedback("Saved arguments.txt and restarted UxPlay.");
                await RefreshDiagnosticsAsync();
            }
            else
            {
                SetFeedback($"Saved {Path.GetFileName(savedPath)}.");
            }
        }
        catch (UnauthorizedAccessException)
        {
            SetFeedback("Permission denied writing ProgramData\\uxplay-windows\\arguments.txt — run as Admin.", isError: true);
        }
        catch (Exception ex)
        {
            SetFeedback($"Save failed: {ex.Message}", isError: true);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async void LocateButton_Click(object sender, RoutedEventArgs e)
    {
        OpenFileDialog dialog = new()
        {
            Title = "Locate uxplay-windows.exe",
            Filter = "UxPlay Executable (uxplay-windows.exe)|uxplay-windows.exe|Executable Files (*.exe)|*.exe",
            CheckFileExists = true,
        };

        if (dialog.ShowDialog(this) == true)
        {
            _processService.SaveExecutablePath(dialog.FileName);
            SetFeedback("Saved uxplay-windows.exe location.");
            await RefreshDiagnosticsAsync();
        }
    }

    private void SetBusy(bool busy)
    {
        RefreshButton.IsEnabled = !busy;
        AutoFixButton.IsEnabled = !busy;
        SaveButton.IsEnabled = !busy;
        LocateButton.IsEnabled = !busy;
        if (busy)
        {
            StartStopButton.IsEnabled = false;
            RestartButton.IsEnabled = false;
            SaveRestartButton.IsEnabled = false;
        }
    }

    private void SetFeedback(string message, bool isError = false)
    {
        FeedbackText.Text = message;
        FeedbackText.Foreground = isError
            ? (Brush)FindResource("ErrBrush")
            : (Brush)FindResource("TextSecondaryBrush");
    }
}
