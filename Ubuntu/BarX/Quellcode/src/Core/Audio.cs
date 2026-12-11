using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;

namespace BarX
{
    /// <summary>Einfache Audioausgabe über waveOut (44,1 kHz mono). Der Generator füllt float-Puffer.</summary>
    public sealed class WaveOut : IDisposable
    {
        public const int Rate = 44100;
        readonly Action<float[]> fill;
        IntPtr dev; Thread th; volatile bool run;
        const int NBuf = 4, Len = 1024;

        public WaveOut(Action<float[]> generator) { fill = generator; }

        public bool Start()
        {
            var fmt = new Native.WAVEFORMATEX { wFormatTag = 1, nChannels = 1, nSamplesPerSec = Rate, wBitsPerSample = 16, nBlockAlign = 2, nAvgBytesPerSec = Rate * 2 };
            if (Native.waveOutOpen(out dev, -1, ref fmt, IntPtr.Zero, IntPtr.Zero, 0) != 0) return false;
            run = true;
            th = new Thread(Loop) { IsBackground = true, Priority = ThreadPriority.Highest, Name = "waveOut" };
            th.Start();
            return true;
        }

        void Loop()
        {
            int hs = Marshal.SizeOf(typeof(Native.WAVEHDR));
            var hdrs = new IntPtr[NBuf]; var datas = new IntPtr[NBuf];
            var f = new float[Len]; var s = new short[Len];
            for (int i = 0; i < NBuf; i++)
            {
                datas[i] = Marshal.AllocHGlobal(Len * 2);
                hdrs[i] = Marshal.AllocHGlobal(hs);
                var h = new Native.WAVEHDR { lpData = datas[i], dwBufferLength = Len * 2 };
                Marshal.StructureToPtr(h, hdrs[i], false);
                Native.waveOutPrepareHeader(dev, hdrs[i], hs);
                Render(f, s, datas[i]);
                Native.waveOutWrite(dev, hdrs[i], hs);
            }
            while (run)
            {
                bool any = false;
                for (int i = 0; i < NBuf && run; i++)
                {
                    var h = (Native.WAVEHDR)Marshal.PtrToStructure(hdrs[i], typeof(Native.WAVEHDR));
                    if ((h.dwFlags & Native.WHDR_DONE) != 0)
                    {
                        Render(f, s, datas[i]);
                        h.dwFlags &= ~Native.WHDR_DONE;
                        Marshal.StructureToPtr(h, hdrs[i], false);
                        Native.waveOutWrite(dev, hdrs[i], hs);
                        any = true;
                    }
                }
                if (!any) Thread.Sleep(2);
            }
            Native.waveOutReset(dev);
            for (int i = 0; i < NBuf; i++) { Native.waveOutUnprepareHeader(dev, hdrs[i], hs); Marshal.FreeHGlobal(hdrs[i]); Marshal.FreeHGlobal(datas[i]); }
            Native.waveOutClose(dev);
        }

        void Render(float[] f, short[] s, IntPtr dst)
        {
            Array.Clear(f, 0, f.Length);
            try { fill(f); } catch { }
            for (int i = 0; i < f.Length; i++)
            {
                float v = f[i]; v = v > 1 ? 1 : v < -1 ? -1 : v;
                s[i] = (short)(v * 32000);
            }
            Marshal.Copy(s, 0, dst, s.Length);
        }

        public void Dispose() { run = false; if (th != null) th.Join(500); }
    }

    /// <summary>Kurze, prozedural erzeugte Soundeffekte (Applaus, Tusch, Trommelwirbel ...), gemischt über einen geteilten Ausgang.</summary>
    public static class Sfx
    {
        static WaveOut wo; static readonly object lk = new object();
        static readonly List<float[]> playing = new List<float[]>(); static readonly List<int> pos = new List<int>();
        static readonly Random rnd = new Random();
        static readonly Dictionary<string, float[]> cache = new Dictionary<string, float[]>();

