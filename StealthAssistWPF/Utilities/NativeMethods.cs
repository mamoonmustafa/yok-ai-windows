using System;
using System.Runtime.InteropServices;
using System.Text;

namespace StealthAssistWPF.Utilities
{
    public static class NativeMethods
    {
        // Add to your NativeMethods.cs class

        // Window message constants
        public const int WM_GETTEXT = 0x000D;
        public const int WM_GETTEXTLENGTH = 0x000E;

        // Window style constants - you already have these but ensure they're correct
        public const int GWL_EXSTYLE = -20;
        public const int WS_EX_LAYERED = 0x80000;
        public const int WS_EX_TOOLWINDOW = 0x80;
        public const int WDA_NONE = 0x00000000;
        public const int WDA_MONITOR = 0x00000001;
        public const int WDA_EXCLUDEFROMCAPTURE = 0x00000011;

        // LayeredWindowAttributes flags
        public const uint LWA_ALPHA = 0x2;
        public const uint LWA_COLORKEY = 0x1;

        // Add these additional constants for enhanced stealth
        public const int HWND_TOPMOST = -1;
        public const int HWND_NOTOPMOST = -2;
        public const int SWP_NOMOVE = 0x0002;
        public const int SWP_NOSIZE = 0x0001;
        public const int SWP_NOACTIVATE = 0x0010;
        public const int SWP_SHOWWINDOW = 0x0040;

        // Import additional methods for window manipulation
        [DllImport("user32.dll")]
        public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool SetLayeredWindowAttributes(IntPtr hwnd, uint crKey, byte bAlpha, uint dwFlags);

        [DllImport("user32.dll", EntryPoint = "SetWindowDisplayAffinity", SetLastError = true)]
        private static extern bool SetWindowDisplayAffinityNative(IntPtr hWnd, uint dwAffinity);

        /// <summary>
        /// True when started with --screenshot-mode: the window stays visible to screenshots and screen sharing
        /// (for documentation and debugging). Off by default.
        /// </summary>
        public static bool ScreenshotMode =
            Array.Exists(Environment.GetCommandLineArgs(), a => string.Equals(a, "--screenshot-mode", StringComparison.OrdinalIgnoreCase));

