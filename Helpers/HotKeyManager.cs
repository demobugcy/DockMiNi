using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;

namespace DockMini.Helpers;

public class HotKeyManager : IDisposable
{
    private readonly IntPtr _hWnd;
    private readonly HwndSource _source;
    private readonly Dictionary<int, Action> _hotKeyCallbacks = new();
    private int _nextId = 0x0000;

    [Flags]
    public enum KeyModifiers : uint
    {
        None = 0x0000,
        Alt = 0x0001,
        Ctrl = 0x0002,
        Shift = 0x0004,
        Win = 0x0008,
        NoRepeat = 0x4000
    }

    public HotKeyManager(Window window)
    {
        var helper = new WindowInteropHelper(window);
        _hWnd = helper.Handle;
        _source = HwndSource.FromHwnd(_hWnd);
        _source.AddHook(HwndHook);
    }

    public bool RegisterHotKey(KeyModifiers modifiers, System.Windows.Input.Key key, Action callback)
    {
        int id = System.Threading.Interlocked.Increment(ref _nextId);

        uint vk = (uint)KeyInterop.VirtualKeyFromKey(key);
        uint mods = (uint)modifiers;

        bool result = Win32Helper.UnregisterHotKey(_hWnd, id);
        result = Win32Helper.RegisterHotKey(_hWnd, id, mods, vk);

        if (result)
        {
            _hotKeyCallbacks[id] = callback;
        }

        return result;
    }

    public void UnregisterAll()
    {
        foreach (var id in _hotKeyCallbacks.Keys)
        {
            Win32Helper.UnregisterHotKey(_hWnd, id);
        }
        _hotKeyCallbacks.Clear();
    }

    private IntPtr HwndHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == Win32Helper.WM_HOTKEY)
        {
            int id = wParam.ToInt32();
            if (_hotKeyCallbacks.TryGetValue(id, out var callback))
            {
                callback?.Invoke();
                handled = true;
            }
        }
        return IntPtr.Zero;
    }

    public void Dispose()
    {
        UnregisterAll();
        _source.RemoveHook(HwndHook);
    }
}
