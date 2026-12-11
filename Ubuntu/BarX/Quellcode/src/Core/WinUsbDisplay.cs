using System;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32.SafeHandles;

namespace BarX
{
    /// <summary>Gemeinsame Schnittstelle für die Touch-Bar-Ausgabe (WinUSB ohne Testmodus oder klassischer Treiber).</summary>
    public interface IBarDisplay : IDisposable
    {
        void Submit(byte[] bgra);
        void SetBrightness(int level);
        void Clear();
        event Action<bool> FnChanged;
        string Kind { get; }
    }

    /// <summary>
    /// Spricht die Touch Bar direkt über WinUSB an (Microsoft-Standardtreiber, kein Testmodus nötig).
    /// Protokoll nach DFRDisplayKm (MIT, Bingxing Wang): GINF → REDY → CLDR, danach Bild-Updates mit UDCL-Bestätigung.
    /// </summary>
    public sealed class WinUsbDisplay : IBarDisplay
    {
        public static readonly Guid InterfaceGuid = new Guid("6e3d5f0a-3b6b-4c3e-9c1f-ba4e5a0d7f21");
        public string Kind { get { return "WinUSB"; } }
        public event Action<bool> FnChanged { add { } remove { } }

        const uint REQ_HEADER = 0x15120002, RESP_HEADER = 0x01140000, FB_HEADER = 0x00120002, FB_RSVD1 = 9, REQ_END = 0x10;
        const uint KEY_GINF = 0x47494e46, KEY_REDY = 0x52454459, KEY_CLDR = 0x434c4452, KEY_UDCL = 0x5544434c, FORMAT = 0x52474241;
        static readonly byte[] Padding = {
            0,0,0,0,0,0,0,0, 0,0,0,0,0xFE,0xFF,0,0, 0,0,0,0,0,0,0,0, 0,0,0,0,1,0,8,0,
            0,0,0,0,0,0,0,0, 0,0,0,0,0,0,0,0, 0,0,0,0,2,0,8,0, 0,0,0,0,0,0,0,0,
            0,0,0,0,0,0,0,0, 0,0,0,0,0xFF,0xFF,0,0, 0,0,0,0,0,0,0,0 };
        const int FbHead = 60;

        SafeFileHandle file; IntPtr usb; byte pipeIn, pipeOut;
        readonly byte[] req = new byte[FbHead + Bar.W * Bar.H * 3 + 88];
        readonly byte[] resp = new byte[512];
        IntPtr nReq, nResp, nSmall, ov, evt;   // fester (nicht verschiebbarer) Speicher + OVERLAPPED für WinUSB
        readonly byte[] lut = new byte[256];
        int logFrames = 3; byte frameId; byte[] pending; readonly object lk = new object();
        readonly AutoResetEvent ev = new AutoResetEvent(false);
        Thread th; volatile bool run;
        public int DevWidth, DevHeight;
        static void Log(string m)
        {
            try
            {
                string f = System.IO.Path.Combine(Settings.Dir, "touchbar.log");
                if (System.IO.File.Exists(f) && new System.IO.FileInfo(f).Length > 200000) System.IO.File.Delete(f);
                System.IO.File.AppendAllText(f, DateTime.Now.ToString("HH:mm:ss.fff") + "  " + m + "\r\n");
            }
            catch { }
        }
        static string Hex(byte[] b, int n) { var sb = new System.Text.StringBuilder(); for (int i = 0; i < Math.Min(n, 72); i++) sb.Append(b[i].ToString("X2")).Append(i % 4 == 3 ? " " : ""); return sb.ToString(); }
        public string LastError = "";

        public static WinUsbDisplay TryOpen(out string status)
        {
            status = "";
            var paths = Native.DevicePaths(InterfaceGuid);
            if (paths.Count == 0) return null;
            var d = new WinUsbDisplay();
            try
            {
                if (!d.Open(paths[0], out status)) { d.Close(); return null; }
                d.SetBrightness(1);
                d.run = true;
                d.th = new Thread(d.Loop) { IsBackground = true, Name = "WinUSB-Touchbar", Priority = ThreadPriority.AboveNormal };
                d.th.Start();
                status = "Touch Bar verbunden (ohne Testmodus)";
                return d;
            }
            catch (Exception ex) { status = "WinUSB-Fehler: " + ex.Message; d.Close(); return null; }
        }