        public static bool SetWindowDisplayAffinity(IntPtr hWnd, uint dwAffinity)
        {
            return SetWindowDisplayAffinityNative(hWnd, ScreenshotMode ? (uint)WDA_NONE : dwAffinity);
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct OSVERSIONINFOEX
        {
            public int dwOSVersionInfoSize;
            public int dwMajorVersion;
            public int dwMinorVersion;
            public int dwBuildNumber;
            public int dwPlatformId;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string szCSDVersion;
            public ushort wServicePackMajor;
            public ushort wServicePackMinor;
            public ushort wSuiteMask;
            public byte wProductType;
            public byte wReserved;
        }

        [DllImport("ntdll.dll", CharSet = CharSet.Unicode)]
        private static extern int RtlGetVersion(ref OSVERSIONINFOEX info);

        /// <summary>
        /// The real Windows build number. Environment.OSVersion can report an older version when the
        /// app manifest doesn't list the newer OS, RtlGetVersion doesn't. 0 if it can't be read.
        /// </summary>
        public static int WindowsBuild
        {
            get
            {
                try
                {
                    var info = new OSVERSIONINFOEX { dwOSVersionInfoSize = Marshal.SizeOf(typeof(OSVERSIONINFOEX)) };
                    return RtlGetVersion(ref info) == 0 ? info.dwBuildNumber : 0;
                }
                catch
                {
                    return 0;
                }
            }
        }

        /// <summary>
        /// WDA_EXCLUDEFROMCAPTURE really hides the window only from Windows 10 version 2004 (build 19041).
        /// On older builds Windows accepts it but treats it as WDA_MONITOR: a black box in captures.
        /// </summary>
        public static bool CaptureExclusionSupported
        {
            get
            {
                int build = WindowsBuild;
                return build == 0 || build >= 19041; // unknown build: assume a current Windows
            }
        }

        [DllImport("user32.dll", SetLastError = true)]
        public static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

        [DllImport("dwmapi.dll")]
        public static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        // DWM constants for Windows 10/11 exclusive capture blocking
        public const int DWMWA_CLOAK = 13;
        public const int DWMWA_EXCLUDED_FROM_PEEK = 12;
        public const int DWM_CLOAKED_APP = 0x00000001;


        public static void EnhanceStealthForRelease(IntPtr windowHandle)
        {
            try
            {
                // Apply all available stealth techniques
                if (windowHandle != IntPtr.Zero)
                {
                    // 1. Make window layered and hide from taskbar
                    int exStyle = GetWindowLong(windowHandle, GWL_EXSTYLE);
                    exStyle |= WS_EX_LAYERED | WS_EX_TOOLWINDOW;
                    SetWindowLong(windowHandle, GWL_EXSTYLE, exStyle);

                    // 2. Apply transparency using SetLayeredWindowAttributes 
                    // (instead of AllowsTransparency which conflicts with WDA_EXCLUDEFROMCAPTURE)
                    SetLayeredWindowAttributes(windowHandle, 0, 245, LWA_ALPHA);

                    // 3. Try to exclude from capture first (Windows 10 v2004+)
                    bool result = SetWindowDisplayAffinity(windowHandle, WDA_EXCLUDEFROMCAPTURE);

                    // 4. If that fails, fall back to WDA_MONITOR (black box in capture)
                    if (!result)
                    {
                        SetWindowDisplayAffinity(windowHandle, WDA_MONITOR);
                    }

                    // 5. Add DWM cloaking (Windows 10+)
                    // This helps with more modern screen sharing tech
                    int cloakValue = DWM_CLOAKED_APP;
                    DwmSetWindowAttribute(windowHandle, DWMWA_CLOAK, ref cloakValue, sizeof(int));

                    // 6. Exclude from Windows Peek
                    int excludeFromPeek = 1;
                    DwmSetWindowAttribute(windowHandle, DWMWA_EXCLUDED_FROM_PEEK, ref excludeFromPeek, sizeof(int));

                    // 7. Set topmost but don't activate
                    SetWindowPos(
                        windowHandle,
                        (IntPtr)HWND_TOPMOST,
                        0, 0, 0, 0,
                        SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE
                    );
                }
            }
            catch
            {
                // Silent fail
            }
        }

        // For detecting window enumeration
        [DllImport("user32.dll")]
        public static extern bool EnumWindows(EnumWindowsProc enumProc, IntPtr lParam);
        public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        // For hiding from window enumeration
        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Auto)]
        public static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

        // For thread manipulation to avoid hooks
        [DllImport("kernel32.dll")]
        public static extern IntPtr OpenThread(ThreadAccess dwDesiredAccess, bool bInheritHandle, uint dwThreadId);

        [DllImport("kernel32.dll")]
        public static extern uint SuspendThread(IntPtr hThread);

        [DllImport("kernel32.dll")]
        public static extern uint ResumeThread(IntPtr hThread);

        [DllImport("kernel32.dll")]
        public static extern bool CloseHandle(IntPtr hObject);

        [Flags]
        public enum ThreadAccess : int
        {
            TERMINATE = (0x0001),
            SUSPEND_RESUME = (0x0002),
            GET_CONTEXT = (0x0008),
            SET_CONTEXT = (0x0010),
            SET_INFORMATION = (0x0020),
            QUERY_INFORMATION = (0x0040),
            SET_THREAD_TOKEN = (0x0080),
            IMPERSONATE = (0x0100),
            DIRECT_IMPERSONATION = (0x0200)
        }

        // For window appearance manipulation
        [DllImport("user32.dll")]
        public static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

        [DllImport("user32.dll")]
        public static extern bool IsWindowVisible(IntPtr hWnd);

        // For injecting input directly
        [DllImport("user32.dll", SetLastError = true)]
        public static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

        [StructLayout(LayoutKind.Sequential)]
        public struct INPUT
        {
            public uint type;
            public InputUnion u;
        }

