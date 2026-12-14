using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Linq;

namespace BarX
{
    /// <summary>Erzeugt Vorstellungs-Fotos: jeder Modus im MacBook-Mockup, Profil-Übersichten und ein Titelbild.</summary>
    public static class Photos
    {
        sealed class Info { public string Title, Tag; public string[] Bullets; }

        static readonly Dictionary<string, Info> Text = new Dictionary<string, Info> {
            { "praesentation", new Info { Title = L.T("Präsentations-Cockpit"), Tag = L.T("Deine Präsentation im Griff – nur du siehst es."), Bullets = new[] { L.T("Folien-Vorschau: antippen und direkt hinspringen"), L.T("Redezeit-Timer wird von Grün zu Rot"), L.T("Startet automatisch mit der PowerPoint-Bildschirmpräsentation") } } },
            { "praesentation#1", new Info { Title = L.T("Teleprompter"), Tag = L.T("Deine Sprechernotizen laufen unsichtbar mit."), Bullets = new[] { L.T("Notizen der aktuellen Folie als Laufschrift"), L.T("Mit dem Finger vor- und zurückschieben"), L.T("Das Publikum sieht davon nichts") } } },
            { "meeting", new Info { Title = L.T("Meeting-Leiste"), Tag = L.T("Nie wieder „Du bist stumm!“"), Bullets = new[] { L.T("Mikro stumm/an mit einem Tipp – für alle Apps"), L.T("Live-Pegel, Warnung wenn du stumm redest"), L.T("Dein Redeanteil und Countdown bis zum Meetingende") } } },
            { "clipboard", new Info { Title = L.T("Zwischenablage"), Tag = L.T("Die letzten 10 Kopien immer griffbereit."), Bullets = new[] { L.T("Texte, Links und Bilder als Kacheln"), L.T("Antippen = sofort einfügen"), L.T("Lange drücken = anheften") } } },
            { "fokus", new Info { Title = L.T("Fokus-Begleiter"), Tag = L.T("Produktiv sein mit einem kleinen Freund."), Bullets = new[] { L.T("Pomodoro als brennende Zündschnur"), L.T("Bit freut sich übers Schreiben – und wird bei YouTube traurig"), L.T("Tages-Wortziel mit Feuerwerk beim Erreichen") } } },
            { "feuerwerk", new Info { Title = L.T("Tastatur-Feuerwerk"), Tag = L.T("Jede Taste zündet einen Funken – genau darüber."), Bullets = new[] { L.T("Schnell tippen = Feuer und Combo"), L.T("Leertaste = Welle, Enter = Rakete"), L.T("Touch = Feuerwerk") } } },
            { "haustier", new Info { Title = L.T("Touch-Bar-Haustier"), Tag = L.T("Ein Tamagotchi, das mit dir wächst."), Bullets = new[] { L.T("Streicheln, schubsen, füttern"), L.T("Reagiert auf Leertaste, Backspace und Nichtstun"), L.T("Level-ups schalten Schleife, Brille, Krone und Aura frei") } } },
            { "synth", new Info { Title = L.T("Ribbon-Synth"), Tag = L.T("Die Touch Bar wird zum Instrument."), Bullets = new[] { L.T("Mehrere Finger = Akkorde"), L.T("Skala oder stufenlos gleiten"), L.T("4 Klangfarben mit Echo") } } },
            { "ambilight", new Info { Title = L.T("Ambilight"), Tag = L.T("Dein Bildschirm geht nach unten weiter."), Bullets = new[] { L.T("Übernimmt live die Farben vom Bildschirmrand"), L.T("Perfekt für Filme und Spiele"), L.T("Sättigung per Tipp") } } },
            { "visualizer", new Info { Title = L.T("Musik-Visualizer"), Tag = L.T("Die Leiste tanzt zu deiner Musik."), Bullets = new[] { L.T("Echtes Spektrum von allem, was gerade läuft"), L.T("Titel aus Spotify und YouTube"), L.T("3 Stile inklusive Beat-Feuerwerk") } } },
            { "wetter", new Info { Title = L.T("Wetter"), Tag = L.T("Regen, Sonne oder Schnee – animiert."), Bullets = new[] { L.T("Aktuelles Wetter mit Animation"), L.T("12-Stunden-Vorschau"), L.T("Ort frei wählbar") } } },
            { "spiele", new Info { Title = L.T("Pausen-Spiele"), Tag = L.T("Kurz abschalten – aber nur in der Pause."), Bullets = new[] { L.T("Runner, Reaktionstest, Fang den Punkt"), L.T("Im Studium-Profil erst nach einem Pomodoro"), L.T("Rekorde zum Schlagen") } } },
            { "soundboard", new Info { Title = L.T("Soundboard"), Tag = L.T("Applaus auf Knopfdruck."), Bullets = new[] { L.T("Applaus, Trommelwirbel, Tusch, Ta-da"), L.T("Ideal für Workshops und Online-Meetings"), L.T("Alle Sounds selbst erzeugt") } } },
            { "dj", new Info { Title = L.T("DJ-Leiste"), Tag = L.T("Die Touch Bar als DJ-Controller."), Bullets = new[] { L.T("Play, Cue, Loop, Cut und Scrubben per Wischen"), L.T("Crossfader, Effekte und Sampler mit DJ-Sounds"), L.T("DJ.Studio, VirtualDJ, Mixxx – weitere per Datei") } } },
            { "zeichen", new Info { Title = L.T("Zeichen & Emojis"), Tag = L.T("€ → ✓ „“ 🚀 – mit einem Tipp."), Bullets = new[] { L.T("Sonderzeichen ohne Tastenkürzel"), L.T("Emojis für Posts und Nachrichten"), L.T("Eigene Zeichen frei einstellbar") } } },
            { "system", new Info { Title = L.T("System"), Tag = L.T("Dein Laptop auf einen Blick."), Bullets = new[] { L.T("CPU und RAM als Lauflicht"), L.T("CPU-Verlauf und Akku"), L.T("Uhrzeit und Datum") } } },
            { "scroll", new Info { Title = L.T("Scroll-Leiste"), Tag = L.T("Wischen statt Scrollrad."), Bullets = new[] { L.T("Mit Schwung durch lange Dokumente und PDFs"), L.T("Anfang, Ende, Bild runter"), L.T("Vertikal und horizontal") } } },
            { "zeitstrahl", new Info { Title = L.T("Tages-Zeitstrahl"), Tag = L.T("Dein Tag als Balken."), Bullets = new[] { L.T("Termine als Blöcke, rote Jetzt-Linie"), L.T("„Als Nächstes“ mit Countdown"), L.T("Liest Outlook automatisch") } } },
            { "benachrichtigungen", new Info { Title = L.T("Benachrichtigungen"), Tag = L.T("Was reinkommt, läuft durch."), Bullets = new[] { L.T("Windows-Meldungen als Laufschrift"), L.T("Auch Handy-Nachrichten über Smartphone-Link"), L.T("Neue Meldungen kurz in jedem Modus") } } },
            { "mitschrift", new Info { Title = L.T("Mitschrift-Marker"), Tag = L.T("Die wichtigen Stellen wiederfinden."), Bullets = new[] { L.T("„Wichtig“, „Prüfungsrelevant“ … mit einem Tipp"), L.T("Mit Aufnahmezeit der Vorlesung"), L.T("Funktioniert in jedem Notizprogramm") } } },
            { "karteikarten", new Info { Title = L.T("Karteikarten"), Tag = L.T("Lernen nebenbei."), Bullets = new[] { L.T("Frage antippen, Antwort sehen"), L.T("Gewusst oder Nochmal – falsche kommen früher wieder"), L.T("Karten einfach als Textdatei") } } },
            { "abgabe", new Info { Title = L.T("Abgaben-Countdown"), Tag = L.T("Deadlines, die man nicht übersieht."), Bullets = new[] { L.T("Bis zu 4 Abgaben gleichzeitig"), L.T("Wird mit der Zeit immer röter"), L.T("Blinkt in den letzten 2 Tagen") } } },
            { "zitate", new Info { Title = L.T("Zitier-Leiste"), Tag = L.T("Richtig zitieren, schneller schreiben."), Bullets = new[] { L.T("(Autor, Jahr, S. ), vgl., ebd., et al."), L.T("Eigene Formate speichern"), L.T("Für Hausarbeiten und Thesis") } } },
            { "bausteine", new Info { Title = L.T("Textbausteine"), Tag = L.T("Floskeln, Signatur, Hashtags – ein Tipp."), Bullets = new[] { L.T("Häufige Sätze sofort einfügen"), L.T("Markierten Text als neuen Baustein speichern"), L.T("Lange drücken = löschen") } } },
            { "zaehler", new Info { Title = L.T("Zeichenzähler"), Tag = L.T("Passt dein Post?"), Bullets = new[] { L.T("Limits für X, Instagram, LinkedIn, SEO, SMS"), L.T("Live beim Tippen oder für markierten Text"), L.T("Rot, sobald es zu lang wird") } } },
            { "pipette", new Info { Title = L.T("Farbpipette"), Tag = L.T("Jede Farbe auf dem Bildschirm."), Bullets = new[] { L.T("Farbe unter dem Mauszeiger, HEX mit einem Tipp"), L.T("Finger ziehen = Bildschirmzeile abtasten"), L.T("Deine Palette immer dabei") } } },
            { "zeiterfassung", new Info { Title = L.T("Zeiterfassung"), Tag = L.T("Projekt antippen – Zeit läuft."), Bullets = new[] { L.T("Bis zu 8 Projekte oder Kunden"), L.T("Tagessumme auf einen Blick"), L.T("Lange drücken = zurücksetzen") } } },
            { "ticker", new Info { Title = L.T("Kurs-Ticker"), Tag = L.T("Aktien und Krypto als Laufband."), Bullets = new[] { L.T("Kurse mit Tagesveränderung"), L.T("Frei wählbare Werte"), L.T("Antippen = anhalten, wischen = blättern") } } },
            { "abstimmung", new Info { Title = L.T("Live-Abstimmung"), Tag = L.T("Spontane Umfrage im Raum."), Bullets = new[] { L.T("Stimmen per Tipp zählen"), L.T("Prozent-Balken live"), L.T("Antworten frei einstellbar") } } },
            { "ampel", new Info { Title = L.T("Ruhe-Ampel"), Tag = L.T("Zeigt allen, ob du gerade Zeit hast."), Bullets = new[] { L.T("Grün, Gelb oder Rot"), L.T("Automatisch rot im Call, gelb im Fokus"), L.T("Gut sichtbar für Kollegen") } } },
            { "ki", new Info { Title = L.T("KI-Text mit Claude"), Tag = L.T("Markieren, antippen, fertig."), Bullets = new[] { L.T("Kürzen, freundlicher, formeller, korrigieren"), L.T("Übersetzen, Stichpunkte, Hashtags, Social Post"), L.T("Ergebnis erst prüfen: Einfügen, Kopieren oder Verwerfen") } } },
        };

