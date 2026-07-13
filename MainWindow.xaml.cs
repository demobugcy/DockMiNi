using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;
using DockMini.Helpers;
using DockMini.Modules;

namespace DockMini;

public partial class MainWindow : Window
{
    private HwndSource? _hwndSource;
    private HotKeyManager? _hotKeyManager;
    private NovelReader? _novelReader;
    private FundMonitor? _fundMonitor;
    private VideoPlayer? _videoPlayer;
    private MouseWheelHook? _mouseWheelHook;
    private uint _taskbarCreatedMsg;

    private enum DisplayMode { Novel, Fund, Video }
    private DisplayMode _currentMode = DisplayMode.Novel;

    // 窗口位置模式
    public enum WindowPositionMode { TrayLeft, TaskbarCenter, TaskbarTop, DesktopFree }
    private WindowPositionMode _positionMode = WindowPositionMode.DesktopFree;

    private double _currentFontSize = 12;
    private SolidColorBrush _currentFontColor = Brushes.Gray;
    private double _currentOpacity = 0.6;
    private Color? _currentBgColor = null; // null表示透明
    private int _novelLineCount = 3;

    private bool _isVisible = true;
    private bool _positionLocked = true;
    private DispatcherTimer? _topmostTimer;
    private DispatcherTimer? _autoHideTimer;
    private int _autoHideSeconds = 0;
    private string _novelDefaultFolder = string.Empty;
    private string _videoDefaultFolder = string.Empty;

    // 基金模式视图模型
    private List<FundDisplayItem> _fundDisplayItems = new();

    public MainWindow()
    {
        InitializeComponent();
        Loaded += MainWindow_Loaded;
        SourceInitialized += MainWindow_SourceInitialized;
        Closed += MainWindow_Closed;
        LocationChanged += MainWindow_LocationChanged;
        SizeChanged += MainWindow_SizeChanged;
        SystemEvents.DisplaySettingsChanged += MainWindow_DisplaySettingsChanged;
    }

    private bool _suppressPositionSave = false;
    private bool _isMovingWindow = false;
    private bool _wasTransparentBeforeVideo = false;
    private Win32Helper.RECT _expectedWindowRect;

    private void MainWindow_LocationChanged(object? sender, EventArgs e)
    {
        if (IsLoaded && !_suppressPositionSave)
        {
            if (_positionMode == WindowPositionMode.DesktopFree && !_isMovingWindow)
            {
                IntPtr hWnd = new WindowInteropHelper(this).Handle;
                if (hWnd != IntPtr.Zero)
                {
                    Win32Helper.GetWindowRect(hWnd, out Win32Helper.RECT currentRect);
                    bool hasExpectedPos = _expectedWindowRect.Left != 0 || _expectedWindowRect.Top != 0;

                    if (hasExpectedPos)
                    {
                        int dx = Math.Abs(currentRect.Left - _expectedWindowRect.Left);
                        int dy = Math.Abs(currentRect.Top - _expectedWindowRect.Top);

                        if (dx > 2 || dy > 2)
                        {
                            Win32Helper.SetWindowPos(hWnd, 0,
                                _expectedWindowRect.Left, _expectedWindowRect.Top,
                                currentRect.Right - currentRect.Left,
                                currentRect.Bottom - currentRect.Top,
                                Win32Helper.SWP_NOZORDER | Win32Helper.SWP_NOSIZE | Win32Helper.SWP_NOACTIVATE);
                            return;
                        }
                    }
                }
            }
            SavePositionSettings();
        }
    }