        public static void Play(string name)
        {
            float[] buf;
            lock (cache) { if (!cache.TryGetValue(name, out buf)) { buf = Make(name); cache[name] = buf; } }
            lock (lk)
            {
                if (wo == null) { wo = new WaveOut(Mix); if (!wo.Start()) { wo = null; return; } }
                playing.Add(buf); pos.Add(0);
            }
        }

        static void Mix(float[] o)
        {
            lock (lk)
            {
                for (int k = playing.Count - 1; k >= 0; k--)
                {
                    var b = playing[k]; int p = pos[k];
                    int n = Math.Min(o.Length, b.Length - p);
                    for (int i = 0; i < n; i++) o[i] += b[p + i];
                    pos[k] = p + n;
                    if (pos[k] >= b.Length) { playing.RemoveAt(k); pos.RemoveAt(k); }
                }
            }
        }

        static float Env(float t, float a, float d) { return t < a ? t / a : (float)Math.Exp(-(t - a) / d); }

        static float[] Make(string n)
        {
            int R = WaveOut.Rate;
            switch (n)
            {
                case "applaus": return Applause(R);
                case "trommel": return DrumRoll(R);
                case "tusch": return Chord(R, new[] { 261.6, 329.6, 392.0, 523.3 }, 1.6f, true);
                case "ding": return Chord(R, new[] { 1046.5, 1568.0 }, 1.2f, false);
                case "fail": return Fail(R);
                case "tada": return Tada(R);
                case "pop": return Pop(R);
                case "klick": return Pop(R, 0.03f, 1800);
                case "gong": return Chord(R, new[] { 110.0, 165.0, 220.0, 277.0 }, 3.5f, false);
                case "laser": return Laser(R);
                case "airhorn": return Airhorn(R);
                case "sirene": return Siren(R);
                case "rewind": return Rewind(R);
                case "scratch": return Scratch(R);
                case "drop": return Drop(R);
                default: return new float[1];
            }
        }

        static float[] Chord(int R, double[] f, float dur, bool brass)
        {
            var b = new float[(int)(R * dur)];
            for (int i = 0; i < b.Length; i++)
            {
                float t = (float)i / R, v = 0;
                foreach (var fr in f)
                {
                    double ph = 2 * Math.PI * fr * t;
                    v += brass ? (float)(Math.Sin(ph) + 0.5 * Math.Sin(2 * ph) + 0.33 * Math.Sin(3 * ph) + 0.2 * Math.Sin(4 * ph)) : (float)(Math.Sin(ph) + 0.2 * Math.Sin(2.01 * ph));
                }
                b[i] = v / f.Length * 0.35f * Env(t, brass ? 0.04f : 0.005f, brass ? 0.7f : 0.45f);
            }
            return b;
        }

        static float[] Applause(int R)
        {
            var b = new float[R * 3];
            for (int c = 0; c < 140; c++)
            {
                int start = rnd.Next(b.Length - R / 10);
                float amp = (float)(0.15 + rnd.NextDouble() * 0.25);
                for (int i = 0; i < R / 60; i++) b[start + i] += (float)(rnd.NextDouble() * 2 - 1) * amp * (float)Math.Exp(-i / (R / 400.0));
            }
            for (int i = 0; i < b.Length; i++) { float t = (float)i / b.Length; b[i] *= Math.Min(1, t * 8) * Math.Min(1, (1 - t) * 3); }
            return b;
        }

        static float[] DrumRoll(int R)
        {
            var b = new float[(int)(R * 2.6)];
            int hits = 0;
            for (double t = 0; t < 2.0; t += 0.045 - t * 0.008, hits++)
            {
                int s = (int)(t * R); float amp = (float)(0.15 + t * 0.15);
                for (int i = 0; i < R / 25 && s + i < b.Length; i++) b[s + i] += (float)(rnd.NextDouble() * 2 - 1) * amp * (float)Math.Exp(-i / (R / 150.0));
            }
            int c = (int)(2.05 * R);
            for (int i = 0; c + i < b.Length; i++)
            {
                float t = (float)i / R;
                b[c + i] += ((float)(rnd.NextDouble() * 2 - 1) * 0.5f + (float)Math.Sin(2 * Math.PI * 80 * t) * 0.6f) * (float)Math.Exp(-t / 0.18);
            }
            return b;
        }

