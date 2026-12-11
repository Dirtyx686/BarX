using System;
using System.Threading;
using Microsoft.Win32.SafeHandles;

namespace BarX
{
    /// <summary>
    /// Spricht den DFRDisplayKm-Treiber an (Touch Bar als Display).
    /// 2170x60 bzw. 2008x60 beim 16-Zoll-Modell; RGB spaltenweise, Zeilen von unten nach oben.
    /// </summary>
    public sealed class DfrDisplay : IBarDisplay
    {
        static readonly Guid Iface = new Guid("2003cacd-9e7c-477c-ab06-a5a8bbb1a63e");
        const uint IOCTL_UPDATE = 0x8086A004, IOCTL_CLEAR = 0x8086A008, IOCTL_FN = 0x80866010;

        SafeFileHandle h;
        readonly DisplayFrame frame;
        readonly byte[] req;
        byte[] pending; readonly object lk = new object();
        readonly AutoResetEvent ev = new AutoResetEvent(false);
        Thread sender, fnThread; volatile bool run;
        public string Path { get; private set; }
        public volatile bool Connected;
        public volatile string LastError = "";
        public int FramesSent;
        public event Action<bool> FnChanged;
        public string Kind { get { return L.T("Treiber"); } }
        readonly byte[] lut = new byte[256];
        public int Width { get { return frame.Width; } }
        public string Status
        {
            get
            {
                string error = LastError;
                if (!string.IsNullOrEmpty(error)) return error;
                return (FramesSent > 0 ? L.T("Touch-Bar-Bilder gesendet") : L.T("Touch-Bar-Ausgabe wird geprüft")) + " (" + Width + "x" + Bar.H + ")";
            }
        }

        DfrDisplay(int width) { frame = new DisplayFrame(width); req = frame.CreateDriverRequest(); }
        /// <summary>Helligkeitsstufe 0 = normal, 1 = hell, 2 = maximal (Gamma-Anhebung der dunklen und mittleren Töne).</summary>
        public void SetBrightness(int level)
        {
            double gamma = level <= 0 ? 1.0 : level == 1 ? 0.78 : 0.6, gain = level >= 2 ? 1.08 : 1.0;
            for (int i = 0; i < 256; i++) lut[i] = (byte)Math.Min(255, Math.Round(255 * Math.Pow(i / 255.0, gamma) * gain));
        }

        public static DfrDisplay TryOpen(out string status) { return TryOpen(0, out status); }

        public static DfrDisplay TryOpen(int configuredWidth, out string status)
        {
            status = L.T("Treiber nicht gefunden");
            try
            {
                DisplayTrace.Start();
                string model = DisplayFrame.ReadMacModel();
                int width = DisplayFrame.WidthForModel(model, configuredWidth);
                var paths = Native.DevicePaths(Iface);
                DisplayTrace.Write("DFR interfaces=" + paths.Count + "; model=" + model + "; output=" + width + "x" + Bar.H + "; configuredWidth=" + configuredWidth);
                if (paths.Count == 0) { status = L.T("Touch-Bar-Display (DFRDisplayKm) nicht gefunden"); return null; }
                foreach (string path in paths)
                {
                    var d = new DfrDisplay(width);
                    d.Path = path;
                    d.h = Native.CreateFile(path, Native.GENERIC_READ | Native.GENERIC_WRITE, Native.FILE_SHARE_RW, IntPtr.Zero, Native.OPEN_EXISTING, 0, IntPtr.Zero);
                    if (d.h.IsInvalid)
                    {
                        d.h.Dispose();
                        d.h = Native.CreateFile(path, Native.GENERIC_WRITE, Native.FILE_SHARE_RW, IntPtr.Zero, Native.OPEN_EXISTING, 0, IntPtr.Zero);
                    }
                    if (d.h.IsInvalid)
                    {
                        int error = System.Runtime.InteropServices.Marshal.GetLastWin32Error();
                        status = L.T("Touch Bar gefunden, aber Öffnen fehlgeschlagen (Fehler ") + error + ")";
                        DisplayTrace.Write("DFR open failed: " + error);
                        d.h.Dispose(); d.ev.Dispose(); continue;
                    }
                    d.Connected = true;
                    d.Start();
                    status = d.Status;
                    return d;
                }
                return null;
            }
            catch (Exception ex) { status = L.T("Fehler: ") + ex.Message; DisplayTrace.Write("DFR open exception: " + ex.GetType().Name); return null; }
        }

