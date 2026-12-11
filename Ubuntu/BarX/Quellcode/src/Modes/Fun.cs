using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

namespace BarX.Modes
{
    // =====================================================================
    // Tastatur-Feuerwerk
    // =====================================================================
    public sealed partial class Fireworks : Mode
    {
        public override string Id { get { return "feuerwerk"; } }
        public override string Name { get { return L.T("Feuerwerk"); } }
        public override string Glyph { get { return Gl.Flash; } }
        public override bool FullBleed { get { return true; } }

        readonly Particles fx = new Particles(); readonly Fire fire = new Fire();
        readonly List<float[]> rockets = new List<float[]>(); // x, y, vy, hue
        readonly List<float[]> waves = new List<float[]>();   // x, radius, life
        float rate, hue; int combo; double lastKey;

        public override void Tick(float dt)
        {
            rate *= (float)Math.Pow(0.5, dt); hue += dt * 20;
            if (Now - lastKey > 1.2) combo = 0;
            fire.Update(dt); fx.Update(dt);
            for (int i = rockets.Count - 1; i >= 0; i--)
            {
                var r = rockets[i]; r[1] += r[2] * dt; r[2] += 120 * dt;
                fx.Add(new Particles.P { X = r[0], Y = r[1], Vx = Particles.Rnd(-10, 10), Vy = 20, Life = 0.3f, Max = 0.3f, Size = 1.6f, Hue = 40, Sat = 0.5f });
                if (r[2] > -20) { fx.Burst(r[0], r[1], 70, r[3], 260, 25, 0, 180, 3f, 1.3f); rockets.RemoveAt(i); Sfx.Play("pop"); }
            }
            for (int i = waves.Count - 1; i >= 0; i--) { waves[i][1] += 900 * dt; waves[i][2] -= dt; if (waves[i][2] <= 0) waves.RemoveAt(i); }
        }

        public override void Key(KeyInfo k)
        {
            rate += 1; combo++; lastKey = Now;
            float intensity = Math.Min(3, 1 + rate / 6);
            float h = k.IsLetter ? hue + k.X / Bar.W * 120 : k.IsSpace ? 190 : k.IsEnter ? 300 : 30;
            if (k.IsBackspace) { fx.Burst(k.X, Bar.H, 14, 0, 90, 0, -90, 50, 4, 1.0f); for (int i = 0; i < fx.List.Count; i++) { var p = fx.List[i]; if (p.Hue == 0 && p.Sat > 0) { p.Sat = 0.05f; fx.List[i] = p; } } return; }
            if (k.IsSpace) { waves.Add(new[] { k.X, 0f, 0.8f }); fire.Ignite(k.X, 0.5f, 400); }
            if (k.IsEnter) { rockets.Add(new[] { k.X, (float)Bar.H, -230f, h }); }
            fx.Burst(k.X, Bar.H, (int)(12 * intensity), h, 200 + 60 * intensity, 25, -90, 35 + 10 * intensity, 3f, 0.9f);
            fire.Ignite(k.X, 0.35f * intensity, 70 + 20 * intensity);
        }

        public override void Down(Touches.T t) { rockets.Add(new[] { t.X, (float)Bar.H, -230f, Particles.Rnd(0, 360) }); }
        public override void Move(Touches.T t) { fx.Burst(t.X, Bar.H - 4, 3, hue + t.X / 10, 140, 20, -90, 40, 2.5f, 0.6f); fire.Ignite(t.X, 0.15f, 40); }

        protected override void Paint(Graphics g)
        {
            fire.Draw(g);
            foreach (var w in waves)
            {
                int a = (int)(255 * Math.Min(1, w[2] * 1.5f));
                using (var pen = new Pen(Color.FromArgb(a, 120, 220, 255), 3))
                    g.DrawEllipse(pen, w[0] - w[1], Bar.H - w[1] * 0.12f, w[1] * 2, w[1] * 0.24f + 4);
            }
            fx.Draw(g);
            if (combo >= 8)
            {
                float s = Math.Min(30, 16 + combo / 3f);
                Bar.Text(g, "×" + combo + L.T(" COMBO!"), Bar.Ui(s, FontStyle.Bold | FontStyle.Italic), Bar.Hsv(hue * 3, 0.8f, 1), new RectangleF(Bar.W - 340, 0, 330, Bar.H), 1);
            }
            else if (fx.List.Count == 0 && rockets.Count == 0)
                Bar.Text(g, L.T("Tippe irgendwo – jede Taste zündet einen Funken direkt darüber. Leertaste = Welle, Enter = Rakete, Touch = Feuerwerk."), Bar.Ui(17), Bar.Dim, new RectangleF(Bar.CX + 12, 0, Bar.CW, Bar.H), -1);
        }
    }

    // =====================================================================
    // Touch-Bar-Haustier (Tamagotchi)
    // =====================================================================
    public sealed partial class PetMode : Mode
    {
        public override string Id { get { return "haustier"; } }
        public override string Name { get { return L.T("Haustier"); } }
        public override string Glyph { get { return Gl.Heart; } }

        public override void Enter() { E.Pet.MinX = CX + 330; E.Pet.MaxX = Bar.W - 60; }
        public override void Tick(float dt) { E.Pet.Update(dt); }
        public override void Key(KeyInfo k) { E.Pet.Key(k); if (k.IsLetter && Particles.Rnd(0, 1) < 0.15f) E.Pet.AddCrumb(k.X); }

