using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace BarX
{
    public sealed class Profile
    {
        public string Id, Name, Glyph, Desc; public string[] Modes;
        public Profile(string id, string name, string glyph, string desc, params string[] modes) { Id = id; Name = name; Glyph = glyph; Desc = desc; Modes = modes; }
    }

    /// <summary>Herzstück: Render-Schleife, Eingaben, Modusverwaltung, Esc/Fn, Auto-Umschaltung.</summary>
    public sealed class Engine : IDisposable
    {
        public static readonly Profile[] Profiles = {
            new Profile("studium", L.T("Studium"), Gl.Book, L.T("Fokus, Mitschrift, Karteikarten, Abgaben, Zitate"), "fokus", "mitschrift", "karteikarten", "abgabe", "zitate", "praesentation", "zaehler", "scroll", "zeitstrahl", "ki", "spiele", "haustier"),
            new Profile("business", L.T("Business"), Gl.People, L.T("Meetings, Präsentationen, Zeiterfassung, Kurse"), "meeting", "praesentation", "zeitstrahl", "zeiterfassung", "bausteine", "clipboard", "ampel", "ticker", "ki", "benachrichtigungen", "abstimmung", "system"),
            new Profile("office", L.T("Office"), Gl.Edit, L.T("Zwischenablage, Textbausteine, Zeichen, Scrollen"), "clipboard", "bausteine", "zeichen", "scroll", "meeting", "zeitstrahl", "ampel", "fokus", "ki", "benachrichtigungen", "system"),
            new Profile("marketing", L.T("Marketing & Kreativ"), Gl.Megaphone, L.T("Emojis, Zeichenzähler, Farbpipette, Social"), "zeichen", "zaehler", "pipette", "clipboard", "bausteine", "ki", "praesentation", "abstimmung", "soundboard", "dj", "piano", "synth", "visualizer", "ticker", "benachrichtigungen"),
            new Profile("fun", L.T("Fun"), Gl.Game, L.T("Feuerwerk, Haustier, Synth, DJ, Musik"), "feuerwerk", "haustier", "piano", "synth", "ambilight", "visualizer", "wetter", "spiele", "soundboard", "dj"),
            new Profile("alles", L.T("Alles"), Gl.Grid, L.T("Alle Modi freigeschaltet"))
        };

        public Settings S;
        public readonly Touches Tr = new Touches();
        public readonly List<Mode> All = new List<Mode>();
        public Mode Current; Mode manual; string autoId; string autoSuppressed;
        public double TimeOffset;
        public double Now { get { return clock.Elapsed.TotalSeconds + TimeOffset; } }
        public readonly Bitmap Frame = new Bitmap(Bar.W, Bar.H, PixelFormat.Format32bppPArgb);
        readonly Bitmap layer = new Bitmap(Bar.W, Bar.H, PixelFormat.Format32bppPArgb);
        public readonly MediaPlayer Player = new MediaPlayer();
        public readonly MusicMidi Midi;
        public readonly ControlStrip Dock;
        public event Action FrameReady;
        public event Action StatusChanged;

        public IBarDisplay Display; public HidTouch Touch; KeyHook hook;
        public string DisplayStatus = "", TouchStatus = "";
        public readonly SysInfo Sys = new SysInfo();
        public readonly PowerPoint PP = new PowerPoint();
        public readonly Notifications Notif = new Notifications();
        public readonly Pet Pet = new Pet();
        public bool Fn; bool fnSticky; public bool PickerOpen, ProfileOpen;
        public event Action<KeyInfo> KeyPressed;
        public event Action ClipboardChanged;

        readonly Stopwatch clock = Stopwatch.StartNew();
        readonly Timer timer = new Timer { Interval = 15 };
        double lastFrame, lastSlow, lastSave, lastDevRetry, lastSent;
        byte[] bufA = new byte[Bar.W * Bar.H * 4], bufB = new byte[Bar.W * Bar.H * 4]; bool flip;
        string toast; double toastUntil; float pickerScroll; float pickerVel;
        bool inWord; int wordsSinceXp;
        ClipWatcher clip;
        Microsoft.Win32.PowerModeChangedEventHandler powerChanged;
        readonly System.Collections.Concurrent.ConcurrentQueue<Action> inbox = new System.Collections.Concurrent.ConcurrentQueue<Action>();

        public Engine(Settings s)
        {
            S = s;
            Dock = new ControlStrip(this);
            Midi = new MusicMidi(() => S, Post);
            Midi.Received = (status, note, value) => { if (Current != null) Current.Midi(status, note, value); };
            Player.Feedback = message => Post(() => Toast(message, 4));
            ApplyChromeLayout();
            Pet.Name = s.PetName; Pet.Xp = s.PetXp;
            foreach (var m in BarX.Modes.Registry.Create()) { m.E = this; All.Add(m); }
            foreach (var m in All) m.Init();
        }

        public void ApplyChromeLayout()
        {
            Bar.HideEscape = S.HideEscape;
            CancelTouches();
            pickerScroll = pickerVel = 0;
        }

        public void CancelTouches()
        {
            if (Midi != null) Midi.Panic();
            if (Dock != null) Dock.Cancel();
            Tr.Clear();
        }

        void LongTouch(Touches.T t)
        {
            if ("esc".Equals(t.Tag) || (S.HideEscape && "mode".Equals(t.Tag)))
            {
                fnSticky = !Fn; Fn = fnSticky;
                if (Fn) PickerOpen = ProfileOpen = false;
                Toast(Fn ? L.T(S.HideEscape ? "F-Tasten (Modus lange drücken = zurück)" : "F-Tasten (esc tippen = zurück)") : L.T("F-Tasten aus"));
                return;
            }
            if (t.Tag == (object)Current) try { Current.Long(t); } catch { }
        }

        public void Start()
        {
            Native.timeBeginPeriod(1);
            ConnectDevices();
            Player.Start();
            Midi.Ensure(Now);
            powerChanged = (sender, args) => Post(CancelTouches);
            Microsoft.Win32.SystemEvents.PowerModeChanged += powerChanged;
            hook = new KeyHook();
            hook.KeyDown += OnKey;
            clip = new ClipWatcher(() => { var e = ClipboardChanged; if (e != null) e(); });
            Mode start = Find(S.LastMode);
            if (start == null || !Visible(start)) start = VisibleModes().FirstOrDefault() ?? All[0];
            SetMode(start, true);
            if (string.IsNullOrEmpty(S.Profile)) ProfileOpen = true;
            timer.Tick += (a, b) => Loop();
            timer.Start();
        }

        void ConnectDevices()
        {
            string st;
            if (Display == null) { var dk = DfrDisplay.TryOpen(S.TouchBarWidth, out st); Display = dk; if (dk == null) { string st2; var wu = WinUsbDisplay.TryOpen(out st2); if (wu != null) { Display = wu; st = st2; Setup.MarkWinUsb(true); } } DisplayStatus = st; if (Display != null) Display.SetBrightness(S.Brightness); if (Display != null) Display.FnChanged += p => inbox.Enqueue(() => { Fn = p; }); }
            if (Touch == null) { Touch = HidTouch.TryOpen(out st); TouchStatus = st; if (Touch != null) { Touch.InvertX = S.InvertTouchX; Touch.TouchPosition += (id, x, y, ph) => inbox.Enqueue(() => OnTouch(id, x, y, ph)); } }
            var e = StatusChanged; if (e != null) e();
        }

        public bool Visible(Mode m)
        {
            var p = CurrentProfile;
            return p == null || p.Id == "alles" || p.Modes.Contains(m.Id);
        }
        public Profile CurrentProfile { get { return Profiles.FirstOrDefault(p => p.Id == S.Profile) ?? Profiles.Last(); } }
        public IEnumerable<Mode> VisibleModes()
        {
            var p = CurrentProfile;
            if (p.Id == "alles") return All;
            return p.Modes.Select(Find).Where(m => m != null);
        }
        public Mode Find(string id) { return All.FirstOrDefault(m => m.Id == id); }

        public void SetProfile(string id)
        {
            S.Profile = id; S.Save(); ProfileOpen = false;
            var first = VisibleModes().FirstOrDefault();
            if (first != null) SetMode(first, true);
            Toast(L.T("Profil: ") + CurrentProfile.Name);
        }

        public void SetMode(Mode m, bool userChoice)
        {
            if (m == null) return;
            if (userChoice) { manual = m; S.LastMode = m.Id; if (autoId != null) autoSuppressed = autoId; }
            if (Current == m) return;
            if (Current != null) try { Current.Leave(); } catch { }
            Midi.Panic(); Dock.Cancel();
            Tr.Clear();
            Current = m;
            try { m.Enter(); } catch { }
        }

        public void RestartCurrent()
        {
            if (Current == null) return;
            Current.Leave(); Midi.Panic(); Tr.Clear(); Dock.Cancel(); Current.Enter();
        }

        public void Toast(string s, double sec = 1.8) { toast = L.T(s); toastUntil = Now + sec; }
        public void Post(Action a) { inbox.Enqueue(a); }

        // ------------------------------------------------------------------ Schleife
        void Loop()
        {
            Action a;
            while (inbox.TryDequeue(out a)) { try { a(); } catch { } }
            double now = Now;
            if (now - lastFrame < 0.030) return;
            float dt = (float)Math.Min(0.1, now - lastFrame);
            lastFrame = now;

            if (now - lastSlow > 1.0) { lastSlow = now; Slow(); }
            if (now - lastSave > 30) { lastSave = now; S.PetXp = Pet.Xp; S.Save(); }
            if ((Display == null || Touch == null) && now - lastDevRetry > 5) { lastDevRetry = now; ConnectDevices(); }

            foreach (var m in All) { try { m.Background(dt); } catch { } }
            try { Current.Tick(dt); } catch { }
            foreach (var t in Tr.LongPresses(now)) LongTouch(t);
            if (PickerOpen && Math.Abs(pickerVel) > 1 && !Tr.All.Any()) { pickerScroll += pickerVel * dt; pickerVel *= (float)Math.Pow(0.02, dt); ClampPicker(); }

            Render();
        }

        void Slow()
        {
            Sys.Update();
            Midi.Ensure(Now);
            // Touch Bar wurde umgestellt (z. B. auf WinUSB) oder Touch ist weg → neu verbinden
            bool reconnect = false;
            var dk = Display as DfrDisplay;
            if (dk != null)
            {
                string status = dk.Status;
                if (DisplayStatus != status) { DisplayStatus = status; var changed = StatusChanged; if (changed != null) changed(); }
                if (!dk.Connected) { try { dk.Dispose(); } catch { } Display = null; reconnect = true; }
            }
            if (Touch != null && Touch.Dead) { CancelTouches(); try { Touch.Dispose(); } catch { } Touch = null; reconnect = true; }
            if (reconnect) ConnectDevices();
            if (S.WordsDate != DateTime.Today.ToString("yyyy-MM-dd")) { S.WordsDate = DateTime.Today.ToString("yyyy-MM-dd"); S.WordsToday = 0; }
            // Automatik: Präsentation / Meeting
            string want = null;
            if (S.AutoPresentation && PP.Active) want = "praesentation";
            else if (S.AutoMeeting && BarX.Modes.Meeting.InCall) want = "meeting";
            else if (!S.AutoDjOff && BarX.Modes.DjKeys.InFront()) want = "dj";
            if (want != autoId)
            {
                autoId = want;
                if (want == null) { autoSuppressed = null; if (manual != null) SetMode(manual, false); }
                else if (autoSuppressed != want) { SetMode(Find(want), false); Toast(Find(want).Name + L.T(" (automatisch)")); }
            }
        }

        public void ShowForPhoto(Mode m) { Current = m; Tr.Clear(); PickerOpen = ProfileOpen = Fn = false; toast = null; }
        public void RenderOnly() { Render(); }

        void Render()
        {
            using (var g = Graphics.FromImage(layer))
            {
                Bar.Setup(g);
                g.Clear(Color.Black);
                if (ProfileOpen) DrawProfiles(g);
                else if (Fn) DrawFn(g);
                else if (PickerOpen) DrawPicker(g);
                else
                {
                    if (!Current.FullBleed) g.SetClip(new Rectangle(Bar.CX - 4, 0, Bar.W - Bar.CX + 4, Bar.H));
                    try { Current.Draw(g); } catch (Exception ex) { g.ResetClip(); Bar.Text(g, L.T("Fehler: ") + ex.Message, Bar.Ui(16), Bar.Red, new RectangleF(Bar.CX, 0, Bar.CW, Bar.H), -1); }
                    g.ResetClip();
                }
                if (toast != null && Now < toastUntil)
                {
                    var f = Bar.Ui(20, FontStyle.Bold);
                    float tw = Bar.Measure(g, toast, f) + 40, x = Bar.CX + (Bar.CW - tw) / 2;
                    Bar.FillRound(g, Color.FromArgb(235, 28, 28, 32), new RectangleF(x, 6, tw, 48), 12);
                    Bar.StrokeRound(g, Bar.Alpha(Bar.Accent, 0.8f), new RectangleF(x, 6, tw, 48), 12, 2);
                    Bar.Text(g, toast, f, Bar.Txt, new RectangleF(x, 6, tw, 48));
                }
            }
            using (var g = Graphics.FromImage(Frame))
            {
                Bar.Setup(g); g.Clear(Color.Black);
                if (Dock.Width == 0) g.DrawImageUnscaled(layer, 0, 0);
                else
                {
                    g.DrawImage(layer, new Rectangle(0, 0, Bar.CX, Bar.H), new Rectangle(0, 0, Bar.CX, Bar.H), GraphicsUnit.Pixel);
                    g.DrawImage(layer, new Rectangle(Bar.CX, 0, Dock.Left - Bar.CX, Bar.H), new Rectangle(Bar.CX, 0, Bar.W - Bar.CX, Bar.H), GraphicsUnit.Pixel);
                }
                DrawChrome(g); Dock.Draw(g);
            }
            var buf = flip ? bufA : bufB; flip = !flip;
            var d = Frame.LockBits(new Rectangle(0, 0, Bar.W, Bar.H), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
            Marshal.Copy(d.Scan0, buf, 0, buf.Length);
            Frame.UnlockBits(d);
            // Unveränderte Bilder nicht erneut über USB schicken (spart Strom), spätestens jede Sekunde aber doch.
            var prev = buf == bufA ? bufB : bufA;
            if (Display != null && (Now - lastSent > 1.0 || !Same(buf, prev))) { Display.Submit(buf); lastSent = Now; }
            var e = FrameReady; if (e != null) e();
        }

        static unsafe bool Same(byte[] a, byte[] b)
        {
            fixed (byte* pa = a) fixed (byte* pb = b)
            {
                long* x = (long*)pa, y = (long*)pb; int n = a.Length / 8;
                for (int i = 0; i < n; i++) if (x[i] != y[i]) return false;
            }
            return true;
        }

        void DrawChrome(Graphics g)
        {
            if (!S.HideEscape)
            {
                var esc = new RectangleF(4, 4, Bar.EscW - 8, Bar.H - 8);
                bool escDown = Tr.All.Any(t => "esc".Equals(t.Tag));
                Bar.FillRound(g, escDown ? Bar.KeyHi : Color.FromArgb(Current != null && Current.FullBleed ? 220 : 255, 44, 44, 46), esc, 8);
                Bar.Text(g, "esc", Bar.Ui(20), Bar.Txt, esc);
            }
            var mb = new RectangleF(Bar.ModeX, 4, Bar.ModeW, Bar.H - 8);
            bool mDown = Tr.All.Any(t => "mode".Equals(t.Tag));
            Bar.FillRound(g, mDown || PickerOpen ? Bar.KeyHi : Color.FromArgb(Current != null && Current.FullBleed ? 220 : 255, 44, 44, 46), mb, 8);
            Bar.Text(g, PickerOpen ? Gl.Cancel : (Current != null ? Current.Glyph : Gl.Grid), Bar.Icon(22), PickerOpen ? Bar.Txt : Bar.Accent, new RectangleF(mb.X, mb.Y - 6, mb.Width, mb.Height));
            Bar.Text(g, L.T("Modus"), Bar.Ui(11), Bar.Dim, new RectangleF(mb.X, mb.Bottom - 18, mb.Width, 16));
            if (autoId != null && Current != null && Current.Id == autoId) Bar.FillRound(g, Bar.Green, new RectangleF(mb.Right - 12, mb.Y + 4, 8, 8), 4);
        }

        // ------------------------------------------------------------------ Overlays
        List<Mode> pickerList = new List<Mode>();
        bool pickerAll;
        const float TileW = 156, TileGap = 8;
        IEnumerable<Mode> PickerModes()
        {
            var visible = VisibleModes();
            if (pickerAll) return visible;
            return (S.FavoriteModes ?? new List<string>()).Select(Find).Where(m => m != null && visible.Contains(m));
        }

        void DrawPicker(Graphics g)
        {
            pickerList = PickerModes().ToList();
            float x = Bar.CX - pickerScroll;
            g.SetClip(new Rectangle(Bar.CX - 4, 0, Bar.W - Bar.CX + 4, Bar.H));
            // Profil-Kachel
            var pr = new RectangleF(x, 4, TileW + 30, Bar.H - 8);
            Bar.FillRound(g, Color.FromArgb(40, 60, 110), pr, 8);
            Bar.Text(g, CurrentProfile.Glyph, Bar.Icon(18), Bar.Txt, new RectangleF(pr.X + 8, pr.Y, 26, pr.Height));
            Bar.Text(g, L.T("Profil"), Bar.Ui(12), Bar.Dim, new RectangleF(pr.X + 38, pr.Y + 4, pr.Width - 40, 20), -1);
            Bar.Text(g, CurrentProfile.Name, Bar.Ui(16, FontStyle.Bold), Bar.Txt, new RectangleF(pr.X + 38, pr.Y + 22, pr.Width - 40, 26), -1);
            x += pr.Width + TileGap;
            var filter = new RectangleF(x, 4, 140, Bar.H - 8);
            Bar.FillRound(g, Bar.Key, filter, 8);
            Bar.Text(g, L.T(pickerAll ? "Favoriten" : "Alle Modi"), Bar.Ui(16), Bar.Accent, filter);
            x += 140 + TileGap;
            foreach (var m in pickerList)
            {
                var r = new RectangleF(x, 4, TileW, Bar.H - 8);
                bool act = m == Current;
                bool pressed = Tr.All.Any(t => "pick".Equals(t.Tag) && !t.Moved && r.Left <= t.X && t.X <= r.Right);
                Bar.FillRound(g, pressed ? Bar.KeyHi : act ? Color.FromArgb(10, 90, 180) : Bar.Key, r, 8);
                Bar.Text(g, m.Glyph, Bar.Icon(20), act ? Color.White : Bar.Accent, new RectangleF(r.X + 6, r.Y, 28, r.Height));
                Bar.Text(g, m.Name, Bar.Ui(15), Bar.Txt, new RectangleF(r.X + 36, r.Y, r.Width - 40, r.Height), -1);
                x += TileW + TileGap;
            }
            g.ResetClip();
            float total = TileW + 30 + TileGap + 140 + TileGap + pickerList.Count * (TileW + TileGap);
            if (total > Bar.CW)
            {
                float vis = Bar.CW / total, pos = pickerScroll / total;
                g.FillRectangle(Bar.B(Color.FromArgb(90, 255, 255, 255)), Bar.CX + pos * Bar.CW, Bar.H - 3, vis * Bar.CW, 2);
            }
        }

        void ClampPicker()
        {
            float total = TileW + 30 + TileGap + 140 + TileGap + PickerModes().Count() * (TileW + TileGap);
            pickerScroll = Math.Max(0, Math.Min(Math.Max(0, total - Bar.CW), pickerScroll));
        }

        void PickerTap(float x)
        {
            float px = x - Bar.CX + pickerScroll;
            if (px < TileW + 30) { PickerOpen = false; ProfileOpen = true; return; }
            px -= TileW + 30 + TileGap;
            if (px < 0) return;
            if (px < 140) { pickerAll = !pickerAll; pickerScroll = pickerVel = 0; return; }
            px -= 140 + TileGap;
            if (px < 0) return;
            int i = (int)(px / (TileW + TileGap));
            var list = PickerModes().ToList();
            if (i >= 0 && i < list.Count) { SetMode(list[i], true); PickerOpen = false; Toast(list[i].Name); }
        }

        void DrawProfiles(Graphics g)
        {
            Bar.Text(g, L.T("Wofür nutzt du\ndie Touch Bar?"), Bar.Ui(14, FontStyle.Bold), Bar.Txt, new RectangleF(Bar.CX, 0, 170, Bar.H), -1);
            float x0 = Bar.CX + 180, w = Bar.W - x0 - 6;
            for (int i = 0; i < Profiles.Length; i++)
            {
                var r = new RectangleF(x0 + i * (w / Profiles.Length), 4, w / Profiles.Length - 8, Bar.H - 8);
                var p = Profiles[i];
                bool act = p.Id == S.Profile;
                bool pressed = Tr.All.Any(t => "profile".Equals(t.Tag) && r.Left <= t.X && t.X <= r.Right);
                Bar.FillRound(g, pressed ? Bar.KeyHi : act ? Color.FromArgb(10, 90, 180) : Bar.Key, r, 8);
                Bar.Text(g, p.Glyph, Bar.Icon(22), act ? Color.White : Bar.Accent, new RectangleF(r.X + 8, r.Y, 30, r.Height));
                Bar.Text(g, p.Name, Bar.Ui(17, FontStyle.Bold), Bar.Txt, new RectangleF(r.X + 44, r.Y + 3, r.Width - 48, 24), -1);
                Bar.Text(g, p.Desc, Bar.Ui(11), Bar.Dim, new RectangleF(r.X + 44, r.Y + 26, r.Width - 48, 20), -1);
            }
        }

        void ProfileTap(float x)
        {
            float x0 = Bar.CX + 180, w = Bar.W - x0 - 6;
            int i = (int)((x - x0) / (w / Profiles.Length));
            if (i >= 0 && i < Profiles.Length) SetProfile(Profiles[i].Id);
        }

        static readonly string[] FnLabels = { "F1", "F2", "F3", "F4", "F5", "F6", "F7", "F8", "F9", "F10", "F11", "F12" };
        void DrawFn(Graphics g)
        {
            int n = 16; float x0 = Bar.CX, w = Bar.CW;
            for (int i = 0; i < n; i++)
            {
                var r = new RectangleF(x0 + i * (w / n), 4, w / n - 6, Bar.H - 8);
                bool pressed = Tr.All.Any(t => "fn".Equals(t.Tag) && r.Left <= t.X && t.X <= r.Right);
                Bar.FillRound(g, pressed ? Bar.KeyHi : Bar.Key, r, 8);
                if (i < 12) Bar.Text(g, FnLabels[i], Bar.Ui(19), Bar.Txt, r);
                else Bar.Text(g, new[] { Gl.VolDown, Gl.Mute, Gl.VolUp, Gl.Play }[i - 12], Bar.Icon(20), Bar.Txt, r);
            }
        }

        void FnTap(float x)
        {
            int n = 16; int i = (int)((x - Bar.CX) / (Bar.CW / (float)n));
            if (i < 0 || i >= n) return;
            if (i < 12) Sim.Tap(0x70 + i);
            else Sim.Tap(new[] { 0xAE, 0xAD, 0xAF, 0xB3 }[i - 12]);
        }

        // ------------------------------------------------------------------ Eingaben
        public void OnTouch(int id, float x, TouchPhase ph)
        { OnTouch(id, x, 30, ph); }

        public void OnTouch(int id, float x, float y, TouchPhase ph)
        {
            double now = Now;
            if (ph == TouchPhase.Down)
            {
                if (Dock.Contains(x)) { var dockTouch = Tr.Down(id, x, y, now); dockTouch.Tag = Dock; Dock.Down(dockTouch); return; }
                x = Dock.ContentX(x);
                var t = Tr.Down(id, x, y, now);
                if (x < Bar.EscW) { t.Tag = "esc"; return; }
                if (x < Bar.CX - 2) { t.Tag = "mode"; return; }
                if (ProfileOpen) { t.Tag = "profile"; return; }
                if (Fn) { t.Tag = "fn"; return; }
                if (PickerOpen) { t.Tag = "pick"; pickerVel = 0; return; }
                t.Tag = Current;
                try { Current.Down(t); } catch { }
            }
            else if (ph == TouchPhase.Move)
            {
                var old = Tr.All.FirstOrDefault(touch => touch.Id == id); if (old == null) return;
                if (old.Tag != Dock) x = Dock.ContentX(x);
                var t = Tr.Move(id, x, y); if (t == null || t.Tag == Dock) return;
                if ("pick".Equals(t.Tag)) { float dx = t.X - t.LastX; pickerScroll -= dx; pickerVel = -dx / 0.03f; ClampPicker(); return; }
                if (t.Tag == (object)Current) try { Current.Move(t); } catch { }
            }
            else
            {
                var old = Tr.All.FirstOrDefault(touch => touch.Id == id); if (old == null) return;
                if (old.Tag != Dock) x = Dock.ContentX(x);
                Tr.Move(id, x, y);
                var t = Tr.Up(id); if (t == null) return;
                if (t.Tag == Dock) { Dock.Up(t); return; }
                if ("esc".Equals(t.Tag)) { if (!t.LongFired) { if (fnSticky) { fnSticky = false; Fn = false; } else Sim.Tap(Sim.VK_ESCAPE); } return; }
                if ("mode".Equals(t.Tag)) { if (!t.LongFired || !S.HideEscape) { if (ProfileOpen) ProfileOpen = false; else PickerOpen = !PickerOpen; } return; }
                if ("profile".Equals(t.Tag)) { if (x >= Bar.CX) ProfileTap(x); return; }
                if ("fn".Equals(t.Tag)) { FnTap(x); if (fnSticky) { fnSticky = false; Fn = false; } return; }
                if ("pick".Equals(t.Tag)) { if (!t.Moved) PickerTap(x); return; }
                if (t.Tag == (object)Current) try { Current.Up(t); } catch { }
            }
        }

        void OnKey(KeyInfo k)
        {
            if (!k.Ctrl && !k.Alt)
            {
                if (k.IsLetter) inWord = true;
                else if (k.IsSeparator && inWord)
                {
                    inWord = false; S.WordsToday++;
                    if (++wordsSinceXp >= 25) { wordsSinceXp = 0; Pet.Xp++; }
                }
            }
            var e = KeyPressed; if (e != null) e(k);
            try { Current.Key(k); } catch { }
        }

        public void Dispose()
        {
            timer.Stop();
            if (powerChanged != null) Microsoft.Win32.SystemEvents.PowerModeChanged -= powerChanged;
            foreach (var m in All) try { m.Leave(); } catch { }
            Midi.Dispose(); Player.Dispose();
            S.PetXp = Pet.Xp; S.Save();
            if (hook != null) hook.Dispose();
            if (clip != null) clip.Dispose();
            if (Touch != null) Touch.Dispose();
            if (Display != null) Display.Dispose();
            Native.timeEndPeriod(1);
            timer.Dispose(); layer.Dispose(); Frame.Dispose();
        }
    }

    /// <summary>Unsichtbares Fenster, das bei jeder Änderung der Zwischenablage Bescheid gibt.</summary>
    sealed class ClipWatcher : NativeWindow, IDisposable
    {
        readonly Action onChange;
        public ClipWatcher(Action a) { onChange = a; CreateHandle(new CreateParams()); Native.AddClipboardFormatListener(Handle); }
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x031D) { try { onChange(); } catch { } }
            base.WndProc(ref m);
        }
        public void Dispose() { Native.RemoveClipboardFormatListener(Handle); DestroyHandle(); }
    }
}