        void Start()
        {
            run = true;
            if (lut[255] == 0) SetBrightness(1);
            sender = new Thread(SendLoop) { IsBackground = true, Name = "DFR-Sender", Priority = ThreadPriority.AboveNormal };
            sender.Start();
            fnThread = new Thread(FnLoop) { IsBackground = true, Name = "DFR-Fn" };
            fnThread.Start();
        }

        /// <summary>Übergibt ein BGRA-Bild (W*H*4, oben nach unten). Ältere, noch nicht gesendete Bilder werden verworfen.</summary>
        public void Submit(byte[] bgra)
        {
            lock (lk) pending = bgra;
            ev.Set();
        }

        void SendLoop()
        {
            int fails = 0;
            while (run)
            {
                ev.WaitOne(500);
                byte[] f;
                lock (lk) { f = pending; pending = null; }
                if (f == null) continue;
                frame.Pack(f, req, 16, lut);
                int ret;
                if (Native.DeviceIoControl(h, IOCTL_UPDATE, req, req.Length, null, 0, out ret, IntPtr.Zero))
                {
                    fails = 0; LastError = ""; Interlocked.Increment(ref FramesSent); Connected = true;
                    if (FramesSent == 1) DisplayTrace.Write("First DFR frame accepted: " + Width + "x" + Bar.H + "; bytes=" + req.Length);
                }
                else
                {
                    int error = System.Runtime.InteropServices.Marshal.GetLastWin32Error();
                    fails++;
                    string message = L.T("Senden fehlgeschlagen (Fehler ") + error + ", " + Width + "x" + Bar.H + ")";
                    if (LastError != message) DisplayTrace.Write("DFR frame failed: error=" + error + "; output=" + Width + "x" + Bar.H + "; bytes=" + req.Length);
                    LastError = message;
                    if (fails > 30) { Connected = false; Thread.Sleep(1000); }
                }
            }
        }

        void FnLoop()
        {
            SafeFileHandle fh = null;
            try
            {
                fh = Native.CreateFile(Path, Native.GENERIC_READ, Native.FILE_SHARE_RW, IntPtr.Zero, Native.OPEN_EXISTING, 0, IntPtr.Zero);
                if (fh.IsInvalid) return;
                var outb = new byte[1];
                bool last = false; int fails = 0;
                while (run)
                {
                    int ret; long t0 = Environment.TickCount;
                    if (Native.DeviceIoControl(fh, IOCTL_FN, null, 0, outb, 1, out ret, IntPtr.Zero))
                    {
                        fails = 0;
                        bool p = outb[0] != 0;
                        if (p != last) { last = p; var e = FnChanged; if (e != null) e(p); }
                        if (Environment.TickCount - t0 < 5) Thread.Sleep(15);
                    }
                    else
                    {
                        if (++fails > 20) return;
                        Thread.Sleep(1000);
                    }
                }
            }
            catch { }
            finally { if (fh != null) fh.Dispose(); }
        }

        public void Clear()
        {
            try { int r; Native.DeviceIoControl(h, IOCTL_CLEAR, null, 0, null, 0, out r, IntPtr.Zero); } catch { }
        }

        public void Dispose()
        {
            run = false; ev.Set();
            try { if (sender != null) sender.Join(500); } catch { }
            Clear();
            if (h != null) h.Dispose();
        }
    }
}
