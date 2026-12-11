using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

namespace BarX.Modes
{
    static class Ui
    {
        /// <summary>Kopiert die aktuelle Markierung (Strg+C) und liefert danach den Text (auf dem UI-Thread).</summary>
        public static void CopySelection(Action<string> done)
        {
            string before = null; try { if (Clipboard.ContainsText()) before = Clipboard.GetText(); } catch { }
            try { Clipboard.Clear(); } catch { }
            Sim.Copy();
            var t = new System.Windows.Forms.Timer { Interval = 180 };
            t.Tick += (a, b) =>
            {
                t.Stop(); t.Dispose();
                string s = null; try { if (Clipboard.ContainsText()) s = Clipboard.GetText(); } catch { }
                if (string.IsNullOrEmpty(s) && before != null) try { Clipboard.SetText(before); } catch { }
                done(s);
            };
            t.Start();
        }

        public static void Later(int ms, Action a) { var t = new System.Windows.Forms.Timer { Interval = ms }; t.Tick += (x, y) => { t.Stop(); t.Dispose(); a(); }; t.Start(); }
        public static void Open(string path) { try { Process.Start(new ProcessStartInfo(path) { UseShellExecute = true }); } catch { } }
    }

    // =====================================================================
    // Zeichen-Leiste (Sonderzeichen & Emojis)
    // =====================================================================
    public sealed partial class Symbols : Mode
    {
        public override string Id { get { return "zeichen"; } }
        public override string Name { get { return L.T("Zeichen & Emojis"); } }
        public override string Glyph { get { return Gl.Emoji; } }
        int page; double flashT; int flashI = -1;
        protected override void Paint(Graphics g)
        {
            var list = S.Symbols; int per = 30, pages = (list.Count + per - 1) / per; page = Math.Min(page, Math.Max(0, pages - 1));
            int n = Math.Min(per, list.Count - page * per);
            float x0 = CX, w = CW - (pages > 1 ? 60 : 0);
            for (int i = 0; i < n; i++)
            {
                int idx = page * per + i; string s = list[idx];
                var r = Cell(i, per, x0, w, 5);
                bool fl = flashI == idx && Now - flashT < 0.25;
                Bar.FillRound(g, fl ? Bar.Accent : Pressed(r) ? Bar.KeyHi : Bar.Key, r, 8);
                Bar.Text(g, s, Bar.Emoji(char.IsSurrogate(s, 0) || s.Length > 1 ? 24 : 26), Bar.Txt, r);
                Region(r, () => { Sim.Type(s); flashI = idx; flashT = Now; });
            }
            if (pages > 1) Btn(g, R(Bar.W - 60, 54), (page + 1) + "/" + pages, null, () => page = (page + 1) % pages, null, null, 15);
        }
    }

    // =====================================================================
    // System-Lauflicht
    // =====================================================================
    public sealed partial class SystemMon : Mode
    {
        public override string Id { get { return "system"; } }
        public override string Name { get { return L.T("System"); } }
        public override string Glyph { get { return Gl.Cpu; } }
        readonly float[] cpuHist = new float[160]; int ch; double next; float cpuS, ramS;

        public override void Tick(float dt)
        {
            if (Now > next) { next = Now + 0.5; E.Sys.Update(); cpuHist[ch] = E.Sys.Cpu; ch = (ch + 1) % cpuHist.Length; }
            cpuS += (E.Sys.Cpu - cpuS) * Math.Min(1, dt * 6); ramS += (E.Sys.Ram - ramS) * Math.Min(1, dt * 6);
        }

        void Led(Graphics g, RectangleF r, string label, float v, string val)
        {
            Bar.Text(g, label, Bar.Ui(13), Bar.Dim, new RectangleF(r.X, 2, 80, 20), -1);
            Bar.Text(g, val, Bar.Ui(18, FontStyle.Bold), Bar.Txt, new RectangleF(r.Right - 110, 0, 110, 26), 1);
            int n = 30; float sw = r.Width / n;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n; bool on = t < v;
                var c = Bar.Hsv(130 - t * 130, 0.85f, on ? 1 : 0.18f);
                if (on && Math.Abs(t - v) < 1.5f / n) c = Bar.Hsv(130 - t * 130, 0.4f, 1);
                g.FillRectangle(Bar.B(c), r.X + i * sw, 30, sw - 3, 22);
            }
        }