    private void MainWindow_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (IsLoaded)
        {
            SavePositionSettings();
        }
    }

    private void SavePositionSettings()
    {
        try
        {
            IntPtr hWnd = new WindowInteropHelper(this).Handle;
            if (hWnd == IntPtr.Zero) return;

            Win32Helper.GetWindowRect(hWnd, out Win32Helper.RECT rect);

            var settings = SettingsManager.Load();
            settings.WinLeft = rect.Left;
            settings.WinTop = rect.Top;
            settings.WinWidth = rect.Right - rect.Left;
            settings.WinHeight = rect.Bottom - rect.Top;
            SettingsManager.Save();
        }
        catch
        {
        }
    }

    private void RestorePositionSettings()
    {
        try
        {
            IntPtr hWnd = new WindowInteropHelper(this).Handle;
            if (hWnd == IntPtr.Zero) return;

            var settings = SettingsManager.Load();

            bool isDesktopFree = settings.PositionMode == 3;

            if (settings.WinLeft >= 0 && settings.WinTop >= 0 && settings.WinWidth > 0 && settings.WinHeight > 0)
            {
                if (isDesktopFree && settings.WinLeft == 0 && settings.WinTop == 0)
                {
                    // DesktopFree 模式下，如果保存的位置是 (0,0)，不恢复位置和尺寸
                    // 让窗口保持在 WPF 默认位置
                    SyncWpfPositionFromWin32();
                }
                else
                {
                    Win32Helper.SetWindowPos(hWnd, 0,
                        settings.WinLeft, settings.WinTop,
                        settings.WinWidth, settings.WinHeight,
                        Win32Helper.SWP_NOZORDER | Win32Helper.SWP_NOACTIVATE);
                    SyncWpfPositionFromWin32();
                }
            }
            else
            {
                Win32Helper.SetWindowPos(hWnd, 0,
                    (int)Left, (int)Top,
                    (int)Width, (int)Height,
                    Win32Helper.SWP_NOZORDER | Win32Helper.SWP_NOACTIVATE);
                SyncWpfPositionFromWin32();
            }

            UpdateExpectedWindowRect();
        }
        catch
        {
        }
    }

    private void MainWindow_SourceInitialized(object? sender, EventArgs e)
    {
        _hwndSource = HwndSource.FromHwnd(new WindowInteropHelper(this).Handle);
        _hwndSource?.AddHook(WndProc);

        _taskbarCreatedMsg = Win32Helper.RegisterWindowMessage("TaskbarCreated");
    }

    private void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        IntPtr hWnd = new WindowInteropHelper(this).Handle;

        Win32Helper.SetWindowTransparent(hWnd, true);
        Win32Helper.SetWindowTopmost(hWnd, true);

        var settings = SettingsManager.Load();

        _currentFontSize = settings.FontSize;
        _currentFontColor = new SolidColorBrush(SettingsManager.ParseColor(settings.FontColor, Colors.Gray));
        _currentOpacity = settings.Opacity;
        _novelLineCount = settings.NovelLineCount;
        _positionMode = (WindowPositionMode)settings.PositionMode;
        _positionLocked = settings.PositionLocked;
        _autoHideSeconds = settings.AutoHideSeconds;
        _novelDefaultFolder = settings.NovelDefaultFolder ?? string.Empty;
        _videoDefaultFolder = settings.VideoDefaultFolder ?? string.Empty;
        _currentMode = (DisplayMode)settings.CurrentMode;

        if (settings.HasBgColor)
        {
            _currentBgColor = SettingsManager.ParseColor(settings.BgColor, Colors.Black);
        }
        else
        {
            _currentBgColor = null;
        }

        Opacity = _currentOpacity;
        NovelTextBlock.FontSize = _currentFontSize;
        NovelTextBlock.Foreground = _currentFontColor;

        bool hasSavedPosition = settings.WinLeft >= 0 && settings.WinTop >= 0 && settings.WinWidth > 0 && settings.WinHeight > 0;

        if (!hasSavedPosition)
        {
            PositionAboveTaskbar();
        }

        ApplyBgColor();

        _hotKeyManager = new HotKeyManager(this);
        RegisterHotKeys();

        _novelReader = new NovelReader(NovelTextBlock);
        _novelReader.DisplayLineCount = _novelLineCount;
        _fundMonitor = new FundMonitor();
        _fundMonitor.DataUpdated += OnFundDataUpdated;
        _fundMonitor.LoadFromSettings();
        _fundMonitor.SetRefreshInterval(settings.FundRefreshSeconds);
        _videoPlayer = new VideoPlayer();
        _videoPlayer.CreateWindow(this, 80, 30);

        _mouseWheelHook = new MouseWheelHook();
        _mouseWheelHook.WheelScroll += OnMouseWheelScroll;
        _mouseWheelHook.Start(this);

        if (!hasSavedPosition)
        {
            UpdateNovelPanelHeight();
        }

        if (_fundMonitor.Funds.Count == 0)
        {
            _fundMonitor.AddFund("000001");
            _fundMonitor.AddFund("110011");
        }
        _fundMonitor.Start();

        UpdateMenuChecks();
        UpdateFontMenuChecks();
        UpdateStealthMenuChecks();
        UpdateBgColorMenuChecks();
        UpdatePositionMenuChecks();
        UpdateFundRefreshMenuChecks();

        Dispatcher.BeginInvoke(new Action(() =>
        {
            RestorePositionSettings();
        }), DispatcherPriority.Loaded);

        _topmostTimer = new DispatcherTimer();
        _topmostTimer.Interval = TimeSpan.FromSeconds(1);
        _topmostTimer.Tick += (s, e) =>
        {
            if (_isVisible)
            {
                IntPtr hwnd = new WindowInteropHelper(this).Handle;
                Win32Helper.SetWindowTopmost(hwnd, true);
            }
        };
        _topmostTimer.Start();

        var savePosTimer = new DispatcherTimer();
        savePosTimer.Interval = TimeSpan.FromSeconds(3);
        savePosTimer.Tick += (s, e) =>
        {
            SavePositionSettings();
        };
        savePosTimer.Start();

        _autoHideTimer = new DispatcherTimer();
        _autoHideTimer.Interval = TimeSpan.FromSeconds(_autoHideSeconds);
        _autoHideTimer.Tick += (s, e) =>
        {
            if (_isVisible)
            {
                HideWindow();
            }
        };
    }

    private void MainWindow_Closed(object? sender, EventArgs e)
    {
        SaveAllSettings();
        _novelReader?.SaveCurrentProgress();
        _hotKeyManager?.Dispose();
        _mouseWheelHook?.Dispose();
        _fundMonitor?.Stop();
        _videoPlayer?.Cleanup();
        _hwndSource?.RemoveHook(WndProc);
        TrayIcon?.Dispose();
        _topmostTimer?.Stop();
        _autoHideTimer?.Stop();
    }

    private void SaveAllSettings()
    {
        SavePositionSettings();

        var settings = SettingsManager.Load();
        settings.FontSize = _currentFontSize;
        settings.FontColor = SettingsManager.ColorToString(_currentFontColor.Color);
        settings.Opacity = _currentOpacity;
        settings.NovelLineCount = _novelLineCount;
        settings.PositionMode = (int)_positionMode;
        settings.PositionLocked = _positionLocked;
        settings.AutoHideSeconds = _autoHideSeconds;
        settings.NovelDefaultFolder = _novelDefaultFolder;
        settings.VideoDefaultFolder = _videoDefaultFolder;
        settings.CurrentMode = (int)_currentMode;

        if (_currentBgColor.HasValue)
        {
            settings.HasBgColor = true;
            settings.BgColor = SettingsManager.ColorToString(_currentBgColor.Value);
        }
        else
        {
            settings.HasBgColor = false;
        }

        SettingsManager.Save();
    }

    private void MainWindow_DisplaySettingsChanged(object? sender, EventArgs e)
    {
        if (_positionMode != WindowPositionMode.DesktopFree)
        {
            PositionAboveTaskbar();
        }
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == (int)_taskbarCreatedMsg)
        {
            if (_positionMode != WindowPositionMode.DesktopFree)
            {
                Dispatcher.BeginInvoke(new Action(PositionAboveTaskbar));
            }
        }
        return IntPtr.Zero;
    }

    private void RegisterHotKeys()
    {
        if (_hotKeyManager == null) return;

        // Ctrl+Alt+H: 老板键 - 显示/隐藏
        _hotKeyManager.RegisterHotKey(
            HotKeyManager.KeyModifiers.Ctrl | HotKeyManager.KeyModifiers.Alt,
            System.Windows.Input.Key.H,
            () => Dispatcher.Invoke(ToggleVisibility));

        // Ctrl+Alt+L: 加载小说
        _hotKeyManager.RegisterHotKey(
            HotKeyManager.KeyModifiers.Ctrl | HotKeyManager.KeyModifiers.Alt,
            System.Windows.Input.Key.L,
            () => Dispatcher.Invoke(LoadNovelFile));

        // Ctrl+Alt+Right: 下一行
        _hotKeyManager.RegisterHotKey(
            HotKeyManager.KeyModifiers.Ctrl | HotKeyManager.KeyModifiers.Alt,
            System.Windows.Input.Key.Right,
            () => Dispatcher.Invoke(() =>
            {
                ShowWindowBriefly();
                _novelReader?.NextLine();
            }));

        // Ctrl+Alt+Left: 上一行
        _hotKeyManager.RegisterHotKey(
            HotKeyManager.KeyModifiers.Ctrl | HotKeyManager.KeyModifiers.Alt,
            System.Windows.Input.Key.Left,
            () => Dispatcher.Invoke(() =>
            {
                ShowWindowBriefly();
                _novelReader?.PrevLine();
            }));

        // Ctrl+Alt+1: 小说模式
        _hotKeyManager.RegisterHotKey(
            HotKeyManager.KeyModifiers.Ctrl | HotKeyManager.KeyModifiers.Alt,
            System.Windows.Input.Key.D1,
            () => Dispatcher.Invoke(() =>
            {
                ShowWindowBriefly();
                SwitchMode(DisplayMode.Novel);
            }));

        // Ctrl+Alt+2: 基金模式
        _hotKeyManager.RegisterHotKey(
            HotKeyManager.KeyModifiers.Ctrl | HotKeyManager.KeyModifiers.Alt,
            System.Windows.Input.Key.D2,
            () => Dispatcher.Invoke(() =>
            {
                ShowWindowBriefly();
                SwitchMode(DisplayMode.Fund);
            }));

        // Ctrl+Alt+3: 视频模式
        _hotKeyManager.RegisterHotKey(
            HotKeyManager.KeyModifiers.Ctrl | HotKeyManager.KeyModifiers.Alt,
            System.Windows.Input.Key.D3,
            () => Dispatcher.Invoke(() =>
            {
                ShowWindowBriefly();
                SwitchMode(DisplayMode.Video);
            }));
    }

    private void ToggleVisibility()
    {
        if (_isVisible)
        {
            HideWindow();
        }
        else
        {
            ShowWindow();
        }
    }

    private void ShowWindow()
    {
        _isVisible = true;
        Show();
        IntPtr hWnd = new WindowInteropHelper(this).Handle;
        Win32Helper.SetWindowTopmost(hWnd, true);

        if (_autoHideTimer != null && _autoHideSeconds > 0)
        {
            _autoHideTimer.Stop();
            _autoHideTimer.Start();
        }
    }

    private void ShowWindowBriefly()
    {
        if (!_isVisible)
        {
            ShowWindow();
        }
        else if (_autoHideTimer != null && _autoHideSeconds > 0)
        {
            _autoHideTimer.Stop();
            _autoHideTimer.Start();
        }
    }

    private void HideWindow()
    {
        _isVisible = false;
        Hide();
        _autoHideTimer?.Stop();
    }

    private void SwitchMode(DisplayMode mode)
    {
        IntPtr hWnd = new WindowInteropHelper(this).Handle;

        // 如果从视频模式切换到其他模式，恢复透明度
        if (_currentMode == DisplayMode.Video && mode != DisplayMode.Video)
        {
            if (_positionLocked && _wasTransparentBeforeVideo && hWnd != IntPtr.Zero)
            {
                Win32Helper.SetWindowTransparent(hWnd, true);
            }
            _wasTransparentBeforeVideo = false;
        }

        _currentMode = mode;

        NovelPanel.Visibility = Visibility.Collapsed;
        FundPanel.Visibility = Visibility.Collapsed;
        VideoPanel.Visibility = Visibility.Collapsed;

        double newWidth, newHeight;

        switch (mode)
        {
            case DisplayMode.Novel:
                NovelPanel.Visibility = Visibility.Visible;
                newWidth = 400;
                newHeight = _currentFontSize * 1.5 * _novelLineCount + 8;
                _videoPlayer?.Hide();
                VideoMediaElement?.Pause();
                _videoProgressTimer?.Stop();
                break;
            case DisplayMode.Fund:
                FundPanel.Visibility = Visibility.Visible;
                newWidth = 320;
                newHeight = 300;
                _videoPlayer?.Hide();
                VideoMediaElement?.Pause();
                _videoProgressTimer?.Stop();
                UpdateFundDisplay();
                break;
            case DisplayMode.Video:
                VideoPanel.Visibility = Visibility.Visible;
                newWidth = 320;
                newHeight = 240;
                _videoPlayer?.Hide();

                // 视频模式下暂时关闭透明度，以便控件可以接收鼠标事件
                if (_positionLocked && hWnd != IntPtr.Zero)
                {
                    Win32Helper.SetWindowTransparent(hWnd, false);
                    _wasTransparentBeforeVideo = true;
                }

                if (_currentVideoPath != null && _isVideoPlaying)
                {
                    VideoMediaElement?.Play();
                    _videoProgressTimer?.Start();
                }
                break;
            default:
                newWidth = Width;
                newHeight = Height;
                break;
        }

        UpdateMenuChecks();

        bool isDesktopFree = _positionMode == WindowPositionMode.DesktopFree;

        if (isDesktopFree && hWnd != IntPtr.Zero)
        {
            Win32Helper.GetWindowRect(hWnd, out Win32Helper.RECT currentRect);
            double dpiScale = Win32Helper.GetDpiScale(hWnd);
            int currentPixelWidth = currentRect.Right - currentRect.Left;
            int currentPixelHeight = currentRect.Bottom - currentRect.Top;

            _suppressPositionSave = true;
            Width = currentPixelWidth / dpiScale;
            Height = currentPixelHeight / dpiScale;

            Dispatcher.BeginInvoke(new Action(() =>
            {
                Win32Helper.SetWindowPos(hWnd, 0,
                    currentRect.Left, currentRect.Top,
                    currentPixelWidth, currentPixelHeight,
                    Win32Helper.SWP_NOZORDER | Win32Helper.SWP_NOACTIVATE);
                SyncWpfPositionFromWin32();
                _expectedWindowRect = currentRect;
                _suppressPositionSave = false;
            }), DispatcherPriority.ApplicationIdle);
        }
        else
        {
            Width = newWidth;
            Height = newHeight;
            PositionAboveTaskbar();
        }
    }

    private void UpdateNovelPanelHeight()
    {
        double lineHeight = _currentFontSize * 1.5;
        Height = lineHeight * _novelLineCount + 8;
    }

    private void SetNovelLineCount(int count)
    {
        _novelLineCount = Math.Clamp(count, 1, 20);
        if (_novelReader != null)
        {
            _novelReader.DisplayLineCount = _novelLineCount;
        }
        if (_positionMode != WindowPositionMode.DesktopFree)
        {
            UpdateNovelPanelHeight();
            if (_currentMode == DisplayMode.Novel)
            {
                PositionAboveTaskbar();
            }
        }
        UpdateNovelLineMenuChecks();
    }

    private void OnMouseWheelScroll(int delta)
    {
        if (_currentMode != DisplayMode.Novel || !_isVisible || _novelReader == null) return;

        ShowWindowBriefly();

        if (delta > 0)
        {
            _novelReader.ScrollUp(delta);
        }
        else
        {
            _novelReader.ScrollDown(-delta);
        }
    }

    private void UpdateMenuChecks()
    {
        NovelMenuItem.IsChecked = _currentMode == DisplayMode.Novel;
        FundMenuItem.IsChecked = _currentMode == DisplayMode.Fund;
        VideoMenuItem.IsChecked = _currentMode == DisplayMode.Video;
    }

    private void SetFontSize(double size)
    {
        _currentFontSize = size;
        NovelTextBlock.FontSize = size;
        UpdateFontMenuChecks();
        if (_currentMode == DisplayMode.Novel)
        {
            UpdateNovelPanelHeight();
            if (_positionMode != WindowPositionMode.DesktopFree)
            {
                PositionAboveTaskbar();
            }
        }
    }

    private void SetFontColor(SolidColorBrush color)
    {
        _currentFontColor = color;
        NovelTextBlock.Foreground = color;
        if (_fundMonitor != null)
        {
            _ = _fundMonitor.RefreshAllFundsAsync();
        }
        UpdateFontMenuChecks();
    }

    private void SetOpacity(double opacity)
    {
        _currentOpacity = opacity;
        Opacity = opacity;
        UpdateStealthMenuChecks();
    }

    private void SetBgColor(Color? color)
    {
        _currentBgColor = color;
        ApplyBgColor();
        UpdateBgColorMenuChecks();
    }

    private void ApplyBgColor()
    {
        if (_currentBgColor.HasValue)
        {
            byte a = (byte)(_currentOpacity * 255);
            var c = _currentBgColor.Value;
            RootGrid.Background = new SolidColorBrush(Color.FromArgb(a, c.R, c.G, c.B));
        }
        else
        {
            RootGrid.Background = new SolidColorBrush(Color.FromArgb(0x01, 0, 0, 0));
        }
    }

    private void UpdateBgColorMenuChecks()
    {
        BgNoneItem.IsChecked = !_currentBgColor.HasValue;
        BgBlackItem.IsChecked = _currentBgColor.HasValue && _currentBgColor.Value == Colors.Black;
        BgWhiteItem.IsChecked = _currentBgColor.HasValue && _currentBgColor.Value == Colors.White;
        BgGrayItem.IsChecked = _currentBgColor.HasValue && _currentBgColor.Value == Colors.Gray;
        BgDarkGrayItem.IsChecked = _currentBgColor.HasValue && _currentBgColor.Value == Colors.DarkGray;
    }

    private void BgColorNone_Click(object sender, RoutedEventArgs e) => SetBgColor(null);
    private void BgColorBlack_Click(object sender, RoutedEventArgs e) => SetBgColor(Colors.Black);
    private void BgColorWhite_Click(object sender, RoutedEventArgs e) => SetBgColor(Colors.White);
    private void BgColorGray_Click(object sender, RoutedEventArgs e) => SetBgColor(Colors.Gray);
    private void BgColorDarkGray_Click(object sender, RoutedEventArgs e) => SetBgColor(Colors.DarkGray);

    private void CustomBgColor_Click(object sender, RoutedEventArgs e)
    {
        var color = Win32Helper.ShowColorDialog(_currentBgColor ?? Colors.Black);
        if (color.HasValue)
        {
            SetBgColor(color.Value);
        }
    }

    private void SetAutoHide(int seconds)
    {
        _autoHideSeconds = seconds;
        if (_autoHideTimer != null)
        {
            _autoHideTimer.Stop();
            if (seconds > 0 && _isVisible)
            {
                _autoHideTimer.Start();
            }
        }
        UpdateStealthMenuChecks();
    }

    private void UpdateFontMenuChecks()
    {
        Fs10Item.IsChecked = _currentFontSize == 10;
        Fs12Item.IsChecked = _currentFontSize == 12;
        Fs14Item.IsChecked = _currentFontSize == 14;
        Fs16Item.IsChecked = _currentFontSize == 16;
    }

    private void UpdateNovelLineMenuChecks()
    {
        Line1Item.IsChecked = _novelLineCount == 1;
        Line2Item.IsChecked = _novelLineCount == 2;
        Line3Item.IsChecked = _novelLineCount == 3;
        Line5Item.IsChecked = _novelLineCount == 5;
        Line8Item.IsChecked = _novelLineCount == 8;
    }

    private void UpdateStealthMenuChecks()
    {
        Op30Item.IsChecked = Math.Abs(_currentOpacity - 0.3) < 0.01;
        Op50Item.IsChecked = Math.Abs(_currentOpacity - 0.5) < 0.01;
        Op70Item.IsChecked = Math.Abs(_currentOpacity - 0.7) < 0.01;
        Op100Item.IsChecked = Math.Abs(_currentOpacity - 1.0) < 0.01;

        Ah3Item.IsChecked = _autoHideSeconds == 3;
        Ah5Item.IsChecked = _autoHideSeconds == 5;
        Ah10Item.IsChecked = _autoHideSeconds == 10;
        AhOffItem.IsChecked = _autoHideSeconds == 0;
    }

    private void PositionAboveTaskbar()
    {
        if (_positionMode == WindowPositionMode.DesktopFree)
        {
            IntPtr hWnd = new WindowInteropHelper(this).Handle;
            Win32Helper.SetWindowTopmost(hWnd, true);
            return;
        }

        try
        {
            var taskbarRect = Win32Helper.GetTaskbarRect();
            var trayRect = Win32Helper.GetSystemTrayRect();

            IntPtr hWnd = new WindowInteropHelper(this).Handle;
            double dpiScale = Win32Helper.GetDpiScale(hWnd);

            double windowWidth = Width;
            double windowHeight = Height;

            double left, top;

            switch (_positionMode)
            {
                case WindowPositionMode.TrayLeft:
                    // 靠近托盘左侧
                    if (taskbarRect.Top < taskbarRect.Bottom && taskbarRect.Top > 0)
                    {
                        left = (trayRect.Left - windowWidth * dpiScale - 5 * dpiScale) / dpiScale;
                        top = (taskbarRect.Top + taskbarRect.Height / 2 - windowHeight * dpiScale / 2) / dpiScale;
                    }
                    else if (taskbarRect.Top == 0)
                    {
                        left = (trayRect.Left - windowWidth * dpiScale - 5 * dpiScale) / dpiScale;
                        top = (taskbarRect.Top + taskbarRect.Height / 2 - windowHeight * dpiScale / 2) / dpiScale;
                    }
                    else if (taskbarRect.Left == 0)
                    {
                        left = (taskbarRect.Left + taskbarRect.Width / 2 - windowWidth * dpiScale / 2) / dpiScale;
                        top = (trayRect.Top - windowHeight * dpiScale - 5 * dpiScale) / dpiScale;
                    }
                    else
                    {
                        left = (taskbarRect.Left - windowWidth * dpiScale - 1 * dpiScale) / dpiScale;
                        top = (taskbarRect.Top + taskbarRect.Height / 2 - windowHeight * dpiScale / 2) / dpiScale;
                    }
                    break;

                case WindowPositionMode.TaskbarCenter:
                    // 任务栏中间上方
                    left = (taskbarRect.Left + taskbarRect.Width / 2 - windowWidth * dpiScale / 2) / dpiScale;
                    top = (taskbarRect.Top - windowHeight * dpiScale - 2 * dpiScale) / dpiScale;
                    break;

                case WindowPositionMode.TaskbarTop:
                    // 贴着任务栏顶部中间（完全重叠）
                    left = (taskbarRect.Left + taskbarRect.Width / 2 - windowWidth * dpiScale / 2) / dpiScale;
                    top = (taskbarRect.Top - windowHeight * dpiScale) / dpiScale;
                    break;

                case WindowPositionMode.DesktopFree:
                default:
                    return;
            }

            Left = left;
            Top = top;

            Win32Helper.SetWindowTopmost(hWnd, true);
        }
        catch
        {
            Left = SystemParameters.PrimaryScreenWidth - Width - 200;
            Top = SystemParameters.PrimaryScreenHeight - Height - 40;
        }
    }

    private void SetPositionMode(WindowPositionMode mode)
    {
        _positionMode = mode;
        PositionAboveTaskbar();
        UpdatePositionMenuChecks();

        // 所有模式都保持置顶
        IntPtr hWnd = new WindowInteropHelper(this).Handle;
        Topmost = true;
        Win32Helper.SetWindowTopmost(hWnd, true);
    }

    private void UpdatePositionMenuChecks()
    {
        PosTrayLeftItem.IsChecked = _positionMode == WindowPositionMode.TrayLeft;
        PosTaskbarCenterItem.IsChecked = _positionMode == WindowPositionMode.TaskbarCenter;
        PosTaskbarTopItem.IsChecked = _positionMode == WindowPositionMode.TaskbarTop;
        PosDesktopItem.IsChecked = _positionMode == WindowPositionMode.DesktopFree;
    }

    #region 托盘菜单事件

    private void ShowNovel_Click(object sender, RoutedEventArgs e) { ShowWindow(); SwitchMode(DisplayMode.Novel); }
    private void ShowFund_Click(object sender, RoutedEventArgs e) { ShowWindow(); SwitchMode(DisplayMode.Fund); }
    private void ShowVideo_Click(object sender, RoutedEventArgs e) { ShowWindow(); SwitchMode(DisplayMode.Video); }

    private void FontSize10_Click(object sender, RoutedEventArgs e) => SetFontSize(10);
    private void FontSize12_Click(object sender, RoutedEventArgs e) => SetFontSize(12);
    private void FontSize14_Click(object sender, RoutedEventArgs e) => SetFontSize(14);
    private void FontSize16_Click(object sender, RoutedEventArgs e) => SetFontSize(16);

    private void NovelLine1_Click(object sender, RoutedEventArgs e) { ShowWindow(); SetNovelLineCount(1); }
    private void NovelLine2_Click(object sender, RoutedEventArgs e) { ShowWindow(); SetNovelLineCount(2); }
    private void NovelLine3_Click(object sender, RoutedEventArgs e) { ShowWindow(); SetNovelLineCount(3); }
    private void NovelLine5_Click(object sender, RoutedEventArgs e) { ShowWindow(); SetNovelLineCount(5); }
    private void NovelLine8_Click(object sender, RoutedEventArgs e) { ShowWindow(); SetNovelLineCount(8); }

    private void FontColorBlack_Click(object sender, RoutedEventArgs e) => SetFontColor(Brushes.Black);
    private void FontColorWhite_Click(object sender, RoutedEventArgs e) => SetFontColor(Brushes.White);
    private void FontColorGray_Click(object sender, RoutedEventArgs e) => SetFontColor(Brushes.Gray);
    private void FontColorRed_Click(object sender, RoutedEventArgs e) => SetFontColor(Brushes.Red);
    private void FontColorOrange_Click(object sender, RoutedEventArgs e) => SetFontColor(Brushes.Orange);
    private void FontColorYellow_Click(object sender, RoutedEventArgs e) => SetFontColor(Brushes.Gold);
    private void FontColorGreen_Click(object sender, RoutedEventArgs e) => SetFontColor(Brushes.LimeGreen);
    private void FontColorBlue_Click(object sender, RoutedEventArgs e) => SetFontColor(Brushes.DodgerBlue);
    private void FontColorPurple_Click(object sender, RoutedEventArgs e) => SetFontColor(Brushes.MediumPurple);
    private void FontColorPink_Click(object sender, RoutedEventArgs e) => SetFontColor(Brushes.DeepPink);
    private void FontColorCyan_Click(object sender, RoutedEventArgs e) => SetFontColor(Brushes.Cyan);

    private void CustomColor_Click(object sender, RoutedEventArgs e)
    {
        ShowWindow();

        var color = Win32Helper.ShowColorDialog(_currentFontColor.Color);
        if (color.HasValue)
        {
            SetFontColor(new SolidColorBrush(color.Value));
        }
    }

    private void CustomFontSize_Click(object sender, RoutedEventArgs e)
    {
        ShowWindow();
        string? input = InputDialog.Show("自定义字号", "请输入字号（8-72）：", _currentFontSize.ToString());
        if (double.TryParse(input, out double size) && size >= 8 && size <= 72)
        {
            SetFontSize(size);
        }
    }

    private void CustomLineCount_Click(object sender, RoutedEventArgs e)
    {
        ShowWindow();
        string? input = InputDialog.Show("自定义行数", "请输入行数（1-20）：", _novelLineCount.ToString());
        if (int.TryParse(input, out int count) && count >= 1 && count <= 20)
        {
            SetNovelLineCount(count);
        }
    }

    private void CustomWidth_Click(object sender, RoutedEventArgs e)
    {
        ShowWindow();
        string? input = InputDialog.Show("自定义宽度", "请输入宽度（像素）：", Width.ToString());
        if (double.TryParse(input, out double width) && width >= 50 && width <= 2000)
        {
            Width = width;
        }
    }

    private void CustomHeight_Click(object sender, RoutedEventArgs e)
    {
        ShowWindow();
        string? input = InputDialog.Show("自定义高度", "请输入高度（像素）：", Height.ToString());
        if (double.TryParse(input, out double height) && height >= 20 && height <= 2000)
        {
            Height = height;
        }
    }

    private void CustomSize_Click(object sender, RoutedEventArgs e)
    {
        var result = SizeDialog.Show(Width, Height);
        if (result.HasValue)
        {
            Width = result.Value.width;
            Height = result.Value.height;
        }
    }

    private void PosTrayLeft_Click(object sender, RoutedEventArgs e) { ShowWindow(); SetPositionMode(WindowPositionMode.TrayLeft); }
    private void PosTaskbarCenter_Click(object sender, RoutedEventArgs e) { ShowWindow(); SetPositionMode(WindowPositionMode.TaskbarCenter); }
    private void PosTaskbarTop_Click(object sender, RoutedEventArgs e) { ShowWindow(); SetPositionMode(WindowPositionMode.TaskbarTop); }
    private void PosDesktop_Click(object sender, RoutedEventArgs e) { ShowWindow(); SetPositionMode(WindowPositionMode.DesktopFree); }

    private void Opacity30_Click(object sender, RoutedEventArgs e) => SetOpacity(0.3);
    private void Opacity50_Click(object sender, RoutedEventArgs e) => SetOpacity(0.5);
    private void Opacity70_Click(object sender, RoutedEventArgs e) => SetOpacity(0.7);
    private void Opacity100_Click(object sender, RoutedEventArgs e) => SetOpacity(1.0);

    private void AutoHide3_Click(object sender, RoutedEventArgs e) => SetAutoHide(3);
    private void AutoHide5_Click(object sender, RoutedEventArgs e) => SetAutoHide(5);
    private void AutoHide10_Click(object sender, RoutedEventArgs e) => SetAutoHide(10);
    private void AutoHideOff_Click(object sender, RoutedEventArgs e) => SetAutoHide(0);

    private void ToggleShow_Click(object sender, RoutedEventArgs e) => ToggleVisibility();

    private void ToggleLock_Click(object sender, RoutedEventArgs e)
    {
        // 不调用 ShowWindow()，避免窗口位置被重新定位
        SetPositionLock(!_positionLocked);
    }

    private void SetPositionLock(bool locked)
    {
        _positionLocked = locked;
        IntPtr hWnd = new WindowInteropHelper(this).Handle;

        if (locked)
        {
            Win32Helper.SetWindowTransparent(hWnd, true);
            ApplyBgColor();
            if (_mouseWheelHook != null)
                _mouseWheelHook.IsEnabled = true;
            SavePositionSettings();
        }
        else
        {
            Win32Helper.SetWindowTransparent(hWnd, false);
            RootGrid.Background = new SolidColorBrush(Color.FromArgb(0x30, 128, 128, 128));
            if (_mouseWheelHook != null)
                _mouseWheelHook.IsEnabled = false;
        }

        LockUnlockItem.IsChecked = !locked;
        LockUnlockItem.Header = locked ? "🔓 解锁拖拽" : "🔒 锁定位置";
    }

    private void RootGrid_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (!_positionLocked)
        {
            IntPtr hWnd = new WindowInteropHelper(this).Handle;
            _isMovingWindow = true;
            Win32Helper.StartWindowDrag(hWnd);
            _isMovingWindow = false;
            SyncWpfPositionFromWin32();
            SavePositionSettings();
            UpdateExpectedWindowRect();
        }
    }

    private void UpdateExpectedWindowRect()
    {
        IntPtr hWnd = new WindowInteropHelper(this).Handle;
        if (hWnd != IntPtr.Zero)
        {
            Win32Helper.GetWindowRect(hWnd, out _expectedWindowRect);
        }
    }

    private void SyncWpfPositionFromWin32()
    {
        try
        {
            IntPtr hWnd = new WindowInteropHelper(this).Handle;
            if (hWnd == IntPtr.Zero) return;

            Win32Helper.GetWindowRect(hWnd, out Win32Helper.RECT rect);
            double dpiScale = Win32Helper.GetDpiScale(hWnd);

            double wpfLeft = rect.Left / dpiScale;
            double wpfTop = rect.Top / dpiScale;
            double wpfWidth = (rect.Right - rect.Left) / dpiScale;
            double wpfHeight = (rect.Bottom - rect.Top) / dpiScale;

            if (Math.Abs(Left - wpfLeft) > 0.5) Left = wpfLeft;
            if (Math.Abs(Top - wpfTop) > 0.5) Top = wpfTop;
            if (Math.Abs(Width - wpfWidth) > 0.5) Width = wpfWidth;
            if (Math.Abs(Height - wpfHeight) > 0.5) Height = wpfHeight;
        }
        catch { }
    }

    private void RootGrid_MouseRightButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (TrayIcon?.ContextMenu != null)
        {
            ShowWindow();
            TrayIcon.ContextMenu.PlacementTarget = RootGrid;
            TrayIcon.ContextMenu.IsOpen = true;
        }
    }

    private void LoadNovel_Click(object sender, RoutedEventArgs e) { ShowWindow(); LoadNovelFile(); }
    private void LoadVideo_Click(object sender, RoutedEventArgs e) { ShowWindow(); LoadVideoFile(); }
    private void SetNovelFolder_Click(object sender, RoutedEventArgs e) { ShowWindow(); SetNovelDefaultFolder(); }
    private void SetVideoFolder_Click(object sender, RoutedEventArgs e) { ShowWindow(); SetVideoDefaultFolder(); }
    private void RefreshFund_Click(object sender, RoutedEventArgs e) { ShowWindow(); _ = _fundMonitor?.RefreshAllFundsAsync(); }

    private void Exit_Click(object sender, RoutedEventArgs e)
    {
        Application.Current.Shutdown();
    }

    private void SetNovelDefaultFolder()
    {
        string? folder = FolderPickerHelper.SelectFolder("选择小说文件夹");
        if (!string.IsNullOrEmpty(folder))
        {
            _novelDefaultFolder = folder;
            SaveAllSettings();
        }
    }

    private void NovelShelfMenuItem_SubmenuOpened(object sender, RoutedEventArgs e)
    {
        RefreshNovelShelfMenu();
    }

    private void RefreshNovelShelfMenu()
    {
        if (NovelShelfMenuItem == null) return;

        for (int i = NovelShelfMenuItem.Items.Count - 1; i >= 3; i--)
        {
            NovelShelfMenuItem.Items.RemoveAt(i);
        }

        if (string.IsNullOrEmpty(_novelDefaultFolder) || !Directory.Exists(_novelDefaultFolder))
        {
            if (NoNovelHintItem != null)
                NoNovelHintItem.Visibility = Visibility.Visible;
            return;
        }

        try
        {
            string[] txtFiles = Directory.GetFiles(_novelDefaultFolder, "*.txt", SearchOption.TopDirectoryOnly);

            if (txtFiles.Length == 0)
            {
                if (NoNovelHintItem != null)
                {
                    NoNovelHintItem.Header = "(文件夹里没有txt文件)";
                    NoNovelHintItem.Visibility = Visibility.Visible;
                }
                return;
            }

            if (NoNovelHintItem != null)
                NoNovelHintItem.Visibility = Visibility.Collapsed;

            Array.Sort(txtFiles, StringComparer.OrdinalIgnoreCase);

            foreach (string filePath in txtFiles)
            {
                string fileName = Path.GetFileNameWithoutExtension(filePath);
                var menuItem = new System.Windows.Controls.MenuItem();
                menuItem.Header = fileName;
                menuItem.IsCheckable = true;

                bool isCurrent = _novelReader?.FilePath != null &&
                    Path.GetFullPath(_novelReader.FilePath).Equals(Path.GetFullPath(filePath), StringComparison.OrdinalIgnoreCase);
                menuItem.IsChecked = isCurrent;

                string capturedPath = filePath;
                menuItem.Click += (s, e) =>
                {
                    ShowWindow();
                    LoadNovelFromPath(capturedPath);
                };

                NovelShelfMenuItem.Items.Add(menuItem);
            }
        }
        catch
        {
            if (NoNovelHintItem != null)
            {
                NoNovelHintItem.Header = "(读取文件夹失败)";
                NoNovelHintItem.Visibility = Visibility.Visible;
            }
        }
    }

    private void LoadNovelFromPath(string filePath)
    {
        if (_novelReader?.LoadFile(filePath) == true)
        {
            SwitchMode(DisplayMode.Novel);
            ShowWindow();
        }
        else
        {
            MessageBox.Show("加载小说失败！", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void SetVideoDefaultFolder()
    {
        string? folder = FolderPickerHelper.SelectFolder("选择视频文件夹");
        if (!string.IsNullOrEmpty(folder))
        {
            _videoDefaultFolder = folder;
            SaveAllSettings();
        }
    }

    private void VideoListMenuItem_SubmenuOpened(object sender, RoutedEventArgs e)
    {
        RefreshVideoListMenu();
    }

    private void RefreshVideoListMenu()
    {
        if (VideoListMenuItem == null) return;

        for (int i = VideoListMenuItem.Items.Count - 1; i >= 3; i--)
        {
            VideoListMenuItem.Items.RemoveAt(i);
        }

        if (string.IsNullOrEmpty(_videoDefaultFolder) || !Directory.Exists(_videoDefaultFolder))
        {
            if (NoVideoHintItem != null)
                NoVideoHintItem.Visibility = Visibility.Visible;
            return;
        }

        try
        {
            string[] videoExtensions = new[] { "*.mp4", "*.avi", "*.wmv", "*.mkv", "*.mov", "*.flv", "*.gif" };
            var videoFiles = new System.Collections.Generic.List<string>();

            foreach (string ext in videoExtensions)
            {
                videoFiles.AddRange(Directory.GetFiles(_videoDefaultFolder, ext, SearchOption.TopDirectoryOnly));
            }

            if (videoFiles.Count == 0)
            {
                if (NoVideoHintItem != null)
                {
                    NoVideoHintItem.Header = "(文件夹里没有视频文件)";
                    NoVideoHintItem.Visibility = Visibility.Visible;
                }
                return;
            }

            if (NoVideoHintItem != null)
                NoVideoHintItem.Visibility = Visibility.Collapsed;

            videoFiles.Sort(StringComparer.OrdinalIgnoreCase);

            foreach (string filePath in videoFiles)
            {
                string fileName = Path.GetFileNameWithoutExtension(filePath);
                var menuItem = new System.Windows.Controls.MenuItem();
                menuItem.Header = fileName;
                menuItem.IsCheckable = true;

                bool isCurrent = _currentVideoPath != null &&
                    Path.GetFullPath(_currentVideoPath).Equals(Path.GetFullPath(filePath), StringComparison.OrdinalIgnoreCase);
                menuItem.IsChecked = isCurrent;

                string capturedPath = filePath;
                menuItem.Click += (s, e) =>
                {
                    ShowWindow();
                    LoadVideoFromPath(capturedPath);
                };

                VideoListMenuItem.Items.Add(menuItem);
            }
        }
        catch
        {
            if (NoVideoHintItem != null)
            {
                NoVideoHintItem.Header = "(读取文件夹失败)";
                NoVideoHintItem.Visibility = Visibility.Visible;
            }
        }
    }

    private void LoadVideoFromPath(string filePath)
    {
        SwitchMode(DisplayMode.Video);
        ShowWindow();
        PlayVideoFile(filePath);
    }

    #endregion

    private void LoadNovelFile()
    {
        string? fileName = FileDialogHelper.OpenFile(
            "文本文件 (*.txt)|*.txt|所有文件 (*.*)|*.*",
            "选择小说文件",
            _novelDefaultFolder);

        if (fileName != null)
        {
            if (_novelReader?.LoadFile(fileName) == true)
            {
                SwitchMode(DisplayMode.Novel);
                ShowWindow();
            }
            else
            {
                MessageBox.Show("加载小说失败！", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    private void LoadVideoFile()
    {
        string? fileName = FileDialogHelper.OpenFile(
            "视频文件 (*.mp4;*.avi;*.wmv;*.gif;*.mkv)|*.mp4;*.avi;*.wmv;*.gif;*.mkv|所有文件 (*.*)|*.*",
            "选择视频文件",
            _videoDefaultFolder);

        if (fileName != null)
        {
            SwitchMode(DisplayMode.Video);
            ShowWindow();
            PlayVideoFile(fileName);
        }
    }

    private DispatcherTimer? _videoProgressTimer;
    private bool _isDraggingProgress = false;
    private bool _isVideoPlaying = false;
    private string? _currentVideoPath;

    private void PlayVideoFile(string filePath)
    {
        try
        {
            if (!File.Exists(filePath))
            {
                MessageBox.Show("视频文件不存在！", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            _currentVideoPath = filePath;
            VideoMediaElement.Source = new Uri(filePath, UriKind.Absolute);
            VideoMediaElement.Play();
            _isVideoPlaying = true;
            PlayPauseBtn.Content = "⏸";

            if (_videoProgressTimer == null)
            {
                _videoProgressTimer = new DispatcherTimer();
                _videoProgressTimer.Interval = TimeSpan.FromMilliseconds(200);
                _videoProgressTimer.Tick += VideoProgressTimer_Tick;
            }
            _videoProgressTimer.Start();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"加载视频出错：{ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void VideoProgressTimer_Tick(object? sender, EventArgs e)
    {
        if (_isDraggingProgress || VideoMediaElement.NaturalDuration.HasTimeSpan == false) return;

        try
        {
            var total = VideoMediaElement.NaturalDuration.TimeSpan;
            var current = VideoMediaElement.Position;

            if (total.TotalSeconds > 0)
            {
                double progress = current.TotalSeconds / total.TotalSeconds * 100;
                ProgressSlider.Value = progress;
                TimeTextBlock.Text = $"{FormatTime(current)} / {FormatTime(total)}";
            }
        }
        catch { }
    }

    private string FormatTime(TimeSpan time)
    {
        if (time.TotalHours >= 1)
        {
            return time.ToString(@"hh\:mm\:ss");
        }
        return time.ToString(@"mm\:ss");
    }

    private void VideoMediaElement_MediaEnded(object sender, RoutedEventArgs e)
    {
        VideoMediaElement.Position = TimeSpan.FromMilliseconds(100);
        VideoMediaElement.Play();
    }

    private void VideoMediaElement_MediaOpened(object sender, RoutedEventArgs e)
    {
        if (VideoMediaElement.NaturalDuration.HasTimeSpan)
        {
            var total = VideoMediaElement.NaturalDuration.TimeSpan;
            TimeTextBlock.Text = $"00:00 / {FormatTime(total)}";
        }
    }

    private void PlayPauseBtn_Click(object sender, RoutedEventArgs e)
    {
        if (_isVideoPlaying)
        {
            VideoMediaElement.Pause();
            _isVideoPlaying = false;
            PlayPauseBtn.Content = "▶";
        }
        else
        {
            VideoMediaElement.Play();
            _isVideoPlaying = true;
            PlayPauseBtn.Content = "⏸";
        }
    }

    private void VolumeSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (VideoMediaElement != null)
        {
            VideoMediaElement.Volume = e.NewValue / 100.0;
            VideoMediaElement.IsMuted = e.NewValue == 0;
        }
    }

    private void ProgressSlider_DragStarted(object sender, System.Windows.Controls.Primitives.DragStartedEventArgs e)
    {
        _isDraggingProgress = true;
    }

    private void ProgressSlider_DragCompleted(object sender, System.Windows.Controls.Primitives.DragCompletedEventArgs e)
    {
        _isDraggingProgress = false;
        if (VideoMediaElement.NaturalDuration.HasTimeSpan)
        {
            double ratio = ProgressSlider.Value / 100.0;
            VideoMediaElement.Position = TimeSpan.FromSeconds(
                VideoMediaElement.NaturalDuration.TimeSpan.TotalSeconds * ratio);
        }
    }

    #region 基金模式

    // 基金显示项视图模型
    public class FundDisplayItem : INotifyPropertyChanged
    {
        private FundMonitor.FundData _fundData;
        private MainWindow _window;

        public FundDisplayItem(FundMonitor.FundData fundData, MainWindow window)
        {
            _fundData = fundData;
            _window = window;
        }

        public string Code => _fundData.Code;
        public string Name => string.IsNullOrEmpty(_fundData.Name) ? _fundData.Code : _fundData.Name;
        public string Gsz => _fundData.Gsz;
        public string Gztime => _fundData.Gztime;
        public bool IsLoading => _fundData.IsLoading;
        public bool HasError => _fundData.HasError;

        private string _shareText = "";
        public string ShareText
        {
            get => _shareText;
            set
            {
                if (_shareText != value)
                {
                    _shareText = value;
                    if (decimal.TryParse(value, out decimal share) && share >= 0)
                    {
                        _fundData.Share = share;
                        _window._fundMonitor?.SaveToSettings();
                    }
                }
            }
        }

        public void InitShareText(string text)
        {
            _shareText = text;
        }

        public string GszzlText
        {
            get
            {
                if (_fundData.IsLoading) return "...";
                if (_fundData.HasError) return "错误";
                if (_fundData.Gszzl.HasValue)
                {
                    string sign = _fundData.Gszzl.Value >= 0 ? "+" : "";
                    return $"{sign}{_fundData.Gszzl:F2}%";
                }
                return "-";
            }
        }

        public string ProfitText
        {
            get
            {
                if (_fundData.Share <= 0 || _fundData.YesterdayNav <= 0 || !_fundData.Gszzl.HasValue)
                    return "-";
                decimal profit = _fundData.EstimatedProfit;
                string sign = profit >= 0 ? "+" : "";
                return $"{sign}{profit:F2}";
            }
        }

        public Brush RiseColor
        {
            get
            {
                if (_fundData.IsLoading || _fundData.HasError) return Brushes.Gray;
                if (_fundData.Gszzl.HasValue)
                {
                    return _fundData.Gszzl.Value >= 0
                        ? new SolidColorBrush(Color.FromRgb(0xFF, 0x52, 0x52))  // 红色
                        : new SolidColorBrush(Color.FromRgb(0x4C, 0xAF, 0x50)); // 绿色
                }
                return Brushes.Gray;
            }
        }

        public Brush ProfitColor
        {
            get
            {
                if (_fundData.Share <= 0) return Brushes.Gray;
                decimal profit = _fundData.EstimatedProfit;
                if (profit > 0) return new SolidColorBrush(Color.FromRgb(0xFF, 0x52, 0x52));
                if (profit < 0) return new SolidColorBrush(Color.FromRgb(0x4C, 0xAF, 0x50));
                return Brushes.Gray;
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }

    private void OnFundDataUpdated()
    {
        Dispatcher.BeginInvoke(new Action(() =>
        {
            UpdateFundDisplay();
        }));
    }

    private void UpdateFundDisplay()
    {
        if (_fundMonitor == null) return;

        _fundDisplayItems.Clear();
        foreach (var fund in _fundMonitor.Funds)
        {
            var item = new FundDisplayItem(fund, this);
            if (fund.Share > 0)
            {
                item.InitShareText(fund.Share.ToString("F2"));
            }
            _fundDisplayItems.Add(item);
        }

        FundDataList.ItemsSource = null;
        FundDataList.ItemsSource = _fundDisplayItems;

        UpdateTotalProfit();
    }

    private void UpdateTotalProfit()
    {
        if (_fundMonitor == null)
        {
            TotalProfitText.Text = "+0.00";
            return;
        }

        decimal total = _fundMonitor.GetTotalEstimatedProfit();
        string sign = total >= 0 ? "+" : "";
        TotalProfitText.Text = $"{sign}{total:F2}";
        TotalProfitText.Foreground = total >= 0
            ? new SolidColorBrush(Color.FromRgb(0xFF, 0x52, 0x52))
            : new SolidColorBrush(Color.FromRgb(0x4C, 0xAF, 0x50));
    }

    private async void AddFundBtn_Click(object sender, RoutedEventArgs e)
    {
        string code = FundCodeInput.Text.Trim();
        if (string.IsNullOrEmpty(code)) return;

        if (_fundMonitor == null) return;

        if (_fundMonitor.Funds.Exists(f => f.Code == code))
        {
            MessageBox.Show("该基金已添加！", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        AddFundBtn.Content = "...";
        AddFundBtn.IsEnabled = false;

        bool exists = await _fundMonitor.ValidateFundAsync(code);

        AddFundBtn.Content = "添加";
        AddFundBtn.IsEnabled = true;

        if (!exists)
        {
            MessageBox.Show($"基金代码 {code} 不存在，请检查后重试！", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        _fundMonitor.AddFund(code);
        _ = _fundMonitor.RefreshAllFundsAsync();
        FundCodeInput.Text = "";
    }

    private void RefreshFundBtn_Click(object sender, RoutedEventArgs e)
    {
        ShowWindow();
        _ = _fundMonitor?.RefreshAllFundsAsync();
    }

    private void AddFundMenu_Click(object sender, RoutedEventArgs e)
    {
        ShowWindow();
        SwitchMode(DisplayMode.Fund);
        FundCodeInput.Focus();
    }

    private void FundRefresh30_Click(object sender, RoutedEventArgs e) { SetFundRefreshInterval(30); }
    private void FundRefresh60_Click(object sender, RoutedEventArgs e) { SetFundRefreshInterval(60); }
    private void FundRefresh180_Click(object sender, RoutedEventArgs e) { SetFundRefreshInterval(180); }
    private void FundRefresh300_Click(object sender, RoutedEventArgs e) { SetFundRefreshInterval(300); }
    private void FundRefresh600_Click(object sender, RoutedEventArgs e) { SetFundRefreshInterval(600); }

    private void SetFundRefreshInterval(int seconds)
    {
        if (_fundMonitor != null)
        {
            _fundMonitor.SetRefreshInterval(seconds);
        }
        var settings = SettingsManager.Load();
        settings.FundRefreshSeconds = seconds;
        SettingsManager.Save();
        UpdateFundRefreshMenuChecks();
    }

    private void UpdateFundRefreshMenuChecks()
    {
        var settings = SettingsManager.Load();
        int seconds = settings.FundRefreshSeconds;
        if (FundRefresh30Item != null) FundRefresh30Item.IsChecked = seconds == 30;
        if (FundRefresh60Item != null) FundRefresh60Item.IsChecked = seconds == 60;
        if (FundRefresh180Item != null) FundRefresh180Item.IsChecked = seconds == 180;
        if (FundRefresh300Item != null) FundRefresh300Item.IsChecked = seconds == 300;
        if (FundRefresh600Item != null) FundRefresh600Item.IsChecked = seconds == 600;
    }

    private void ShareInput_PreviewTextInput(object sender, TextCompositionEventArgs e)
    {
        // 只允许输入数字和一个小数点
        if (sender is not TextBox textBox) return;
        string newText = textBox.Text;

        // 如果已经有小数点，不再允许输入
        if (e.Text == "." && newText.Contains("."))
        {
            e.Handled = true;
            return;
        }

        // 只允许数字和小数点
        e.Handled = !IsNumeric(e.Text);
    }

    private bool IsNumeric(string text)
    {
        return System.Text.RegularExpressions.Regex.IsMatch(text, @"^[0-9.]$");
    }

    #endregion
}
