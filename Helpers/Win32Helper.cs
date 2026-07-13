using System;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Windows.Interop;

namespace DockMini.Helpers;

public static class Win32Helper
{
    #region Constants

    public const int GWL_EXSTYLE = -20;
    public const int WS_EX_TRANSPARENT = 0x00000020;
    public const int WS_EX_TOOLWINDOW = 0x00000080;
    public const int WS_EX_TOPMOST = 0x00000008;
    public const int WS_EX_NOACTIVATE = 0x08000000;

    public const uint SWP_NOSIZE = 0x0001;
    public const uint SWP_NOMOVE = 0x0002;
    public const uint SWP_NOZORDER = 0x0004;
    public const uint SWP_NOACTIVATE = 0x0010;
    public const uint SWP_SHOWWINDOW = 0x0040;
    public const int HWND_TOPMOST = -1;
    public const int HWND_NOTOPMOST = -2;
    public const int HWND_TOP = 0;
    public const int HWND_BOTTOM = 1;

    public const int WM_HOTKEY = 0x0312;
    public const int WM_DISPLAYCHANGE = 0x007E;
    public const int WM_TASKBARCREATED = 0x0400 + 1045;
    public const int WM_NCLBUTTONDOWN = 0x00A1;
    public const int HTCAPTION = 2;

    public const uint CC_RGBINIT = 0x00000001;
    public const uint CC_FULLOPEN = 0x00000002;
    public const uint CC_ANYCOLOR = 0x00000100;

    public const int WM_LBUTTONDOWN = 0x0201;
    public const int WM_LBUTTONUP = 0x0202;
    public const int WM_MOUSEMOVE = 0x0200;
    public const uint MK_LBUTTON = 0x0001;

    #endregion

    #region Structures