        static readonly Dictionary<string, Color> ProfileColor = new Dictionary<string, Color> {
            { "studium", Color.FromArgb(48, 160, 255) }, { "business", Color.FromArgb(255, 170, 40) }, { "office", Color.FromArgb(60, 200, 140) },
            { "marketing", Color.FromArgb(255, 70, 140) }, { "fun", Color.FromArgb(170, 90, 255) }, { "alles", Color.FromArgb(200, 200, 210) } };

        public static string Run(string outDir)
        {
            Directory.CreateDirectory(outDir);
            var s = Settings.Defaults().NoSave(); s.Profile = "alles";
            var e = new Engine(s); e.TimeOffset = 100000;
            var shots = new Dictionary<string, Bitmap>();
            int n = 0;
            foreach (var m in e.All)
            {
                int variants = (m.Id == "praesentation" || m.Id == "karteikarten" || m.Id == "ki") ? 2 : 1;
                for (int v = 0; v < variants; v++)
                {
                    e.ShowForPhoto(m);
                    try { m.Demo(v); } catch { }
                    e.RenderOnly();
                    var bar = new Bitmap(e.Frame);
                    e.Tr.Clear();
                    string key = m.Id + (v > 0 ? "#" + v : "");
                    if (v == 0) shots[m.Id] = bar;
                    Info info;
                    if (!Text.TryGetValue(key, out info)) { if (v > 0) continue; info = new Info { Title = m.Name, Tag = "", Bullets = new string[0] }; }
                    if (key == "karteikarten#1" || key == "ki#1") continue;  // zweite Variante nur für die Profil-Übersicht nicht nötig
                    n++;
                    using (var img = ModeImage(m, info, bar)) img.Save(Path.Combine(outDir, string.Format("Modus_{0:00}_{1}.png", n, Safe(info.Title))), ImageFormat.Png);
                }
            }
            // Bedienung: Modus-Menü, Profilwahl, Fn-Leiste
            var first = e.Find("fokus"); e.ShowForPhoto(first); first.Demo(0);
            var extras = new[] { new[] { "menu", L.T("Modus-Menü"), L.T("Ein Tipp auf „Modus“ – alle Funktionen deines Profils.") }, new[] { "profil", L.T("Profil wählen"), L.T("Studium, Business, Office, Marketing, Fun oder Alles.") }, new[] { "fn", L.T("Fn-Taste"), L.T("Fn halten: F1–F12, Lautstärke und Play/Pause.") } };
            foreach (var x in extras)
            {
                e.PickerOpen = x[0] == "menu"; e.ProfileOpen = x[0] == "profil"; e.Fn = x[0] == "fn";
                e.RenderOnly();
                var bar = new Bitmap(e.Frame);
                e.PickerOpen = e.ProfileOpen = e.Fn = false;
                using (var img = ModeImage(null, new Info { Title = x[1], Tag = x[2], Bullets = new[] { L.T("esc ist immer ganz links"), L.T("Lange drücken = Zweitfunktion"), L.T("Grüner Punkt = automatisch gewählt") } }, bar))
                    img.Save(Path.Combine(outDir, "Bedienung_" + Safe(x[1]) + ".png"), ImageFormat.Png);
            }
            // Profile
            foreach (var p in Engine.Profiles.Where(p => p.Id != "alles"))
                using (var img = ProfileImage(p, p.Modes.Where(shots.ContainsKey).Select(id => new KeyValuePair<Mode, Bitmap>(e.Find(id), shots[id])).ToList()))
                    img.Save(Path.Combine(outDir, "Profil_" + Safe(p.Name) + ".png"), ImageFormat.Png);
            using (var img = Cover(shots)) img.Save(Path.Combine(outDir, "00_BarX_Titelbild.png"), ImageFormat.Png);
            return outDir;
        }

