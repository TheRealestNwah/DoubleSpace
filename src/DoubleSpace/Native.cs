using System.Runtime.InteropServices;
using System.Text;

namespace DoubleSpace;

internal static class Native
{
    public const int WH_KEYBOARD_LL = 13, WH_MOUSE_LL = 14;
    public const int WM_KEYDOWN = 0x100, WM_SYSKEYDOWN = 0x104;
    public const int WM_LBUTTONDOWN = 0x201, WM_RBUTTONDOWN = 0x204, WM_MBUTTONDOWN = 0x207;

    /// <summary>Marks our own keystrokes so the hook ignores them.</summary>
    public static readonly IntPtr Marker = 0x44535043;

    public delegate IntPtr HookProc(int code, IntPtr wParam, IntPtr lParam);
    public delegate void WinEventProc(IntPtr hook, uint e, IntPtr window, int obj, int child, uint thread, uint time);

    public const uint EVENT_SYSTEM_FOREGROUND = 3;
    [DllImport("user32.dll")]
    public static extern IntPtr SetWinEventHook(uint min, uint max, IntPtr module, WinEventProc proc, uint processId, uint threadId, uint flags);
    [DllImport("user32.dll")] public static extern bool UnhookWinEvent(IntPtr hook);

    [StructLayout(LayoutKind.Sequential)]
    public struct KeyboardData
    {
        public uint VkCode, ScanCode, Flags, Time;
        public IntPtr ExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KeyboardInput
    {
        public ushort Vk, Scan;
        public uint Flags, Time;
        public IntPtr ExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MouseInput
    {
        public int X, Y;
        public uint Data, Flags, Time;
        public IntPtr ExtraInfo;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct InputUnion
    {
        [FieldOffset(0)] public KeyboardInput Keyboard;
        [FieldOffset(0)] public MouseInput Mouse; // the largest member, sets the size Windows expects
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Input
    {
        public uint Type;
        public InputUnion Union;
    }

    [DllImport("user32.dll", SetLastError = true)]
    public static extern IntPtr SetWindowsHookEx(int id, HookProc proc, IntPtr module, uint threadId);
    [DllImport("user32.dll")] public static extern bool UnhookWindowsHookEx(IntPtr hook);
    [DllImport("user32.dll")] public static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr wParam, IntPtr lParam);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr GetModuleHandle(string? name);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);
    [DllImport("user32.dll")] public static extern IntPtr GetKeyboardLayout(uint threadId);
    [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int vk);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern int ToUnicodeEx(uint vk, uint scan, byte[] state, StringBuilder buffer, int size, uint flags, IntPtr layout);
    [DllImport("user32.dll")] private static extern uint SendInput(uint count, Input[] inputs, int size);

    public static bool IsDown(Keys key) => (GetAsyncKeyState((int)key) & 0x8000) != 0;

    /// <summary>Backspaces, then text, then optionally the swallowed key again, as one uninterrupted batch.</summary>
    public static void Send(int backspaces, string text, Keys? thenPress = null)
    {
        var inputs = new List<Input>();
        void Add(Keys vk, char unicode, uint flags)
        {
            foreach (var up in new uint[] { 0, 2 }) // 2 = KEYEVENTF_KEYUP
                inputs.Add(new Input
                {
                    Type = 1, // keyboard
                    Union = new InputUnion
                    {
                        Keyboard = new KeyboardInput { Vk = (ushort)vk, Scan = unicode, Flags = flags | up, ExtraInfo = Marker },
                    },
                });
        }

        for (var i = 0; i < backspaces; i++) Add(Keys.Back, '\0', 0);
        foreach (var c in text) Add(Keys.None, c, 4); // 4 = KEYEVENTF_UNICODE
        if (thenPress is { } key) Add(key, '\0', 0);
        SendInput((uint)inputs.Count, inputs.ToArray(), Marshal.SizeOf<Input>());
    }
}
