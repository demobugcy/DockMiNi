using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Threading;
using System.Runtime.InteropServices;

namespace DockMini.Modules;

public class VideoPlayer
{
    private Window? _videoWindow;
    private MediaElement? _mediaElement;
    private DispatcherTimer? _maintainTimer;
    private string? _pendingVideoPath;
    private double _lastLeft;
    private double _lastTop;
    private Window? _parent;
    private double _offsetX;
    private double _offsetY;

    public string? VideoPath { get; private set; }
    public bool IsPlaying { get; private set; }
    public bool IsInitialized => _videoWindow != null;

    public void CreateWindow(Window parent, double width, double height)
    {
        if (_videoWindow != null) return;
        _parent = parent;

        _mediaElement = new MediaElement
        {
            LoadedBehavior = MediaState.Manual,
            UnloadedBehavior = MediaState.Manual,
            IsMuted = false,
            Volume = 1.0,
            Stretch = System.Windows.Media.Stretch.UniformToFill,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Width = width,
            Height = height
        };
        _mediaElement.MediaEnded += (s, e) =>
        {
            try { _mediaElement.Position = TimeSpan.FromMilliseconds(100); _mediaElement.Play(); } catch { }
        };

        _videoWindow = new Window
        {
            WindowStyle = WindowStyle.None,
            AllowsTransparency = true,
            Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Colors.Transparent),
            Topmost = true,
            ShowInTaskbar = false,
            ResizeMode = ResizeMode.NoResize,
            Width = width,
            Height = height,
            Content = _mediaElement,
            Owner = parent
        };

        _videoWindow.Closed += (s, e) =>
        {
            _maintainTimer?.Stop();
            _mediaElement?.Stop();
            _mediaElement = null;
            _videoWindow = null;
            IsPlaying = false;
        };

        _offsetX = 350;
        _offsetY = 0;

        UpdatePosition();
        _videoWindow.Show();

        _maintainTimer = new DispatcherTimer();
        _maintainTimer.Interval = TimeSpan.FromMilliseconds(500);
        _maintainTimer.Tick += (s, e) => MaintainWindow();
        _maintainTimer.Start();

        if (_pendingVideoPath != null)
        {
            LoadVideo(_pendingVideoPath);
            _pendingVideoPath = null;
        }
    }

    private void UpdatePosition()
    {
        if (_videoWindow == null || _parent == null) return;

        double targetLeft = _parent.Left + _offsetX;
        double targetTop = _parent.Top + (_parent.Height - _videoWindow.Height) / 2 + _offsetY;

        if (Math.Abs(targetLeft - _lastLeft) > 0.5 || Math.Abs(targetTop - _lastTop) > 0.5)
        {
            _videoWindow.Left = targetLeft;
            _videoWindow.Top = targetTop;
            _lastLeft = targetLeft;
            _lastTop = targetTop;
        }
    }

    private void MaintainWindow()
    {
        if (_videoWindow == null || !_videoWindow.IsVisible) return;

        try
        {
            UpdatePosition();

            if (!_videoWindow.Topmost)
            {
                _videoWindow.Topmost = true;
            }

            var hwnd = new WindowInteropHelper(_videoWindow).Handle;
            if (hwnd != IntPtr.Zero)
            {
                const uint SWP_NOMOVE = 0x0002;
                const uint SWP_NOSIZE = 0x0001;
                const uint SWP_NOACTIVATE = 0x0010;
                const uint SWP_SHOWWINDOW = 0x0040;
                const int HWND_TOPMOST = -1;

                SetWindowPos(hwnd, (IntPtr)HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE | SWP_SHOWWINDOW);
            }
        }
        catch { }
    }

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

    public bool LoadVideo(string filePath)
    {
        if (!File.Exists(filePath)) return false;
        VideoPath = filePath;

        if (_videoWindow == null)
        {
            _pendingVideoPath = filePath;
            return true;
        }

        try
        {
            _mediaElement?.Dispatcher.BeginInvoke(new Action(() =>
            {
                try
                {
                    if (_mediaElement == null) return;
                    _mediaElement.Source = null;
                    _mediaElement.Source = new Uri(filePath, UriKind.Absolute);
                    _mediaElement.Play();
                    IsPlaying = true;
                }
                catch { }
            }), DispatcherPriority.Background);

            return true;
        }
        catch
        {
            return false;
        }
    }

    public void Show()
    {
        if (_videoWindow != null)
        {
            _videoWindow.Show();
            _maintainTimer?.Start();
        }
    }

    public void Hide()
    {
        _videoWindow?.Hide();
    }

    public void Stop()
    {
        try
        {
            _mediaElement?.Stop();
            IsPlaying = false;
        }
        catch { }
    }

    public void Cleanup()
    {
        _maintainTimer?.Stop();
        try { _videoWindow?.Close(); } catch { }
        _videoWindow = null;
        _mediaElement = null;
        IsPlaying = false;
    }
}
