using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;

namespace DockMini.Helpers;

public class MouseWheelHook : IDisposable
{
    private const int WH_MOUSE_LL = 14;
    private const int WM_MOUSEWHEEL = 0x020A;
    private const int WM_MOUSEHWHEEL = 0x020E;

    private LowLevelMouseProc? _proc;
    private IntPtr _hookId = IntPtr.Zero;
    private Window? _targetWindow;

    public event Action<int>? WheelScroll;

    public bool IsEnabled { get; set; } = true;
    public int ScrollLinesPerTick { get; set; } = 1;

    public void Start(Window window)
    {
        _targetWindow = window;
        if (_hookId != IntPtr.Zero) return;

        _proc = HookCallback;
        _hookId = SetHook(_proc);
    }

    public void Stop()
    {
        if (_hookId != IntPtr.Zero)
        {
            UnhookWindowsHookEx(_hookId);
            _hookId = IntPtr.Zero;
        }
    }

    private IntPtr SetHook(LowLevelMouseProc proc)
    {
        using Process curProcess = Process.GetCurrentProcess();
        if (curProcess.MainModule == null) return IntPtr.Zero;
        using ProcessModule curModule = curProcess.MainModule;
        return SetWindowsHookEx(WH_MOUSE_LL, proc, GetModuleHandle(curModule.ModuleName), 0);
    }

    private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0 && wParam == (IntPtr)WM_MOUSEWHEEL && IsEnabled && _targetWindow != null)
        {
            MSLLHOOKSTRUCT hookStruct = Marshal.PtrToStructure<MSLLHOOKSTRUCT>(lParam);
            int delta = (short)(hookStruct.mouseData >> 16);

            try
            {
                Point mousePos = new Point(hookStruct.pt.x, hookStruct.pt.y);
                Point windowTopLeft = _targetWindow.PointFromScreen(mousePos);

                if (windowTopLeft.X >= 0 && windowTopLeft.X <= _targetWindow.ActualWidth &&
                    windowTopLeft.Y >= 0 && windowTopLeft.Y <= _targetWindow.ActualHeight)
                {
                    int scrollAmount = delta / 120;
                    if (scrollAmount != 0)
                    {
                        WheelScroll?.Invoke(scrollAmount * ScrollLinesPerTick);
                        return (IntPtr)1;
                    }
                }
            }
            catch { }
        }

        return CallNextHookEx(_hookId, nCode, wParam, lParam);
    }

    public void Dispose()
    {
        Stop();
    }

    #region Win32 API

    private delegate IntPtr LowLevelMouseProc(int nCode, IntPtr wParam, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT
    {
        public int x;
        public int y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MSLLHOOKSTRUCT
    {
        public POINT pt;
        public uint mouseData;
        public uint flags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelMouseProc lpfn, IntPtr hMod, uint dwThreadId);

    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnhookWindowsHookEx(IntPtr hhk);

    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern IntPtr GetModuleHandle(string lpModuleName);

    #endregion
}
