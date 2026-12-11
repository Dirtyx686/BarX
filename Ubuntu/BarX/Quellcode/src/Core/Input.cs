using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;

namespace BarX
{
    public sealed class KeyInfo
    {
        public int Vk, Scan; public bool Extended;
        public float X;            // Position über der Taste auf der Touch Bar (Pixel)
        public bool IsLetter, IsSpace, IsBackspace, IsEnter, IsSeparator, Ctrl, Alt;
    }

    /// <summary>Globaler Tastatur-Hook (systemweit), ohne Auto-Repeat, ignoriert eigene simulierte Eingaben.</summary>
    public sealed class KeyHook : IDisposable
    {
        public event Action<KeyInfo> KeyDown;
        IntPtr hook; readonly Native.HookProc proc;
        readonly HashSet<int> held = new HashSet<int>();

        public KeyHook()
        {
            proc = Callback;
            hook = Native.SetWindowsHookEx(13, proc, Native.GetModuleHandle(null), 0);
        }

        IntPtr Callback(int code, IntPtr w, IntPtr l)
        {
            if (code >= 0)
            {
                try
                {
                    var k = (Native.KBDLLHOOKSTRUCT)Marshal.PtrToStructure(l, typeof(Native.KBDLLHOOKSTRUCT));
                    int msg = w.ToInt32();
                    bool injected = (k.flags & 0x10) != 0;
                    if (msg == 0x100 || msg == 0x104)
                    {
                        if (!held.Contains(k.vkCode) && !injected)
                        {
                            held.Add(k.vkCode);
                            var e = KeyDown;
                            if (e != null) e(Make(k));
                        }
                    }
                    else if (msg == 0x101 || msg == 0x105) held.Remove(k.vkCode);
                }
                catch { }
            }
            return Native.CallNextHookEx(hook, code, w, l);
        }

        static KeyInfo Make(Native.KBDLLHOOKSTRUCT k)
        {
            int vk = k.vkCode;
            var ki = new KeyInfo { Vk = vk, Scan = k.scanCode, Extended = (k.flags & 1) != 0 };
            ki.X = KeyMap.X(k.scanCode, ki.Extended);
            ki.Ctrl = (Native.GetAsyncKeyState(0x11) & 0x8000) != 0;
            ki.Alt = (Native.GetAsyncKeyState(0x12) & 0x8000) != 0;
            ki.IsLetter = (vk >= 0x41 && vk <= 0x5A) || (vk >= 0x30 && vk <= 0x39) || vk == 0xBA || vk == 0xC0 || vk == 0xDE || vk == 0xDB;
            ki.IsSpace = vk == 0x20; ki.IsBackspace = vk == 0x08; ki.IsEnter = vk == 0x0D;
            ki.IsSeparator = ki.IsSpace || ki.IsEnter || vk == 0x09 || vk == 0xBE || vk == 0xBC;
            return ki;
        }

        public void Dispose() { if (hook != IntPtr.Zero) Native.UnhookWindowsHookEx(hook); hook = IntPtr.Zero; }
    }

    /// <summary>Ordnet Scan-Codes der ISO-Tastatur des MacBook Pro 15" einer X-Position auf der Touch Bar zu.</summary>
    public static class KeyMap
    {
        static readonly Dictionary<int, float> units = new Dictionary<int, float>();
        const float PxPerUnit = Bar.W / 13.5f;

        static KeyMap()
        {
            units[0x29] = 0.5f; for (int i = 0; i < 12; i++) units[0x02 + i] = 1.5f + i; units[0x0E] = 13.75f;
            units[0x0F] = 0.75f; for (int i = 0; i < 12; i++) units[0x10 + i] = 2.0f + i; units[0x1C] = 13.9f;
            units[0x3A] = 0.9f; for (int i = 0; i < 11; i++) units[0x1E + i] = 2.25f + i; units[0x2B] = 13.25f;
            units[0x2A] = 0.6f; units[0x56] = 1.75f; for (int i = 0; i < 10; i++) units[0x2C + i] = 2.75f + i; units[0x36] = 13.4f;
            units[0x1D] = 1.3f; units[0x38] = 2.4f; units[0x39] = 7.0f;
        }

        public static float X(int scan, bool ext)
        {
            if (ext)
            {
                if (scan == 0x4B) return Px(11.6f); if (scan == 0x50 || scan == 0x48) return Px(12.6f); if (scan == 0x4D) return Px(13.4f);
                if (scan == 0x5B) return Px(3.5f); if (scan == 0x5C) return Px(10.4f); if (scan == 0x38) return Px(11.0f); if (scan == 0x1D) return Px(11.0f);
            }
            float u;
            if (units.TryGetValue(scan, out u)) return Px(u);
            return Bar.W / 2f;
        }
        static float Px(float u) { return Math.Min(Bar.W - 8, Math.Max(8, u * PxPerUnit)); }
    }

