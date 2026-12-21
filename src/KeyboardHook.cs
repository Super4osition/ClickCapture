using System;
using System.Runtime.InteropServices;

namespace ClickCapture
{
    /// 저수준 키보드 훅: Win+S 처럼 Windows가 이미 쓰는 조합도 가로챌 수 있다.
    class KeyboardHook : IDisposable
    {
        public event Action CaptureTriggered;
        public event Action PenTriggered;
        public bool Enabled = true;

        readonly Settings settings;
        readonly Native.LowLevelKeyboardProc proc; // GC 방지를 위해 필드로 보관
        IntPtr hook = IntPtr.Zero;
        int swallowVk = -1;
        Hotkey swallowHotkey;

        public KeyboardHook(Settings s)
        {
            settings = s;
            proc = Callback;
        }

        public void Install()
        {
            hook = Native.SetWindowsHookEx(Native.WH_KEYBOARD_LL, proc, Native.GetModuleHandle(null), 0);
            if (hook == IntPtr.Zero)
                throw new InvalidOperationException("키보드 훅 설치 실패 (오류 " + Marshal.GetLastWin32Error() + ")");
        }

        static bool ModifiersMatch(Hotkey h)
        {
            bool ctrl = Native.IsDown(Native.VK_CONTROL);
            bool alt = Native.IsDown(Native.VK_MENU);
            bool shift = Native.IsDown(Native.VK_SHIFT);
            bool win = Native.IsDown(Native.VK_LWIN) || Native.IsDown(Native.VK_RWIN);
            return ctrl == h.Ctrl && alt == h.Alt && shift == h.Shift && win == h.Win;
        }

        IntPtr Callback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (!Enabled) swallowVk = -1;
            if (nCode >= 0 && Enabled)
            {
                Native.KBDLLHOOKSTRUCT k = (Native.KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(Native.KBDLLHOOKSTRUCT));
                if ((k.flags & Native.LLKHF_INJECTED) == 0)
                {
                    int msg = wParam.ToInt32();
                    bool down = msg == Native.WM_KEYDOWN || msg == Native.WM_SYSKEYDOWN;
                    bool up = msg == Native.WM_KEYUP || msg == Native.WM_SYSKEYUP;

                    if (k.vkCode == swallowVk)
                    {
                        if (up) { swallowVk = -1; return (IntPtr)1; }                 // 단축키의 키 떼기
                        if (ModifiersMatch(swallowHotkey)) return (IntPtr)1;           // 누르고 있는 동안의 자동 반복
                        swallowVk = -1; // 키 떼기를 놓친 경우: 조합키 없이 누른 일반 입력은 통과시킨다
                    }

                    if (down)
                    {
                        if (Match(k.vkCode, settings.Capture)) return Fire(k.vkCode, settings.Capture, CaptureTriggered);
                        if (Match(k.vkCode, settings.Pen)) return Fire(k.vkCode, settings.Pen, PenTriggered);
                    }
                }
            }
            return Native.CallNextHookEx(hook, nCode, wParam, lParam);
        }

        static bool Match(int vk, Hotkey h) { return vk == (int)h.Key && ModifiersMatch(h); }

        IntPtr Fire(int vk, Hotkey h, Action handler)
        {
            if (h.Win || h.Alt) Native.SendMaskKey(); // 시작 메뉴/메뉴바 활성화 방지
            swallowVk = vk;
            swallowHotkey = h;
            if (handler != null) handler();
            return (IntPtr)1;
        }

        public void Dispose()
        {
            if (hook != IntPtr.Zero) { Native.UnhookWindowsHookEx(hook); hook = IntPtr.Zero; }
        }
    }
}