        [StructLayout(LayoutKind.Explicit)]
        public struct InputUnion
        {
            [FieldOffset(0)]
            public MOUSEINPUT mi;
            [FieldOffset(0)]
            public KEYBDINPUT ki;
            [FieldOffset(0)]
            public HARDWAREINPUT hi;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct MOUSEINPUT
        {
            public int dx;
            public int dy;
            public uint mouseData;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct KEYBDINPUT
        {
            public ushort wVk;
            public ushort wScan;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct HARDWAREINPUT
        {
            public uint uMsg;
            public ushort wParamL;
            public ushort wParamH;
        }

        // Constants for SendInput
        public const uint INPUT_MOUSE = 0;
        public const uint INPUT_KEYBOARD = 1;
        public const uint INPUT_HARDWARE = 2;
        public const uint KEYEVENTF_KEYUP = 0x0002;
        public const uint KEYEVENTF_UNICODE = 0x0004;
        public const uint KEYEVENTF_SCANCODE = 0x0008;





        // Window styles
        public const int WS_EX_TRANSPARENT = 0x20;



        // For window transparency
        [DllImport("user32.dll")]
        public static extern bool SetLayeredWindowAttributes(IntPtr hwnd, int crKey, byte bAlpha, uint dwFlags);


        // Hotkey registration
        [DllImport("user32.dll")]
        public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll")]
        public static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        // Cursor methods
        [DllImport("user32.dll")]
        public static extern bool SetCursorPos(int x, int y);

        // Keyboard hook methods
        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern IntPtr GetModuleHandle(string lpModuleName);

        // Keyboard hook delegate
        public delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

        // Keyboard hook constants
        public const int WH_KEYBOARD_LL = 13;
        public const int WM_KEYDOWN = 0x0100;
        public const int WM_KEYUP = 0x0101;

        // Hot key constants
        public const uint MOD_ALT = 0x0001;
        public const uint MOD_CONTROL = 0x0002;
        public const uint MOD_SHIFT = 0x0004;
        public const uint VK_SPACE = 0x20;
        public const uint VK_Y = 0x59;
        public const uint VK_C = 0x43;
        public const uint VK_X = 0x58;
        public const uint VK_V = 0x56;

        // Window dragging
        [DllImport("user32.dll")]
        public static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        public static extern int SendMessage(IntPtr hWnd, int Msg, int wParam, int lParam);

        public const int WM_NCLBUTTONDOWN = 0xA1;
        public const int HT_CAPTION = 0x2;

        // Hotkey IDs
        public const int HOTKEY_TOGGLE_UI = 1;
        public const int HOTKEY_SCREEN_CAPTURE = 2;
        public const int HOTKEY_EMERGENCY_EXIT = 3;
        public const int HOTKEY_VOICE_TOGGLE = 4;
        public const int HOTKEY_MULTI_CAPTURE_START = 5;
        public const int HOTKEY_MULTI_CAPTURE_FINISH = 6;
        public const int HOTKEY_KEYSTROKE_HIDE = 7;
        public const int HOTKEY_CURSOR_HIDE = 8;
        public const int HOTKEY_STEALTH_MODE = 9;
        public const int HOTKEY_OPACITY_TOGGLE = 10;  // Use a number that isn't already used
        public const int HOTKEY_CLICK_THROUGH = 11;
        public const uint VK_T = 0x54;
        public const uint VK_O = 0x4F;                // Virtual key code for 'O'

        #region Cursor

        public const int WM_SETCURSOR = 0x0020;
        private const int IDC_ARROW = 32512;

        [DllImport("user32.dll")]
        private static extern IntPtr LoadCursor(IntPtr hInstance, int lpCursorName);

        [DllImport("user32.dll")]
        private static extern IntPtr SetCursor(IntPtr hCursor);

        /// <summary>Shows the standard Windows arrow pointer.</summary>
        public static void SetArrowCursor() => SetCursor(LoadCursor(IntPtr.Zero, IDC_ARROW));

        #endregion

        #region Focus and real keyboard state (used by keystroke protection)

        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        public static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern IntPtr GetWindow(IntPtr hWnd, uint uCmd);

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);

        private const uint GW_HWNDNEXT = 2;
        private const int VK_SHIFT = 0x10, VK_CONTROL = 0x11, VK_MENU = 0x12, VK_LWIN = 0x5B, VK_RWIN = 0x5C;

        /// <summary>True while the key is physically held down right now (not WPF's cached view).</summary>
        public static bool IsKeyDown(int vk) => (GetAsyncKeyState(vk) & 0x8000) != 0;

        public static bool IsCtrlDown => IsKeyDown(VK_CONTROL);
        public static bool IsAltDown => IsKeyDown(VK_MENU);
        public static bool IsShiftDown => IsKeyDown(VK_SHIFT);
        public static bool IsWinDown => IsKeyDown(VK_LWIN) || IsKeyDown(VK_RWIN);

        [DllImport("user32.dll")]
        private static extern bool IsWindow(IntPtr hWnd);

        /// <summary>
        /// Gives keyboard focus back to the app the user was in before, so hiding Yok-AI never leaves the
        /// keyboard pointed at an invisible window. Uses <paramref name="previous"/> (the window that was
        /// active before Yok-AI) when it still exists; otherwise the next normal window under
        /// <paramref name="ours"/> in the z-order.
        /// </summary>
        public static void ActivateWindowBelow(IntPtr ours, IntPtr previous)
        {
            if (previous != IntPtr.Zero && previous != ours && IsWindow(previous) && IsWindowVisible(previous))
            {
                IntPtr root = GetAncestor(previous, GA_ROOT);
                if (SetForegroundWindow(root != IntPtr.Zero ? root : previous)) return;
            }

            IntPtr h = ours;
            for (int i = 0; i < 500; i++)
            {
                h = GetWindow(h, GW_HWNDNEXT);
                if (h == IntPtr.Zero) return;
                if (!IsWindowVisible(h)) continue;
                int ex = GetWindowLong(h, GWL_EXSTYLE);
                if ((ex & WS_EX_TOOLWINDOW) != 0) continue; // skip tool windows (and other Yok-AI style overlays)
                if (GetWindowTextLength(h) == 0) continue;  // skip untitled helper windows
                SetForegroundWindow(h);
                return;
            }
        }

        [DllImport("user32.dll")]
        private static extern int GetWindowTextLength(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern short GetKeyState(int nVirtKey);

        [DllImport("user32.dll")]
        private static extern IntPtr GetKeyboardLayout(uint idThread);

        [DllImport("user32.dll")]
        private static extern int ToUnicodeEx(uint wVirtKey, uint wScanCode, byte[] lpKeyState,
            [Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pwszBuff, int cchBuff, uint wFlags, IntPtr dwhkl);

        private const int VK_LSHIFT = 0xA0, VK_RSHIFT = 0xA1, VK_CAPITAL = 0x14, VK_NUMLOCK = 0x90;
        private const uint TOUNICODE_KEEP_KEYBOARD_STATE = 0x4; // don't disturb dead-key state (Win10 1607+)

        /// <summary>The Shift / Caps Lock / Num Lock state right now, in the form ToUnicodeEx wants.</summary>
        public static byte[] CurrentKeyState()
        {
            var state = new byte[256];
            if (IsKeyDown(VK_LSHIFT)) state[VK_LSHIFT] = 0x80;
            if (IsKeyDown(VK_RSHIFT)) state[VK_RSHIFT] = 0x80;
            if (IsShiftDown) state[VK_SHIFT] = 0x80;
            if ((GetKeyState(VK_CAPITAL) & 1) != 0) state[VK_CAPITAL] = 0x01;
            if ((GetKeyState(VK_NUMLOCK) & 1) != 0) state[VK_NUMLOCK] = 0x01;
            return state;
        }

        /// <summary>True for Shift, Ctrl, Alt, Win, Caps Lock and Num Lock keys.</summary>
        public static bool IsModifierOrLockKey(uint vk)
        {
            return vk == VK_SHIFT || vk == VK_CONTROL || vk == VK_MENU
                || (vk >= 0xA0 && vk <= 0xA5)   // left/right Shift, Ctrl, Alt
                || vk == VK_LWIN || vk == VK_RWIN || vk == VK_CAPITAL || vk == VK_NUMLOCK;
        }

        /// <summary>
        /// The text a key press would type with the current keyboard layout (any language), Shift,
        /// Caps Lock and Num Lock. Returns null for keys that type nothing printable (arrows, Esc,
        /// Enter, Tab...). For a dead key (an accent that waits for the next key, as on US-International
        /// or French layouts) it returns null and sets <paramref name="isDeadKey"/>; combine it with the
        /// next key using <see cref="ComposeDeadKey"/>. Call on the UI thread, which owns the active layout.
        /// </summary>
        public static string TranslateKeyToText(uint vk, uint scanCode, out bool isDeadKey)
        {
            var buffer = new StringBuilder(8);
            int count = ToUnicodeEx(vk, scanCode, CurrentKeyState(), buffer, buffer.Capacity, TOUNICODE_KEEP_KEYBOARD_STATE, GetKeyboardLayout(0));
            isDeadKey = count < 0;
            return PrintableOrNull(buffer, count);
        }

        /// <summary>
        /// What a dead key followed by another key types: the combined letter (' then e gives é), or
        /// both characters when they don't combine (' then s gives 's). Returns null if nothing printable.
        /// </summary>
        public static string ComposeDeadKey(uint deadVk, uint deadScanCode, byte[] deadKeyState, uint vk, uint scanCode)
        {
            IntPtr layout = GetKeyboardLayout(0);
            var buffer = new StringBuilder(8);

            // Feed the dead key, then the next key, without the keep-state flag so Windows combines them.
            // Both real key presses were blocked, so this leaves no dead-key state behind for later keys.
            ToUnicodeEx(deadVk, deadScanCode, deadKeyState, buffer, buffer.Capacity, 0, layout);
            byte[] state = CurrentKeyState();
            int count = ToUnicodeEx(vk, scanCode, state, buffer, buffer.Capacity, 0, layout);
            if (count < 0)
            {
                // The second key was a dead key too: feeding it once more prints and clears the pending accent.
                count = ToUnicodeEx(vk, scanCode, state, buffer, buffer.Capacity, 0, layout);
            }
            return PrintableOrNull(buffer, count);
        }

        private static string PrintableOrNull(StringBuilder buffer, int count)
        {
            if (count <= 0) return null;
            string text = buffer.ToString(0, Math.Min(count, buffer.Length));
            foreach (char c in text)
            {
                if (char.IsControl(c)) return null; // Enter, Tab, Esc, Backspace...: not plain text
            }
            return text;
        }

        #endregion

        #region Hide popups (tooltips, dropdowns, menus) from screen capture

        // Tooltips, ComboBox dropdowns and context menus are separate top-level windows, so the
        // capture exclusion set on the main window does not cover them. This thread hook sees
        // every window the UI thread creates and excludes it right after WM_CREATE, before it is
        // ever shown, so it never appears in screen shares, recordings or screenshots.

        private const int WH_CALLWNDPROCRET = 12;
        private const uint WM_CREATE = 0x0001;
        private const uint GA_ROOT = 2;

        // CWPRETSTRUCT is { LRESULT lResult; LPARAM lParam; WPARAM wParam; UINT message; HWND hwnd; }.
        // The hook runs for every message the UI thread sends, so instead of marshalling the whole struct
        // each time it reads only the two fields it needs, at their offsets (same on 32- and 64-bit:
        // message after three pointer-sized fields, hwnd after that, aligned to pointer size).
        private static readonly int CwpRetMessageOffset = 3 * IntPtr.Size;
        private static readonly int CwpRetHwndOffset = 4 * IntPtr.Size;

        [DllImport("kernel32.dll")]
        private static extern uint GetCurrentThreadId();

        [DllImport("user32.dll")]
        private static extern IntPtr GetAncestor(IntPtr hwnd, uint gaFlags);

        private static LowLevelKeyboardProc popupHookProc; // kept in a field so the GC doesn't collect it
        private static IntPtr popupHookId = IntPtr.Zero;

        /// <summary>Call once on the UI thread, before any popup can open.</summary>
        public static void StartHidingPopupsFromCapture()
        {
            if (ScreenshotMode || popupHookId != IntPtr.Zero) return; // in screenshot mode everything stays visible
            popupHookProc = PopupHookCallback;
            popupHookId = SetWindowsHookEx(WH_CALLWNDPROCRET, popupHookProc, IntPtr.Zero, GetCurrentThreadId());
        }

        public static void StopHidingPopupsFromCapture()
        {
            if (popupHookId == IntPtr.Zero) return;
            UnhookWindowsHookEx(popupHookId);
            popupHookId = IntPtr.Zero;
        }

        private static IntPtr PopupHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                try
                {
                    // Cheap check first: almost every message is not WM_CREATE
                    if ((uint)Marshal.ReadInt32(lParam, CwpRetMessageOffset) == WM_CREATE)
                    {
                        IntPtr hwnd = Marshal.ReadIntPtr(lParam, CwpRetHwndOffset);
                        if (hwnd != IntPtr.Zero && GetAncestor(hwnd, GA_ROOT) == hwnd)
                        {
                            SetWindowDisplayAffinity(hwnd, WDA_EXCLUDEFROMCAPTURE);
                        }
                    }
                }
                catch
                {
                    // Never let the hook break the app.
                }
            }
            return CallNextHookEx(popupHookId, nCode, wParam, lParam);
        }

        #endregion
    }
}