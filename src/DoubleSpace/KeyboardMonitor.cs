using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace DoubleSpace;

/// <summary>Feeds keystrokes to the engine and applies its edits. Install on a thread with a message loop.</summary>
internal sealed class KeyboardMonitor : IDisposable
{
    private readonly Engine _engine = new();
    private readonly FieldInspector _inspector = new();
    private readonly Native.HookProc _keyboardProc, _mouseProc; // held so they aren't garbage collected
    private readonly Native.WinEventProc _foregroundProc;
    private readonly IntPtr _keyboardHook, _mouseHook, _foregroundHook;
    private HashSet<string> _excludedApps = [];
    private bool _excluded;

    public bool Enabled { get; set; } = true;

    public KeyboardMonitor()
    {
        LoadLists();
        _keyboardProc = OnKey;
        _mouseProc = OnMouse;
        var module = Native.GetModuleHandle(null);
        _keyboardHook = Native.SetWindowsHookEx(Native.WH_KEYBOARD_LL, _keyboardProc, module, 0);
        _mouseHook = Native.SetWindowsHookEx(Native.WH_MOUSE_LL, _mouseProc, module, 0);
        if (_keyboardHook == IntPtr.Zero || _mouseHook == IntPtr.Zero)
            throw new System.ComponentModel.Win32Exception();

        // React to window switches before the first keystroke, so an empty box is already known.
        _foregroundProc = (_, _, window, _, _, _, _) => OnForeground(window);
        _foregroundHook = Native.SetWinEventHook(Native.EVENT_SYSTEM_FOREGROUND, Native.EVENT_SYSTEM_FOREGROUND,
            IntPtr.Zero, _foregroundProc, 0, 0, 0);
        OnForeground(Native.GetForegroundWindow());
    }

    private void OnForeground(IntPtr window)
    {
        Native.GetWindowThreadProcessId(window, out var processId);
        LoadLists(); // picks up edits to the text files
        _excluded = IsExcluded(processId);
        Moved();
    }

    private void LoadLists()
    {
        _excludedApps = Lists.ParseApps(Lists.Read(Lists.ExcludedAppsFile, Lists.DefaultExcludedApps));
        _engine.Contractions = Lists.ParseContractions(Lists.Read(Lists.ContractionsFile, Lists.DefaultContractions));
    }

    private void Moved()
    {
        _engine.Reset();
        _inspector.Refresh();
    }

    private IntPtr OnMouse(int code, IntPtr wParam, IntPtr lParam)
    {
        if (code >= 0 && (int)wParam is Native.WM_LBUTTONDOWN or Native.WM_RBUTTONDOWN or Native.WM_MBUTTONDOWN)
            Moved();
        return Native.CallNextHookEx(_mouseHook, code, wParam, lParam);
    }

    private IntPtr OnKey(int code, IntPtr wParam, IntPtr lParam)
    {
        if (code >= 0 && (int)wParam is Native.WM_KEYDOWN or Native.WM_SYSKEYDOWN)
        {
            var data = Marshal.PtrToStructure<Native.KeyboardData>(lParam);
            if (data.ExtraInfo != Native.Marker && Handle(data)) return 1;
        }
        return Native.CallNextHookEx(_keyboardHook, code, wParam, lParam);
    }

    /// <returns>True to swallow the key.</returns>
    private bool Handle(Native.KeyboardData data)
    {
        var key = (Keys)data.VkCode;
        if (key is Keys.ShiftKey or Keys.LShiftKey or Keys.RShiftKey or Keys.ControlKey or Keys.LControlKey
            or Keys.RControlKey or Keys.Menu or Keys.LMenu or Keys.RMenu or Keys.CapsLock or Keys.NumLock)
            return false;

        var thread = Native.GetWindowThreadProcessId(Native.GetForegroundWindow(), out _);
        if (!Enabled || _excluded) return false;

        bool ctrl = Native.IsDown(Keys.ControlKey), alt = Native.IsDown(Keys.Menu);
        bool shortcut = ctrl != alt // Ctrl+Alt together is AltGr, which types characters
            || Native.IsDown(Keys.LWin) || Native.IsDown(Keys.RWin);

        var field = _inspector.Current;
        if (field is Field.Unknown or Field.Protected)
        {
            _engine.Reset();
            if (key is Keys.Tab or Keys.Enter || shortcut) _inspector.Refresh();
            return false;
        }
        if (field == Field.Empty) _engine.MarkEmpty();

        if (shortcut) { Moved(); return false; }

        if (key == Keys.Back)
        {
            if (ctrl) { Moved(); return false; }
            return Apply(_engine.Backspace(), null);
        }

        if (key == Keys.Enter)
            return Apply(_engine.Type('\n', Environment.TickCount64), Keys.Enter);

        var c = key == Keys.Tab ? null : ToChar(data, thread);
        if (c is null) { Moved(); return false; } // arrows, Home, Delete, Tab, dead keys and so on
        return Apply(_engine.Type(c.Value, Environment.TickCount64), null);
    }

    private static bool Apply(Edit? edit, Keys? key)
    {
        if (edit is not { } e) return false;
        Native.Send(e.Delete, e.Insert, e.PassKey ? key : null);
        return true;
    }

    private static char? ToChar(Native.KeyboardData data, uint thread)
    {
        var state = new byte[256];
        if (Native.IsDown(Keys.ShiftKey)) state[(int)Keys.ShiftKey] = 0x80;
        if (Native.IsDown(Keys.ControlKey)) state[(int)Keys.ControlKey] = 0x80;
        if (Native.IsDown(Keys.Menu)) state[(int)Keys.Menu] = 0x80;
        if (Control.IsKeyLocked(Keys.CapsLock)) state[(int)Keys.CapsLock] = 1;

        var buffer = new StringBuilder(8);
        // Flag 4: translate without disturbing the pending dead-key state.
        var count = Native.ToUnicodeEx(data.VkCode, data.ScanCode, state, buffer, buffer.Capacity, 4,
            Native.GetKeyboardLayout(thread));
        return count == 1 && !char.IsControl(buffer[0]) ? buffer[0] : null;
    }

    private bool IsExcluded(uint processId)
    {
        try
        {
            using var process = Process.GetProcessById((int)processId);
            return _excludedApps.Contains(process.ProcessName);
        }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException)
        {
            return true; // can't tell what it is, so leave it alone
        }
    }

    public void Dispose()
    {
        Native.UnhookWindowsHookEx(_keyboardHook);
        Native.UnhookWindowsHookEx(_mouseHook);
        Native.UnhookWinEvent(_foregroundHook);
    }
}