        bool Open(string path, out string status)
        {
            status = "";
            file = Native.CreateFile(path, Native.GENERIC_READ | Native.GENERIC_WRITE, Native.FILE_SHARE_RW, IntPtr.Zero, Native.OPEN_EXISTING, Native.FILE_FLAG_OVERLAPPED, IntPtr.Zero);
            if (file.IsInvalid) { status = "Touch Bar belegt (Fehler " + Marshal.GetLastWin32Error() + ")"; return false; }
            Alloc();
            if (!WinUsb_Initialize(file, out usb)) { status = "WinUSB-Start fehlgeschlagen (Fehler " + Marshal.GetLastWin32Error() + ")"; return false; }
            Log("Öffne " + path);
            USB_INTERFACE_DESCRIPTOR id;
            if (!WinUsb_QueryInterfaceSettings(usb, 0, out id)) { status = "Schnittstelle unbekannt"; Log("QueryInterfaceSettings Fehler " + Marshal.GetLastWin32Error()); return false; }
            Log(string.Format("Interface {0} Alt {1} Klasse {2:X2}/{3:X2}/{4:X2} Endpunkte {5}", id.bInterfaceNumber, id.bAlternateSetting, id.bInterfaceClass, id.bInterfaceSubClass, id.bInterfaceProtocol, id.bNumEndpoints));
            for (byte i = 0; i < id.bNumEndpoints; i++)
            {
                WINUSB_PIPE_INFORMATION pi;
                if (!WinUsb_QueryPipe(usb, 0, i, out pi)) continue;
                Log(string.Format("  Pipe {0:X2} Typ {1} MaxPacket {2}", pi.PipeId, pi.PipeType, pi.MaximumPacketSize));
                if (pi.PipeType != 2) continue; // 2 = Bulk
                if ((pi.PipeId & 0x80) != 0) pipeIn = pi.PipeId; else pipeOut = pi.PipeId;
            }
            if (pipeIn == 0 || pipeOut == 0) { status = "Touch-Bar-Endpunkte fehlen"; return false; }
            byte off = 0;
            Log("AutoSuspend aus: " + WinUsb_SetPowerPolicy(usb, 0x81, 1, ref off) + " Err " + Marshal.GetLastWin32Error());
            Thread.Sleep(300);
            uint timeout = 700;
            Log("Timeout-Policy: " + WinUsb_SetPipePolicy(usb, pipeIn, 3, 4, ref timeout) + "/" + WinUsb_SetPipePolicy(usb, pipeOut, 3, 4, ref timeout) + " Err " + Marshal.GetLastWin32Error());
            Log("ResetPipe out: " + WinUsb_ResetPipe(usb, pipeOut) + " Err " + Marshal.GetLastWin32Error() + ", in: " + WinUsb_ResetPipe(usb, pipeIn) + " Err " + Marshal.GetLastWin32Error());
            Diagnose();
            // GINF: Display-Infos abfragen (am Anfang manchmal noch nicht bereit → wiederholen)
            bool ok = false;
            for (int r = 0; r < 12 && !ok; r++)
            {
                if (!Generic(KEY_GINF)) { Log("GINF senden: Fehler " + lastErr); Thread.Sleep(100); continue; }
                int n = Read();
                Log("GINF Antwort " + n + " Bytes" + (n < 0 ? " (Fehler " + lastErr + ")" : ": " + Hex(resp, n)));
                if (n >= 40 && U32(resp, 16) == KEY_GINF)
                {
                    DevWidth = (int)U32(resp, 32); DevHeight = (int)U32(resp, 36);
                    ok = true;
                }
                else Thread.Sleep(100);
            }
            Log(ok ? ("GINF ok: " + DevWidth + "x" + DevHeight) : "GINF fehlgeschlagen");
            if (!ok) { status = "Touch Bar antwortet nicht (GINF)"; return false; }
            Generic(KEY_REDY);
            Generic(KEY_CLDR);
            timeout = 3000;
            WinUsb_SetPipePolicy(usb, pipeIn, 3, 4, ref timeout); WinUsb_SetPipePolicy(usb, pipeOut, 3, 4, ref timeout);
            return true;
        }

