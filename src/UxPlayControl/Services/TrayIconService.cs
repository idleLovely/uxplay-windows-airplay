using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using UxPlayControl.Core.Localization;
using UxPlayControl.Core.ViewModels;

namespace UxPlayControl.Services;

/// <summary>
/// Native Win32 <c>Shell_NotifyIconW</c> system tray integration paired with an Obsidian Crimson Noir
/// WPF <see cref="ContextMenu"/> supporting English LTR and Arabic RTL dynamically.
/// </summary>
public sealed class TrayIconService : IDisposable
{
    private const uint NimAdd = 0x00000000;
    private const uint NimModify = 0x00000001;
    private const uint NimDelete = 0x00000002;

    private const uint NifMessage = 0x00000001;
    private const uint NifIcon = 0x00000002;
    private const uint NifTip = 0x00000004;

    private const int TrayCallbackMessage = 0x0400 + 0x55; // WM_USER + 0x55
    private const int WmLButtonUp = 0x0202;
    private const int WmLButtonDblClk = 0x0203;
    private const int WmRButtonUp = 0x0205;
    private const int WmContextMenu = 0x007B;
    private const int IdiApplication = 32512;

    private readonly MainViewModel _viewModel;
    private readonly Action _openMainWindow;
    private readonly Action _exitApplication;
    private readonly uint _taskbarCreatedMsg;

    private HwndSource? _messageSink;
    private IntPtr _hIcon;
    private bool _ownsIcon;
    private bool _iconAdded;
    private ContextMenu? _contextMenu;
    private bool _disposed;

    /// <summary>
    /// Initializes and displays the UxPlay Control system tray icon.
    /// </summary>
    /// <param name="viewModel">Main view-model bound to tray actions.</param>
    /// <param name="openMainWindow">Callback to show and focus the main window.</param>
    /// <param name="exitApplication">Callback to perform an explicit clean application exit.</param>
    public TrayIconService(
        MainViewModel viewModel,
        Action openMainWindow,
        Action exitApplication)
    {
        _viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
        _openMainWindow = openMainWindow ?? throw new ArgumentNullException(nameof(openMainWindow));
        _exitApplication = exitApplication ?? throw new ArgumentNullException(nameof(exitApplication));

        _taskbarCreatedMsg = RegisterWindowMessageW("TaskbarCreated");

        InitializeMessageWindow();
        LoadApplicationIcon();
        AddOrUpdateNotifyIcon(isModify: false);

        _viewModel.TrayStateChanged += OnViewModelTrayStateChanged;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _viewModel.TrayStateChanged -= OnViewModelTrayStateChanged;

        if (_contextMenu is not null)
        {
            _contextMenu.IsOpen = false;
            _contextMenu = null;
        }

        RemoveNotifyIcon();

        if (_ownsIcon && _hIcon != IntPtr.Zero)
        {
            _ = DestroyIcon(_hIcon);
            _hIcon = IntPtr.Zero;
        }

        if (_messageSink is not null)
        {
            _messageSink.RemoveHook(WndProc);
            _messageSink.Dispose();
            _messageSink = null;
        }
    }

    private void InitializeMessageWindow()
    {
        const int WsExToolWindow = 0x00000080;
        HwndSourceParameters parameters = new("UxPlayControlTraySink")
        {
            Width = 0,
            Height = 0,
            PositionX = 0,
            PositionY = 0,
            WindowStyle = 0,
            ExtendedWindowStyle = WsExToolWindow,
        };

        _messageSink = new HwndSource(parameters);
        _messageSink.AddHook(WndProc);
    }

    private void LoadApplicationIcon()
    {
        string? exePath = Environment.ProcessPath;
        if (!string.IsNullOrWhiteSpace(exePath))
        {
            uint extracted = ExtractIconExW(exePath, 0, out IntPtr hLarge, out IntPtr hSmall, 1);
            if (extracted > 0)
            {
                if (hSmall != IntPtr.Zero)
                {
                    _hIcon = hSmall;
                    _ownsIcon = true;
                    if (hLarge != IntPtr.Zero)
                    {
                        _ = DestroyIcon(hLarge);
                    }

                    return;
                }

                if (hLarge != IntPtr.Zero)
                {
                    _hIcon = hLarge;
                    _ownsIcon = true;
                    return;
                }
            }
        }

        _hIcon = LoadIconW(IntPtr.Zero, new IntPtr(IdiApplication));
        _ownsIcon = false;
    }

    private void OnViewModelTrayStateChanged(object? sender, EventArgs e)
    {
        if (!_disposed && _iconAdded)
        {
            AddOrUpdateNotifyIcon(isModify: true);
        }
    }