        protected override void Paint(Graphics g)
        {
            var p = E.Pet;
            var info = new RectangleF(CX, 4, 320, 52);
            Bar.FillRound(g, Color.FromArgb(28, 28, 32), info, 8);
            Bar.Text(g, p.Name + L.T("  ·  Level ") + p.Level, Bar.Ui(17, FontStyle.Bold), Bar.Txt, new RectangleF(info.X + 10, 6, 300, 24), -1);
            int lv = p.Level; float need0 = (lv - 1) * (lv - 1) * 40, need1 = lv * lv * 40;
            Bar.Progress(g, new RectangleF(info.X + 10, 36, 180, 8), (p.Xp - need0) / (need1 - need0), Bar.Purple);
            string mood = p.Mood > 0.5f ? L.T("glücklich") : p.Mood > 0 ? "zufrieden" : p.Mood > -0.5f ? "gelangweilt" : "traurig";
            Bar.Text(g, mood, Bar.Ui(13), Bar.Dim, new RectangleF(info.X + 196, 28, 120, 24), -1);
            string next = lv < 2 ? L.T("Lv 2: Schleife") : lv < 3 ? L.T("Lv 3: Sonnenbrille") : lv < 4 ? L.T("Lv 4: Krone") : lv < 5 ? L.T("Lv 5: Aura") : L.T("Max-Level!");
            Region(info, () => E.Toast(L.T("Nächstes Accessoire: ") + next + L.T(" · XP gibt's für Wörter, Pomodoros & Streicheln")));
            p.Draw(g);
        }

        public override void Down(Touches.T t) { if (t.X > CX + 320) E.Pet.TouchDown(t.X); }
        public override void Move(Touches.T t) { E.Pet.TouchMove(t.X, t.X - t.LastX); }
        public override void Up(Touches.T t) { E.Pet.TouchUp(); base.Up(t); }
    }

    // =====================================================================
    // Ribbon-Synth
    // =====================================================================
    public sealed partial class Synth : Mode
    {
        public override string Id { get { return "synth"; } }
        public override string Name { get { return L.T("Synth"); } }
        public override string Glyph { get { return Gl.Music; } }

        sealed class Voice { public volatile float Target; public float Freq, Phase, Amp, Ph2; public volatile bool Gate; }
        readonly Voice[] voices = new Voice[12];
        readonly Dictionary<int, int> voiceSlots = new Dictionary<int, int>();
        readonly HashSet<int> sustained = new HashSet<int>(); bool midiSustain;
        WaveOut wo; volatile int wave; bool glide;
        readonly float[] delay = new float[WaveOut.Rate / 3]; int dpos; float lp;
        readonly float[] scope = new float[512]; int sp;
        static readonly int[] Penta = { 0, 3, 5, 7, 10 };
        static readonly string[] Names = { "C", "C#", "D", "D#", "E", "F", "F#", "G", "G#", "A", "A#", "H" };
        static readonly string[] Waves = { L.T("Sinus"), L.T("Säge"), L.T("Rechteck"), L.T("Glocke") };
        const float Base = 130.81f; const int Range = 36;
        float Kx0 { get { return CX + 250; } } float Kw { get { return Bar.W - 6 - Kx0; } }

        public override void Init() { for (int i = 0; i < voices.Length; i++) voices[i] = new Voice(); }
        public override void Enter() { if (!S.InstrumentsMuted) { wo = new WaveOut(Gen); if (!wo.Start()) { wo = null; E.Toast(L.T("Keine Audioausgabe verfügbar")); } } }
        public override void Leave() { ResetVoices(); E.Midi.Notes.Clear(); if (wo != null) { wo.Dispose(); wo = null; } }

        void ResetVoices() { voiceSlots.Clear(); sustained.Clear(); midiSustain = false; foreach (var v in voices) v.Gate = false; }
        void VoiceOn(int token, float frequency)
        {
            int index;
            if (!voiceSlots.TryGetValue(token, out index))
            {
                index = Array.FindIndex(voices, v => !v.Gate);
                if (index < 0) index = token % voices.Length;
                foreach (var old in voiceSlots.Where(pair => pair.Value == index).Select(pair => pair.Key).ToArray()) { voiceSlots.Remove(old); sustained.Remove(old); }
                voiceSlots[token] = index;
            }
            sustained.Remove(token); var voice = voices[index]; voice.Target = frequency;
            if (voice.Amp < 0.01f) voice.Freq = frequency; voice.Gate = true;
        }
        void VoiceOff(int token)
        {
            int index; if (!voiceSlots.TryGetValue(token, out index)) return;
            if (token >= 1000 && midiSustain) { sustained.Add(token); return; }
            voices[index].Gate = false; voiceSlots.Remove(token); sustained.Remove(token);
        }
        public override void Midi(int status, int note, int value)
        {
            if ((status & 15) != E.Midi.Channel) return;
            int kind = status & 0xF0;
            if (kind == 0x90 && value > 0) VoiceOn(1000 + note, 440f * (float)Math.Pow(2, (note - 69) / 12.0));
            else if (kind == 0x80 || kind == 0x90) VoiceOff(1000 + note);
            else if (kind == 0xB0 && note == 64) { midiSustain = value >= 64; if (!midiSustain) foreach (int token in sustained.ToArray()) VoiceOff(token); }
            else if (kind == 0xB0 && (note == 120 || note == 123)) ResetVoices();
        }