        static float[] Fail(int R)
        {
            var b = new float[(int)(R * 1.8)];
            double[] notes = { 392, 370, 349, 330 };
            for (int k = 0; k < 4; k++)
            {
                int s = (int)(k * 0.38 * R); float len = k == 3 ? 0.7f : 0.34f;
                for (int i = 0; i < len * R && s + i < b.Length; i++)
                {
                    float t = (float)i / R; double wob = k == 3 ? Math.Sin(2 * Math.PI * 6 * t) * 6 : 0;
                    double ph = 2 * Math.PI * (notes[k] + wob) * t;
                    b[s + i] += (float)(Math.Sin(ph) + 0.4 * Math.Sin(2 * ph) + 0.25 * Math.Sin(3 * ph)) * 0.3f * Env(t, 0.02f, len * 0.8f);
                }
            }
            return b;
        }

        static float[] Tada(int R)
        {
            var a = Chord(R, new[] { 392.0, 493.9, 587.3 }, 0.18f, true);
            var c = Chord(R, new[] { 523.3, 659.3, 784.0, 1046.5 }, 1.4f, true);
            var b = new float[a.Length + c.Length];
            Array.Copy(a, b, a.Length); Array.Copy(c, 0, b, a.Length, c.Length);
            return b;
        }

        static float[] Pop(int R, float dur = 0.12f, double f0 = 900)
        {
            var b = new float[(int)(R * dur)];
            for (int i = 0; i < b.Length; i++) { float t = (float)i / R; b[i] = (float)Math.Sin(2 * Math.PI * (f0 - t * 4000) * t) * 0.4f * Env(t, 0.002f, dur / 4); }
            return b;
        }

        static float[] Laser(int R)
        {
            var b = new float[(int)(R * 0.5)];
            double ph = 0;
            for (int i = 0; i < b.Length; i++) { float t = (float)i / R; ph += 2 * Math.PI * (1800 * Math.Exp(-t * 6) + 120) / R; b[i] = (float)Math.Sign(Math.Sin(ph)) * 0.18f * Env(t, 0.003f, 0.15f); }
            return b;
        }

        // ---------- DJ-Sounds (DJ-Leiste) ----------
        static float[] Airhorn(int R)
        {
            var b = new float[(int)(R * 1.6)];
            double[][] blasts = { new[] { 0.0, 0.15 }, new[] { 0.21, 0.15 }, new[] { 0.42, 1.05 } };
            foreach (var bl in blasts)
            {
                int s = (int)(bl[0] * R), n = (int)(bl[1] * R); double p1 = 0, p2 = 0, p3 = 0;
                for (int i = 0; i < n && s + i < b.Length; i++)
                {
                    float t = (float)i / R;
                    double f = 466 * (0.9 + 0.1 * Math.Min(1, t * 25)) * (1 + 0.006 * Math.Sin(2 * Math.PI * 7 * t));
                    p1 += f / R; p2 += f * 1.007 / R; p3 += f * 2.0 / R;
                    double v = (2 * (p1 % 1) - 1) + (2 * (p2 % 1) - 1) * 0.8 + (2 * (p3 % 1) - 1) * 0.35;
                    float env = Math.Min(1, t / 0.012f) * Math.Min(1, (float)(n - i) / (R * 0.04f));
                    b[s + i] += (float)Math.Tanh(v * 0.9) * 0.32f * env;
                }
            }
            return b;
        }