    private void AddOrUpdateNotifyIcon(bool isModify)
    {
        if (_messageSink is null)
        {
            return;
        }

        string tip = $"UxPlay Control — {_viewModel.RuntimeStatusText}";
        if (tip.Length >= 127)
        {
            tip = tip[..126];
        }

        NotifyIconData data = new()
        {
            cbSize = (uint)Marshal.SizeOf<NotifyIconData>(),
            hWnd = _messageSink.Handle,
            uID = 1,
            uFlags = NifMessage | NifIcon | NifTip,
            uCallbackMessage = TrayCallbackMessage,
            hIcon = _hIcon,
            szTip = tip,
        };

        bool ok = Shell_NotifyIconW(isModify ? NimModify : NimAdd, ref data);
        if (!isModify && ok)
        {
            _iconAdded = true;
        }
    }

    private void RemoveNotifyIcon()
    {
        if (!_iconAdded || _messageSink is null)
        {
            return;
        }

        NotifyIconData data = new()
        {
            cbSize = (uint)Marshal.SizeOf<NotifyIconData>(),
            hWnd = _messageSink.Handle,
            uID = 1,
        };

        _ = Shell_NotifyIconW(NimDelete, ref data);
        _iconAdded = false;
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (_taskbarCreatedMsg != 0 && (uint)msg == _taskbarCreatedMsg)
        {
            _iconAdded = false;
            AddOrUpdateNotifyIcon(isModify: false);
            return IntPtr.Zero;
        }

        if (msg == TrayCallbackMessage)
        {
            int eventId = lParam.ToInt32() & 0xFFFF;
            switch (eventId)
            {
                case WmLButtonUp:
                case WmLButtonDblClk:
                    handled = true;
                    _openMainWindow();
                    break;
                case WmRButtonUp:
                case WmContextMenu:
                    handled = true;
                    ShowTrayContextMenu(hwnd);
                    break;
            }
        }

        return IntPtr.Zero;
    }

    private void ShowTrayContextMenu(IntPtr hwnd)
    {
        string lang = _viewModel.Language;
        ContextMenu menu = new()
        {
            FlowDirection = _viewModel.IsRtl ? FlowDirection.RightToLeft : FlowDirection.LeftToRight,
            Placement = PlacementMode.MousePoint,
        };

        MenuItem openItem = new()
        {
            Header = AppLocalizer.Get("OpenWindow", lang),
            FontWeight = FontWeights.SemiBold,
        };
        openItem.Click += (_, _) => _openMainWindow();
        menu.Items.Add(openItem);

        menu.Items.Add(new Separator());

        MenuItem startStopItem = new()
        {
            Header = AppLocalizer.Get(_viewModel.IsUxPlayRunning ? "StopReceiver" : "StartReceiver", lang),
            IsEnabled = _viewModel.ToggleStartStopCommand.CanExecute(null),
        };
        startStopItem.Click += (_, _) => _viewModel.ToggleStartStopCommand.Execute(null);
        menu.Items.Add(startStopItem);

        MenuItem restartItem = new()
        {
            Header = AppLocalizer.Get("RestartReceiver", lang),
            IsEnabled = _viewModel.RestartCommand.CanExecute(null),
        };
        restartItem.Click += (_, _) => _viewModel.RestartCommand.Execute(null);
        menu.Items.Add(restartItem);

        MenuItem presetsMenu = new()
        {
            Header = AppLocalizer.Get("PresetsMenu", lang),
        };

        foreach (PresetItemViewModel preset in _viewModel.Presets)
        {
            string prefix = preset.IsActive ? "● " : string.Empty;
            MenuItem presetItem = new()
            {
                Header = prefix + preset.Title,
            };
            string capturedId = preset.Id;
            presetItem.Click += async (_, _) => await _viewModel.ApplyPresetFromTrayAsync(capturedId).ConfigureAwait(true);
            presetsMenu.Items.Add(presetItem);
        }

        menu.Items.Add(presetsMenu);
        menu.Items.Add(new Separator());

        MenuItem exitItem = new()
        {
            Header = AppLocalizer.Get("ExitApp", lang),
        };
        exitItem.Click += (_, _) => _exitApplication();
        menu.Items.Add(exitItem);

        _contextMenu = menu;
        _ = SetForegroundWindow(hwnd);
        menu.IsOpen = true;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct NotifyIconData
    {
        public uint cbSize;
        public IntPtr hWnd;
        public uint uID;
        public uint uFlags;
        public uint uCallbackMessage;
        public IntPtr hIcon;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string szTip;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool Shell_NotifyIconW(uint dwMessage, ref NotifyIconData lpData);

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern uint ExtractIconExW(
        string lpszFile,
        int nIconIndex,
        out IntPtr phiconLarge,
        out IntPtr phiconSmall,
        uint nIcons);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyIcon(IntPtr hIcon);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr LoadIconW(IntPtr hInstance, IntPtr lpIconName);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern uint RegisterWindowMessageW(string lpString);
}