        float Semis(float x) { float s = (x - Kx0) / Kw * Range; if (glide) return s; int oct = (int)Math.Floor(s / 12); float rem = s - oct * 12; int best = 0; float bd = 99; foreach (var p in Penta.Concat(new[] { 12 })) { float d = Math.Abs(rem - p); if (d < bd) { bd = d; best = p; } } return oct * 12 + best; }
        float Freq(float semis) { return Base * (float)Math.Pow(2, semis / 12); }

        void Gen(float[] o)
        {
            float R = WaveOut.Rate; int w = wave;
            for (int i = 0; i < o.Length; i++)
            {
                float s = 0;
                foreach (var v in voices)
                {
                    if (!v.Gate && v.Amp < 0.0005f) continue;
                    v.Freq += (v.Target - v.Freq) * 0.0025f;
                    v.Amp += ((v.Gate ? 0.28f : 0) - v.Amp) * (v.Gate ? 0.004f : 0.0007f);
                    v.Phase += v.Freq / R; if (v.Phase >= 1) v.Phase -= 1;
                    v.Ph2 += v.Freq * 1.005f / R; if (v.Ph2 >= 1) v.Ph2 -= 1;
                    float x;
                    switch (w)
                    {
                        case 1: x = (2 * v.Phase - 1) * 0.5f + (2 * v.Ph2 - 1) * 0.5f; break;
                        case 2: x = (v.Phase < 0.5f ? 0.6f : -0.6f); break;
                        case 3: x = (float)(Math.Sin(2 * Math.PI * v.Phase) * 0.7 + Math.Sin(2 * Math.PI * v.Phase * 3.01) * 0.3); break;
                        default: x = (float)Math.Sin(2 * Math.PI * v.Phase); break;
                    }
                    s += x * v.Amp;
                }
                lp += (s - lp) * 0.25f;
                float d = delay[dpos]; delay[dpos] = lp + d * 0.38f; dpos = (dpos + 1) % delay.Length;
                float y = (float)Math.Tanh((lp + d * 0.3f) * 1.4f) * 0.8f;
                o[i] = y;
                if ((i & 1) == 0) { scope[sp] = y; sp = (sp + 1) % scope.Length; }
            }
        }

        protected override void Paint(Graphics g)
        {
            Btn(g, R(CX, 118), Waves[wave], Gl.Music, () => wave = (wave + 1) % Waves.Length, null, null, 15);
            Btn(g, R(CX + 124, 118), glide ? L.T("Gleiten") : L.T("Skala"), null, () => glide = !glide, glide ? Color.FromArgb(90, 40, 140) : (Color?)null, null, 15);
            // Tonbereiche
            for (int s = 0; s <= Range; s++)
            {
                int pc = s % 12; bool inScale = Penta.Contains(pc);
                float x = Kx0 + s * Kw / Range;
                if (glide || inScale)
                {
                    g.FillRectangle(Bar.B(Color.FromArgb(pc == 0 ? 90 : 40, 255, 255, 255)), x, 0, pc == 0 ? 2 : 1, Bar.H);
                    if (inScale) Bar.Text(g, Names[pc] + (pc == 0 ? (3 + s / 12).ToString() : ""), Bar.Ui(11), Bar.Dim, new RectangleF(x + 3, Bar.H - 16, 40, 14), -1);
                }
            }
            // Oszilloskop
            var pts = new PointF[scope.Length / 2];
            for (int i = 0; i < pts.Length; i++) pts[i] = new PointF(Kx0 + i * Kw / pts.Length, 26 - scope[(sp + i * 2) % scope.Length] * 22);
            using (var pen = new Pen(Color.FromArgb(120, 100, 210, 255), 1.5f)) g.DrawLines(pen, pts);
            // Finger
            foreach (var t in E.Tr.All)
            {
                if (t.Tag != (object)this || t.Tag == null || t.DownX < Kx0) continue;
                float semis = Semis(t.X), x = Kx0 + semis * Kw / Range;
                var c = Bar.Hsv(semis * 30, 0.8f, 1);
                using (var br = new System.Drawing.Drawing2D.LinearGradientBrush(new RectangleF(x - 40, 0, 80, Bar.H), Color.FromArgb(0, c), Color.FromArgb(0, c), 0f))
                {
                    var bl = new System.Drawing.Drawing2D.ColorBlend { Colors = new[] { Color.FromArgb(0, c), Color.FromArgb(200, c), Color.FromArgb(0, c) }, Positions = new[] { 0f, 0.5f, 1f } };
                    br.InterpolationColors = bl; g.FillRectangle(br, x - 40, 0, 80, Bar.H);
                }
                Bar.Text(g, Names[((int)Math.Round(semis) % 12 + 12) % 12], Bar.Ui(18, FontStyle.Bold), Color.White, new RectangleF(x - 30, 0, 60, 24));
            }
            if (!E.Tr.All.Any(t => t.Tag == (object)this && t.DownX >= Kx0)) Bar.Text(g, L.T("Leg einen oder mehrere Finger auf die Leiste und gleite – wie ein Moog-Ribbon."), Bar.Ui(16), Bar.Dim, new RectangleF(Kx0 + 20, 26, Kw, 30), -1);
        }