        static float[] Siren(int R)
        {
            var b = new float[(int)(R * 2.2)]; double ph = 0;
            for (int i = 0; i < b.Length; i++)
            {
                float t = (float)i / R;
                ph += 2 * Math.PI * (900 + 320 * Math.Sin(2 * Math.PI * 1.4 * t)) / R;
                float env = Math.Min(1, t / 0.05f) * Math.Min(1, (b.Length - i) / (R * 0.3f));
                b[i] = (float)Math.Tanh(Math.Sin(ph) * 2.5) * 0.22f * env;
            }
            return b;
        }

        static float[] Rewind(int R)
        {
            var b = new float[(int)(R * 1.0)]; double ph = 0; float lp = 0;
            for (int i = 0; i < b.Length; i++)
            {
                float t = (float)i / R;
                double f = 180 + 1400 * t * t + 120 * Math.Sin(2 * Math.PI * 14 * t);
                ph += f / R;
                lp += ((float)(rnd.NextDouble() * 2 - 1) - lp) * 0.2f;
                float env = Math.Min(1, t / 0.03f) * Math.Min(1, (b.Length - i) / (R * 0.15f));
                b[i] = ((float)(2 * (ph % 1) - 1) * 0.22f + lp * 0.18f) * env;
            }
            return b;
        }

        static float[] Scratch(int R)
        {
            var b = new float[(int)(R * 0.9)]; double ph = 0; float lp = 0;
            for (int i = 0; i < b.Length; i++)
            {
                float t = (float)i / R;
                double sp = Math.Abs(Math.Sin(2 * Math.PI * 2.3 * t));
                ph += (120 + 650 * sp) / R;
                lp += ((float)(rnd.NextDouble() * 2 - 1) - lp) * (0.05f + 0.3f * (float)sp);
                float v = (float)(2 * (ph % 1) - 1) * 0.5f + lp * 0.8f;
                b[i] = v * 0.35f * (float)sp * Math.Min(1, (b.Length - i) / (R * 0.05f));
            }
            return b;
        }

        static float[] Drop(int R)
        {
            var b = new float[(int)(R * 2.0)]; double ph = 0;
            for (int i = 0; i < b.Length; i++)
            {
                float t = (float)i / R;
                ph += 2 * Math.PI * (35 + 95 * Math.Exp(-t * 2.2)) / R;
                float hit = t < 0.12f ? (float)(rnd.NextDouble() * 2 - 1) * (1 - t / 0.12f) * 0.35f : 0;
                b[i] = ((float)Math.Tanh(Math.Sin(ph) * 1.8) * 0.5f + hit) * Env(t, 0.004f, 0.9f);
            }
            return b;
        }
    }

