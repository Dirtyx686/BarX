using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace BarX.Modes
{
    // =====================================================================
    // 1. Präsentations-Cockpit (+ Teleprompter)
    // =====================================================================
    public sealed partial class Presentation : Mode
    {
        public override string Id { get { return "praesentation"; } }
        public override string Name { get { return L.T("Präsentation"); } }
        public override string Glyph { get { return Gl.Slides; } }

        double started = -1, pausedAt = -1; bool wasActive, notes; float stripScroll, notesOff; double lastDrag = -10;
        static readonly int[] Targets = { 5, 10, 15, 20, 30, 45, 60 };

        public override void Background(float dt)
        {
            E.PP.Poll(Now);
            if (E.PP.Active && !wasActive) { started = Now; pausedAt = -1; }
            wasActive = E.PP.Active;
            if (notes && E.Current == this) notesOff += dt * 70;
        }

        double Elapsed { get { return started < 0 ? 0 : (pausedAt >= 0 ? pausedAt : Now) - started; } }

        protected override void Paint(Graphics g)
        {
            var pp = E.PP; bool live = pp.Active;
            Btn(g, R(CX, 80), null, Gl.Prev, () => { if (live) pp.Prev(); else Sim.Tap(0x25); });
            var strip = new RectangleF(CX + 88, 4, 1140, 52);
            Btn(g, R(strip.Right + 8, 80), null, Gl.Next, () => { if (live) pp.Next(); else Sim.Tap(0x27); });
            float x = strip.Right + 96;
            Btn(g, R(x, 92), L.T("Notizen"), null, () => { notes = !notes; notesOff = 0; }, notes ? Color.FromArgb(10, 90, 180) : (Color?)null, null, 15);
            x += 100;

            if (!live && !notes)
            {
                Bar.Text(g, L.T("Starte eine PowerPoint-Bildschirmpräsentation (F5) – Folien, Notizen und Steuerung erscheinen hier. ◀ ▶ funktionieren auch in Browser & PDF."), Bar.Ui(15), Bar.Dim, strip, -1);
            }
            else if (notes)
            {
                string n = live ? pp.Notes : "";
                if (string.IsNullOrEmpty(n)) n = live ? L.T("Keine Sprechernotizen auf dieser Folie.") : L.T("Teleprompter: Sprechernotizen erscheinen hier während der Präsentation.");
                var f = Bar.Ui(26, FontStyle.Bold);
                float tw = Bar.Measure(g, n, f);
                g.SetClip(strip);
                if (tw <= strip.Width) Bar.Text(g, n, f, Bar.Yellow, strip, -1);
                else
                {
                    float loop = tw + 120; float off = notesOff % loop;
                    Bar.Text(g, n, f, Bar.Yellow, new RectangleF(strip.X - off, 0, tw + 20, Bar.H), -1);
                    Bar.Text(g, n, f, Bar.Yellow, new RectangleF(strip.X - off + loop, 0, tw + 20, Bar.H), -1);
                }
                g.SetClip(new Rectangle(Bar.CX - 4, 0, Bar.W - Bar.CX + 4, Bar.H));
            }
            else
            {
                // Folien-Streifen
                float tw = 96;
                if (Now - lastDrag > 3) { float want = (pp.Slide - 1) * tw - strip.Width / 2 + tw / 2; stripScroll += (want - stripScroll) * 0.2f; }
                stripScroll = Math.Max(0, Math.Min(Math.Max(0, pp.Total * tw - strip.Width), stripScroll));
                g.SetClip(strip);
                for (int i = 1; i <= pp.Total; i++)
                {
                    float sx = strip.X + (i - 1) * tw - stripScroll;
                    if (sx + tw < strip.X || sx > strip.Right) continue;
                    var r = new RectangleF(sx + 4, 5, 88, 50);
                    Bitmap b;
                    if (pp.Thumbs.TryGetValue(i, out b)) g.DrawImage(b, r);
                    else { Bar.FillRound(g, Bar.Key, r, 4); Bar.Text(g, i.ToString(), Bar.Ui(16), Bar.Dim, r); }
                    if (i == pp.Slide) Bar.StrokeRound(g, Bar.Yellow, r, 4, 3);
                    else if (i < pp.Slide) g.FillRectangle(Bar.B(Color.FromArgb(110, 0, 0, 0)), r);
                    int n = i; Region(r, () => pp.Go(n));
                }
                g.SetClip(new Rectangle(Bar.CX - 4, 0, Bar.W - Bar.CX + 4, Bar.H));
            }

            // Fortschritt
            var pr = new RectangleF(x, 4, 216, 52);
            Bar.Text(g, live ? string.Format(L.T("Folie {0} / {1}"), pp.Slide, pp.Total) : L.T("Folie – / –"), Bar.Ui(18, FontStyle.Bold), Bar.Txt, new RectangleF(pr.X, 4, pr.Width, 30), -1);
            Bar.Progress(g, new RectangleF(pr.X, 40, pr.Width - 10, 8), live && pp.Total > 0 ? (float)pp.Slide / pp.Total : 0, Bar.Accent);
            x += 224;
            Btn(g, R(x, 64), null, Gl.Eye, () => { if (live) pp.Black(); else Sim.Tap(0xBE); });
            x += 72;

            // Timer
            var tr = new RectangleF(x, 4, Bar.W - 6 - x, 52);
            float target = S.TalkMinutes * 60f, t = (float)Elapsed / target;
            Color c = t < 0.6f ? Bar.Green : t < 0.85f ? Bar.Lerp(Bar.Green, Bar.Yellow, (t - 0.6f) / 0.25f) : t < 1 ? Bar.Lerp(Bar.Yellow, Bar.Red, (t - 0.85f) / 0.15f) : Bar.Red;
            if (t >= 1 && ((int)(Now * 2)) % 2 == 0) c = Color.FromArgb(120, 20, 20);
            Bar.FillRound(g, Color.FromArgb(30, 30, 34), tr, 8);
            Bar.FillRound(g, Bar.Alpha(c, 0.85f), new RectangleF(tr.X, tr.Y, Math.Max(16, tr.Width * Math.Min(1, t)), tr.Height), 8);
            string lbl = started < 0 ? L.T("Timer starten") : Bar.Mmss(Elapsed) + " / " + S.TalkMinutes + ":00";
            Bar.Text(g, lbl, Bar.Ui(20, FontStyle.Bold), Color.White, tr);
            Region(tr, () =>
            {
                if (started < 0) { started = Now; return; }
                int i = Array.IndexOf(Targets, S.TalkMinutes); S.TalkMinutes = Targets[(i + 1) % Targets.Length]; E.Toast(L.T("Redezeit: ") + S.TalkMinutes + L.T(" Min"));
            });
            LongRegion(tr, () => { started = Now; pausedAt = -1; E.Toast(L.T("Timer zurückgesetzt")); });
        }

        public override void Move(Touches.T t)
        {
            if (t.DownX > CX + 88 && t.DownX < CX + 88 + 1140 && t.Moved)
            {
                if (notes) notesOff -= t.X - t.LastX; else stripScroll -= t.X - t.LastX;
                lastDrag = Now;
            }
        }
    }

    // =====================================================================
    // 2. Meeting-Leiste (+ Redeanteil)
    // =====================================================================
    public sealed partial class Meeting : Mode
    {
        public override string Id { get { return "meeting"; } }
        public override string Name { get { return L.T("Meeting"); } }
        public override string Glyph { get { return Gl.Phone; } }

        public static bool InCall;
        static List<string> apps = new List<string>();
        CoreAudio.Mic mic; double nextPoll, nextMic, callStart = -1, lastTalk = -10, streakStart = -1;
        DateTime end; float peak, peakHold; double callSecs, talkSecs; bool warned;
        readonly float[] hist = new float[120]; int hi;

        public override void Background(float dt)
        {
            if (Now > nextPoll) { nextPoll = Now + 2; apps = MicUsage.ActiveApps(); bool was = InCall; InCall = apps.Count > 0; if (InCall && !was) StartCall(); if (!InCall && was) callStart = -1; }
            if (!InCall && E.Current != this) return;
            if (mic == null || Now > nextMic) { nextMic = Now + 10; mic = new CoreAudio.Mic(); }
            float p = mic.Peak;
            peak = Math.Max(p, peak - dt * 1.5f); peakHold = Math.Max(p, peakHold - dt * 0.3f);
            hist[hi] = p; hi = (hi + 1) % hist.Length;
            if (InCall)
            {
                callSecs += dt;
                bool talking = p > 0.08f && !mic.Muted;
                if (talking) { if (streakStart < 0) streakStart = Now; lastTalk = Now; }
                if (Now - lastTalk < 0.5) talkSecs += dt;
                else if (Now - lastTalk > 2.5) { streakStart = -1; warned = false; }
                if (streakStart > 0 && Now - streakStart > 180 && !warned) { warned = true; E.Toast(L.T("Du redest seit 3 Minuten am Stück – Zeit für eine Frage an die Runde?"), 4); }
            }
        }

        void StartCall()
        {
            callStart = Now; callSecs = talkSecs = 0; streakStart = -1;
            var n = DateTime.Now; var e = new DateTime(n.Year, n.Month, n.Day, n.Hour, n.Minute >= 30 ? 30 : 0, 0).AddMinutes(30);
            if ((e - n).TotalMinutes < 10) e = e.AddMinutes(30);
            end = e;
        }

        protected override void Paint(Graphics g)
        {
            bool muted = mic != null && mic.Muted;
            var mr = R(CX, 250);
            Btn(g, mr, muted ? "STUMM" : L.T("Mikro an"), muted ? Gl.MicOff : Gl.Mic, () => { if (mic != null) { mic.Muted = !mic.Muted; E.Toast(mic.Muted ? L.T("Mikrofon stumm") : L.T("Mikrofon an")); } }, muted ? Color.FromArgb(200, 30, 30) : Color.FromArgb(30, 120, 60), Color.White, 22);

            // Pegel (LED-Kette)
            var lr = new RectangleF(CX + 258, 8, 640, 44);
            int n = 40; float sw = lr.Width / n;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n, lvl = (float)Math.Sqrt(peak) * 1.15f;
                Color c = t < 0.6f ? Bar.Green : t < 0.85f ? Bar.Yellow : Bar.Red;
                bool on = t < lvl, hold = Math.Abs(t - (float)Math.Sqrt(peakHold) * 1.15f) < 1f / n;
                g.FillRectangle(Bar.B(on || hold ? (muted ? Color.FromArgb(110, 110, 110) : c) : Color.FromArgb(32, 32, 36)), lr.X + i * sw, lr.Y + 6, sw - 4, lr.Height - 12);
            }
            if (muted && peak > 0.12f && ((int)(Now * 3)) % 2 == 0)
            {
                Bar.FillRound(g, Color.FromArgb(230, 200, 30, 30), lr, 8);
                Bar.Text(g, L.T("Du redest – bist aber stumm!"), Bar.Ui(22, FontStyle.Bold), Color.White, lr);
            }

            // Redeanteil
            var rr = new RectangleF(lr.Right + 10, 4, 290, 52);
            float share = callSecs > 5 ? (float)(talkSecs / callSecs) : 0;
            Bar.Text(g, L.T("Dein Redeanteil"), Bar.Ui(13), Bar.Dim, new RectangleF(rr.X, 4, rr.Width, 20), -1);
            Bar.Progress(g, new RectangleF(rr.X, 30, rr.Width - 80, 12), share, share > 0.6f ? Bar.Orange : Bar.Teal);
            Bar.Text(g, (int)(share * 100) + " %", Bar.Ui(20, FontStyle.Bold), Bar.Txt, new RectangleF(rr.Right - 76, 18, 76, 36), 1);

            // App
            var ar = new RectangleF(rr.Right + 10, 4, 190, 52);
            Bar.FillRound(g, InCall ? Color.FromArgb(28, 50, 34) : Color.FromArgb(32, 32, 36), ar, 8);
            Bar.Text(g, InCall ? "● " + string.Join(", ", apps.Distinct().Take(2)) : L.T("kein Call"), Bar.Ui(17, FontStyle.Bold), InCall ? Bar.Green : Bar.Dim, ar);

            // Countdown
            var cr = new RectangleF(ar.Right + 10, 4, Bar.W - 6 - ar.Right - 10, 52);
            if (callStart < 0)
            {
                Bar.Text(g, L.T("Startet automatisch, sobald Teams, Zoom & Co. dein Mikro nutzen."), Bar.Ui(14), Bar.Dim, cr, -1);
            }
            else
            {
                var left = end - DateTime.Now; float total = (float)(end - DateTime.Now.AddSeconds(-callSecs)).TotalSeconds;
                float t = Bar.Clamp01((float)left.TotalSeconds / Math.Max(1, total));
                Color c = left.TotalMinutes > 5 ? Bar.Accent : left.TotalMinutes > 0 ? Bar.Orange : Bar.Red;
                Bar.FillRound(g, Color.FromArgb(30, 30, 34), cr, 8);
                Bar.FillRound(g, Bar.Alpha(c, 0.7f), new RectangleF(cr.X, cr.Y, Math.Max(16, cr.Width * t), cr.Height), 8);
                string s = left.TotalSeconds >= 0 ? L.T("noch ") + Bar.Mmss(left.TotalSeconds) + L.T("  · bis ") + end.ToString("HH:mm") : L.T("überzogen ") + Bar.Mmss(-left.TotalSeconds);
                Bar.Text(g, s, Bar.Ui(19, FontStyle.Bold), Color.White, cr);
                Region(cr, () => { end = end.AddMinutes(15); E.Toast(L.T("Ende: ") + end.ToString("HH:mm")); });
                LongRegion(cr, () => { StartCall(); E.Toast(L.T("Countdown neu berechnet")); });
            }
        }
    }

    // =====================================================================
    // 3. Clipboard-Leiste
    // =====================================================================
    public sealed partial class ClipboardBar : Mode
    {
        public override string Id { get { return "clipboard"; } }
        public override string Name { get { return L.T("Zwischenablage"); } }
        public override string Glyph { get { return Gl.Paste; } }

        sealed class Clip { public string Text; public Image Img, Thumb; public bool Pinned; public double Flash; }
        readonly List<Clip> clips = new List<Clip>();
        uint ownSeq;

        public override void Init()
        {
            foreach (var p in S.PinnedClips) clips.Add(new Clip { Text = p, Pinned = true });
            E.ClipboardChanged += OnClip;
        }

        void OnClip()
        {
            if (Native.GetClipboardSequenceNumber() == ownSeq) return;
            try
            {
                Clip c = null;
                if (Clipboard.ContainsText())
                {
                    string t = Clipboard.GetText();
                    if (string.IsNullOrWhiteSpace(t) || t.Length > 20000) return;
                    var ex = clips.FirstOrDefault(x => x.Text == t);
                    if (ex != null) { clips.Remove(ex); clips.Insert(ex.Pinned ? 0 : PinnedCount(), ex); return; }
                    c = new Clip { Text = t };
                }
                else if (Clipboard.ContainsImage())
                {
                    var img = Clipboard.GetImage(); if (img == null) return;
                    var th = new Bitmap(88, 48);
                    using (var g = Graphics.FromImage(th))
                    {
                        g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                        float s = Math.Min(88f / img.Width, 48f / img.Height);
                        g.DrawImage(img, (88 - img.Width * s) / 2, (48 - img.Height * s) / 2, img.Width * s, img.Height * s);
                    }
                    c = new Clip { Img = img, Thumb = th };
                }
                if (c == null) return;
                clips.Insert(PinnedCount(), c);
                while (clips.Count > 12) { var last = clips.LastOrDefault(x => !x.Pinned); if (last == null) break; clips.Remove(last); }
            }
            catch { }
        }

        int PinnedCount() { return clips.Count(x => x.Pinned); }

        void PasteClip(Clip c)
        {
            try
            {
                if (c.Text != null) Clipboard.SetText(c.Text); else Clipboard.SetImage(c.Img);
                ownSeq = Native.GetClipboardSequenceNumber();
                c.Flash = Now;
                var t = new Timer { Interval = 60 };
                t.Tick += (a, b) => { t.Stop(); t.Dispose(); Sim.Paste(); };
                t.Start();
            }
            catch { E.Toast(L.T("Zwischenablage gerade belegt")); }
        }

        protected override void Paint(Graphics g)
        {
            if (clips.Count == 0) { Info(g, L.T("Kopiere etwas mit Strg+C – deine letzten Texte, Links und Bilder landen hier. Antippen = einfügen, lange drücken = anheften."), Gl.Paste); return; }
            int n = Math.Min(10, clips.Count);
            for (int i = 0; i < n; i++)
            {
                var c = clips[i]; var r = Cell(i, 10);
                bool flash = Now - c.Flash < 0.4;
                Bar.FillRound(g, flash ? Bar.Accent : Pressed(r) ? Bar.KeyHi : Bar.Key, r, 8);
                if (c.Pinned) Bar.StrokeRound(g, Bar.Yellow, r, 8, 2);
                if (c.Thumb != null) g.DrawImage(c.Thumb, r.X + (r.Width - 88) / 2, r.Y + 2);
                else
                {
                    string t = c.Text.Trim().Replace("\r", " ").Replace("\n", " ");
                    string ic = t.StartsWith("http") || t.StartsWith("www.") ? Gl.Link : t.StartsWith("#") ? Gl.Hash : c.Text.Contains("@") && !c.Text.Contains(" ") ? Gl.People : Gl.Text;
                    Bar.Text(g, ic, Bar.Icon(14), c.Pinned ? Bar.Yellow : Bar.Accent, new RectangleF(r.X + 6, r.Y, 18, r.Height));
                    Bar.TextWrap(g, t, Bar.Ui(13), Bar.Txt, new RectangleF(r.X + 26, r.Y + 2, r.Width - 30, r.Height - 4));
                }
                var cc = c;
                Region(r, () => PasteClip(cc));
                LongRegion(r, () =>
                {
                    if (cc.Text == null) { E.Toast(L.T("Bilder kann man nicht anheften")); return; }
                    cc.Pinned = !cc.Pinned; clips.Remove(cc); clips.Insert(0, cc);
                    S.PinnedClips = clips.Where(x => x.Pinned && x.Text != null).Select(x => x.Text).ToList(); S.Save();
                    E.Toast(cc.Pinned ? L.T("Angeheftet") : L.T("Gelöst"));
                });
            }
        }
    }

    // =====================================================================
    // 4. Fokus-Begleiter
    // =====================================================================
    public sealed partial class Focus : Mode
    {
        public override string Id { get { return "fokus"; } }
        public override string Name { get { return L.T("Fokus"); } }
        public override string Glyph { get { return Gl.Bulb; } }

        public enum P { Idle, Run, Paused, Break }
        public static P State = P.Idle;
        public static bool InBreak { get { return State == P.Break; } }
        double remaining; bool goalCelebrated; int lastWords = -1; double distracted; double nextCheck;
        readonly Particles fx = new Particles();
        static readonly int[] Goals = { 250, 500, 1000, 1500, 2000, 3000, 5000 };

        public override void Init() { remaining = S.PomodoroMinutes * 60; }

        public override void Enter() { E.Pet.MinX = CX + 720; E.Pet.MaxX = CX + 1340; E.Pet.X = Math.Max(E.Pet.MinX, Math.Min(E.Pet.MaxX, E.Pet.X)); }
        public override void Leave() { E.Pet.MinX = Bar.CX + 10; E.Pet.MaxX = Bar.W - 60; }

        public override void Background(float dt)
        {
            var pet = E.Pet;
            // Pomodoro läuft immer weiter, auch in anderen Modi
            if (State == P.Run || State == P.Break)
            {
                remaining -= dt;
                if (remaining <= 0)
                {
                    if (State == P.Run)
                    {
                        State = P.Break; remaining = S.BreakMinutes * 60; S.PomodorosDone++; pet.Xp += 15;
                        Sfx.Play("ding"); E.Toast(L.T("Pomodoro geschafft! ") + S.BreakMinutes + L.T(" Min Pause – Lust auf ein Spiel?"), 4); pet.Celebrate();
                    }
                    else { State = P.Idle; remaining = S.PomodoroMinutes * 60; Sfx.Play("ding"); E.Toast(L.T("Pause vorbei – weiter geht's!"), 3); }
                }
            }
            // Laune
            if (lastWords >= 0 && S.WordsToday > lastWords) { pet.Mood = Math.Min(1, pet.Mood + 0.015f * (S.WordsToday - lastWords)); }
            lastWords = S.WordsToday;
            if (Now > nextCheck)
            {
                nextCheck = Now + 1;
                string title = Sim.ForegroundTitle();
                bool bad = S.DistractionSites.Any(s => title.IndexOf(s, StringComparison.OrdinalIgnoreCase) >= 0) && State != P.Break;
                if (bad) { distracted += 1; if (distracted > 30) pet.Mood = Math.Max(-1, pet.Mood - 0.02f); if (distracted == 90 && E.Current == this) pet.Say(L.T("Zurück an die Arbeit? :("), 4); }
                else { distracted = Math.Max(0, distracted - 2); pet.Mood += (0.2f - pet.Mood) * 0.01f; }
            }
            if (!goalCelebrated && S.WordsToday >= S.WordGoal)
            {
                goalCelebrated = true; Sfx.Play("tada"); E.Toast(L.T("Tagesziel erreicht: ") + S.WordGoal + L.T(" Wörter! 🎉"), 4); pet.Xp += 30; pet.Celebrate();
                for (int i = 0; i < 8; i++) fx.Burst(CX + 200 + i * 220, Bar.H, 30, i * 45, 260, 25, -90, 40, 3.5f, 1.4f);
            }
            if (S.WordsToday < S.WordGoal) goalCelebrated = false;
            if (E.Current == this) pet.Update(dt);
            fx.Update(dt);
        }

        public override void Key(KeyInfo k) { E.Pet.Key(k); }

        protected override void Paint(Graphics g)
        {
            // Zündschnur-Pomodoro
            var fr = new RectangleF(CX, 4, 700, 52);
            float total = (State == P.Break ? S.BreakMinutes : S.PomodoroMinutes) * 60f, t = Bar.Clamp01((float)remaining / total);
            Bar.FillRound(g, Color.FromArgb(26, 26, 30), fr, 8);
            float y = 44, x0 = fr.X + 16, x1 = fr.Right - 16, tip = x0 + (x1 - x0) * t;
            using (var pen = new Pen(Color.FromArgb(70, 60, 50), 4)) g.DrawLine(pen, x0, y, x1, y);
            using (var pen = new Pen(State == P.Break ? Bar.Teal : Color.FromArgb(200, 160, 110), 4)) g.DrawLine(pen, x0, y, tip, y);
            if (State == P.Run)
            {
                for (int i = 0; i < 3; i++) fx.Add(new Particles.P { X = tip, Y = y, Vx = Particles.Rnd(-60, 60), Vy = Particles.Rnd(-120, -20), Life = 0.4f, Max = 0.4f, Size = 2, Hue = Particles.Rnd(20, 50), Sat = 1 });
                g.FillEllipse(Bar.B(Color.FromArgb(255, 220, 120)), tip - 5, y - 5, 10, 10);
            }
            string st = State == P.Idle ? L.T("Fokus starten") : State == P.Paused ? L.T("Pausiert") : State == P.Break ? L.T("Pause") : L.T("Fokus");
            Bar.Text(g, st + "  " + Bar.Mmss(remaining), Bar.Ui(19, FontStyle.Bold), State == P.Break ? Bar.Teal : Bar.Txt, new RectangleF(fr.X + 14, 4, fr.Width - 28, 30), -1);
            Bar.Text(g, S.PomodorosDone + " 🍅", Bar.Ui(15), Bar.Dim, new RectangleF(fr.X + 14, 4, fr.Width - 28, 30), 1);
            Region(fr, () =>
            {
                if (State == P.Idle) { State = P.Run; remaining = S.PomodoroMinutes * 60; E.Pet.Say(L.T("Los geht's!")); }
                else if (State == P.Run) State = P.Paused;
                else if (State == P.Paused) State = P.Run;
                else if (State == P.Break) { State = P.Idle; remaining = S.PomodoroMinutes * 60; }
            });
            LongRegion(fr, () => { State = P.Idle; remaining = S.PomodoroMinutes * 60; E.Toast(L.T("Pomodoro zurückgesetzt")); });

            // Haustier-Bereich
            var pa = new RectangleF(CX + 712, 0, 680, Bar.H);
            if (State == P.Break) Btn(g, new RectangleF(pa.X + 8, 8, 150, 44), L.T("Spielen"), Gl.Game, () => E.SetMode(E.Find("spiele"), true), Color.FromArgb(30, 90, 60), null, 16);
            Bar.Text(g, E.Pet.Name + L.T(" · Lv ") + E.Pet.Level, Bar.Ui(12), Bar.Dim, new RectangleF(pa.Right - 120, 2, 116, 16), 1);
            g.SetClip(pa);
            E.Pet.Draw(g);
            g.SetClip(new Rectangle(Bar.CX - 4, 0, Bar.W - Bar.CX + 4, Bar.H));
            Region(pa, null);

            // Wortziel
            var wr = new RectangleF(pa.Right + 8, 4, Bar.W - 6 - pa.Right - 8, 52);
            float wt = (float)S.WordsToday / S.WordGoal;
            Bar.Text(g, string.Format(L.T("{0:N0} / {1:N0} Wörter heute"), S.WordsToday, S.WordGoal), Bar.Ui(18, FontStyle.Bold), wt >= 1 ? Bar.Green : Bar.Txt, new RectangleF(wr.X, 4, wr.Width, 28), -1);
            Bar.Progress(g, new RectangleF(wr.X, 36, wr.Width - 6, 12), wt, wt >= 1 ? Bar.Green : Bar.Lerp(Bar.Orange, Bar.Green, wt));
            Region(wr, () => { int i = Array.IndexOf(Goals, S.WordGoal); S.WordGoal = Goals[(i + 1) % Goals.Length]; E.Toast(L.T("Tagesziel: ") + S.WordGoal + L.T(" Wörter")); });
            fx.Draw(g);
        }

        public override void Down(Touches.T t) { if (t.X > CX + 712 && t.X < CX + 1392) E.Pet.TouchDown(t.X); }
        public override void Move(Touches.T t) { if (t.DownX > CX + 712 && t.DownX < CX + 1392) E.Pet.TouchMove(t.X, t.X - t.LastX); }
        public override void Up(Touches.T t) { if (t.DownX > CX + 712 && t.DownX < CX + 1392) E.Pet.TouchUp(); base.Up(t); }
    }
}