        void Ribbon(Touches.T t) { float semis = Semis(Math.Max(Kx0, Math.Min(Bar.W - 6, t.X))); VoiceOn(t.Id, Freq(semis)); E.Midi.Notes.On(t.Id, 48 + (int)Math.Round(semis), E.Midi.Channel, E.Midi.Velocity); }
        public override void Down(Touches.T t) { if (t.X >= Kx0) Ribbon(t); }
        public override void Move(Touches.T t) { if (t.DownX >= Kx0) Ribbon(t); }
        public override void Up(Touches.T t) { if (t.DownX >= Kx0) { VoiceOff(t.Id); E.Midi.Notes.Off(t.Id); } else base.Up(t); }
    }

    // =====================================================================
    // Ambilight
    // =====================================================================
    public sealed partial class Ambilight : Mode
    {
        public override string Id { get { return "ambilight"; } }
        public override string Name { get { return L.T("Ambilight"); } }
        public override string Glyph { get { return Gl.Brightness; } }
        public override bool FullBleed { get { return true; } }

        const int N = 217;
        readonly float[] col = new float[N * 3];
        Bitmap cap, small = new Bitmap(N, 1, PixelFormat.Format32bppArgb), grad = new Bitmap(N, 3, PixelFormat.Format32bppArgb);
        float boost = 1.3f; double next;

        public override void Tick(float dt)
        {
            if (Now < next) return; next = Now + 0.045;
            var scr = Screen.PrimaryScreen; var wa = scr.WorkingArea; int bh = 30;
            if (cap == null || cap.Width != wa.Width) { if (cap != null) cap.Dispose(); cap = new Bitmap(wa.Width, bh, PixelFormat.Format32bppArgb); }
            try { using (var g = Graphics.FromImage(cap)) g.CopyFromScreen(wa.Left, wa.Bottom - bh, 0, 0, cap.Size); } catch { return; }
            using (var g = Graphics.FromImage(small)) { g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBilinear; g.DrawImage(cap, new Rectangle(0, 0, N, 1)); }
            for (int i = 0; i < N; i++)
            {
                var c = small.GetPixel(i, 0);
                float r = c.R, gg = c.G, b = c.B, avg = (r + gg + b) / 3;
                r = avg + (r - avg) * boost; gg = avg + (gg - avg) * boost; b = avg + (b - avg) * boost;
                col[i * 3] += (r - col[i * 3]) * 0.35f; col[i * 3 + 1] += (gg - col[i * 3 + 1]) * 0.35f; col[i * 3 + 2] += (b - col[i * 3 + 2]) * 0.35f;
            }
        }

        protected override void Paint(Graphics g)
        {
            for (int i = 0; i < N; i++)
            {
                int r = Bar.Clamp((int)col[i * 3]), gg = Bar.Clamp((int)col[i * 3 + 1]), b = Bar.Clamp((int)col[i * 3 + 2]);
                grad.SetPixel(i, 0, Color.FromArgb(r, gg, b));
                grad.SetPixel(i, 1, Color.FromArgb(r * 6 / 10, gg * 6 / 10, b * 6 / 10));
                grad.SetPixel(i, 2, Color.FromArgb(r / 7, gg / 7, b / 7));
            }
            var old = g.PixelOffsetMode; g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half;
            g.DrawImage(grad, new Rectangle(0, 0, Bar.W, Bar.H));
            g.PixelOffsetMode = old;
        }

        public override void Down(Touches.T t) { boost = boost >= 2.2f ? 1f : boost + 0.4f; E.Toast(L.T("Farbsättigung ×") + boost.ToString("0.0")); }
    }

    // =====================================================================
    // Musik-Visualizer
    // =====================================================================
    public sealed partial class Visualizer : Mode
    {
        public override string Id { get { return "visualizer"; } }
        public override string Name { get { return L.T("Visualizer"); } }
        public override string Glyph { get { return Gl.Speaker; } }
        public override bool FullBleed { get { return true; } }

        CoreAudio.Loopback lb; readonly float[] buf = new float[2048], re = new float[2048], im = new float[2048];
        const int Bands = 96; readonly float[] bands = new float[Bands], peaks = new float[Bands];
        int style; float beat, avgEnergy; string title = ""; double nextTitle;
        readonly Particles fx = new Particles();

        public override void Enter() { lb = new CoreAudio.Loopback(); lb.Start(); }
        public override void Leave() { if (lb != null) lb.Dispose(); lb = null; }