    // ---------------- Core Audio (Mikrofon, Pegel, Loopback) ----------------

    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDeviceEnumerator
    {
        int EnumAudioEndpoints(int dataFlow, int state, out IntPtr devices);
        int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice endpoint);
    }

    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDevice
    {
        int Activate(ref Guid iid, int clsCtx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object iface);
    }

    [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioEndpointVolume
    {
        int RegisterControlChangeNotify(IntPtr p); int UnregisterControlChangeNotify(IntPtr p);
        int GetChannelCount(out int c); int SetMasterVolumeLevel(float l, ref Guid ctx); int SetMasterVolumeLevelScalar(float l, ref Guid ctx);
        int GetMasterVolumeLevel(out float l); int GetMasterVolumeLevelScalar(out float l);
        int SetChannelVolumeLevel(int ch, float l, ref Guid ctx); int SetChannelVolumeLevelScalar(int ch, float l, ref Guid ctx);
        int GetChannelVolumeLevel(int ch, out float l); int GetChannelVolumeLevelScalar(int ch, out float l);
        int SetMute([MarshalAs(UnmanagedType.Bool)] bool m, ref Guid ctx); int GetMute([MarshalAs(UnmanagedType.Bool)] out bool m);
    }

    [ComImport, Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioMeterInformation { int GetPeakValue(out float p); }

    [ComImport, Guid("1CB9AD4C-DBFA-4c32-B178-C2F568A703B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioClient
    {
        int Initialize(int shareMode, int flags, long bufferDuration, long periodicity, IntPtr format, IntPtr session);
        int GetBufferSize(out int frames); int GetStreamLatency(out long l); int GetCurrentPadding(out int p);
        int IsFormatSupported(int mode, IntPtr fmt, out IntPtr closest); int GetMixFormat(out IntPtr fmt);
        int GetDevicePeriod(out long def, out long min); int Start(); int Stop(); int Reset();
        int SetEventHandle(IntPtr h); int GetService(ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object svc);
    }

    [ComImport, Guid("C8ADBD64-E71E-48a0-A4DE-185C395CD317"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioCaptureClient
    {
        int GetBuffer(out IntPtr data, out int frames, out int flags, out long devPos, out long qpc);
        int ReleaseBuffer(int frames); int GetNextPacketSize(out int frames);
    }

    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class MMDeviceEnumeratorCo { }

    public static class CoreAudio
    {
        static Guid IID_Vol = new Guid("5CDF2C82-841E-4546-9722-0CF74078229A");
        static Guid IID_Meter = new Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064");
        static Guid IID_Client = new Guid("1CB9AD4C-DBFA-4c32-B178-C2F568A703B2");

        static IMMDevice Default(int flow, int role)
        {
            var en = (IMMDeviceEnumerator)new MMDeviceEnumeratorCo();
            IMMDevice d;
            if (en.GetDefaultAudioEndpoint(flow, role, out d) != 0) return null;
            return d;
        }

        /// <summary>Standard-Mikrofon (Kommunikation): Lautstärke-Interface + Pegelmesser.</summary>
        public sealed class Mic
        {
            IAudioEndpointVolume vol; IAudioMeterInformation meter;
            public bool Ok { get { return vol != null; } }
            public Mic()
            {
                try
                {
                    var d = Default(1, 2) ?? Default(1, 0);
                    if (d == null) return;
                    object o;
                    if (d.Activate(ref IID_Vol, 23, IntPtr.Zero, out o) == 0) vol = (IAudioEndpointVolume)o;
                    if (d.Activate(ref IID_Meter, 23, IntPtr.Zero, out o) == 0) meter = (IAudioMeterInformation)o;
                }
                catch { }
            }
            public float Peak { get { float p = 0; try { if (meter != null) meter.GetPeakValue(out p); } catch { } return p; } }
            public bool Muted
            {
                get { bool m = false; try { if (vol != null) vol.GetMute(out m); } catch { } return m; }
                set { try { var g = Guid.Empty; if (vol != null) vol.SetMute(value, ref g); } catch { } }
            }
        }

        /// <summary>Pegel der Standard-Wiedergabe (für einfache Reaktionen ohne Loopback).</summary>
        public static float OutputPeak()
        {
            try
            {
                var d = Default(0, 0); if (d == null) return 0;
                object o; if (d.Activate(ref IID_Meter, 23, IntPtr.Zero, out o) != 0) return 0;
                float p; ((IAudioMeterInformation)o).GetPeakValue(out p); return p;
            }
            catch { return 0; }
        }

        /// <summary>Nimmt mit, was gerade am PC abgespielt wird (WASAPI-Loopback), mono als float.</summary>
        public sealed class Loopback : IDisposable
        {
            readonly float[] ring = new float[8192]; int w; readonly object lk = new object();
            Thread th; volatile bool run;
            public int SampleRate = 48000;
            public string Error = "";

            public void Start() { run = true; th = new Thread(Loop) { IsBackground = true, Name = "Loopback" }; th.Start(); }

            void Loop()
            {
                IAudioClient client = null;
                try
                {
                    var d = Default(0, 0); if (d == null) { Error = L.T("Kein Ausgabegerät"); return; }
                    object o; if (d.Activate(ref IID_Client, 23, IntPtr.Zero, out o) != 0) { Error = L.T("Audio nicht verfügbar"); return; }
                    client = (IAudioClient)o;
                    IntPtr fmt; client.GetMixFormat(out fmt);
                    int ch = Marshal.ReadInt16(fmt, 2); SampleRate = Marshal.ReadInt32(fmt, 4); int bits = Marshal.ReadInt16(fmt, 14);
                    int hr = client.Initialize(0, 0x00020000, 2000000, 0, fmt, IntPtr.Zero);
                    if (hr != 0) { Error = L.T("Loopback-Fehler 0x") + hr.ToString("X"); return; }
                    var iidCap = new Guid("C8ADBD64-E71E-48a0-A4DE-185C395CD317");
                    client.GetService(ref iidCap, out o);
                    var cap = (IAudioCaptureClient)o;
                    client.Start();
                    while (run)
                    {
                        Thread.Sleep(10);
                        int pk;
                        while (cap.GetNextPacketSize(out pk) == 0 && pk > 0)
                        {
                            IntPtr data; int frames, flags; long a, b;
                            if (cap.GetBuffer(out data, out frames, out flags, out a, out b) != 0) break;
                            lock (lk)
                            {
                                bool silent = (flags & 2) != 0;
                                for (int i = 0; i < frames; i++)
                                {
                                    float v = 0;
                                    if (!silent && bits == 32)
                                    {
                                        for (int c = 0; c < ch; c++) v += BitConverter.ToSingle(BitConverter.GetBytes(Marshal.ReadInt32(data, (i * ch + c) * 4)), 0);
                                        v /= ch;
                                    }
                                    else if (!silent && bits == 16)
                                    {
                                        for (int c = 0; c < ch; c++) v += Marshal.ReadInt16(data, (i * ch + c) * 2) / 32768f;
                                        v /= ch;
                                    }
                                    ring[w] = v; w = (w + 1) & (ring.Length - 1);
                                }
                            }
                            cap.ReleaseBuffer(frames);
                        }
                    }
                    client.Stop();
                }
                catch (Exception ex) { Error = ex.Message; }
            }

            /// <summary>Kopiert die letzten n Samples.</summary>
            public void Latest(float[] dst)
            {
                lock (lk)
                {
                    int n = dst.Length, start = (w - n + ring.Length) & (ring.Length - 1);
                    for (int i = 0; i < n; i++) dst[i] = ring[(start + i) & (ring.Length - 1)];
                }
            }

            public void Dispose() { run = false; }
        }
    }

    public static class Fft
    {
        /// <summary>In-place Radix-2-FFT (re/im Länge = 2^k).</summary>
        public static void Run(float[] re, float[] im)
        {
            int n = re.Length;
            for (int i = 1, j = 0; i < n; i++)
            {
                int bit = n >> 1;
                for (; (j & bit) != 0; bit >>= 1) j ^= bit;
                j ^= bit;
                if (i < j) { float t = re[i]; re[i] = re[j]; re[j] = t; t = im[i]; im[i] = im[j]; im[j] = t; }
            }
            for (int len = 2; len <= n; len <<= 1)
            {
                double ang = -2 * Math.PI / len;
                float wr = (float)Math.Cos(ang), wi = (float)Math.Sin(ang);
                for (int i = 0; i < n; i += len)
                {
                    float cr = 1, ci = 0;
                    for (int k = 0; k < len / 2; k++)
                    {
                        int a = i + k, b = i + k + len / 2;
                        float tr = re[b] * cr - im[b] * ci, ti = re[b] * ci + im[b] * cr;
                        re[b] = re[a] - tr; im[b] = im[a] - ti; re[a] += tr; im[a] += ti;
                        float nr = cr * wr - ci * wi; ci = cr * wi + ci * wr; cr = nr;
                    }
                }
            }
        }
    }
}
