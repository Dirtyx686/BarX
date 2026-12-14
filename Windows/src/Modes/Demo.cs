using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;

namespace BarX.Modes
{
    // Beispieldaten für die Vorstellungs-Fotos (Foto-Modus). Nichts davon läuft im normalen Betrieb.
    static class DemoUtil
    {
        public static Bitmap Slide(int i, string title)
        {
            var b = new Bitmap(96, 54);
            using (var g = Graphics.FromImage(b))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                var c = Bar.Hsv(210 + i * 9, 0.55f, 0.55f);
                using (var br = new LinearGradientBrush(new Rectangle(0, 0, 96, 54), Color.White, Color.FromArgb(225, 230, 240), 90f)) g.FillRectangle(br, 0, 0, 96, 54);
                g.FillRectangle(Bar.B(c), 0, 0, 96, 12);
                using (var f = new Font("Segoe UI", 6.5f, FontStyle.Bold)) g.DrawString(L.T(title), f, Brushes.White, 3, 0);
                if (i % 3 == 0) { g.FillPie(Bar.B(c), 58, 18, 30, 30, 0, 250); g.FillPie(Bar.B(Bar.Orange), 58, 18, 30, 30, 250, 110); }
                else if (i % 3 == 1) { for (int k = 0; k < 5; k++) g.FillRectangle(Bar.B(Bar.Lerp(c, Bar.Teal, k / 5f)), 56 + k * 7, 46 - (k + 2) * 4, 5, (k + 2) * 4); }
                else g.FillEllipse(Bar.B(Bar.Alpha(c, 0.5f)), 60, 18, 28, 28);
                for (int k = 0; k < 4; k++) g.FillRectangle(Bar.B(Color.FromArgb(150, 90, 90, 100)), 6, 19 + k * 8, 40 - (k * 7) % 15, 3);
            }
            return b;
        }
    }

    public sealed partial class Presentation
    {
        public override void Demo(int v)
        {
            var titles = new[] { L.T("Willkommen"), L.T("Agenda"), L.T("Problem"), L.T("Markt"), L.T("Zielgruppe"), L.T("Lösung"), L.T("Demo"), L.T("Zahlen"), L.T("Wachstum"), L.T("Roadmap"), L.T("Team"), L.T("Finanzen"), L.T("Wettbewerb"), L.T("Vorteile"), L.T("Kunden"), L.T("Preise"), L.T("Fazit"), L.T("Fragen?") };
            E.PP.Active = true; E.PP.Total = titles.Length; E.PP.Slide = 7;
            for (int i = 0; i < titles.Length; i++) E.PP.Thumbs[i + 1] = DemoUtil.Slide(i, titles[i]);
            E.PP.Notes = L.T("Live-Demo zeigen: Touch Bar antippen → Folie springt.  Danach Zahlen: +38 % Nutzer in Q3 – kurz Pause machen, Frage ans Publikum stellen.  Überleitung zu Folie 8.");
            started = Now - 512; S.TalkMinutes = 15; lastDrag = -10; stripScroll = 6 * 96 - 1140 / 2 + 48;
            notes = v == 1; notesOff = 0;
        }
    }

    public sealed partial class Meeting
    {
        public override void Demo(int v)
        {
            apps = new List<string> { L.T("Teams") }; InCall = true; callStart = Now - 1100; callSecs = 1100; talkSecs = 380;
            peak = 0.42f; peakHold = 0.62f; end = DateTime.Now.AddMinutes(11).AddSeconds(32);
        }
    }

    public sealed partial class ClipboardBar
    {
        public override void Demo(int v)
        {
            clips.Clear();
            var img = new Bitmap(88, 48);
            using (var g = Graphics.FromImage(img)) using (var br = new LinearGradientBrush(new Rectangle(0, 0, 88, 48), Bar.Purple, Bar.Orange, 30f)) { g.FillRectangle(br, 0, 0, 88, 48); g.FillEllipse(Brushes.White, 30, 10, 26, 26); }
            clips.Add(new Clip { Text = L.T("Mit freundlichen Grüßen\nAnna Schmidt"), Pinned = true });
            clips.Add(new Clip { Text = "https://www.firma.de/kampagne-herbst" });
            clips.Add(new Clip { Text = "#marketing #startup #growth #socialmedia" });
            clips.Add(new Clip { Img = img, Thumb = img });
            clips.Add(new Clip { Text = "anna.schmidt@firma.de" });
            clips.Add(new Clip { Text = L.T("Vielen Dank für das tolle Gespräch heute – ich schicke Ihnen das Angebot bis Freitag.") });
            clips.Add(new Clip { Text = L.T("Q3-Umsatz: 128.400 € (+12 %)") });
            clips.Add(new Clip { Text = L.T("Meeting-Link: teams.microsoft.com/l/meetup-join/…") });
            clips[5].Flash = Now - 0.1;
        }
    }

    public sealed partial class Focus
    {
        public override void Demo(int v)
        {
            State = P.Run; remaining = 14 * 60 + 20; S.WordsToday = 640; S.WordGoal = 1000; S.PomodorosDone = 3;
            Enter(); var p = E.Pet; p.Mood = 0.85f; p.X = CX + 980; p.Xp = 120; p.Say(L.T("Weiter so!"), 99); p.FaceLeft = false;
            for (int i = 0; i < 12; i++) fx.Add(new Particles.P { X = CX + 16 + 668 * (float)remaining / (S.PomodoroMinutes * 60f), Y = 44, Vx = Particles.Rnd(-60, 60), Vy = Particles.Rnd(-120, -20), Life = 0.3f, Max = 0.4f, Size = 2, Hue = Particles.Rnd(20, 50), Sat = 1 });
            fx.Update(0.08f);
        }
    }

    public sealed partial class Fireworks
    {
        public override void Demo(int v)
        {
            float[] xs = { 260, 420, 560, 700, 820, 980, 1100, 1240, 1380, 1500, 1620, 1760, 1900, 2050, 1180, 640 };
            foreach (var x in xs) { Key(new KeyInfo { X = x, IsLetter = true, Vk = 0x41 }); Tick(0.03f); }
            Key(new KeyInfo { X = 1100, IsSpace = true, Vk = 0x20 });
            rockets.Add(new[] { 760f, (float)Bar.H, -230f, 300f });
            for (int i = 0; i < 10; i++) Tick(0.033f);
            Key(new KeyInfo { X = 1450, IsLetter = true, Vk = 0x42 }); Tick(0.05f);
        }
    }

    public sealed partial class PetMode
    {
        public override void Demo(int v)
        {
            Enter(); var p = E.Pet; p.Xp = 260; p.Mood = 0.9f; p.X = 1150; p.FaceLeft = true;
            p.AddCrumb(1500); p.AddCrumb(1720);
            p.TouchDown(p.X + 20); p.Say(L.T("Hihi ♥"), 99);
            for (int i = 0; i < 12; i++) p.Fx.Update(0.05f);
        }
    }

    public sealed partial class Synth
    {
        public override void Demo(int v)
        {
            foreach (var x in new[] { Kx0 + Kw * 0.18f, Kx0 + Kw * 0.43f, Kx0 + Kw * 0.61f }) { var t = E.Tr.Down(E.Tr.All.Count() + 1, x, Now); t.Tag = this; }
            for (int i = 0; i < scope.Length; i++) scope[i] = (float)(Math.Sin(i * 0.11) * 0.45 + Math.Sin(i * 0.27) * 0.25 + Math.Sin(i * 0.034) * 0.2);
            sp = 0; wave = 1;
        }
    }

    public sealed partial class Ambilight
    {
        public override void Demo(int v)
        {
            Color[] stops = { Color.FromArgb(40, 20, 120), Color.FromArgb(200, 40, 160), Color.FromArgb(255, 120, 40), Color.FromArgb(255, 200, 60), Color.FromArgb(40, 180, 200), Color.FromArgb(20, 60, 140) };
            for (int i = 0; i < N; i++)
            {
                float t = (float)i / (N - 1) * (stops.Length - 1); int k = Math.Min(stops.Length - 2, (int)t);
                var c = Bar.Lerp(stops[k], stops[k + 1], t - k);
                col[i * 3] = c.R; col[i * 3 + 1] = c.G; col[i * 3 + 2] = c.B;
            }
        }
    }

    public sealed partial class Visualizer
    {
        public override void Demo(int v)
        {
            var r = new Random(4);
            for (int b = 0; b < Bands; b++)
            {
                float t = (float)b / Bands;
                bands[b] = Bar.Clamp01((float)(0.85 - t * 0.55 + Math.Sin(b * 0.45) * 0.12 + r.NextDouble() * 0.15));
                peaks[b] = Math.Min(1, bands[b] + 0.08f);
            }
            title = L.T("Neon Drift — Extended Mix"); beat = 0.35f;
        }
    }

    public sealed partial class Weather
    {
        public override void Demo(int v)
        {
            temp = 11; wind = 18; code = 61; day = true; place = "Berlin"; status = "";
            hourly = new float[] { 11, 11, 10, 10, 9, 8, 8, 7, 7, 6, 6, 6 };
            hourCode = new[] { 61, 61, 63, 61, 3, 3, 2, 2, 1, 0, 0, 0 };
            next = double.MaxValue;
            for (int i = 0; i < 40; i++) Tick(0.033f);
        }
    }

    public sealed partial class Games
    {
        public override void Demo(int v)
        {
            game = 2; dead = false; score = 27; best = 41; speed = 380; py = -26; pv = 0;
            obstacles.Clear(); obstacles.AddRange(new[] { 640f, 1180f, 1690f, 2080f });
        }
    }

    public sealed partial class Soundboard { public override void Demo(int v) { hit[0] = Now; } }

    public sealed partial class SystemMon
    {
        public override void Demo(int v)
        {
            for (int i = 0; i < cpuHist.Length; i++) cpuHist[i] = Bar.Clamp01((float)(0.3 + Math.Sin(i * 0.15) * 0.15 + Math.Sin(i * 0.53) * 0.08));
            ch = 0; cpuS = 0.37f; ramS = 0.58f; next = double.MaxValue;
        }
    }

    public sealed partial class Scroller { public override void Demo(int v) { phase = 13; } }

    public sealed partial class DayTimeline
    {
        public override void Demo(int v)
        {
            var n = DateTime.Now; Func<double, string> t = h => n.AddHours(h).ToString("HH:mm");
            S.DayEvents = new List<DayEvent> {
                new DayEvent { Title = L.T("Vorlesung BWL"), Start = t(-4), End = t(-2.5) },
                new DayEvent { Title = L.T("Mittag"), Start = t(-2), End = t(-1.3) },
                new DayEvent { Title = L.T("Team-Call"), Start = t(-0.4), End = t(0.35) },
                new DayEvent { Title = L.T("Kunde Müller"), Start = t(1), End = t(1.75) },
                new DayEvent { Title = L.T("Sport"), Start = t(2.5), End = t(3.5) } };
            outlook = new List<Ev>(); nextOl = double.MaxValue;
        }
    }

    public sealed partial class NotifyTicker
    {
        public override void Demo(int v)
        {
            lock (E.Notif.Items) E.Notif.Items.Clear();
            E.Notif.Demo(L.T("Outlook"), L.T("Outlook · Neue Mail von Prof. Weber: Rückmeldung zur Hausarbeit"));
            E.Notif.Demo(L.T("Teams"), L.T("Teams · Jonas: Kannst du die Folien bis 15 Uhr schicken?"));
            E.Notif.Demo(L.T("Kalender"), L.T("Kalender · Kunde Müller in 15 Minuten"));
            E.Notif.Demo(L.T("WhatsApp"), L.T("WhatsApp (Handy) · Lisa: Bist du heute Abend dabei? Pizza um 8!"));
            sel = 0; off = 0; known = 4;
        }
    }

    public sealed partial class LectureMarker { public override void Demo(int v) { start = Now - 2534; count = 7; flashI = 2; flashT = Now; } }

    public sealed partial class Flashcards
    {
        public override void Demo(int v)
        {
            cards = new List<string[]> { new[] { L.T("Opportunitätskosten"), L.T("Entgangener Nutzen der nächstbesten Alternative") } };
            idx = 0; shown = v == 1; right = 12; wrong = 3; slide = 0; loaded = DateTime.MaxValue;
        }
    }

    public sealed partial class Deadlines
    {
        public override void Demo(int v)
        {
            var n = DateTime.Now; Func<double, string> d = h => n.AddHours(h).ToString("yyyy-MM-dd HH:mm");
            S.Deadlines = new List<Deadline> {
                new Deadline { Name = L.T("Hausarbeit Marketing"), Due = d(29.5) },
                new Deadline { Name = L.T("Klausur Statistik"), Due = d(24 * 6 + 3) },
                new Deadline { Name = L.T("Referat Präsentation"), Due = d(24 * 13) },
                new Deadline { Name = L.T("Bachelorarbeit"), Due = d(24 * 61) } };
        }
    }

    public sealed partial class SnippetBar { public override void Demo(int v) { flashI = 1; flashT = Now; } }

    public sealed partial class CharCounter
    {
        public override void Demo(int v)
        {
            liveMode = false;
            text = L.T("Wir sind live! Nach 8 Monaten Entwicklung startet heute unsere neue App – gebaut für Teams, die schneller arbeiten wollen. Danke an alle, die uns unterstützt haben! Jetzt testen, Link in den Kommentaren. #startup #launch #productivity");
        }
    }

    public sealed partial class ColorPicker
    {
        public override void Demo(int v)
        {
            cur = Color.FromArgb(255, 94, 58);
            saved.Clear(); saved.AddRange(new[] { Color.FromArgb(255, 94, 58), Color.FromArgb(20, 33, 61), Color.FromArgb(252, 163, 17), Color.FromArgb(229, 229, 229), Color.FromArgb(46, 196, 182), Color.FromArgb(124, 77, 255) });
            next = double.MaxValue;
        }
    }

    public sealed partial class TimeTracker
    {
        public override void Demo(int v)
        {
            Running = L.T("Kunde A"); S.TrackedDate = DateTime.Today.ToString("yyyy-MM-dd");
            S.TrackedSeconds = new Dictionary<string, double> { { L.T("Kunde A"), 2 * 3600 + 14 * 60 + 33 }, { L.T("Kunde B"), 58 * 60 + 12 }, { L.T("Intern"), 41 * 60 }, { L.T("Weiterbildung"), 25 * 60 } };
        }
    }

    public sealed partial class Ticker
    {
        public override void Demo(int v)
        {
            quotes = new List<Q> {
                new Q { Sym = "DAX", Price = 19284.51, Change = 0.84, Cur = L.T("Pkt.") }, new Q { Sym = "BITCOIN", Price = 61240.00, Change = 2.31, Cur = "€" },
                new Q { Sym = "ETHEREUM", Price = 2412.80, Change = -1.12, Cur = "€" }, new Q { Sym = "AAPL", Price = 228.43, Change = 0.47, Cur = "$" },
                new Q { Sym = "NVDA", Price = 141.06, Change = 3.08, Cur = "$" }, new Q { Sym = "SAP.DE", Price = 221.35, Change = -0.36, Cur = "€" } };
            off = 0; next = double.MaxValue; paused = true;
        }
    }

    public sealed partial class Poll { public override void Demo(int v) { votes = new[] { 14, 6, 3 }; } }
    public sealed partial class Ampel { public override void Demo(int v) { state = 2; } }
    public sealed partial class AiBar { public override void Demo(int v) { if (v == 1) { busy = L.T("Freundlicher"); busySince = Now - 2; } else busy = null; if (v == 2) { result = L.T("Hallo Herr Weber, vielen Dank für Ihre schnelle Rückmeldung – ich freue mich sehr auf unser Gespräch am Donnerstag!"); resultAction = L.T("Freundlicher"); demoSameWindow = true; } } }
}