        public override void Tick(float dt)
        {
            if (lb == null) return;
            lb.Latest(buf);
            for (int i = 0; i < buf.Length; i++) { float w = 0.5f - 0.5f * (float)Math.Cos(2 * Math.PI * i / (buf.Length - 1)); re[i] = buf[i] * w; im[i] = 0; }
            Fft.Run(re, im);
            int nb = buf.Length / 2; float energy = 0;
            for (int b = 0; b < Bands; b++)
            {
                double f0 = 40 * Math.Pow(16000.0 / 40, (double)b / Bands), f1 = 40 * Math.Pow(16000.0 / 40, (double)(b + 1) / Bands);
                int k0 = Math.Max(1, (int)(f0 / lb.SampleRate * buf.Length)), k1 = Math.Min(nb - 1, Math.Max(k0 + 1, (int)(f1 / lb.SampleRate * buf.Length)));
                float m = 0; for (int k = k0; k < k1; k++) m = Math.Max(m, (float)Math.Sqrt(re[k] * re[k] + im[k] * im[k]));
                float v = Bar.Clamp01((float)(20 * Math.Log10(m + 1e-6) + 50) / 55);
                bands[b] = Math.Max(v, bands[b] - dt * 2.2f);
                peaks[b] = Math.Max(bands[b], peaks[b] - dt * 0.5f);
                if (b < 10) energy += v;
            }
            energy /= 10; avgEnergy += (energy - avgEnergy) * dt * 2;
            if (energy > avgEnergy * 1.25f && energy > 0.35f && beat < 0.3f) { beat = 1; if (style == 2) fx.Burst(Particles.Rnd(Bar.CX, Bar.W), Bar.H, 30, Particles.Rnd(0, 360), 240, 30, -90, 50, 3, 1); }
            beat = Math.Max(0, beat - dt * 3); fx.Update(dt);
            if (Now > nextTitle) { nextTitle = Now + 2; title = FindTitle(); }
        }

        static string FindTitle()
        {
            string found = "";
            Native.EnumWindows((h, l) =>
            {
                if (!Native.IsWindowVisible(h)) return true;
                string p = Native.ProcessName(h).ToLowerInvariant();
                if (p == "spotify") { string t = Native.WindowTitle(h); if (t.Contains(" - ")) { found = t; return false; } }
                return true;
            }, IntPtr.Zero);
            if (found == "") { string t = Sim.ForegroundTitle(); if (t.Contains("YouTube")) found = t.Replace(" - YouTube", "").Split(new[] { " – ", " - Google Chrome", " — " }, StringSplitOptions.None)[0]; }
            return found;
        }

        protected override void Paint(Graphics g)
        {
            float x0 = Bar.CX, w = Bar.W - x0, bw = w / Bands;
            if (beat > 0) g.FillRectangle(Bar.B(Color.FromArgb((int)(beat * 50), 255, 255, 255)), 0, 0, Bar.W, Bar.H);
            for (int b = 0; b < Bands; b++)
            {
                float v = bands[b], x = x0 + b * bw; var c = Bar.Hsv(260 - b * 2.6f + (float)Now * 20, 0.85f, 0.4f + 0.6f * v);
                if (style == 1) { float hh = v * Bar.H / 2; g.FillRectangle(Bar.B(c), x, Bar.H / 2 - hh, bw - 2, hh * 2 + 1); }
                else
                {
                    float hh = v * (Bar.H - 4); g.FillRectangle(Bar.B(c), x, Bar.H - hh, bw - 2, hh);
                    g.FillRectangle(Bar.B(Color.FromArgb(220, 255, 255, 255)), x, Bar.H - peaks[b] * (Bar.H - 4) - 2, bw - 2, 2);
                }
            }
            fx.Draw(g);
            string mediaTitle = E.Player.State.Available ? E.Player.State.Title + (string.IsNullOrEmpty(E.Player.State.Artist) ? "" : " · " + E.Player.State.Artist) : title;
            if (!string.IsNullOrEmpty(mediaTitle))
            {
                var f = Bar.Ui(17, FontStyle.Bold); float tw = Math.Min(700, Bar.Measure(g, mediaTitle, f) + 50);
                var r = new RectangleF(Bar.W - tw - 10, 6, tw, 30);
                Bar.FillRound(g, Color.FromArgb(170, 0, 0, 0), r, 10);
                Bar.Text(g, "♪ " + mediaTitle, f, Bar.Txt, r);
            }
            Btn(g, R(CX + 6, 166), L.T("Stil") + ": " + (style + 1), null, () => style = (style + 1) % 3, Color.FromArgb(190, 25, 25, 30), null, 16);
            Btn(g, R(CX + 180, 166), L.T("Medien"), Gl.Play, () => { E.Dock.Expanded = E.Dock.MediaPage = true; S.ControlStripOff = false; E.ApplyChromeLayout(); S.Save(); }, Color.FromArgb(190, 25, 25, 30), null, 16);
            if (lb != null && lb.Error != "") Bar.Text(g, lb.Error, Bar.Ui(15), Bar.Red, new RectangleF(Bar.CX + 10, 0, 600, Bar.H), -1);
        }

    }

    // =====================================================================
    // Wetter
    // =====================================================================
    public sealed partial class Weather : Mode
    {
        public override string Id { get { return "wetter"; } }
        public override string Name { get { return L.T("Wetter"); } }
        public override string Glyph { get { return Gl.Sun; } }
        public override bool FullBleed { get { return true; } }

        volatile string status = L.T("Lade Wetter …"); double next = -1; float temp = float.NaN, wind; int code = -1; bool day = true;
        float[] hourly = new float[0]; int[] hourCode = new int[0]; string place = "";
        readonly Particles fx = new Particles { Gravity = 0 };
        readonly List<float[]> drops = new List<float[]>();

        public override void Background(float dt) { if (E.Current == this && Now > next) { next = Now + 900; ThreadPool.QueueUserWorkItem(_ => Load()); } }

