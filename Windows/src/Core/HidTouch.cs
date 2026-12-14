using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32.SafeHandles;

namespace BarX
{
    public enum TouchPhase { Down, Move, Up }

    /// <summary>
    /// Liest den HID-Digitizer der Touch Bar (Apple 05AC:8302) direkt über die Windows-HID-API.
    /// Jede Link-Collection mit einer X-Achse gilt als Finger-Slot (bis zu 11 Finger).
    /// </summary>
    public sealed class HidTouch : IDisposable
    {
        public event Action<int, float, TouchPhase> Touch;   // Slot, X in Bar-Pixeln
        public event Action<int, float, float, TouchPhase> TouchPosition;
        public string Status = "";
        public bool InvertX;
        public volatile bool Dead;

        SafeFileHandle h; IntPtr pp; Thread th; volatile bool run;
        int reportLen;
        class Slot { public ushort Link; public byte ReportId; public int XMin, XMax, YMin, YMax; public bool HasY, TouchIsValue; public ushort TouchUsage; public bool Down; public float X, Y = 30; }
        readonly List<Slot> slots = new List<Slot>();

        public static HidTouch TryOpen(out string status)
        {
            status = L.T("Touch-Digitizer nicht gefunden");
            try
            {
                Guid hidGuid; Native.HidD_GetHidGuid(out hidGuid);
                foreach (var path in Native.DevicePaths(hidGuid))
                {
                    var lower = path.ToLowerInvariant();
                    if (!lower.Contains("vid_05ac") || !lower.Contains("pid_8302")) continue;
                    var hh = Native.CreateFile(path, Native.GENERIC_READ | Native.GENERIC_WRITE, Native.FILE_SHARE_RW, IntPtr.Zero, Native.OPEN_EXISTING, 0, IntPtr.Zero);
                    if (hh.IsInvalid) hh = Native.CreateFile(path, Native.GENERIC_READ, Native.FILE_SHARE_RW, IntPtr.Zero, Native.OPEN_EXISTING, 0, IntPtr.Zero);
                    if (hh.IsInvalid) { int err = Marshal.GetLastWin32Error(); status = err == 5 ? L.T("Touch Bar im F-Tasten-Modus (Boot Camp) – Touch kommt nach der Treiber-Installation") : L.T("Touch nicht verfügbar (Fehler ") + err + ")"; continue; }
                    var t = new HidTouch();
                    if (t.Init(hh)) { status = L.T("Touch aktiv (") + t.slots.Count + L.T(" Finger)"); t.Status = status; t.Start(); return t; }
                    t.Dispose();
                }
            }
            catch (Exception ex) { status = L.T("Touch-Fehler: ") + ex.Message; }
            return null;
        }

        bool Init(SafeFileHandle hh)
        {
            h = hh;
            if (!Native.HidD_GetPreparsedData(h, out pp)) return false;
            var caps = new Native.HIDP_CAPS();
            if (Native.HidP_GetCaps(pp, ref caps) != Native.HIDP_STATUS_SUCCESS) return false;
            reportLen = caps.InputReportByteLength;
            ushort n = caps.NumberInputValueCaps;
            if (n == 0) return false;
            IntPtr buf = Marshal.AllocHGlobal(n * Native.VALUE_CAPS_SIZE);
            try
            {
                if (Native.HidP_GetValueCaps(0, buf, ref n, pp) != Native.HIDP_STATUS_SUCCESS) return false;
                var touchValueLinks = new Dictionary<int, ushort>();
                var vertical = new Dictionary<int, int[]>();
                for (int i = 0; i < n; i++)
                {
                    IntPtr p = new IntPtr(buf.ToInt64() + i * Native.VALUE_CAPS_SIZE);
                    ushort page = (ushort)Marshal.ReadInt16(p, 0);
                    byte rid = Marshal.ReadByte(p, 2);
                    ushort link = (ushort)Marshal.ReadInt16(p, 6);
                    int lmin = Marshal.ReadInt32(p, 40), lmax = Marshal.ReadInt32(p, 44);
                    ushort usage = (ushort)Marshal.ReadInt16(p, 56);
                    if (page == 0x01 && usage == 0x30)
                        slots.Add(new Slot { Link = link, ReportId = rid, XMin = lmin, XMax = lmax > lmin ? lmax : lmin + 32767 });
                    if (page == 0x01 && usage == 0x31 && lmax > lmin) vertical[link] = new[] { lmin, lmax };
                    if (page == 0x0D && (usage == 0x33 || usage == 0x42 || usage == 0x32))
                        if (!touchValueLinks.ContainsKey(link) || usage != 0x32) touchValueLinks[link] = usage;
                }
                foreach (var s in slots)
                {
                    ushort u;
                    if (touchValueLinks.TryGetValue(s.Link, out u)) { s.TouchIsValue = true; s.TouchUsage = u; }
                    int[] range;
                    if (vertical.TryGetValue(s.Link, out range)) { s.HasY = true; s.YMin = range[0]; s.YMax = range[1]; }
                }
            }
            finally { Marshal.FreeHGlobal(buf); }
            if (slots.Count > 11) slots.RemoveRange(11, slots.Count - 11);
            return slots.Count > 0;
        }