    /// <summary>Simulierte Eingaben (Tasten, Unicode-Text, Mausrad).</summary>
    public static class Sim
    {
        public const int VK_CONTROL = 0x11, VK_SHIFT = 0x10, VK_MENU = 0x12, VK_LWIN = 0x5B, VK_ESCAPE = 0x1B, VK_RETURN = 0x0D;

        static Native.INPUT Key(int vk, bool up)
        {
            var i = new Native.INPUT { type = 1 };
            i.u.ki.wVk = (ushort)vk;
            i.u.ki.dwFlags = up ? 2u : 0u;
            if (vk == 0x21 || vk == 0x22 || vk == 0x23 || vk == 0x24 || (vk >= 0x25 && vk <= 0x28) || vk == 0x2D || vk == 0x2E) i.u.ki.dwFlags |= 1;
            return i;
        }

        public static void Tap(int vk) { Send(new[] { Key(vk, false), Key(vk, true) }); }

        public static void Combo(params int[] vks)
        {
            var l = new List<Native.INPUT>();
            foreach (var v in vks) l.Add(Key(v, false));
            for (int i = vks.Length - 1; i >= 0; i--) l.Add(Key(vks[i], true));
            Send(l.ToArray());
        }

        /// <summary>Tippt beliebigen Unicode-Text (inkl. Emojis) in das aktive Fenster.</summary>
        public static void Type(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            var l = new List<Native.INPUT>();
            foreach (char c in text)
            {
                if (c == '\n') { l.Add(Key(VK_RETURN, false)); l.Add(Key(VK_RETURN, true)); continue; }
                if (c == '\r') continue;
                var d = new Native.INPUT { type = 1 }; d.u.ki.wScan = c; d.u.ki.dwFlags = 4; // KEYEVENTF_UNICODE
                var u = new Native.INPUT { type = 1 }; u.u.ki.wScan = c; u.u.ki.dwFlags = 4 | 2;
                l.Add(d); l.Add(u);
            }
            Send(l.ToArray());
        }

        public static void Wheel(int delta, bool horizontal = false)
        {
            var i = new Native.INPUT { type = 0 };
            i.u.mi.mouseData = (uint)delta;
            i.u.mi.dwFlags = horizontal ? 0x1000u : 0x0800u;
            Send(new[] { i });
        }

        public static void Paste() { Combo(VK_CONTROL, 0x56); }
        public static void Copy() { Combo(VK_CONTROL, 0x43); }

        static void Send(Native.INPUT[] a) { Native.SendInput((uint)a.Length, a, Marshal.SizeOf(typeof(Native.INPUT))); }

        /// <summary>Fenster im Vordergrund (Titel, Prozessname).</summary>
        public static string ForegroundTitle() { return Native.WindowTitle(Native.GetForegroundWindow()); }
        public static string ForegroundProcess() { return Native.ProcessName(Native.GetForegroundWindow()); }
    }

    /// <summary>Merkt sich Touch-Punkte für Tippen / Langes Drücken / Wischen.</summary>
    public sealed class Touches
    {
        public sealed class T { public int Id; public float DownX, X, LastX, DownY = 30, Y = 30; public double DownT; public bool Moved, LongFired; public object Tag; }
        readonly Dictionary<int, T> map = new Dictionary<int, T>();
        public T Down(int id, float x, double now) { return Down(id, x, 30, now); }
        public T Down(int id, float x, float y, double now) { var t = new T { Id = id, DownX = x, X = x, LastX = x, DownY = y, Y = y, DownT = now }; map[id] = t; return t; }
        public T Move(int id, float x) { var t = Get(id); return Move(id, x, t == null ? 30 : t.Y); }
        public T Move(int id, float x, float y) { T t; if (!map.TryGetValue(id, out t)) return null; t.LastX = t.X; t.X = x; t.Y = y; if (Math.Abs(x - t.DownX) > 16 || Math.Abs(y - t.DownY) > 16) t.Moved = true; return t; }
        public T Up(int id) { T t; if (!map.TryGetValue(id, out t)) return null; map.Remove(id); return t; }
        public T Get(int id) { T t; map.TryGetValue(id, out t); return t; }
        public IEnumerable<T> All { get { return map.Values; } }
        public List<T> LongPresses(double now, double sec = 0.6)
        {
            var r = new List<T>();
            foreach (var t in map.Values) if (!t.Moved && !t.LongFired && now - t.DownT > sec) { t.LongFired = true; r.Add(t); }
            return r;
        }
        public void Clear() { map.Clear(); }
    }
}