        void Load()
        {
            try
            {
                var geo = Net.Json(Net.Get("https://geocoding-api.open-meteo.com/v1/search?count=1&language=de&name=" + Uri.EscapeDataString(S.City)));
                object lat = Net.At(geo, "results", 0, "latitude"), lon = Net.At(geo, "results", 0, "longitude");
                if (lat == null) { status = L.T("Ort \"") + S.City + L.T("\" nicht gefunden – in den Einstellungen (City) ändern"); return; }
                place = (string)Net.At(geo, "results", 0, "name");
                var ci = System.Globalization.CultureInfo.InvariantCulture;
                var w = Net.Json(Net.Get(string.Format(ci, "https://api.open-meteo.com/v1/forecast?latitude={0}&longitude={1}&current=temperature_2m,weather_code,wind_speed_10m,is_day&hourly=temperature_2m,weather_code&forecast_hours=12&timezone=auto", Net.Num(lat), Net.Num(lon))));
                temp = (float)Net.Num(Net.At(w, "current", "temperature_2m"));
                wind = (float)Net.Num(Net.At(w, "current", "wind_speed_10m"));
                code = (int)Net.Num(Net.At(w, "current", "weather_code"));
                day = Net.Num(Net.At(w, "current", "is_day")) > 0;
                var ht = Net.At(w, "hourly", "temperature_2m") as object[]; var hc = Net.At(w, "hourly", "weather_code") as object[];
                if (ht != null) hourly = ht.Select(o => (float)Net.Num(o)).ToArray();
                if (hc != null) hourCode = hc.Select(o => (int)Net.Num(o)).ToArray();
                status = "";
            }
            catch (Exception ex) { status = L.T("Wetter nicht erreichbar: ") + ex.Message; next = Now + 60; }
        }

        static string Desc(int c)
        {
            if (c == 0) return "klar"; if (c <= 2) return L.T("leicht bewölkt"); if (c == 3) return "bedeckt"; if (c <= 48) return L.T("Nebel");
            if (c <= 57) return L.T("Niesel"); if (c <= 67) return L.T("Regen"); if (c <= 77) return L.T("Schnee"); if (c <= 82) return L.T("Schauer"); if (c <= 86) return L.T("Schneeschauer"); return L.T("Gewitter");
        }
        static string Icon(int c, bool day) { return c == 0 ? (day ? "☀️" : "🌙") : c <= 2 ? "⛅" : c == 3 ? "☁️" : c <= 48 ? "🌫️" : c <= 67 || (c >= 80 && c <= 82) ? "🌧️" : c <= 77 || c <= 86 ? "❄️" : "⛈️"; }

        public override void Tick(float dt)
        {
            bool rain = (code >= 51 && code <= 67) || (code >= 80 && code <= 82) || code >= 95, snow = (code >= 71 && code <= 77) || code == 85 || code == 86;
            if (rain || snow)
                for (int i = 0; i < (rain ? 6 : 2); i++) drops.Add(new[] { Particles.Rnd(Bar.CX, Bar.W + 100), -5f, rain ? 1f : 0f, Particles.Rnd(0, 6) });
            for (int i = drops.Count - 1; i >= 0; i--)
            {
                var d = drops[i]; bool r = d[2] > 0;
                d[1] += (r ? 220 : 25) * dt; d[0] += (r ? -wind * 1.5f : (float)Math.Sin(Now * 2 + d[3]) * 15) * dt;
                if (d[1] > Bar.H) drops.RemoveAt(i);
            }
            if (code == 0 && day && Particles.Rnd(0, 1) < dt * 3) fx.Add(new Particles.P { X = Particles.Rnd(Bar.CX, Bar.W), Y = Particles.Rnd(5, 55), Life = 1.2f, Max = 1.2f, Size = 2.5f, Hue = 50, Sat = 0.5f });
            if (code >= 95 && Particles.Rnd(0, 1) < dt * 0.3f) flash = 1;
            flash = Math.Max(0, flash - dt * 4);
            fx.Update(dt);
        }
        float flash;