        static string Safe(string s) { foreach (var c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_'); return s.Replace(' ', '_').Replace("&", "und").Replace("„", "").Replace("“", ""); }

        static Graphics G(Bitmap b)
        {
            var g = Graphics.FromImage(b);
            g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            return g;
        }

        static Color AccentFor(Mode m)
        {
            if (m == null) return Bar.Accent;
            var p = Engine.Profiles.FirstOrDefault(x => x.Id != "alles" && x.Modes.Contains(m.Id));
            return p != null ? ProfileColor[p.Id] : Bar.Accent;
        }

        static void Background(Graphics g, int w, int h, Color accent)
        {
            using (var br = new LinearGradientBrush(new Rectangle(0, 0, w, h), Color.FromArgb(18, 18, 26), Color.FromArgb(6, 6, 10), 90f)) g.FillRectangle(br, 0, 0, w, h);
            using (var path = new GraphicsPath())
            {
                path.AddEllipse(-w * 0.2f, h * 0.15f, w * 1.4f, h * 1.1f);
                using (var pb = new PathGradientBrush(path) { CenterColor = Color.FromArgb(70, accent), SurroundColors = new[] { Color.FromArgb(0, accent) } }) g.FillPath(pb, path);
            }
        }

        static void Logo(Graphics g, float x, float y, float s = 1)
        {
            using (var br = new LinearGradientBrush(new RectangleF(x, y, 60 * s, 22 * s), Bar.Accent, Bar.Purple, 0f))
            using (var p = Bar.Round(new RectangleF(x, y, 60 * s, 22 * s), 8 * s)) g.FillPath(br, p);
            g.FillRectangle(Brushes.White, x + 10 * s, y + 10 * s, 8 * s, 3 * s); g.FillRectangle(Brushes.White, x + 24 * s, y + 10 * s, 12 * s, 3 * s); g.FillRectangle(Brushes.White, x + 42 * s, y + 10 * s, 8 * s, 3 * s);
            Bar.Text(g, "BarX", new Font("Segoe UI", 22 * s, FontStyle.Bold, GraphicsUnit.Pixel), Color.White, new RectangleF(x + 70 * s, y - 6 * s, 120 * s, 34 * s), -1);
        }

        /// <summary>MacBook-Pro-Oberseite: Touch Bar + Touch ID + angedeutete Tastatur.</summary>
        static void Laptop(Graphics g, Bitmap bar, float x, float y, float w, Color accent)
        {
            float barW = w - 150, s = barW / Bar.W, barH = Bar.H * s;
            var deck = new RectangleF(x, y, w, 470);
            using (var br = new LinearGradientBrush(deck, Color.FromArgb(70, 70, 76), Color.FromArgb(34, 34, 38), 90f)) using (var p = Bar.Round(deck, 34)) g.FillPath(br, p);
            using (var pen = new Pen(Color.FromArgb(90, 255, 255, 255), 1.5f)) using (var p = Bar.Round(deck, 34)) g.DrawPath(pen, p);
            // Glow
            using (var path = new GraphicsPath())
            {
                var gr = new RectangleF(x + 40, y + 10, barW + 20, barH + 70);
                path.AddEllipse(gr);
                using (var pb = new PathGradientBrush(path) { CenterColor = Color.FromArgb(70, accent), SurroundColors = new[] { Color.FromArgb(0, accent) } }) g.FillPath(pb, path);
            }
            var slot = new RectangleF(x + 46, y + 40, barW + 12, barH + 12);
            Bar.FillRound(g, Color.Black, slot, 10);
            using (var pen = new Pen(Color.FromArgb(40, 255, 255, 255), 1)) using (var p = Bar.Round(slot, 10)) g.DrawPath(pen, p);
            g.DrawImage(bar, new RectangleF(slot.X + 6, slot.Y + 6, barW, barH));
            // Touch ID
            var tid = new RectangleF(slot.Right + 18, slot.Y, barH + 12, barH + 12);
            Bar.FillRound(g, Color.FromArgb(14, 14, 16), tid, 10);
            using (var pen = new Pen(Color.FromArgb(70, 200, 200, 210), 1.5f)) g.DrawEllipse(pen, tid.X + 10, tid.Y + 10, tid.Width - 20, tid.Height - 20);
            // Tastatur (3 Reihen, ausgeblendet)
            string[][] rows = {
                new[] { "^", "1", "2", "3", "4", "5", "6", "7", "8", "9", "0", "ß", "´", "⌫" },
                new[] { "⇥", "Q", "W", "E", "R", "T", "Z", "U", "I", "O", "P", "Ü", "+", "↩" },
                new[] { "⇪", "A", "S", "D", "F", "G", "H", "J", "K", "L", "Ö", "Ä", "#", "" } };
            float ky = slot.Bottom + 26, kw = (w - 92) / 14.5f, kh = kw * 0.86f;
            var kf = new Font("Segoe UI", kh * 0.28f, GraphicsUnit.Pixel);
            for (int r = 0; r < rows.Length; r++)
            {
                float kx = x + 46;
                for (int i = 0; i < rows[r].Length; i++)
                {
                    float ww = kw - 8;
                    if (r == 0 && i == 13) ww = kw * 1.5f - 8;
                    if (r == 1 && i == 0) ww = kw * 1.5f - 8;
                    if (r == 2 && i == 0) ww = kw * 1.75f - 8;
                    if (r == 1 && i == 13) ww = kw - 8;
                    if (r == 2 && i == 13) continue;
                    var kr = new RectangleF(kx, ky, ww, kh);
                    Bar.FillRound(g, Color.FromArgb(22, 22, 24), kr, 8);
                    Bar.Text(g, rows[r][i], kf, Color.FromArgb(200, 200, 205), kr);
                    kx += ww + 8;
                }
                ky += kh + 8;
            }
            // Ausblenden nach unten
            var fade = new RectangleF(x - 2, y + 290, w + 4, 182);
            using (var br = new LinearGradientBrush(fade, Color.FromArgb(0, 10, 10, 14), Color.FromArgb(255, 8, 8, 12), 90f)) g.FillRectangle(br, fade);
        }

        static Bitmap ModeImage(Mode m, Info info, Bitmap bar)
        {
            const int W = 1920, H = 1080;
            var b = new Bitmap(W, H); var accent = AccentFor(m);
            using (var g = G(b))
            {
                Background(g, W, H, accent);
                Logo(g, 80, 64);
                // Profil-Chips
                if (m != null)
                {
                    float cx = W - 80;
                    foreach (var p in Engine.Profiles.Reverse().Where(p => p.Id != "alles" && p.Modes.Contains(m.Id)))
                    {
                        var f = new Font("Segoe UI", 18, FontStyle.Bold, GraphicsUnit.Pixel); float tw = Bar.Measure(g, p.Name, f) + 36;
                        cx -= tw; var r = new RectangleF(cx, 60, tw, 38);
                        Bar.FillRound(g, Color.FromArgb(50, ProfileColor[p.Id]), r, 19); Bar.StrokeRound(g, ProfileColor[p.Id], r, 19, 1.5f);
                        Bar.Text(g, p.Name, f, Color.White, r); cx -= 12;
                    }
                }
                if (m != null) Bar.Text(g, m.Glyph, Bar.Icon(44), accent, new RectangleF(76, 150, 64, 70));
                Bar.Text(g, info.Title, new Font("Segoe UI", 64, FontStyle.Bold, GraphicsUnit.Pixel), Color.White, new RectangleF(m != null ? 150 : 76, 140, 1100, 90), -1);
                Bar.Text(g, info.Tag, new Font("Segoe UI", 30, GraphicsUnit.Pixel), Color.FromArgb(200, 205, 215), new RectangleF(80, 232, 1100, 50), -1);
                float by = 150;
                foreach (var bl in info.Bullets)
                {
                    g.FillEllipse(Bar.B(accent), 1230, by + 15, 12, 12);
                    Bar.TextWrap(g, bl, new Font("Segoe UI", 24, GraphicsUnit.Pixel), Color.FromArgb(225, 225, 232), new RectangleF(1256, by - 8, 600, 70));
                    by += 66;
                }
                Laptop(g, bar, 80, 360, W - 160, accent);
                // Detail-Ausschnitt in Originalgröße
                Bar.Text(g, L.T("Touch Bar · Originalgröße (Ausschnitt)"), new Font("Segoe UI", 18, GraphicsUnit.Pixel), Color.FromArgb(150, 150, 160), new RectangleF(80, 856, 800, 28), -1);
                var crop = new Rectangle(0, 0, 1760, Bar.H);
                var dst = new RectangleF(80, 896, 1760, Bar.H);
                Bar.FillRound(g, Color.Black, new RectangleF(dst.X - 8, dst.Y - 8, dst.Width + 16, dst.Height + 16), 10);
                g.DrawImage(bar, dst, crop, GraphicsUnit.Pixel);
                Bar.Text(g, L.T("BarX – die Touch Bar für Windows auf dem MacBook Pro"), new Font("Segoe UI", 18, GraphicsUnit.Pixel), Color.FromArgb(120, 120, 130), new RectangleF(80, 1000, 1760, 40), 1);
            }
            return b;
        }

        static Bitmap ProfileImage(Profile p, List<KeyValuePair<Mode, Bitmap>> modes)
        {
            const int W = 1920; float rowH = 82; int H = (int)(300 + modes.Count * rowH + 80);
            var b = new Bitmap(W, H); var accent = ProfileColor[p.Id];
            using (var g = G(b))
            {
                Background(g, W, H, accent);
                Logo(g, 80, 64);
                Bar.Text(g, p.Glyph, Bar.Icon(48), accent, new RectangleF(76, 140, 70, 80));
                Bar.Text(g, L.T("Profil ") + p.Name, new Font("Segoe UI", 64, FontStyle.Bold, GraphicsUnit.Pixel), Color.White, new RectangleF(154, 134, 1400, 90), -1);
                Bar.Text(g, p.Desc + " – " + modes.Count + L.T(" Modi"), new Font("Segoe UI", 28, GraphicsUnit.Pixel), Color.FromArgb(200, 205, 215), new RectangleF(80, 226, 1700, 46), -1);
                float y = 300, bw = W - 160 - 380, s = bw / Bar.W, bh = Bar.H * s;
                foreach (var kv in modes)
                {
                    Info info; Text.TryGetValue(kv.Key.Id, out info);
                    Bar.Text(g, kv.Key.Glyph, Bar.Icon(26), accent, new RectangleF(80, y, 40, rowH - 14));
                    Bar.Text(g, info != null ? info.Title : kv.Key.Name, new Font("Segoe UI", 22, FontStyle.Bold, GraphicsUnit.Pixel), Color.White, new RectangleF(124, y + 2, 340, 34), -1);
                    if (info != null) Bar.Text(g, info.Tag, new Font("Segoe UI", 14, GraphicsUnit.Pixel), Color.FromArgb(160, 165, 175), new RectangleF(124, y + 34, 340, 26), -1);
                    var slot = new RectangleF(W - 80 - bw - 12, y + (rowH - 14 - bh - 12) / 2, bw + 12, bh + 12);
                    Bar.FillRound(g, Color.Black, slot, 8);
                    using (var pen = new Pen(Color.FromArgb(50, accent), 1)) using (var pa = Bar.Round(slot, 8)) g.DrawPath(pen, pa);
                    g.DrawImage(kv.Value, new RectangleF(slot.X + 6, slot.Y + 6, bw, bh));
                    y += rowH;
                }
            }
            return b;
        }

        static Bitmap Cover(Dictionary<string, Bitmap> shots)
        {
            const int W = 1920, H = 1080;
            var b = new Bitmap(W, H);
            using (var g = G(b))
            {
                Background(g, W, H, Bar.Purple);
                Logo(g, 80, 70, 2.2f);
                Bar.Text(g, L.T("Die Touch Bar für Windows."), new Font("Segoe UI", 60, FontStyle.Bold, GraphicsUnit.Pixel), Color.White, new RectangleF(80, 160, 1760, 84), -1);
                Bar.Text(g, L.T("29 Modi für Studium, Business, Office, Marketing und Fun – auf dem MacBook Pro mit Boot Camp."), new Font("Segoe UI", 28, GraphicsUnit.Pixel), Color.FromArgb(200, 205, 215), new RectangleF(80, 246, 1760, 46), -1);
                Laptop(g, shots["feuerwerk"], 80, 320, W - 160, Bar.Orange);
                var ps = Engine.Profiles.Where(p => p.Id != "alles").ToArray();
                float cw = (W - 160 - 4 * 20) / 5f;
                for (int i = 0; i < ps.Length; i++)
                {
                    var r = new RectangleF(80 + i * (cw + 20), 820, cw, 200); var c = ProfileColor[ps[i].Id];
                    Bar.FillRound(g, Color.FromArgb(200, 22, 22, 28), r, 18); Bar.StrokeRound(g, Bar.Alpha(c, 0.8f), r, 18, 2);
                    Bar.Text(g, ps[i].Glyph, Bar.Icon(28), c, new RectangleF(r.X + 18, r.Y + 16, 40, 40));
                    Bar.Text(g, ps[i].Name, new Font("Segoe UI", 24, FontStyle.Bold, GraphicsUnit.Pixel), Color.White, new RectangleF(r.X + 62, r.Y + 16, r.Width - 70, 40), -1);
                    Bar.TextWrap(g, string.Join(" · ", ps[i].Modes.Take(7).Select(id => { Info inf; return Text.TryGetValue(id, out inf) ? inf.Title : id; })), new Font("Segoe UI", 16, GraphicsUnit.Pixel), Color.FromArgb(180, 185, 195), new RectangleF(r.X + 18, r.Y + 64, r.Width - 36, 124));
                }
            }
            return b;
        }
    }
}