        void Alloc()
        {
            nReq = Marshal.AllocHGlobal(req.Length); nResp = Marshal.AllocHGlobal(resp.Length); nSmall = Marshal.AllocHGlobal(64);
            int ovSize = Marshal.SizeOf(typeof(NativeOverlapped));
            ov = Marshal.AllocHGlobal(ovSize);
            evt = CreateEvent(IntPtr.Zero, true, false, null);
        }

        /// <summary>Überlappte WinUSB-Übertragung mit Warten auf das Ergebnis. Rückgabe: übertragene Bytes oder -1.</summary>
        int Transfer(bool write, byte pipe, IntPtr buf, int len)
        {
            for (int i = 0; i < Marshal.SizeOf(typeof(NativeOverlapped)); i++) Marshal.WriteByte(ov, i, 0);
            ResetEvent(evt);
            var o = new NativeOverlapped { EventHandle = evt };
            Marshal.StructureToPtr(o, ov, false);
            uint n;
            bool ok = write ? WinUsb_WritePipe(usb, pipe, buf, (uint)len, out n, ov) : WinUsb_ReadPipe(usb, pipe, buf, (uint)len, out n, ov);
            if (!ok)
            {
                int err = Marshal.GetLastWin32Error();
                if (err != 997) { lastErr = err; return -1; } // 997 = ERROR_IO_PENDING
                if (!WinUsb_GetOverlappedResult(usb, ov, out n, true)) { lastErr = Marshal.GetLastWin32Error(); return -1; }
            }
            return (int)n;
        }
        int lastErr;

        static bool diagDone;
        void Diagnose()
        {
            if (diagDone) return; diagDone = true;
            try
            {
                Log("--- Diagnose ---");
                Log("Prozess 64-Bit: " + Environment.Is64BitProcess + ", OS: " + Environment.OSVersion);
                // Standard-Statusabfrage über Control-Pipe
                var setup = new WINUSB_SETUP_PACKET { RequestType = 0x80, Request = 0, Value = 0, Index = 0, Length = 2 };
                uint n; var buf = Marshal.AllocHGlobal(64);
                bool c = WinUsb_ControlTransfer(usb, setup, buf, 2, out n, IntPtr.Zero);
                Log("ControlTransfer GET_STATUS: " + c + " n=" + n + " Err " + (c ? 0 : Marshal.GetLastWin32Error()));
                setup = new WINUSB_SETUP_PACKET { RequestType = 0x80, Request = 8, Value = 0, Index = 0, Length = 1 };
                c = WinUsb_ControlTransfer(usb, setup, buf, 1, out n, IntPtr.Zero);
                Log("ControlTransfer GET_CONFIGURATION: " + c + " Wert=" + (c ? Marshal.ReadByte(buf).ToString() : "-") + " Err " + (c ? 0 : Marshal.GetLastWin32Error()));
                Marshal.FreeHGlobal(buf);
                // Lesen
                int r = Transfer(false, pipeIn, nResp, 512); Log("Lesen 512: " + r + " Err " + (r < 0 ? lastErr : 0));
                // Senden synchron (ohne OVERLAPPED) mit 32 und 512 Bytes
                var b = new byte[512]; W32(b, 0, REQ_HEADER); W32(b, 12, 16); W32(b, 16, KEY_GINF); W32(b, 28, REQ_END);
                Marshal.Copy(b, 0, nReq, 512);
                bool w = WinUsb_WritePipe(usb, pipeOut, nReq, 32, out n, IntPtr.Zero); Log("Senden 32 sync: " + w + " n=" + n + " Err " + (w ? 0 : Marshal.GetLastWin32Error()));
                w = WinUsb_WritePipe(usb, pipeOut, nReq, 512, out n, IntPtr.Zero); Log("Senden 512 sync: " + w + " n=" + n + " Err " + (w ? 0 : Marshal.GetLastWin32Error()));
                uint one = 1; Log("ShortPacketTerminate: " + WinUsb_SetPipePolicy(usb, pipeOut, 1, 1, ref one));
                r = Transfer(true, pipeOut, nReq, 32); Log("Senden 32 overlapped+ZLP: " + r + " Err " + (r < 0 ? lastErr : 0));
                r = Transfer(false, pipeIn, nResp, 512); Log("Lesen danach: " + r + (r > 0 ? " " + HexPtr(nResp, r) : " Err " + lastErr));
                Log("--- Ende Diagnose ---");
            }
            catch (Exception ex) { Log("Diagnose-Ausnahme: " + ex.Message); }
        }
        static string HexPtr(IntPtr p, int n) { var b = new byte[Math.Min(n, 72)]; Marshal.Copy(p, b, 0, b.Length); return Hex(b, b.Length); }