    [StructLayout(LayoutKind.Sequential)]
    public struct POINT
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
        public int Width => Right - Left;
        public int Height => Bottom - Top;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct MSG
    {
        public IntPtr hwnd;
        public int message;
        public IntPtr wParam;
        public IntPtr lParam;
        public int time;
        public POINT pt;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct CHOOSECOLOR
    {
        public int lStructSize;
        public IntPtr hwndOwner;
        public IntPtr hInstance;
        public int rgbResult;
        public IntPtr lpCustColors;
        public uint Flags;
        public IntPtr lCustData;
        public IntPtr lpfnHook;
        public string? lpTemplateName;
    }

    #endregion

    #region User32.dll

    [DllImport("user32.dll", SetLastError = true)]
    public static extern IntPtr FindWindow(string lpClassName, string? lpWindowName);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

    [DllImport("user32.dll", SetLastError = true)]
    public static extern int GetWindowLong(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", SetLastError = true)]
    public static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool SetWindowPos(IntPtr hWnd, int hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    [DllImport("user32.dll")]
    public static extern uint RegisterWindowMessage(string lpString);

    [DllImport("user32.dll")]
    public static extern IntPtr GetActiveWindow();

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

    public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    public static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

    [DllImport("user32.dll", SetLastError = true)]
    public static extern IntPtr FindWindowEx(IntPtr hWndParent, IntPtr hWndChildAfter, string lpszClass, string? lpszWindow);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool ReleaseCapture();

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    public static extern IntPtr SendMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool GetCursorPos(out POINT lpPoint);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool PeekMessage(out MSG lpMsg, IntPtr hWnd, uint wMsgFilterMin, uint wMsgFilterMax, uint wRemoveMsg);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool TranslateMessage(ref MSG lpMsg);

    [DllImport("user32.dll")]
    public static extern IntPtr DispatchMessage(ref MSG lpMsg);

    [DllImport("user32.dll")]
    public static extern IntPtr SetCapture(IntPtr hWnd);

    [DllImport("comdlg32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool ChooseColor(ref CHOOSECOLOR lpcc);

    public const uint PM_REMOVE = 0x0001;
    public const uint PM_NOYIELD = 0x0002;

    [DllImport("shell32.dll", CharSet = CharSet.Auto)]
    public static extern IntPtr SHBrowseForFolder(ref BROWSEINFO lpbi);

    [DllImport("shell32.dll", CharSet = CharSet.Auto)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool SHGetPathFromIDList(IntPtr pidl, StringBuilder pszPath);

    public const uint BIF_RETURNONLYFSDIRS = 0x00000001;
    public const uint BIF_NEWDIALOGSTYLE = 0x00000040;
    public const uint BIF_EDITBOX = 0x00000010;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    public struct BROWSEINFO
    {
        public IntPtr hwndOwner;
        public IntPtr pidlRoot;
        public string pszDisplayName;
        public string lpszTitle;
        public uint ulFlags;
        public IntPtr lpfn;
        public IntPtr lParam;
        public int iImage;
    }

    #endregion

    #region Shell32.dll

    [DllImport("shell32.dll")]
    public static extern uint SHAppBarMessage(uint dwMessage, ref APPBARDATA pData);

    public const uint ABM_GETTASKBARPOS = 0x00000005;
    public const uint ABM_GETSTATE = 0x00000004;
    public const uint ABS_AUTOHIDE = 0x00000001;

    public enum AppBarEdge : uint
    {
        Left = 0,
        Top = 1,
        Right = 2,
        Bottom = 3
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct APPBARDATA
    {
        public uint cbSize;
        public IntPtr hWnd;
        public uint uCallbackMessage;
        public AppBarEdge uEdge;
        public RECT rc;
        public IntPtr lParam;
    }

    #endregion

    #region DPI Helper

    [DllImport("user32.dll")]
    public static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint dwFlags);

    [DllImport("shcore.dll")]
    public static extern int GetDpiForMonitor(IntPtr hmonitor, int dpiType, out uint dpiX, out uint dpiY);

    public const int MONITOR_DEFAULTTONEAREST = 2;
    public const int MDT_EFFECTIVE_DPI = 0;

    public static double GetDpiScale(IntPtr hWnd)
    {
        try
        {
            IntPtr hMonitor = MonitorFromWindow(hWnd, MONITOR_DEFAULTTONEAREST);
            if (hMonitor == IntPtr.Zero) return 1.0;

            GetDpiForMonitor(hMonitor, MDT_EFFECTIVE_DPI, out uint dpiX, out _);
            return dpiX / 96.0;
        }
        catch
        {
            return 1.0;
        }
    }

    #endregion

    #region Helper Methods

    public static RECT GetTaskbarRect()
    {
        APPBARDATA data = new APPBARDATA();
        data.cbSize = (uint)Marshal.SizeOf(typeof(APPBARDATA));
        SHAppBarMessage(ABM_GETTASKBARPOS, ref data);
        return data.rc;
    }

    public static RECT GetSystemTrayRect()
    {
        IntPtr taskbarHwnd = FindWindow("Shell_TrayWnd", null);
        if (taskbarHwnd == IntPtr.Zero)
        {
            return GetTaskbarRect();
        }

        IntPtr trayNotify = FindWindowEx(taskbarHwnd, IntPtr.Zero, "TrayNotifyWnd", null);
        if (trayNotify == IntPtr.Zero)
        {
            trayNotify = FindWindowEx(taskbarHwnd, IntPtr.Zero, "System.Windows.Forms.ToolbarWindow32", null);
        }
        if (trayNotify != IntPtr.Zero && GetWindowRect(trayNotify, out RECT trayRect))
        {
            return trayRect;
        }

        RECT taskbarRect = GetTaskbarRect();
        taskbarRect.Left = taskbarRect.Right - 300;
        return taskbarRect;
    }

    public static bool IsTaskbarAutoHide()
    {
        APPBARDATA data = new APPBARDATA();
        data.cbSize = (uint)Marshal.SizeOf(typeof(APPBARDATA));
        uint state = SHAppBarMessage(ABM_GETSTATE, ref data);
        return (state & ABS_AUTOHIDE) != 0;
    }

    public static void SetWindowTransparent(IntPtr hWnd, bool transparent)
    {
        int exStyle = GetWindowLong(hWnd, GWL_EXSTYLE);
        if (transparent)
        {
            exStyle |= WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE;
        }
        else
        {
            exStyle &= ~WS_EX_TRANSPARENT;
            exStyle &= ~WS_EX_TOOLWINDOW;
        }
        SetWindowLong(hWnd, GWL_EXSTYLE, exStyle);
    }

    public static void SetWindowTopmost(IntPtr hWnd, bool topmost)
    {
        SetWindowPos(hWnd, topmost ? HWND_TOPMOST : HWND_NOTOPMOST, 0, 0, 0, 0,
            SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE | SWP_SHOWWINDOW);
    }

    public static void BringToFront(IntPtr hWnd)
    {
        SetWindowPos(hWnd, HWND_TOPMOST, 0, 0, 0, 0,
            SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE | SWP_SHOWWINDOW);
        SetWindowPos(hWnd, HWND_TOP, 0, 0, 0, 0,
            SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE | SWP_SHOWWINDOW);
    }

    public static void StartDrag(IntPtr hWnd)
    {
        ReleaseCapture();
        SendMessage(hWnd, WM_NCLBUTTONDOWN, (IntPtr)HTCAPTION, IntPtr.Zero);
    }

    /// <summary>
    /// 使用Win32消息循环实现窗口拖拽
    /// </summary>
    public static void StartWindowDrag(IntPtr hWnd)
    {
        // 获取鼠标初始位置
        GetCursorPos(out POINT mousePos);

        // 获取窗口初始位置
        GetWindowRect(hWnd, out RECT windowRect);

        // 计算初始偏移（鼠标相对于窗口左上角的位置）
        int offsetX = mousePos.X - windowRect.Left;
        int offsetY = mousePos.Y - windowRect.Top;

        // 捕获鼠标
        SetCapture(hWnd);

        MSG msg;
        bool dragging = true;

        // 消息循环
        while (dragging)
        {
            if (PeekMessage(out msg, IntPtr.Zero, 0, 0, PM_REMOVE))
            {
                if (msg.message == WM_LBUTTONUP)
                {
                    dragging = false;
                }
                else if (msg.message == WM_MOUSEMOVE)
                {
                    // 检查左键是否仍然按下
                    if ((msg.wParam.ToInt64() & MK_LBUTTON) != 0)
                    {
                        GetCursorPos(out POINT newPos);
                        // 移动窗口
                        SetWindowPos(hWnd, 0,
                            newPos.X - offsetX,
                            newPos.Y - offsetY,
                            0, 0, SWP_NOSIZE | SWP_NOZORDER);
                    }
                }
                else if (msg.message == WM_LBUTTONDOWN && msg.hwnd != hWnd)
                {
                    // 如果在其他地方按下左键，停止拖拽
                    dragging = false;
                }
                else
                {
                    TranslateMessage(ref msg);
                    DispatchMessage(ref msg);
                }
            }

            // 添加小延迟避免CPU占用过高
            System.Threading.Thread.Sleep(10);
        }

        ReleaseCapture();
    }

    public static Color? ShowColorDialog(Color initialColor)
    {
        int[] customColors = new int[16];
        for (int i = 0; i < 16; i++)
        {
            customColors[i] = 0xFFFFFF;
        }

        GCHandle handle = GCHandle.Alloc(customColors, GCHandleType.Pinned);
        try
        {
            CHOOSECOLOR cc = new CHOOSECOLOR();
            cc.lStructSize = Marshal.SizeOf(cc);
            cc.hwndOwner = IntPtr.Zero;
            cc.rgbResult = ColorToBgr(initialColor);
            cc.lpCustColors = handle.AddrOfPinnedObject();
            cc.Flags = CC_RGBINIT | CC_FULLOPEN | CC_ANYCOLOR;

            if (ChooseColor(ref cc))
            {
                return BgrToColor(cc.rgbResult);
            }
            return null;
        }
        finally
        {
            handle.Free();
        }
    }

    private static int ColorToBgr(Color c)
    {
        return c.R | (c.G << 8) | (c.B << 16);
    }

    private static Color BgrToColor(int bgr)
    {
        return Color.FromRgb(
            (byte)(bgr & 0xFF),
            (byte)((bgr >> 8) & 0xFF),
            (byte)((bgr >> 16) & 0xFF));
    }

    #endregion
}