        protected override void Paint(Graphics g)
        {
            Color sky = code < 0 ? Color.Black : !day ? Color.FromArgb(10, 14, 40) : code == 0 ? Color.FromArgb(20, 90, 170) : code <= 3 ? Color.FromArgb(50, 70, 95) : Color.FromArgb(35, 40, 50);
            using (var br = new System.Drawing.Drawing2D.LinearGradientBrush(new Rectangle(0, 0, Bar.W, Bar.H), sky, Color.Black, 90f)) g.FillRectangle(br, 0, 0, Bar.W, Bar.H);
            if (flash > 0) g.FillRectangle(Bar.B(Color.FromArgb((int)(flash * 180), 255, 255, 255)), 0, 0, Bar.W, Bar.H);
            foreach (var d in drops)
            {
                if (d[2] > 0) using (var pen = new Pen(Color.FromArgb(150, 150, 190, 255), 1.5f)) g.DrawLine(pen, d[0], d[1], d[0] + wind * 0.08f, d[1] - 9);
                else g.FillEllipse(Bar.B(Color.FromArgb(220, 255, 255, 255)), d[0], d[1], 4, 4);
            }
            fx.Draw(g);
            if (status != "" && float.IsNaN(temp)) { Bar.Text(g, status, Bar.Ui(17), Bar.Txt, new RectangleF(Bar.CX + 12, 0, Bar.CW, Bar.H), -1); return; }
            float x = Bar.CX + 10;
            Bar.Text(g, Icon(code, day), Bar.Emoji(32), Color.White, new RectangleF(x, 0, 56, Bar.H));
            Bar.Text(g, Math.Round(temp) + "°", Bar.Ui(36, FontStyle.Bold), Color.White, new RectangleF(x + 58, 0, 100, Bar.H), -1);
            Bar.Text(g, place, Bar.Ui(16, FontStyle.Bold), Color.White, new RectangleF(x + 160, 6, 260, 24), -1);
            Bar.Text(g, Desc(code) + L.T(" · Wind ") + Math.Round(wind) + L.T(" km/h"), Bar.Ui(14), Color.FromArgb(200, 220, 240), new RectangleF(x + 160, 30, 300, 24), -1);
            // 12-Stunden-Vorschau
            float hx = x + 480, hw = (Bar.W - 10 - hx) / Math.Max(1, hourly.Length);
            for (int i = 0; i < hourly.Length; i++)
            {
                var r = new RectangleF(hx + i * hw, 4, hw - 6, 52);
                Bar.FillRound(g, Color.FromArgb(80, 0, 0, 0), r, 8);
                Bar.Text(g, DateTime.Now.AddHours(i).ToString("HH") + L.T(" Uhr"), Bar.Ui(11), Color.FromArgb(200, 210, 230), new RectangleF(r.X, 4, r.Width, 16));
                Bar.Text(g, (i < hourCode.Length ? Icon(hourCode[i], true) : "") + " " + Math.Round(hourly[i]) + "°", Bar.Emoji(17), Color.White, new RectangleF(r.X, 22, r.Width, 30));
            }
        }

        public override void Down(Touches.T t) { next = 0; status = L.T("Aktualisiere …"); }
    }

    // =====================================================================
    // Pausen-Spiele: Reaktionstest + Runner
    // =====================================================================
    public sealed partial class Games : Mode
    {
        public override string Id { get { return "spiele"; } }
        public override string Name { get { return L.T("Pausen-Spiele"); } }
        public override string Glyph { get { return Gl.Game; } }

        int game; // 0 Auswahl, 1 Reaktion, 2 Runner, 3 Fang den Punkt
        // Reaktion
        double rStart, rGo; bool rWait; string rResult = ""; double rBest = 999;
        // Runner
        float py, pv; readonly List<float> obstacles = new List<float>(); float speed, spawn; int score, best; bool dead;
        // Fangen
        float dot; double dotT; int caught; double catchEnd;
        readonly Particles fx = new Particles();

        bool Locked { get { return S.Profile == "studium" && !Focus.InBreak; } }

        public override void Tick(float dt)
        {
            fx.Update(dt);
            if (game == 2 && !dead)
            {
                pv += 900 * dt; py += pv * dt; if (py > 0) { py = 0; pv = 0; }
                speed += dt * 12; spawn -= dt;
                if (spawn <= 0) { obstacles.Add(Bar.W); spawn = Particles.Rnd(0.7f, 1.6f) * 300 / speed; }
                for (int i = obstacles.Count - 1; i >= 0; i--)
                {
                    obstacles[i] -= speed * dt;
                    if (obstacles[i] < Bar.CX) { obstacles.RemoveAt(i); score++; continue; }
                    float px = Bar.CX + 120;
                    if (obstacles[i] > px - 14 && obstacles[i] < px + 30 && py > -22) { dead = true; best = Math.Max(best, score); Sfx.Play("fail"); fx.Burst(px, Bar.H - 10, 40, 0, 200); }
                }
            }
            if (game == 3 && Now > catchEnd && catchEnd > 0) { catchEnd = 0; E.Toast(caught + L.T(" Punkte gefangen!")); }
        }

        public override void Key(KeyInfo k) { if (game == 2 && k.IsSpace) Jump(); }
        void Jump() { if (dead) { RestartRunner(); return; } if (py >= 0) pv = -330; }
        void RestartRunner() { obstacles.Clear(); speed = 300; spawn = 1; score = 0; dead = false; py = 0; pv = 0; }