        bool Generic(uint key)
        {
            var b = new byte[32];
            W32(b, 0, REQ_HEADER); W32(b, 12, 16); W32(b, 16, key); W32(b, 28, REQ_END);
            Marshal.Copy(b, 0, nSmall, 32);
            return Transfer(true, pipeOut, nSmall, 32) == 32;
        }

        int Read()
        {
            int n = Transfer(false, pipeIn, nResp, resp.Length);
            if (n > 0) Marshal.Copy(nResp, resp, 0, n);
            return n;
        }

        public void SetBrightness(int level)
        {
            double gamma = level <= 0 ? 1.0 : level == 1 ? 0.78 : 0.6, gain = level >= 2 ? 1.08 : 1.0;
            for (int i = 0; i < 256; i++) lut[i] = (byte)Math.Min(255, Math.Round(255 * Math.Pow(i / 255.0, gamma) * gain));
        }

        public void Submit(byte[] bgra) { lock (lk) pending = bgra; ev.Set(); }

        unsafe void Loop()
        {
            int fails = 0;
            while (run)
            {
                ev.WaitOne(500);
                byte[] f; lock (lk) { f = pending; pending = null; }
                if (f == null) continue;
                int pix = Bar.W * Bar.H * 3, total = FbHead + pix + Padding.Length;
                Array.Clear(req, 0, FbHead);
                W32(req, 0, FB_HEADER); W32(req, 4, FB_RSVD1); W32(req, 12, (uint)(total - 16));
                req[16] = 1; req[17] = 0; // Reserved0 = 1
                if (++frameId == 0xFF) frameId = 1;
                req[18] = frameId;
                W16(req, 48, 0); W16(req, 50, 0); W16(req, 52, Bar.W); W16(req, 54, Bar.H); W32(req, 56, (uint)pix);
                fixed (byte* src = f) fixed (byte* L = lut) fixed (byte* dst0 = req)
                {
                    byte* dst = dst0 + FbHead; const int W = Bar.W, H = Bar.H;
                    for (int x = 0; x < W; x++)
                    {
                        byte* s = src + ((H - 1) * W + x) * 4;
                        for (int y = H - 1; y >= 0; y--) { dst[0] = L[s[2]]; dst[1] = L[s[1]]; dst[2] = L[s[0]]; dst += 3; s -= W * 4; }
                    }
                }
                Buffer.BlockCopy(Padding, 0, req, FbHead + pix, Padding.Length);
                Marshal.Copy(req, 0, nReq, total);
                int written = Transfer(true, pipeOut, nReq, total);
                if (written < 0)
                {
                    LastError = "Senden fehlgeschlagen (Fehler " + lastErr + ")";
                    if (logFrames-- > 0) Log(LastError);
                    if (++fails > 20) { Thread.Sleep(1000); WinUsb_ResetPipe(usb, pipeOut); WinUsb_ResetPipe(usb, pipeIn); fails = 0; }
                    continue;
                }
                fails = 0;
                int rn = Read(); // UDCL-Bestätigung abholen
                if (logFrames-- > 0) Log("Bild " + frameId + " gesendet (" + written + " Bytes), Antwort " + rn + ": " + (rn > 0 ? Hex(resp, rn) : "Fehler " + lastErr));
            }
        }

        public void Clear()
        {
            try { var black = new byte[Bar.W * Bar.H * 4]; for (int i = 3; i < black.Length; i += 4) black[i] = 255; Submit(black); Thread.Sleep(150); } catch { }
        }

