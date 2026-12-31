using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using UxPlayControl.Core.ViewModels;

namespace UxPlayControl;

/// <summary>
/// Thin MVVM view shell for UxPlay Control handling DWM dark titlebar theming,
/// minimize-to-tray close interception, and live log auto-scrolling.
/// </summary>
public partial class MainWindow : Window
{
    private const int DwmwaUseImmersiveDarkMode = 20;

    private readonly MainViewModel _viewModel;
    private readonly Action _requestApplicationExit;

    /// <summary>
    /// Initializes a new instance of <see cref="MainWindow"/>.
    /// </summary>
    /// <param name="viewModel">Bound <see cref="MainViewModel"/> instance.</param>
    /// <param name="requestApplicationExit">Callback invoked when closing should exit the entire application.</param>
    public MainWindow(MainViewModel viewModel, Action requestApplicationExit)
    {
        _viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
        _requestApplicationExit = requestApplicationExit ?? throw new ArgumentNullException(nameof(requestApplicationExit));

        InitializeComponent();
        DataContext = _viewModel;

        SourceInitialized += OnSourceInitialized;
        Closing += OnWindowClosing;
        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
    }

    /// <summary>
    /// Gets or sets a value indicating whether an explicit Exit action requested closing the window.
    /// </summary>
    public bool IsExplicitExit { get; set; }

    [DllImport("dwmapi.dll", PreserveSig = true)]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        IntPtr hwnd = new WindowInteropHelper(this).Handle;
        int dark = 1;
        _ = DwmSetWindowAttribute(hwnd, DwmwaUseImmersiveDarkMode, ref dark, sizeof(int));
    }

    private void OnWindowClosing(object? sender, CancelEventArgs e)
    {
        if (!IsExplicitExit && _viewModel.MinimizeToTrayOnClose)
        {
            e.Cancel = true;
            Hide();
            return;
        }

        _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
        if (!IsExplicitExit)
        {
            IsExplicitExit = true;
            Dispatcher.BeginInvoke(_requestApplicationExit);
        }
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.LogText) && _viewModel.IsLogDrawerOpen)
        {
            LogOutputBox.ScrollToEnd();
        }
    }
}