        protected override void Paint(Graphics g)
        {
            if (Locked)
            {
                Info(g, L.T("Spiele gibt's in der Pomodoro-Pause 🙂 – starte im Fokus-Modus einen Pomodoro, danach ist das hier frei."), Gl.Lock);
                return;
            }
            if (game != 0) Btn(g, R(CX, 70), null, Gl.Prev, () => game = 0);
            float x = CX + (game != 0 ? 78 : 0), w = Bar.W - 6 - x;
            switch (game)
            {
                case 0:
                    Btn(g, Cell(0, 3), L.T("Reaktionstest"), Gl.Flash, () => { game = 1; rWait = false; rResult = L.T("Tippen zum Starten"); });
                    Btn(g, Cell(1, 3), L.T("Runner (Leertaste)"), Gl.Game, () => { game = 2; RestartRunner(); });
                    Btn(g, Cell(2, 3), L.T("Fang den Punkt"), Gl.Star, () => { game = 3; caught = 0; catchEnd = Now + 20; NewDot(); });
                    break;
                case 1:
                    var r = new RectangleF(x, 4, w, 52);
                    bool go = rWait && Now >= rGo;
                    Bar.FillRound(g, go ? Color.FromArgb(20, 160, 60) : rWait ? Color.FromArgb(150, 30, 30) : Bar.Key, r, 8);
                    Bar.Text(g, go ? L.T("JETZT!") : rWait ? L.T("Warte auf Grün …") : rResult + (rBest < 999 ? L.T("   ·   Bestzeit ") + (int)(rBest * 1000) + L.T(" ms") : ""), Bar.Ui(22, FontStyle.Bold), Color.White, r);
                    break;
                case 2:
                    float ground = Bar.H - 4;
                    g.FillRectangle(Bar.B(Color.FromArgb(70, 70, 80)), x, ground, w, 2);
                    float px = Bar.CX + 120;
                    g.FillRectangle(Bar.B(Bar.Yellow), px, ground - 24 + py, 18, 24);
                    g.FillRectangle(Bar.B(Color.Black), px + 11, ground - 20 + py, 3, 3);
                    foreach (var o in obstacles) { g.FillRectangle(Bar.B(Bar.Red), o, ground - 20, 12, 20); }
                    Bar.Text(g, dead ? L.T("Autsch! ") + score + L.T(" Punkte – Leertaste/Tippen für Neustart") : score.ToString(), Bar.Ui(18, FontStyle.Bold), dead ? Bar.Red : Bar.Txt, new RectangleF(Bar.W - 600, 0, 590, 30), 1);
                    Bar.Text(g, L.T("Rekord ") + best, Bar.Ui(13), Bar.Dim, new RectangleF(Bar.W - 300, 30, 290, 26), 1);
                    break;
                case 3:
                    if (catchEnd > 0)
                    {
                        float pulse = 10 + 4 * (float)Math.Sin(Now * 10);
                        g.FillEllipse(Bar.B(Bar.Hsv((float)Now * 90, 0.8f, 1)), dot - pulse, Bar.H / 2 - pulse, pulse * 2, pulse * 2);
                        Bar.Text(g, caught + "  ·  " + (int)(catchEnd - Now) + " s", Bar.Ui(18, FontStyle.Bold), Bar.Txt, new RectangleF(x, 0, 200, Bar.H), -1);
                        if (Now - dotT > 1.2) NewDot();
                    }
                    else Bar.Text(g, caught + L.T(" gefangen – tippen für neue Runde"), Bar.Ui(20, FontStyle.Bold), Bar.Txt, new RectangleF(x, 0, w, Bar.H));
                    break;
            }
            fx.Draw(g);
        }

        void NewDot() { dot = Particles.Rnd(CX + 300, Bar.W - 30); dotT = Now; }

        public override void Down(Touches.T t)
        {
            if (Locked || t.X < CX + 78) return;
            if (game == 1)
            {
                if (!rWait) { rWait = true; rGo = Now + Particles.Rnd(1.5f, 4f); }
                else if (Now < rGo) { rWait = false; rResult = L.T("Zu früh! Nochmal tippen"); Sfx.Play("fail"); }
                else { double ms = Now - rGo; rBest = Math.Min(rBest, ms); rWait = false; rResult = (int)(ms * 1000) + L.T(" ms") + (ms < 0.25 ? L.T(" – Blitz! ⚡") : ""); Sfx.Play("ding"); }
            }
            else if (game == 2) Jump();
            else if (game == 3)
            {
                if (catchEnd <= 0) { caught = 0; catchEnd = Now + 20; NewDot(); return; }
                if (Math.Abs(t.X - dot) < 40) { caught++; fx.Burst(dot, Bar.H / 2, 25, Particles.Rnd(0, 360), 160, 30, 0, 180); Sfx.Play("pop"); NewDot(); }
            }
        }
    }

    // =====================================================================
    // Soundboard
    // =====================================================================
    public sealed partial class Soundboard : Mode
    {
        public override string Id { get { return "soundboard"; } }
        public override string Name { get { return L.T("Soundboard"); } }
        public override string Glyph { get { return Gl.Volume; } }
        static readonly string[][] Sounds = {
            new[] { "applaus", L.T("👏 Applaus") }, new[] { "trommel", L.T("🥁 Trommelwirbel") }, new[] { "tusch", L.T("🎺 Tusch") }, new[] { "tada", L.T("🎉 Ta-da!") },
            new[] { "ding", L.T("🔔 Richtig") }, new[] { "fail", L.T("📯 Fail") }, new[] { "gong", L.T("🥢 Gong") }, new[] { "laser", L.T("🔫 Laser") }, new[] { "pop", L.T("🫧 Pop") } };
        readonly double[] hit = new double[Sounds.Length];

        protected override void Paint(Graphics g)
        {
            for (int i = 0; i < Sounds.Length; i++)
            {
                var r = Cell(i, Sounds.Length); int k = i;
                bool lit = Now - hit[i] < 0.3;
                Bar.FillRound(g, lit ? Bar.Accent : Pressed(r) ? Bar.KeyHi : Bar.Key, r, 8);
                Bar.Text(g, Sounds[i][1], Bar.Emoji(17), Bar.Txt, r);
                Region(r, () => { Sfx.Play(Sounds[k][0]); hit[k] = Now; });
            }
        }
    }
}