        void Close()
        {
            if (usb != IntPtr.Zero) { WinUsb_Free(usb); usb = IntPtr.Zero; }
            foreach (var p in new[] { nReq, nResp, nSmall, ov }) if (p != IntPtr.Zero) Marshal.FreeHGlobal(p);
            nReq = nResp = nSmall = ov = IntPtr.Zero;
            if (evt != IntPtr.Zero) { CloseHandle(evt); evt = IntPtr.Zero; }
            if (file != null) file.Dispose();
        }

        public void Dispose() { Clear(); run = false; ev.Set(); try { if (th != null) th.Join(800); } catch { } Close(); }

        static uint U32(byte[] b, int o) { return (uint)(b[o] | b[o + 1] << 8 | b[o + 2] << 16 | b[o + 3] << 24); }
        static void W32(byte[] b, int o, uint v) { b[o] = (byte)v; b[o + 1] = (byte)(v >> 8); b[o + 2] = (byte)(v >> 16); b[o + 3] = (byte)(v >> 24); }
        static void W16(byte[] b, int o, int v) { b[o] = (byte)v; b[o + 1] = (byte)(v >> 8); }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        struct USB_INTERFACE_DESCRIPTOR { public byte bLength, bDescriptorType, bInterfaceNumber, bAlternateSetting, bNumEndpoints, bInterfaceClass, bInterfaceSubClass, bInterfaceProtocol, iInterface; }
        [StructLayout(LayoutKind.Sequential)]
        struct WINUSB_PIPE_INFORMATION { public int PipeType; public byte PipeId; public ushort MaximumPacketSize; public byte Interval; }

        [DllImport("winusb.dll", SetLastError = true)] static extern bool WinUsb_Initialize(SafeFileHandle h, out IntPtr iface);
        [DllImport("winusb.dll", SetLastError = true)] static extern bool WinUsb_Free(IntPtr iface);
        [DllImport("winusb.dll", SetLastError = true)] static extern bool WinUsb_QueryInterfaceSettings(IntPtr iface, byte alt, out USB_INTERFACE_DESCRIPTOR d);
        [DllImport("winusb.dll", SetLastError = true)] static extern bool WinUsb_QueryPipe(IntPtr iface, byte alt, byte index, out WINUSB_PIPE_INFORMATION p);
        [DllImport("winusb.dll", SetLastError = true)] static extern bool WinUsb_SetPipePolicy(IntPtr iface, byte pipe, uint policy, uint len, ref uint value);
        [DllImport("winusb.dll", SetLastError = true)] static extern bool WinUsb_ResetPipe(IntPtr iface, byte pipe);
        [DllImport("winusb.dll", SetLastError = true)] static extern bool WinUsb_WritePipe(IntPtr iface, byte pipe, IntPtr buf, uint len, out uint written, IntPtr ov);
        [DllImport("winusb.dll", SetLastError = true)] static extern bool WinUsb_ReadPipe(IntPtr iface, byte pipe, IntPtr buf, uint len, out uint read, IntPtr ov);
        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        struct WINUSB_SETUP_PACKET { public byte RequestType, Request; public ushort Value, Index, Length; }
        [DllImport("winusb.dll", SetLastError = true)] static extern bool WinUsb_ControlTransfer(IntPtr iface, WINUSB_SETUP_PACKET setup, IntPtr buf, uint len, out uint transferred, IntPtr ov);
        [DllImport("winusb.dll", SetLastError = true)] static extern bool WinUsb_SetPowerPolicy(IntPtr iface, uint policy, uint len, ref byte value);
        [DllImport("winusb.dll", SetLastError = true)] static extern bool WinUsb_GetOverlappedResult(IntPtr iface, IntPtr ov, out uint transferred, bool wait);
        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)] static extern IntPtr CreateEvent(IntPtr sa, bool manualReset, bool initial, string name);
        [DllImport("kernel32.dll", SetLastError = true)] static extern bool ResetEvent(IntPtr h);
        [DllImport("kernel32.dll", SetLastError = true)] static extern bool CloseHandle(IntPtr h);
    }
}