        protected override void Paint(Graphics g)
        {
            Led(g, new RectangleF(CX + 4, 0, 440, Bar.H), "CPU", cpuS, (int)(cpuS * 100) + " %");
            // Verlauf
            var hr = new RectangleF(CX + 456, 6, 300, 48);
            Bar.FillRound(g, Color.FromArgb(24, 24, 28), hr, 6);
            var pts = new PointF[cpuHist.Length];
            for (int i = 0; i < pts.Length; i++) pts[i] = new PointF(hr.X + i * hr.Width / (pts.Length - 1), hr.Bottom - 2 - cpuHist[(ch + i) % cpuHist.Length] * (hr.Height - 4));
            using (var pen = new Pen(Bar.Teal, 1.6f)) g.DrawLines(pen, pts);
            Led(g, new RectangleF(CX + 770, 0, 440, Bar.H), "RAM", ramS, (int)(ramS * 100) + " %");
            var ps = SystemInformation.PowerStatus;
            float bat = ps.BatteryLifePercent > 1 ? 1 : ps.BatteryLifePercent;
            bool charging = ps.PowerLineStatus == PowerLineStatus.Online;
            var br = new RectangleF(CX + 1226, 10, 200, 40);
            Bar.StrokeRound(g, Bar.Txt, br, 6, 2);
            g.FillRectangle(Bar.B(Bar.Txt), br.Right + 2, br.Y + 12, 5, 16);
            Bar.FillRound(g, bat < 0.2f ? Bar.Red : charging ? Bar.Green : Bar.Lerp(Bar.Orange, Bar.Green, bat), new RectangleF(br.X + 4, br.Y + 4, (br.Width - 8) * bat, br.Height - 8), 4);
            Bar.Text(g, (charging ? "⚡ " : "") + (int)(bat * 100) + " %", Bar.Ui(18, FontStyle.Bold), Color.White, br);
            var now = DateTime.Now;
            Bar.Text(g, now.ToString("HH:mm:ss"), Bar.Ui(30, FontStyle.Bold), Bar.Txt, new RectangleF(CX + 1450, 0, 280, Bar.H));
            Bar.Text(g, now.ToString("ddd, d. MMM"), Bar.Ui(17), Bar.Dim, new RectangleF(CX + 1720, 0, Bar.W - CX - 1726, Bar.H), -1);
        }
    }

    // =====================================================================
    // Scroll-Leiste
    // =====================================================================
    public sealed partial class Scroller : Mode
    {
        public override string Id { get { return "scroll"; } }
        public override string Name { get { return L.T("Scrollen"); } }
        public override string Glyph { get { return Gl.Scroll; } }
        float acc, vel, phase; bool horiz;
        float Sx0 { get { return CX + 340; } }

        public override void Tick(float dt)
        {
            if (!E.Tr.All.Any(t => t.Tag == (object)this && t.DownX >= Sx0) && Math.Abs(vel) > 5)
            { Push(vel * dt); vel *= (float)Math.Pow(0.03, dt); }
        }

        void Push(float px)
        {
            phase += px; acc += px * 4;
            while (Math.Abs(acc) >= 30) { int d = Math.Sign(acc) * 30; Sim.Wheel(horiz ? d : -d, horiz); acc -= d; }
        }

        protected override void Paint(Graphics g)
        {
            Btn(g, R(CX, 80), null, Gl.Up, () => Sim.Combo(Sim.VK_CONTROL, 0x24));
            Btn(g, R(CX + 86, 80), null, Gl.Down, () => Sim.Combo(Sim.VK_CONTROL, 0x23));
            Btn(g, R(CX + 172, 76), L.T("Bild"), null, () => Sim.Tap(0x22), null, null, 15);
            Btn(g, R(CX + 254, 80), horiz ? "↔" : "↕", null, () => horiz = !horiz, null, null, 22);
            var r = new RectangleF(Sx0, 4, Bar.W - 6 - Sx0, 52);
            Bar.FillRound(g, Color.FromArgb(26, 26, 30), r, 10);
            g.SetClip(r);
            for (float x = r.X - 40 + (phase % 40 + 40) % 40; x < r.Right; x += 40)
            {
                float d = Math.Abs(x - (r.X + r.Width / 2)) / (r.Width / 2);
                g.FillRectangle(Bar.B(Color.FromArgb((int)(140 * (1 - d * 0.8f)), 200, 200, 210)), x, 12, 3, 36);
            }
            g.SetClip(new Rectangle(Bar.CX - 4, 0, Bar.W - Bar.CX + 4, Bar.H));
            Bar.Text(g, L.T("← wischen zum Scrollen →"), Bar.Ui(13), Bar.Dim, new RectangleF(r.X, r.Bottom - 18, r.Width, 16));
        }

        public override void Down(Touches.T t) { if (t.X >= Sx0) vel = 0; }
        public override void Move(Touches.T t) { if (t.DownX < Sx0) return; float dx = t.X - t.LastX; Push(-dx); vel = -dx / 0.03f; }
    }

    // =====================================================================
    // Tages-Zeitstrahl
    // =====================================================================
    public sealed partial class DayTimeline : Mode
    {
        public override string Id { get { return "zeitstrahl"; } }
        public override string Name { get { return L.T("Tag"); } }
        public override string Glyph { get { return Gl.Calendar; } }
        sealed class Ev { public string Title; public DateTime A, B; public bool Outlook; }
        List<Ev> outlook = new List<Ev>(); double nextOl; readonly StaWorker w = new StaWorker(L.T("Outlook"));

        public override void Background(float dt) { if (E.Current == this && Now > nextOl) { nextOl = Now + 300; w.Post(ReadOutlook); } }

        void ReadOutlook()
        {
            dynamic app = null, ns = null, f = null, items = null, res = null;
            try
            {
                app = Com.Active("Outlook.Application"); if (app == null) return;
                ns = app.GetNamespace("MAPI"); f = ns.GetDefaultFolder(9); items = f.Items;
                items.IncludeRecurrences = true; items.Sort("[Start]");
                var d = DateTime.Today;
                res = items.Restrict("[Start] < '" + d.AddDays(1).ToString("g") + "' AND [End] > '" + d.ToString("g") + "'");
                var l = new List<Ev>();
                foreach (dynamic it in res) { try { l.Add(new Ev { Title = (string)it.Subject, A = (DateTime)it.Start, B = (DateTime)it.End, Outlook = true }); } catch { } if (l.Count > 30) break; }
                outlook = l;
            }
            catch { }
            finally { Com.Release(res); Com.Release(items); Com.Release(f); Com.Release(ns); Com.Release(app); }
        }

        List<Ev> Events()
        {
            var l = new List<Ev>(outlook);
            foreach (var e in S.DayEvents)
            {
                DateTime a, b;
                if (DateTime.TryParse(DateTime.Today.ToString("yyyy-MM-dd") + " " + e.Start, out a) && DateTime.TryParse(DateTime.Today.ToString("yyyy-MM-dd") + " " + e.End, out b))
                    l.Add(new Ev { Title = e.Title, A = a, B = b });
            }
            return l.OrderBy(e => e.A).ToList();
        }

        protected override void Paint(Graphics g)
        {
            var ev = Events(); var now = DateTime.Now;
            int h0 = 7, h1 = 21;
            foreach (var e in ev) { h0 = Math.Min(h0, e.A.Hour); h1 = Math.Max(h1, e.B.Hour + 1); }
            var info = new RectangleF(CX, 4, 300, 52);
            var nextEv = ev.FirstOrDefault(e => e.A > now); var cur = ev.FirstOrDefault(e => e.A <= now && e.B > now);
            Bar.FillRound(g, Color.FromArgb(28, 28, 32), info, 8);
            if (cur != null) { Bar.Text(g, L.T("Jetzt: ") + cur.Title, Bar.Ui(15, FontStyle.Bold), Bar.Green, new RectangleF(info.X + 10, 4, 280, 24), -1); Bar.Text(g, L.T("noch ") + Bar.Mmss((cur.B - now).TotalSeconds), Bar.Ui(14), Bar.Dim, new RectangleF(info.X + 10, 28, 280, 24), -1); }
            else if (nextEv != null) { Bar.Text(g, L.T("Als Nächstes: ") + nextEv.Title, Bar.Ui(15, FontStyle.Bold), Bar.Txt, new RectangleF(info.X + 10, 4, 280, 24), -1); Bar.Text(g, "in " + Bar.Mmss((nextEv.A - now).TotalSeconds) + " · " + nextEv.A.ToString("HH:mm"), Bar.Ui(14), Bar.Dim, new RectangleF(info.X + 10, 28, 280, 24), -1); }
            else Bar.Text(g, L.T("Keine weiteren Termine heute 🎉"), Bar.Ui(15), Bar.Dim, new RectangleF(info.X + 10, 4, 280, 48), -1);

            var tl = new RectangleF(CX + 310, 4, Bar.W - 6 - CX - 310, 52);
            Func<DateTime, float> X = d => tl.X + (float)((d - DateTime.Today.AddHours(h0)).TotalHours / (h1 - h0)) * tl.Width;
            for (int h = h0; h <= h1; h++)
            {
                float x = X(DateTime.Today.AddHours(h));
                g.FillRectangle(Bar.B(Color.FromArgb(50, 255, 255, 255)), x, 40, 1, 16);
                if (h < h1) Bar.Text(g, h.ToString(), Bar.Ui(11), Bar.Dim, new RectangleF(x + 2, 42, 30, 14), -1);
            }
            int k = 0;
            foreach (var e in ev)
            {
                float a = Math.Max(tl.X, X(e.A)), b = Math.Min(tl.Right, X(e.B)); if (b <= a) continue;
                var r = new RectangleF(a, 6, Math.Max(6, b - a - 2), 32);
                bool past = e.B < now;
                var c = Bar.Hsv(200 + k++ * 47, 0.55f, past ? 0.35f : 0.8f);
                Bar.FillRound(g, c, r, 6);
                Bar.Text(g, e.Title, Bar.Ui(13, FontStyle.Bold), Color.White, new RectangleF(r.X + 4, r.Y, r.Width - 8, r.Height), -1);
                var ee = e; Region(r, () => E.Toast(ee.Title + "  " + ee.A.ToString("HH:mm") + "–" + ee.B.ToString("HH:mm")));
            }
            float nx = X(now);
            if (nx >= tl.X && nx <= tl.Right) { g.FillRectangle(Bar.B(Bar.Red), nx - 1, 2, 3, 56); g.FillEllipse(Bar.B(Bar.Red), nx - 5, 0, 10, 10); }
        }

        public override void Up(Touches.T t)
        {
            base.Up(t);
            if (!t.Moved && t.X < CX + 300) { Ui.Open(Settings.FilePath); E.Toast(L.T("Termine unter \"DayEvents\" eintragen (Outlook wird automatisch gelesen)"), 3.5); }
        }
    }

    // =====================================================================
    // Benachrichtigungs-Ticker (+ Handy über Smartphone-Link)
    // =====================================================================
    public sealed partial class NotifyTicker : Mode
    {
        public override string Id { get { return "benachrichtigungen"; } }
        public override string Name { get { return L.T("Benachrichtigungen"); } }
        public override string Glyph { get { return Gl.Bell; } }
        int known; float off; int sel;

        public override void Background(float dt)
        {
            if (!E.Visible(this)) return;
            E.Notif.Poll(Now);
            int n; lock (E.Notif.Items) n = E.Notif.Items.Count;
            if (n > known && known >= 0 && E.Current != this)
            {
                string t; lock (E.Notif.Items) t = E.Notif.Items[0].Text;
                E.Toast("🔔 " + (t.Length > 80 ? t.Substring(0, 80) + "…" : t), 4);
            }
            known = n; off += dt * 90;
        }

        protected override void Paint(Graphics g)
        {
            List<Notifications.Item> items; lock (E.Notif.Items) items = E.Notif.Items.ToList();
            if (items.Count == 0)
            {
                Info(g, L.T("Neue Windows-Benachrichtigungen laufen hier durch – auch WhatsApp & Co. vom Handy, wenn \"Smartphone-Link\" verbunden ist.") + (E.Notif.Error != "" ? "  (" + E.Notif.Error + ")" : ""), Gl.Bell);
                Btn(g, R(Bar.W - 120, 114), "Test", null, () => E.Notif.Demo("BarX", L.T("So sieht eine Benachrichtigung auf der Touch Bar aus 👋")), null, null, 15);
                return;
            }
            sel = Math.Min(sel, items.Count - 1);
            var it = items[sel];
            var mr = new RectangleF(CX, 4, 1240, 52);
            Bar.FillRound(g, Color.FromArgb(28, 34, 48), mr, 8);
            Bar.Text(g, it.Time.ToString("HH:mm"), Bar.Ui(14), Bar.Dim, new RectangleF(mr.X + 8, 4, 50, 52), -1);
            var tr = new RectangleF(mr.X + 60, 4, mr.Width - 68, 52);
            var f = Bar.Ui(21, FontStyle.Bold); float tw = Bar.Measure(g, it.Text, f);
            g.SetClip(tr);
            if (tw < tr.Width) Bar.Text(g, it.Text, f, Bar.Txt, tr, -1);
            else { float loop = tw + 100, o = off % loop; Bar.Text(g, it.Text, f, Bar.Txt, new RectangleF(tr.X - o, 4, tw + 10, 52), -1); Bar.Text(g, it.Text, f, Bar.Txt, new RectangleF(tr.X - o + loop, 4, tw + 10, 52), -1); }
            g.SetClip(new Rectangle(Bar.CX - 4, 0, Bar.W - Bar.CX + 4, Bar.H));
            float x = mr.Right + 8;
            for (int i = 0; i < items.Count && x < Bar.W - 150; i++)
            {
                if (i == sel) continue;
                var r = R(x, 140); int k = i;
                Bar.FillRound(g, Pressed(r) ? Bar.KeyHi : Bar.Key, r, 8);
                Bar.TextWrap(g, items[i].Text, Bar.Ui(12), Bar.Txt, new RectangleF(r.X + 6, r.Y + 2, r.Width - 10, r.Height - 4));
                Region(r, () => { sel = k; off = 0; });
                x += 146;
            }
            Btn(g, R(Bar.W - 66, 60), null, Gl.Remove, () => { lock (E.Notif.Items) E.Notif.Items.Clear(); sel = 0; known = 0; });
        }
    }

    // =====================================================================
    // Mitschrift-Marker
    // =====================================================================
    public sealed partial class LectureMarker : Mode
    {
        public override string Id { get { return "mitschrift"; } }
        public override string Name { get { return L.T("Mitschrift"); } }
        public override string Glyph { get { return Gl.Flag; } }
        double start = -1; int count; double flashT; int flashI = -1;

        string Stamp() { return start < 0 ? DateTime.Now.ToString("HH:mm") : Bar.Mmss(Now - start); }

        protected override void Paint(Graphics g)
        {
            var tr = R(CX, 230);
            Bar.FillRound(g, start < 0 ? Bar.Key : Color.FromArgb(120, 20, 30), tr, 8);
            Bar.Text(g, start < 0 ? L.T("● Vorlesung starten") : L.T("● REC ") + Bar.Mmss(Now - start), Bar.Ui(18, FontStyle.Bold), start < 0 ? Bar.Txt : Color.White, tr);
            Region(tr, () => { if (start < 0) { start = Now; count = 0; E.Toast(L.T("Zeit läuft – Marker enthalten jetzt die Aufnahmezeit")); } else { E.Toast(count + L.T(" Marker gesetzt")); start = -1; } });
            var list = new List<string>(S.Markers); list.Insert(0, "🕒 Zeit");
            float x0 = CX + 238, w = Bar.W - 6 - x0;
            for (int i = 0; i < list.Count; i++)
            {
                var r = Cell(i, list.Count, x0, w); string m = list[i]; int k = i;
                bool fl = flashI == i && Now - flashT < 0.3;
                Bar.FillRound(g, fl ? Bar.Accent : Pressed(r) ? Bar.KeyHi : Bar.Key, r, 8);
                Bar.Text(g, m, Bar.Emoji(16), Bar.Txt, r);
                Region(r, () =>
                {
                    string text = k == 0 ? "[" + Stamp() + "] " : "[" + Stamp() + " " + m + "] ";
                    Sim.Type(text); count++; flashI = k; flashT = Now;
                });
            }
        }
    }

    // =====================================================================
    // Karteikarten
    // =====================================================================
    public sealed partial class Flashcards : Mode
    {
        public override string Id { get { return "karteikarten"; } }
        public override string Name { get { return L.T("Karteikarten"); } }
        public override string Glyph { get { return Gl.Book; } }
        static string FilePath { get { return Path.Combine(Settings.Dir, "karteikarten.txt"); } }
        List<string[]> cards = new List<string[]>(); int idx; bool shown; int right, wrong; DateTime loaded; float slide;

        void Load()
        {
            try
            {
                if (!File.Exists(FilePath))
                {
                    Directory.CreateDirectory(Settings.Dir);
                    File.WriteAllText(FilePath, L.T("# Eine Karte pro Zeile:  Frage ; Antwort\nMitochondrium ; Kraftwerk der Zelle (ATP-Produktion)\nOpportunitätskosten ; Entgangener Nutzen der nächstbesten Alternative\nto procrastinate ; aufschieben, prokrastinieren\nPythagoras ; a² + b² = c²\nHauptstadt von Kanada ; Ottawa\nBIP ; Bruttoinlandsprodukt – Wert aller Güter & Dienstleistungen eines Landes in einem Jahr\n"), System.Text.Encoding.UTF8);
                }
                var t = File.GetLastWriteTime(FilePath);
                if (t == loaded && cards.Count > 0) return;
                loaded = t;
                string[] lines = null;
                for (int tries = 0; lines == null && tries < 10; tries++) { try { lines = File.ReadAllLines(FilePath); } catch (IOException) { Thread.Sleep(50); } }
                if (lines == null) { loaded = DateTime.MinValue; return; }
                cards = lines.Where(l => !l.TrimStart(' ', '\t', '\uFEFF').StartsWith("#") && l.Contains(";")).Select(l => { int i = l.IndexOf(';'); return new[] { l.Substring(0, i).Trim(), l.Substring(i + 1).Trim() }; }).ToList();
                var rnd = new Random(); cards = cards.OrderBy(c => rnd.Next()).ToList(); idx = 0;
            }
            catch { }
        }

        public override void Enter() { Load(); }
        public override void Tick(float dt) { slide = Math.Max(0, slide - dt * 4); }

        void Answer(bool ok)
        {
            if (cards.Count == 0) return;
            var c = cards[idx]; cards.RemoveAt(idx);
            if (ok) { right++; cards.Add(c); E.Pet.Xp++; } else { wrong++; cards.Insert(Math.Min(cards.Count, idx + 3), c); }
            if (idx >= cards.Count) idx = 0;
            shown = false; slide = 1;
        }

        protected override void Paint(Graphics g)
        {
            if (cards.Count == 0) { Info(g, "Keine Karten – tippe hier, um karteikarten.txt zu öffnen (Frage ; Antwort pro Zeile).", Gl.Book); Region(R(CX, CW), () => { Load(); Ui.Open(FilePath); }); return; }
            var c = cards[idx];
            var cr = new RectangleF(CX + slide * 200, 4, 1300, 52);
            Bar.FillRound(g, shown ? Color.FromArgb(24, 60, 40) : Color.FromArgb(40, 40, 60), cr, 10);
            Bar.Text(g, shown ? "A" : "F", Bar.Ui(14, FontStyle.Bold), Bar.Dim, new RectangleF(cr.X + 6, 4, 24, 52));
            Bar.TextWrap(g, shown ? c[1] : c[0], Bar.Ui(shown ? 18 : 22, FontStyle.Bold), Color.White, new RectangleF(cr.X + 34, 4, cr.Width - 40, 52));
            Region(cr, () => shown = !shown);
            float x = CX + 1308;
            if (shown)
            {
                Btn(g, R(x, 150), L.T("Gewusst"), Gl.Accept, () => Answer(true), Color.FromArgb(30, 120, 60), Color.White, 16);
                Btn(g, R(x + 156, 150), L.T("Nochmal"), Gl.Refresh, () => Answer(false), Color.FromArgb(140, 50, 40), Color.White, 16);
            }
            else Bar.Text(g, L.T("Tippen = Antwort zeigen"), Bar.Ui(15), Bar.Dim, new RectangleF(x, 4, 306, 52));
            Bar.Text(g, "✓ " + right + "  ✗ " + wrong + "\n" + cards.Count + L.T(" Karten"), Bar.Ui(13), Bar.Dim, new RectangleF(Bar.W - 150, 4, 100, 52), 1);
            Btn(g, R(Bar.W - 46, 40), null, Gl.Edit, () => Ui.Open(FilePath));
        }
    }

    // =====================================================================
    // Abgabe-Countdown
    // =====================================================================
    public sealed partial class Deadlines : Mode
    {
        public override string Id { get { return "abgabe"; } }
        public override string Name { get { return L.T("Abgaben"); } }
        public override string Glyph { get { return Gl.Timer; } }

        protected override void Paint(Graphics g)
        {
            var list = new List<KeyValuePair<string, DateTime>>();
            foreach (var d in S.Deadlines) { DateTime t; if (DateTime.TryParse(d.Due, out t)) list.Add(new KeyValuePair<string, DateTime>(d.Name, t)); }
            list = list.OrderBy(k => k.Value).ToList();
            if (list.Count == 0) { Info(g, L.T("Keine Abgaben eingetragen – tippen, um sie in den Einstellungen (\"Deadlines\") einzutragen."), Gl.Timer); Region(R(CX, CW), () => Ui.Open(Settings.FilePath)); return; }
            int n = Math.Min(4, list.Count);
            for (int i = 0; i < n; i++)
            {
                var r = Cell(i, n, CX, CW - 56);
                var left = list[i].Value - DateTime.Now; double days = left.TotalDays;
                float urg = Bar.Clamp01(1 - (float)days / 21);
                Color c = days < 0 ? Color.FromArgb(90, 90, 90) : Bar.Lerp(Bar.Green, Bar.Red, urg);
                Bar.FillRound(g, Color.FromArgb(28, 28, 32), r, 8);
                Bar.FillRound(g, Bar.Alpha(c, 0.8f), new RectangleF(r.X, r.Y, Math.Max(16, r.Width * (1 - urg)), r.Height), 8);
                if (days < 2 && days > 0 && ((int)(Now * 2)) % 2 == 0) Bar.StrokeRound(g, Bar.Red, r, 8, 3);
                string s = days < 0 ? "abgelaufen" : days >= 2 ? (int)days + L.T(" Tage ") + left.Hours + L.T(" Std") : (int)left.TotalHours + ":" + left.Minutes.ToString("00") + ":" + left.Seconds.ToString("00");
                Bar.Text(g, list[i].Key, Bar.Ui(16, FontStyle.Bold), Color.White, new RectangleF(r.X + 10, 4, r.Width - 20, 26), -1);
                Bar.Text(g, s + " · " + list[i].Value.ToString("dd.MM. HH:mm"), Bar.Ui(14), Color.FromArgb(230, 255, 255, 255), new RectangleF(r.X + 10, 28, r.Width - 20, 26), -1);
            }
            Btn(g, R(Bar.W - 52, 46), null, Gl.Edit, () => Ui.Open(Settings.FilePath));
        }
    }

    // =====================================================================
    // Textbausteine & Zitier-Leiste
    // =====================================================================
    public sealed partial class SnippetBar : Mode
    {
        readonly bool cite;
        public SnippetBar(bool citations) { cite = citations; }
        public override string Id { get { return cite ? "zitate" : "bausteine"; } }
        public override string Name { get { return cite ? L.T("Zitieren") : L.T("Textbausteine"); } }
        public override string Glyph { get { return cite ? Gl.Quote : Gl.Text; } }
        List<Snippet> List { get { return cite ? S.Citations : S.Snippets; } }
        double flashT; int flashI = -1;

        protected override void Paint(Graphics g)
        {
            var l = List; int n = Math.Min(10, l.Count);
            float w = CW - 120;
            for (int i = 0; i < n; i++)
            {
                var r = Cell(i, n, CX, w); var sn = l[i]; int k = i;
                Bar.FillRound(g, flashI == i && Now - flashT < 0.3 ? Bar.Accent : Pressed(r) ? Bar.KeyHi : Bar.Key, r, 8);
                Bar.Text(g, sn.Label, Bar.Emoji(16), Bar.Txt, r);
                Region(r, () => { Sim.Type(sn.Text); flashI = k; flashT = Now; });
                LongRegion(r, () => { l.RemoveAt(k); S.Save(); E.Toast(L.T("Baustein gelöscht")); });
            }
            Btn(g, R(Bar.W - 114, 58), null, Gl.Add, () => Ui.CopySelection(s =>
            {
                if (string.IsNullOrWhiteSpace(s)) { E.Toast(L.T("Erst Text markieren, dann + tippen")); return; }
                string lbl = s.Trim().Replace("\n", " "); if (lbl.Length > 14) lbl = lbl.Substring(0, 13) + "…";
                l.Add(new Snippet { Label = lbl, Text = s }); S.Save(); E.Toast(L.T("Gespeichert: ") + lbl);
            }));
            Btn(g, R(Bar.W - 52, 46), null, Gl.Edit, () => Ui.Open(Settings.FilePath));
        }
    }

    // =====================================================================
    // Zeichenzähler
    // =====================================================================
    public sealed partial class CharCounter : Mode
    {
        public override string Id { get { return "zaehler"; } }
        public override string Name { get { return L.T("Zeichenzähler"); } }
        public override string Glyph { get { return Gl.Hash; } }
        string text = ""; int live; bool liveMode = true;
        static readonly object[][] Limits = { new object[] { L.T("X / Tweet"), 280 }, new object[] { L.T("Instagram"), 2200 }, new object[] { L.T("LinkedIn"), 3000 }, new object[] { L.T("Meta-Desc."), 160 }, new object[] { L.T("SEO-Titel"), 60 }, new object[] { "SMS", 160 } };

        public override void Init() { E.ClipboardChanged += () => { if (!liveMode) try { if (Clipboard.ContainsText()) text = Clipboard.GetText(); } catch { } }; }
        public override void Key(KeyInfo k) { if (!liveMode || k.Ctrl || k.Alt) return; if (k.IsBackspace) live = Math.Max(0, live - 1); else if (k.IsLetter || k.IsSpace || k.IsSeparator || (k.Vk >= 0xBA && k.Vk <= 0xE2)) live++; }

        protected override void Paint(Graphics g)
        {
            int chars = liveMode ? live : text.Length;
            int words = liveMode ? 0 : text.Split(new[] { ' ', '\n', '\t', '\r' }, StringSplitOptions.RemoveEmptyEntries).Length;
            Btn(g, R(CX, 150), liveMode ? L.T("Live tippen") : L.T("Markierung"), liveMode ? Gl.Edit : Gl.Copy, () => { liveMode = !liveMode; }, null, null, 15);
            var cr = new RectangleF(CX + 158, 4, 210, 52);
            Bar.FillRound(g, Color.FromArgb(28, 28, 32), cr, 8);
            Bar.Text(g, chars.ToString("N0"), Bar.Ui(26, FontStyle.Bold), Bar.Txt, new RectangleF(cr.X + 8, 0, 120, 44), -1);
            Bar.Text(g, liveMode ? L.T("Zeichen") : L.T("Zeichen · ") + words + L.T(" Wörter"), Bar.Ui(12), Bar.Dim, new RectangleF(cr.X + 8, 36, cr.Width - 10, 18), -1);
            Btn(g, R(cr.Right + 6, 120), liveMode ? L.T("Reset") : L.T("Zählen"), liveMode ? Gl.Refresh : Gl.Copy, () =>
            {
                if (liveMode) live = 0;
                else Ui.CopySelection(s => { text = s ?? ""; if (s == null) E.Toast(L.T("Erst Text markieren")); });
            }, null, null, 15);
            float x0 = cr.Right + 134, w = Bar.W - 6 - x0;
            for (int i = 0; i < Limits.Length; i++)
            {
                var r = Cell(i, Limits.Length, x0, w); int lim = (int)Limits[i][1]; float t = (float)chars / lim;
                Color c = t > 1 ? Bar.Red : t > 0.9f ? Bar.Orange : Bar.Green;
                Bar.FillRound(g, Color.FromArgb(28, 28, 32), r, 8);
                Bar.Text(g, (string)Limits[i][0], Bar.Ui(13, FontStyle.Bold), Bar.Txt, new RectangleF(r.X + 8, 4, r.Width - 16, 20), -1);
                Bar.Text(g, t > 1 ? "+" + (chars - lim) : (lim - chars) + L.T(" frei"), Bar.Ui(13), c, new RectangleF(r.X + 8, 4, r.Width - 16, 20), 1);
                Bar.Progress(g, new RectangleF(r.X + 8, 32, r.Width - 16, 10), Math.Min(1, t), c);
            }
        }
    }

    // =====================================================================
    // Farbpipette
    // =====================================================================
    public sealed partial class ColorPicker : Mode
    {
        public override string Id { get { return "pipette"; } }
        public override string Name { get { return L.T("Farbpipette"); } }
        public override string Glyph { get { return Gl.Color; } }
        Color cur = Color.Black; readonly List<Color> saved = new List<Color>(); readonly Bitmap px = new Bitmap(1, 1); double next; float? fingerX; Point lastP;

        public override void Tick(float dt)
        {
            if (Now < next) return; next = Now + 0.05;
            Point p; Native.GetCursorPos(out p);
            if (fingerX.HasValue)
            {
                var vs = SystemInformation.VirtualScreen;
                p = new Point(vs.Left + (int)((fingerX.Value - (CX + 560)) / (Bar.W - CX - 566) * vs.Width), lastP.Y);
            }
            else lastP = p;
            try { using (var g = Graphics.FromImage(px)) g.CopyFromScreen(p.X, p.Y, 0, 0, new Size(1, 1)); cur = px.GetPixel(0, 0); } catch { }
        }

        static string Hex(Color c) { return "#" + c.R.ToString("X2") + c.G.ToString("X2") + c.B.ToString("X2"); }

        protected override void Paint(Graphics g)
        {
            var sw = new RectangleF(CX, 4, 120, 52);
            Bar.FillRound(g, cur, sw, 8); Bar.StrokeRound(g, Color.FromArgb(90, 255, 255, 255), sw, 8, 1);
            Region(sw, () => { try { Clipboard.SetText(Hex(cur)); } catch { } saved.Insert(0, cur); if (saved.Count > 12) saved.RemoveAt(12); E.Toast(Hex(cur) + L.T(" kopiert")); });
            Bar.Text(g, Hex(cur), Bar.Ui(24, FontStyle.Bold), Bar.Txt, new RectangleF(CX + 128, 2, 190, 32), -1);
            Bar.Text(g, string.Format(L.T("RGB {0}, {1}, {2}  ·  HSL {3:0}°, {4:0}%, {5:0}%"), cur.R, cur.G, cur.B, cur.GetHue(), cur.GetSaturation() * 100, cur.GetBrightness() * 100), Bar.Ui(13), Bar.Dim, new RectangleF(CX + 128, 34, 420, 22), -1);
            var strip = new RectangleF(CX + 560, 4, Bar.W - 6 - CX - 560, 52);
            if (saved.Count == 0 && !fingerX.HasValue) Bar.Text(g, L.T("Maus über eine Farbe → Farbfeld antippen = HEX kopieren. Oder Finger hier entlangziehen = Bildschirmzeile abtasten."), Bar.Ui(15), Bar.Dim, strip, -1);
            for (int i = 0; i < saved.Count; i++)
            {
                var r = new RectangleF(strip.X + i * 112, 6, 104, 48); var c = saved[i];
                Bar.FillRound(g, c, r, 8);
                Bar.Text(g, Hex(c), Bar.Ui(13, FontStyle.Bold), c.GetBrightness() > 0.55f ? Color.Black : Color.White, r);
                Region(r, () => { try { Clipboard.SetText(Hex(c)); } catch { } E.Toast(Hex(c) + L.T(" kopiert")); });
            }
            if (fingerX.HasValue) { g.FillRectangle(Bar.B(Color.White), fingerX.Value - 1, 0, 3, Bar.H); }
        }

        public override void Down(Touches.T t) { if (t.X > CX + 560 && saved.Count == 0) fingerX = t.X; }
        public override void Move(Touches.T t) { if (t.DownX > CX + 560 && t.Moved) fingerX = t.X; }
        public override void Up(Touches.T t) { if (fingerX.HasValue && t.Moved) { saved.Insert(0, cur); E.Toast(Hex(cur) + L.T(" gemerkt")); } fingerX = null; base.Up(t); }
    }

    // =====================================================================
    // Zeiterfassung
    // =====================================================================
    public sealed partial class TimeTracker : Mode
    {
        public override string Id { get { return "zeiterfassung"; } }
        public override string Name { get { return L.T("Zeiterfassung"); } }
        public override string Glyph { get { return Gl.Clock; } }
        // Eigene Zeitmessung über die Systemuhr – unabhängig von der Bildwiederholung (die dt auf 0,1 s begrenzt).
        // Standby wird nicht mitgezählt: Suspend-Ereignis von Windows, als Rückfall jede Lücke > 10 min.
        static string running;
        public static string Running { get { return running; } set { Instance.Switch(value); } }
        static TimeTracker Instance;
        DateTime last = DateTime.MinValue; bool suspended; DateTime lastSave = DateTime.UtcNow;
        static readonly TimeSpan MaxGap = TimeSpan.FromMinutes(10);

        public TimeTracker()
        {
            Instance = this;
            try
            {
                // Ereignis kommt auf einem Windows-Systemthread: Zeitpunkt hier festhalten, alles Weitere
                // über die Aufgabenwarteschlange im UI-Thread (kein gleichzeitiger Zugriff auf Einstellungen/Speichern).
                Microsoft.Win32.SystemEvents.PowerModeChanged += (o, ev) =>
                {
                    var at = DateTime.UtcNow;
                    if (ev.Mode == Microsoft.Win32.PowerModes.Suspend) E.Post(() => { Commit(at); suspended = true; Persist(); });
                    else if (ev.Mode == Microsoft.Win32.PowerModes.Resume) E.Post(() => { suspended = false; last = DateTime.UtcNow; if (running != null) E.Toast(L.T("Standby – Zeit dazwischen nicht gezählt"), 3); });
                };
            }
            catch { }
        }

        void Switch(string name)
        {
            Commit(DateTime.UtcNow);
            running = name; last = DateTime.UtcNow; suspended = false;
            Persist();
        }

        void Commit(DateTime nowUtc)
        {
            string today = DateTime.Today.ToString("yyyy-MM-dd");
            if (S.TrackedDate != today)
            {
                // Tageswechsel: nur den Anteil nach Mitternacht dem neuen Tag zuschreiben
                S.TrackedDate = today; S.TrackedSeconds = new Dictionary<string, double>();
                DateTime midnight = DateTime.Today.ToUniversalTime();
                if (last < midnight) last = midnight;
            }
            if (running == null || suspended || last == DateTime.MinValue) { last = nowUtc; return; }
            var gap = nowUtc - last; last = nowUtc;
            if (gap <= TimeSpan.Zero) return;                 // Uhr zurückgestellt
            if (gap > MaxGap) { E.Toast(L.T("Pause von ") + (int)gap.TotalMinutes + L.T(" min erkannt – nicht gezählt"), 3); return; }
            double v; S.TrackedSeconds.TryGetValue(running, out v); S.TrackedSeconds[running] = v + gap.TotalSeconds;
        }

        void Persist() { lastSave = DateTime.UtcNow; try { S.Save(); } catch { } }

        public override void Background(float dt)
        {
            var now = DateTime.UtcNow;
            if (running != null || S.TrackedDate != DateTime.Today.ToString("yyyy-MM-dd")) Commit(now);
            else last = now;
            if (running != null && (now - lastSave).TotalSeconds > 60) Persist();
        }

        protected override void Paint(Graphics g)
        {
            var p = S.Projects; int n = Math.Min(8, p.Count);
            double total = S.TrackedSeconds.Values.Sum();
            var sr = new RectangleF(CX, 4, 200, 52);
            Bar.FillRound(g, Color.FromArgb(28, 28, 32), sr, 8);
            Bar.Text(g, L.T("Heute gesamt"), Bar.Ui(12), Bar.Dim, new RectangleF(sr.X + 10, 4, 180, 18), -1);
            Bar.Text(g, Bar.Mmss(total), Bar.Ui(22, FontStyle.Bold), Bar.Txt, new RectangleF(sr.X + 10, 20, 180, 34), -1);
            Region(sr, () => { Running = null; E.Toast(L.T("Zeiterfassung gestoppt")); });
            for (int i = 0; i < n; i++)
            {
                var r = Cell(i, n, CX + 208, CW - 208); string name = p[i];
                bool run = Running == name; double s; S.TrackedSeconds.TryGetValue(name, out s);
                var c = Bar.Hsv(i * 55 + 190, 0.6f, run ? 0.75f : 0.25f);
                Bar.FillRound(g, Pressed(r) ? Bar.KeyHi : c, r, 8);
                if (run) Bar.StrokeRound(g, Color.White, r, 8, 2);
                Bar.Text(g, (run ? "● " : "") + name, Bar.Ui(15, FontStyle.Bold), Color.White, new RectangleF(r.X + 8, 4, r.Width - 16, 26), -1);
                Bar.Text(g, Bar.Mmss(s), Bar.Ui(16), Color.FromArgb(220, 255, 255, 255), new RectangleF(r.X + 8, 28, r.Width - 16, 26), -1);
                Region(r, () => { Running = run ? null : name; E.Toast(run ? name + L.T(" pausiert") : name + L.T(" läuft")); });
                LongRegion(r, () => { S.TrackedSeconds[name] = 0; E.Toast(name + L.T(" zurückgesetzt")); });
            }
        }
    }

    // =====================================================================
    // Kurs-Ticker
    // =====================================================================
    public sealed partial class Ticker : Mode
    {
        public override string Id { get { return "ticker"; } }
        public override string Name { get { return L.T("Kurse"); } }
        public override string Glyph { get { return Gl.Chart; } }
        sealed class Q { public string Sym; public double Price, Change; public string Cur; }
        volatile List<Q> quotes = new List<Q>(); double next; float off; string status = L.T("Lade Kurse …"); bool paused;

        public override void Background(float dt) { if (E.Current == this && Now > next) { next = Now + 120; ThreadPool.QueueUserWorkItem(_ => Load()); } if (!paused) off += dt * 80; }

        void Load()
        {
            var l = new List<Q>();
            try
            {
                if (S.Crypto.Count > 0)
                {
                    var j = Net.Json(Net.Get("https://api.coingecko.com/api/v3/simple/price?vs_currencies=eur&include_24hr_change=true&ids=" + string.Join(",", S.Crypto)));
                    foreach (var id in S.Crypto) { var p = Net.At(j, id, "eur"); if (p != null) l.Add(new Q { Sym = id.ToUpperInvariant(), Price = Net.Num(p), Change = Net.Num(Net.At(j, id, "eur_24h_change")), Cur = "€" }); }
                }
            }
            catch (Exception ex) { status = L.T("Krypto: ") + ex.Message; }
            foreach (var s in S.Stocks)
            {
                try
                {
                    var j = Net.Json(Net.Get("https://query1.finance.yahoo.com/v8/finance/chart/" + Uri.EscapeDataString(s) + "?range=1d&interval=1d"));
                    double price = Net.Num(Net.At(j, "chart", "result", 0, "meta", "regularMarketPrice")), prev = Net.Num(Net.At(j, "chart", "result", 0, "meta", "chartPreviousClose"));
                    string cur = Net.At(j, "chart", "result", 0, "meta", "currency") as string;
                    if (!double.IsNaN(price)) l.Add(new Q { Sym = s, Price = price, Change = prev > 0 ? (price / prev - 1) * 100 : 0, Cur = cur == "EUR" ? "€" : cur == "USD" ? "$" : cur });
                }
                catch { }
            }
            if (l.Count > 0) { quotes = l; status = ""; } else if (status == L.T("Lade Kurse …")) status = L.T("Keine Kurse erreichbar");
        }

        protected override void Paint(Graphics g)
        {
            var q = quotes;
            if (q.Count == 0) { Info(g, status, Gl.Chart); return; }
            var f = Bar.Ui(20, FontStyle.Bold); var fs = Bar.Ui(16);
            var parts = q.Select(x => new { x, a = x.Sym + "  " + x.Price.ToString(x.Price < 10 ? "N4" : "N2") + " " + x.Cur, b = (x.Change >= 0 ? "▲ " : "▼ ") + Math.Abs(x.Change).ToString("0.00") + " %" }).ToList();
            float total = parts.Sum(p => Bar.Measure(g, p.a, f) + Bar.Measure(g, p.b, fs) + 70);
            float x0 = CX - off % total;
            for (int rep = 0; rep < 3 && x0 < Bar.W; rep++)
                foreach (var p in parts)
                {
                    float wa = Bar.Measure(g, p.a, f), wb = Bar.Measure(g, p.b, fs);
                    if (x0 + wa + wb + 70 > CX && x0 < Bar.W)
                    {
                        Bar.Text(g, p.a, f, Bar.Txt, new RectangleF(x0, 0, wa + 10, Bar.H), -1);
                        Bar.Text(g, p.b, fs, p.x.Change >= 0 ? Bar.Green : Bar.Red, new RectangleF(x0 + wa + 12, 0, wb + 10, Bar.H), -1);
                        g.FillEllipse(Bar.B(Color.FromArgb(70, 70, 75)), x0 + wa + wb + 40, Bar.H / 2 - 3, 6, 6);
                    }
                    x0 += wa + wb + 70;
                }
        }

        public override void Down(Touches.T t) { paused = !paused; }
        public override void Move(Touches.T t) { off -= t.X - t.LastX; }
    }

    // =====================================================================
    // Live-Abstimmung
    // =====================================================================
    public sealed partial class Poll : Mode
    {
        public override string Id { get { return "abstimmung"; } }
        public override string Name { get { return L.T("Abstimmung"); } }
        public override string Glyph { get { return Gl.Vote; } }
        int[] votes = new int[0];

        protected override void Paint(Graphics g)
        {
            var o = S.PollOptions; if (votes.Length != o.Count) votes = new int[o.Count];
            int total = votes.Sum();
            for (int i = 0; i < o.Count; i++)
            {
                var r = Cell(i, o.Count, CX, CW - 120); int k = i;
                float t = total > 0 ? (float)votes[i] / total : 0;
                var c = Bar.Hsv(i * 70 + 140, 0.65f, 0.75f);
                Bar.FillRound(g, Pressed(r) ? Bar.KeyHi : Color.FromArgb(28, 28, 32), r, 8);
                Bar.FillRound(g, c, new RectangleF(r.X, r.Y, Math.Max(12, r.Width * t), r.Height), 8);
                Bar.Text(g, o[i], Bar.Ui(18, FontStyle.Bold), Color.White, new RectangleF(r.X + 12, 4, r.Width - 24, 52), -1);
                Bar.Text(g, votes[i] + (total > 0 ? "  (" + (int)(t * 100) + " %)" : ""), Bar.Ui(17), Color.White, new RectangleF(r.X + 12, 4, r.Width - 24, 52), 1);
                Region(r, () => { votes[k]++; Sfx.Play("pop"); });
                LongRegion(r, () => { if (votes[k] > 0) votes[k]--; });
            }
            Btn(g, R(Bar.W - 114, 52), null, Gl.Refresh, () => { votes = new int[o.Count]; E.Toast(L.T("Abstimmung zurückgesetzt")); });
            Btn(g, R(Bar.W - 56, 50), null, Gl.Edit, () => Ui.Open(Settings.FilePath));
        }
    }

    // =====================================================================
    // Ruhe-Ampel
    // =====================================================================
    public sealed partial class Ampel : Mode
    {
        public override string Id { get { return "ampel"; } }
        public override string Name { get { return L.T("Ruhe-Ampel"); } }
        public override string Glyph { get { return Gl.Lock; } }
        public override bool FullBleed { get { return true; } }
        int state = -1; // -1 = automatisch
        static readonly string[] Txt = { L.T("Frei – sprich mich an 🙂"), L.T("Bitte nur kurz"), L.T("Bitte nicht stören") };
        static readonly Color[] Col = { Color.FromArgb(40, 200, 90), Color.FromArgb(255, 190, 20), Color.FromArgb(240, 50, 50) };

        int Effective { get { if (state >= 0) return state; if (Meeting.InCall) return 2; if (Focus.State == Focus.P.Run) return 1; return 0; } }

        protected override void Paint(Graphics g)
        {
            int s = Effective; var c = Col[s];
            float pulse = 0.55f + 0.25f * (float)Math.Sin(Now * (s == 2 ? 3 : 1.5));
            using (var br = new System.Drawing.Drawing2D.LinearGradientBrush(new Rectangle(0, 0, Bar.W, Bar.H), Bar.Alpha(c, pulse), Color.FromArgb(0, c), 90f)) g.FillRectangle(br, 0, 0, Bar.W, Bar.H);
            for (int i = 0; i < 3; i++) g.FillEllipse(Bar.B(i == s ? c : Color.FromArgb(50, 50, 50)), Bar.CX + 20 + i * 54, 9, 42, 42);
            string sub = state < 0 ? (Meeting.InCall ? L.T("automatisch · im Call") : Focus.State == Focus.P.Run ? L.T("automatisch · Fokus läuft") : "automatisch") : "manuell";
            Bar.Text(g, Txt[s], Bar.Ui(30, FontStyle.Bold), Color.White, new RectangleF(Bar.CX + 200, 0, 1200, Bar.H), -1);
            Bar.Text(g, sub + L.T(" · tippen zum Wechseln"), Bar.Ui(14), Color.FromArgb(220, 255, 255, 255), new RectangleF(Bar.W - 420, 0, 410, Bar.H), 1);
        }

        public override void Down(Touches.T t) { state = state >= 2 ? -1 : state + 1; E.Toast(state < 0 ? L.T("Ampel: automatisch") : Txt[state]); }
    }

    // =====================================================================
    // KI-Leiste (Claude)
    // =====================================================================
    public sealed partial class AiBar : Mode
    {
        public override string Id { get { return "ki"; } }
        public override string Name { get { return L.T("KI-Text"); } }
        public override string Glyph { get { return Gl.Robot; } }
        static readonly string[][] Actions = {
            new[] { L.T("Kürzen"), L.T("Kürze den Text deutlich, behalte die Kernaussage und den Ton.") },
            new[] { L.T("Freundlicher"), L.T("Formuliere den Text freundlicher und wärmer, ohne ihn länger zu machen.") },
            new[] { L.T("Formeller"), L.T("Formuliere den Text professionell und formell (Business-Ton).") },
            new[] { L.T("Korrigieren"), L.T("Korrigiere Rechtschreibung, Grammatik und Zeichensetzung. Ändere sonst nichts.") },
            new[] { L.T("→ Englisch"), L.T("Übersetze den Text ins Englische.") },
            new[] { L.T("→ Deutsch"), L.T("Übersetze den Text ins Deutsche.") },
            new[] { L.T("Stichpunkte"), L.T("Fasse den Text als kurze Stichpunktliste zusammen (Zeilen mit •).") },
            new[] { L.T("Hashtags"), L.T("Gib den Text unverändert zurück und hänge 5 passende Hashtags in einer neuen Zeile an.") },
            new[] { L.T("Social Post"), L.T("Mach daraus einen ansprechenden LinkedIn/Instagram-Post mit Hook in der ersten Zeile und passenden Emojis.") }
        };
        volatile string busy; volatile string result; double busySince;
        IntPtr sourceWnd; string resultAction; bool demoSameWindow;

        void Run(int i)
        {
            if (busy != null) return;
            string apiKey = S.ApiKey();
            if (apiKey == null)
            {
                if (S.HasApiKey) E.Toast(L.T("Der API-Schlüssel konnte nicht entschlüsselt werden – bitte neu eingeben."), 4);
                if (!KeyDialog.Ask(E) || (apiKey = S.ApiKey()) == null) return;
            }
            Ui.CopySelection(text =>
            {
                if (string.IsNullOrWhiteSpace(text)) { E.Toast(L.T("Erst Text markieren, dann Aktion tippen")); return; }
                busy = Actions[i][0]; busySince = Now; result = null; sourceWnd = Native.GetForegroundWindow();
                string instr = Actions[i][1], key = apiKey, model = S.AiModel;
                string busyAction = busy;
                ThreadPool.QueueUserWorkItem(_ =>
                {
                    try
                    {
                        var body = Net.ToJson(new Dictionary<string, object> {
                            { "model", model }, { "max_tokens", 2048 },
                            { "system", L.T("Du bist ein Schreibassistent. Antworte ausschließlich mit dem fertigen Text – ohne Einleitung, ohne Anführungszeichen, ohne Erklärung.") },
                            { "messages", new object[] { new Dictionary<string, object> { { "role", "user" }, { "content", instr + L.T("\n\nText:\n") + text } } } } });
                        var resp = Net.Json(Net.Post("https://api.anthropic.com/v1/messages", body, new Dictionary<string, string> { { "x-api-key", key }, { "anthropic-version", "2023-06-01" } }));
                        string outText = Net.At(resp, "content", 0, "text") as string;
                        E.Post(() =>
                        {
                            busy = null;
                            if (string.IsNullOrEmpty(outText)) { E.Toast(L.T("Keine Antwort erhalten")); return; }
                            // Nicht automatisch einfügen: der Nutzer kann inzwischen in einem anderen Fenster sein.
                            result = outText; resultAction = busyAction;
                            E.Toast(L.T("✨ Fertig – „Einfügen“ tippen"));
                        });
                    }
                    catch (Exception ex)
                    {
                        string m = ex.Message; if (m.Length > 120) m = m.Substring(0, 120);
                        E.Post(() => { busy = null; E.Toast(L.T("KI-Fehler: ") + m, 5); });
                    }
                });
            });
        }

        void PaintResult(Graphics g)
        {
            // Ergebnis bereithalten: Vorschau + Einfügen / Kopieren / Verwerfen
            bool otherWnd = !demoSameWindow && Native.GetForegroundWindow() != sourceWnd;
            float bw = 190, x = CX + CW - 3 * (bw + 8);
            var prev = R(CX, x - CX - 8);
            Bar.FillRound(g, Color.FromArgb(40, 30, 70), prev, 10);
            string one = result.Replace("\r", "").Replace("\n", " ⏎ ");
            Bar.Text(g, (resultAction ?? "") + ":  " + one, Bar.Ui(18), Bar.Txt, new RectangleF(prev.X + 12, 0, prev.Width - 24, Bar.H), -1);
            Btn(g, new RectangleF(x, 6, bw, Bar.H - 12), otherWnd ? L.T("Einfügen (anderes Fenster!)") : L.T("Einfügen"), Gl.Paste, () =>
            {
                string t = result; result = null;
                try { Clipboard.SetText(t); Ui.Later(80, Sim.Paste); E.Toast(L.T("✨ Eingefügt")); } catch { E.Toast(L.T("Zwischenablage gerade belegt")); result = t; }
            }, otherWnd ? Color.FromArgb(150, 90, 20) : Color.FromArgb(40, 120, 70), null, 15);
            x += bw + 8;
            Btn(g, new RectangleF(x, 6, bw, Bar.H - 12), L.T("Kopieren"), Gl.Copy, () =>
            {
                try { Clipboard.SetText(result); E.Toast("kopiert"); result = null; } catch { E.Toast(L.T("Zwischenablage gerade belegt")); }
            }, Color.FromArgb(46, 36, 78), null, 15);
            x += bw + 8;
            Btn(g, new RectangleF(x, 6, bw, Bar.H - 12), L.T("Verwerfen"), null, () => { result = null; }, Color.FromArgb(70, 40, 40), null, 15);
        }

        protected override void Paint(Graphics g)
        {
            if (busy != null)
            {
                var r = R(CX, CW);
                Bar.FillRound(g, Color.FromArgb(40, 30, 70), r, 10);
                for (int i = 0; i < 3; i++) { float a = (float)Math.Sin(Now * 6 - i * 0.8) * 0.5f + 0.5f; g.FillEllipse(Bar.B(Bar.Alpha(Bar.Purple, 0.3f + 0.7f * a)), CX + 30 + i * 22, 24, 12, 12); }
                Bar.Text(g, L.T("Claude schreibt: ") + busy + " …  (" + (int)(Now - busySince) + " s)", Bar.Ui(20, FontStyle.Bold), Bar.Txt, new RectangleF(CX + 110, 0, CW - 120, Bar.H), -1);
                return;
            }
            if (result != null) { PaintResult(g); return; }
            int n = Actions.Length;
            for (int i = 0; i < n; i++) { int k = i; Btn(g, Cell(i, n), Actions[i][0], i == 0 ? Gl.Robot : null, () => Run(k), Color.FromArgb(46, 36, 78), null, 16); }
        }
    }
}