        void Start()
        {
            run = true;
            th = new Thread(ReadLoop) { IsBackground = true, Name = "HID-Touch" };
            th.Start();
        }

        void ReadLoop()
        {
            var rep = new byte[Math.Max(64, reportLen)];
            var usages = new ushort[32]; int fails = 0;
            while (run)
            {
                int read;
                if (!Native.ReadFile(h, rep, reportLen, out read, IntPtr.Zero) || read <= 0) { if (++fails > 10) { Dead = true; return; } Thread.Sleep(200); continue; }
                fails = 0;
                for (int i = 0; i < slots.Count; i++)
                {
                    var s = slots[i];
                    if (s.ReportId != 0 && rep[0] != s.ReportId) continue;
                    int xv;
                    if (Native.HidP_GetUsageValue(0, 0x01, s.Link, 0x30, out xv, pp, rep, read) != Native.HIDP_STATUS_SUCCESS) continue;
                    bool down = false;
                    if (s.TouchIsValue)
                    {
                        int tv;
                        if (Native.HidP_GetUsageValue(0, 0x0D, s.Link, s.TouchUsage, out tv, pp, rep, read) == Native.HIDP_STATUS_SUCCESS) down = tv != 0;
                    }
                    else
                    {
                        int len = usages.Length;
                        if (Native.HidP_GetUsages(0, 0x0D, s.Link, usages, ref len, pp, rep, read) == Native.HIDP_STATUS_SUCCESS)
                            for (int k = 0; k < len; k++) if (usages[k] == 0x42 || usages[k] == 0x33) down = true;
                    }
                    float x = (float)(xv - s.XMin) / (s.XMax - s.XMin) * Bar.W;
                    if (InvertX) x = Bar.W - x;
                    x = Math.Max(0, Math.Min(Bar.W - 1, x));
                    float y = s.Y; int yv;
                    if (s.HasY && Native.HidP_GetUsageValue(0, 0x01, s.Link, 0x31, out yv, pp, rep, read) == Native.HIDP_STATUS_SUCCESS)
                        y = Math.Max(0, Math.Min(Bar.H - 1, (float)(yv - s.YMin) / (s.YMax - s.YMin) * Bar.H));
                    if (down && !s.Down) { s.Down = true; s.X = x; s.Y = y; Emit(i, s, TouchPhase.Down); }
                    else if (down && s.Down) { if (Math.Abs(x - s.X) > 0.5f || Math.Abs(y - s.Y) > 0.5f) { s.X = x; s.Y = y; Emit(i, s, TouchPhase.Move); } }
                    else if (!down && s.Down) { s.Down = false; Emit(i, s, TouchPhase.Up); }
                }
            }
        }

        void Emit(int id, Slot slot, TouchPhase phase)
        {
            var position = TouchPosition; if (position != null) position(id, slot.X, slot.Y, phase);
            var touch = Touch; if (touch != null) touch(id, slot.X, phase);
        }

        public void Dispose()
        {
            run = false;
            if (h != null) h.Dispose();
            if (th != null && th != Thread.CurrentThread && !th.Join(1000)) return;
            if (pp != IntPtr.Zero) { Native.HidD_FreePreparsedData(pp); pp = IntPtr.Zero; }
        }
    }
}
