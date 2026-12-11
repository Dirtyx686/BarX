using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace BarX
{
    /// <summary>Bild-Anleitung: so wird BarX unter Windows eingerichtet und eingestellt (mit den echten BarX-Fenstern).</summary>
    public static class SetupPhotos
    {
        static readonly Color Acc = Color.FromArgb(10, 132, 255);

        public static void Run(string outDir)
        {
            Directory.CreateDirectory(outDir);
            var steps = new List<Action<string>> {
                d => Step(d, 1, "BarX-Setup.exe starten", new[] { "Doppelklick auf BarX-Setup.exe", L.T("Kein Installieren von .NET oder Treibern vorab nötig – alles steckt in der einen Datei"), L.T("Eine ältere, laufende BarX wird automatisch beendet") }, Explorer()),
                d => Step(d, 2, L.T("„Alles einrichten“ klicken"), new[] { L.T("Die Checkliste zeigt, was noch fehlt"), L.T("Ein Klick installiert BarX, schaltet den Testmodus ein und lädt den Touch-Bar-Treiber"), L.T("Windows fragt einmal nach Administratorrechten → „Ja“") }, Capture(new SetupForm(Demo(false), null))),
                d => Step(d, 3, L.T("Fertig – alles grün"), new[] { L.T("Touch Bar ist als Display aktiv"), L.T("Falls nötig: „Jetzt neu starten“ (bleibt die Leiste schwarz, ein zweites Mal)"), L.T("Startmenü-Eintrag, Desktop-Verknüpfung und Autostart sind angelegt") }, Capture(new SetupForm(Demo(true), L.T("Treiber installiert und aktiv!")))),
                d => Step(d, 4, L.T("Profil wählen"), new[] { L.T("Beim ersten Start: Wofür nutzt du die Touch Bar?"), L.T("Das Profil bestimmt, welche Modi erscheinen"), L.T("Jederzeit änderbar – auf der Leiste oder im Menü") }, Capture(new ProfileForm("studium"))),
                d => Step(d, 5, L.T("BarX im Infobereich"), new[] { L.T("BarX läuft unsichtbar im Hintergrund – Symbol unten rechts"), L.T("Rechtsklick öffnet das Menü: Profil, Modus, Helligkeit, Automatik"), L.T("Doppelklick öffnet die Vorschau") }, TrayMenu(-1)),
                d => Step(d, 6, L.T("Helligkeit & Schärfe"), new[] { L.T("Touch-Bar-Helligkeit: Normal, Hell oder Maximal"), L.T("„Scharfe Schrift“ für knackige Texte auf dem OLED"), L.T("Touch spiegeln, falls links/rechts vertauscht") }, TrayMenu(4)),
                d => Step(d, 7, L.T("Vorschaufenster"), new[] { L.T("Zeigt exakt, was auf der Touch Bar ist"), L.T("Maus = Finger – auch ohne Treiber zum Ausprobieren"), L.T("Statuszeile: Verbindung, Touch, Profil") }, Preview()),
                d => Step(d, 8, L.T("Eigene Inhalte eintragen"), new[] { L.T("Menü → „Einstellungen bearbeiten …“"), L.T("Textbausteine, Zitate, Termine, Deadlines, Projekte, Kurse, Ort"), L.T("Speichern → „Einstellungen neu laden“") }, Editor()),
                d => Step(d, 9, L.T("Zurück zum Original"), new[] { L.T("Menü → „Treiber entfernen (zurück zu F-Tasten)“"), L.T("Nach dem Neustart: wieder die normalen Boot-Camp-F-Tasten"), L.T("Testmodus optional aus: bcdedit /set testsigning off") }, TrayMenu(9)),
            };
            foreach (var st in steps) { try { st(outDir); } catch (Exception ex) { File.AppendAllText(Path.Combine(outDir, "fehler.txt"), ex + "\r\n"); } }
            try { Overview(outDir); } catch { }
        }

        /// <summary>Nur die Neuerungen von Beta V2.</summary>
        public static void RunV2(string outDir)
        {
            Directory.CreateDirectory(outDir);
            var pages = new List<Action<string>> {
                d => DeviceOverview(d),
                d => Step(d, 0, L.T("Erkennt dein MacBook"), new[] { L.T("T2 (2018–2020): Touch-Bar-Treiber mit Testmodus"), L.T("Checkliste zeigt nur, was dein Gerät braucht"), L.T("Ein Klick auf „Alles einrichten“") }, Capture(new SetupForm(DemoV2(2, false), null)), "V2_02_Einrichtung_T2.png", L.T("Beta V2 · MacBook Pro mit T2"), "T2"),
                d => Step(d, 0, L.T("T2 – fertig eingerichtet"), new[] { L.T("Treiber installiert und der Touch Bar zugewiesen"), L.T("Testmodus aktiv, Secure Boot aus"), L.T("Danach einmal neu starten") }, Capture(new SetupForm(DemoV2(2, true), L.T("Treiber installiert und aktiv!"))), "V2_03_Einrichtung_T2_fertig.png", L.T("Beta V2 · MacBook Pro mit T2"), "T2"),
                d => Step(d, 0, L.T("T1 – zuerst ohne Testmodus"), new[] { L.T("MacBook Pro 2016/17: BarX versucht zuerst den Windows-Standardtreiber (WinUSB)"), L.T("Kein Testmodus, Secure Boot darf an bleiben"), L.T("Klappt das nicht: automatische Ausweichlösung mit Testmodus") }, Capture(new SetupForm(DemoV2(1, false), null)), "V2_04_Einrichtung_T1.png", L.T("Beta V2 · MacBook Pro mit T1 (experimentell)"), "T1"),
                d => Step(d, 0, L.T("T1 – ohne Testmodus aktiv"), new[] { L.T("Touch Bar läuft über WinUSB"), L.T("Kein Wasserzeichen, Anti-Cheat-Spiele laufen"), L.T("Ungetestet – Rückmeldungen willkommen") }, Capture(new SetupForm(DemoV2(1, true), L.T("Touch Bar aktiv – ganz ohne Testmodus!"))), "V2_05_Einrichtung_T1_fertig.png", L.T("Beta V2 · MacBook Pro mit T1 (experimentell)"), "T1"),
                d => Step(d, 0, L.T("Ohne Touch Bar"), new[] { L.T("Kein Treiber, kein Testmodus, keine Admin-Abfrage"), L.T("BarX läuft im Vorschaufenster – ideal zum Ausprobieren und Präsentieren"), L.T("Alle 29 Modi mit der Maus bedienbar") }, Capture(new SetupForm(DemoV2(0, false), null)), "V2_06_Ohne_Touch_Bar.png", L.T("Beta V2 · jeder Windows-PC"), "PC"),
                d => Step(d, 0, L.T("Neues Menü"), new[] { L.T("„Touch-Bar-Treiber neu zuweisen“, falls die Leiste schwarz bleibt"), L.T("„Touch Bar einrichten“ öffnet die Checkliste"), L.T("Versionsanzeige „BarX Beta V2“") }, TrayMenu(10, MenuV2), "V2_07_Menue.png", L.T("Beta V2 · Infobereich der Taskleiste"), L.T("Menü")),
                d => Step(d, 0, L.T("F-Tasten per esc"), new[] { L.T("esc lange drücken: F1–F12, Lautstärke, Play/Pause"), L.T("esc kurz tippen: zurück"), L.T("Zusätzlich zur Fn-Taste") }, FnShot(), "V2_08_esc_lang_F-Tasten.png", L.T("Beta V2 · Bedienung"), "esc"),
            };
            foreach (var p in pages) { try { p(outDir); } catch (Exception ex) { File.AppendAllText(Path.Combine(outDir, "fehler.txt"), ex + "\r\n"); } }
        }

        /// <summary>Nur die Neuerungen von Beta V4.</summary>
        public static void RunV4(string outDir)
        {
            Directory.CreateDirectory(outDir);
            var pages = new List<Action<string>> {
                d => Step(d, 0, L.T("24 Sprachen der EU"), new[] { L.T("Alle Amtssprachen der EU – von Bulgarisch bis Schwedisch"), L.T("Startet in der Sprache von Windows"), L.T("Umschalten: Rechtsklick → „Sprache / Language“") },
                        LangCollage(), "V4_01_24_Sprachen.png", L.T("Beta V4 · Sprache"), "24"),
                d => Step(d, 0, L.T("API-Schlüssel geschützt"), new[] { L.T("Verschlüsselt mit Windows DPAPI – nur dein Windows-Konto kann ihn lesen"), L.T("Alter Klartext wird automatisch umgewandelt, auch in Sicherungen"), L.T("Eingabe im Menü: „KI-Schlüssel (API-Key) eingeben …“") },
                        KeyShot(), "V4_02_API-Schluessel.png", L.T("Beta V4 · Sicherheit"), "🔒"),
            };
            foreach (var p in pages) { try { p(outDir); } catch (Exception ex) { File.AppendAllText(Path.Combine(outDir, "fehler.txt"), ex + "\r\n"); } }
        }

        /// <summary>Vier Leisten in verschiedenen Sprachen untereinander.</summary>
        static Bitmap LangCollage()
        {
            var codes = new[] { "fr", "pl", "el", "sv" };
            var shots = new List<Bitmap>();
            string old = L.Code;
            try
            {
                foreach (var c in codes) { L.Code = c; shots.Add(BarShot("fokus", 0, L.NativeName(c), false, true)); }
            }
            finally { L.Code = old; }
            int w = shots.Max(b => b.Width), h = shots.Sum(b => b.Height) + 12 * (shots.Count - 1);
            var bmp = new Bitmap(w, h);
            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent); int y = 0;
                foreach (var b in shots) { g.DrawImage(b, 0, y, b.Width, b.Height); y += b.Height + 12; b.Dispose(); }
            }
            return bmp;
        }

        static Bitmap KeyShot()
        {
            TextBox box;
            var f = KeyDialog.Build(false, out box);
            box.Text = "sk-ant-api03-xxxxxxxxxxxxxxxx";
            return Capture(f);
        }

        /// <summary>Nur die Neuerungen von Beta V3.</summary>
        public static void RunV3(string outDir)
        {
            Directory.CreateDirectory(outDir);
            var menu = new List<string>(MenuV2);
            int ei = menu.IndexOf(L.T("Einstellungen bearbeiten …")); if (ei < 0) ei = menu.Count - 3;
            menu.Insert(ei, "Sprache / Language  ›");
            for (int i = 0; i < menu.Count; i++) if (menu[i] == "BarX Beta V2") menu[i] = "BarX Beta V3";
            var pages = new List<Action<string>> {
                d => Step(d, 0, L.T("Klare Fehlermeldungen"), new[] { L.T("Testmodus, Treiber und Zuweisung werden einzeln geprüft"), L.T("Zeigt den Grund statt „Fertig“"), L.T("„Erneut versuchen“ mit einem Klick") },
                        Capture(new SetupForm(DemoV2(2, false), L.T("Windows-Testmodus konnte nicht eingeschaltet werden (Secure Boot aus?).") + "\n" + L.T("bcdedit meldet Fehler ") + "1\nDetails: C:\\ProgramData\\BarX\\installation.log", true)),
                        "V3_01_Fehlermeldungen.png", L.T("Beta V3 · Einrichtung"), "!"),
                d => Step(d, 0, L.T("KI-Text: erst prüfen, dann einfügen"), new[] { L.T("Ergebnis wird bereitgehalten"), L.T("Einfügen, Kopieren oder Verwerfen"), L.T("Warnung, wenn inzwischen ein anderes Fenster aktiv ist") },
                        BarShot("ki", 2, L.T("KI-Ergebnis wartet – eingefügt wird erst nach einem Tipp"), false), "V3_02_KI-Ergebnis.png", L.T("Beta V3 · KI-Text"), L.T("KI")),
                d => Step(d, 0, L.T("Deutsch und Englisch"), new[] { L.T("Startet in der Sprache von Windows"), L.T("Umschalten: Rechtsklick → „Sprache / Language“"), L.T("Leiste, Menüs, Assistent und Meldungen") },
                        TrayMenu(ei, menu.ToArray()), "V3_03_Sprache.png", L.T("Beta V3 · Infobereich der Taskleiste"), "DE/EN"),
                d => Step(d, 0, L.T("BarX auf Englisch"), new[] { L.T("Alle 29 Modi übersetzt"), L.T("Englische Anleitung: GUIDE_EN.md"), L.T("Vorstellungsbilder in beiden Sprachen") },
                        BarShot("fokus", 0, "Long-press esc → F-keys  ·  tap esc → back", true), "V3_04_Englisch.png", L.T("Beta V3 · Sprache"), "EN"),
                d => Step(d, 0, L.T("Sicher gespeichert"), new[] { L.T("Einstellungen mit Sicherung – kaputte Datei wird nie überschrieben"), L.T("Speicherfehler werden sofort angezeigt"), L.T("Zeiterfassung misst mit der Systemuhr – Standby zählt nicht") },
                        BarShot("zeiterfassung", 0, L.T("Projekt antippen – Zeit läuft."), false), "V3_05_Sicher_gespeichert.png", L.T("Beta V3 · Zuverlässigkeit"), "✓"),
            };
            foreach (var p in pages) { try { p(outDir); } catch (Exception ex) { File.AppendAllText(Path.Combine(outDir, "fehler.txt"), ex + "\r\n"); } }
        }

        /// <summary>Vorschaufenster mit einem Modus im Demo-Zustand; en = Englisch nur für dieses Bild.</summary>
        static Bitmap BarShot(string id, int variant, string status, bool en) { return BarShot(id, variant, status, en, false); }

        static Bitmap BarShot(string id, int variant, string status, bool en, bool keepLang)
        {
            string old = L.Code; if (en && !keepLang) L.En = true;
            try
            {
                var s = Settings.Defaults().NoSave(); s.Profile = "alles";
                var e = new Engine(s); e.TimeOffset = 100000;
                var m = e.Find(id); e.ShowForPhoto(m); m.Demo(variant); e.RenderOnly();
                var f = new PreviewForm(e);
                f.SetStatus(status);
                f.ClientSize = new Size(1400, 1400 * Bar.H / Bar.W + 30);
                return Capture(f);
            }
            finally { L.Code = old; }
        }

        static Setup.State DemoV2(int model, bool done)
        {
            var st = new Setup.State { Model = model, Installed = done, Autostart = done, TouchBarFound = model != 0 };
            if (model == 2) { st.TestSigning = true; st.SecureBoot = 0; st.DriverInStore = done; st.DisplayReady = done; }
            if (model == 1) { st.TestSigning = false; st.SecureBoot = 1; st.WinUsbReady = done; st.WinUsbWorks = done; st.DisplayReady = done; }
            return st;
        }

        static Bitmap FnShot()
        {
            var s = Settings.Defaults().NoSave(); s.Profile = "alles";
            var e = new Engine(s); e.TimeOffset = 100000;
            var m = e.Find("fokus"); e.ShowForPhoto(m); m.Demo(0); e.Fn = true; e.RenderOnly(); e.Fn = false;
            var f = new PreviewForm(e);
            f.SetStatus(L.T("esc lange drücken → F-Tasten  ·  esc kurz tippen → zurück"));
            f.ClientSize = new Size(1400, 1400 * Bar.H / Bar.W + 30);
            return Capture(f);
        }

        static void DeviceOverview(string dir)
        {
            const int W = 1920, H = 1080;
            using (var b = new Bitmap(W, H))
            {
                using (var g = G(b))
                {
                    using (var br = new LinearGradientBrush(new Rectangle(0, 0, W, H), Color.FromArgb(18, 20, 30), Color.FromArgb(6, 6, 10), 90f)) g.FillRectangle(br, 0, 0, W, H);
                    Logo(g, 80, 64);
                    TextOut(g, L.T("Neu in Beta V2"), 20, FontStyle.Regular, Color.FromArgb(120, 220, 160), new RectangleF(W - 480, 60, 400, 34), 1);
                    TextOut(g, L.T("BarX erkennt dein Gerät"), 58, FontStyle.Bold, Color.White, new RectangleF(80, 150, 1760, 90), -1);
                    TextOut(g, L.T("… und richtet nur das ein, was es wirklich braucht."), 28, FontStyle.Regular, Color.FromArgb(200, 205, 215), new RectangleF(80, 240, 1760, 50), -1);
                    var cards = new[] {
                        new { Badge = "T2", Title = L.T("MacBook Pro 2018–2020"), Lines = new[] { L.T("Touch-Bar-Treiber (im Setup enthalten)"), L.T("Windows-Testmodus nötig"), L.T("Secure Boot aus") }, Col = Color.FromArgb(10, 132, 255), Tag = "getestet" },
                        new { Badge = "T1", Title = L.T("MacBook Pro 2016/17"), Lines = new[] { L.T("Zuerst ohne Testmodus (WinUSB)"), L.T("Ausweichlösung: Treiber + Testmodus"), L.T("automatisch, falls nötig") }, Col = Color.FromArgb(255, 170, 40), Tag = "experimentell" },
                        new { Badge = "PC", Title = L.T("Ohne Touch Bar"), Lines = new[] { L.T("Kein Treiber, kein Testmodus"), L.T("Vorschaufenster statt Leiste"), L.T("alle Modi mit der Maus") }, Col = Color.FromArgb(48, 190, 110), Tag = L.T("jeder Windows-PC") } };
                    float cw = (W - 160 - 2 * 40) / 3f;
                    for (int i = 0; i < 3; i++)
                    {
                        var c = cards[i]; var r = new RectangleF(80 + i * (cw + 40), 340, cw, 520);
                        Bar.FillRound(g, Color.FromArgb(28, 30, 40), r, 24); Bar.StrokeRound(g, Color.FromArgb(160, c.Col), r, 24, 2);
                        Bar.FillRound(g, c.Col, new RectangleF(r.X + 40, r.Y + 40, 120, 64), 32);
                        TextOut(g, c.Badge, 32, FontStyle.Bold, Color.White, new RectangleF(r.X + 40, r.Y + 40, 120, 64), 0);
                        Bar.FillRound(g, Color.FromArgb(50, c.Col), new RectangleF(r.Right - 230, r.Y + 52, 190, 40), 20);
                        TextOut(g, c.Tag, 17, FontStyle.Bold, Color.White, new RectangleF(r.Right - 230, r.Y + 52, 190, 40), 0);
                        TextOut(g, c.Title, 34, FontStyle.Bold, Color.White, new RectangleF(r.X + 40, r.Y + 140, cw - 80, 54), -1);
                        float y = r.Y + 230;
                        foreach (var l in c.Lines)
                        {
                            g.FillEllipse(B(c.Col), r.X + 44, y + 13, 12, 12);
                            g.DrawString(L.T(l), new Font("Segoe UI", 25, GraphicsUnit.Pixel), B(Color.FromArgb(215, 220, 230)), new RectangleF(r.X + 70, y, cw - 110, 90));
                            y += 86;
                        }
                    }
                    TextOut(g, L.T("Ganz ohne Testmodus auf T2 ginge es nur mit einem offiziell von Microsoft signierten Treiber – geplant für später."), 20, FontStyle.Regular, Color.FromArgb(150, 155, 170), new RectangleF(80, 900, 1760, 40), -1);
                }
                b.Save(Path.Combine(dir, "V2_01_Geraeteerkennung.png"), ImageFormat.Png);
            }
        }

        static Setup.State Demo(bool done)
        {
            return new Setup.State { Model = 2, Installed = done, Autostart = done, TestSigning = true, SecureBoot = 0, DriverInStore = done, TouchBarFound = true, DisplayReady = done };
        }

        // ------------------------------------------------------------ Fenster abfotografieren
        static Bitmap Capture(Form f)
        {
            using (f)
            {
                string title = f.Text;
                f.FormBorderStyle = FormBorderStyle.None; f.StartPosition = FormStartPosition.Manual; f.Location = new Point(-6000, -6000);
                f.ShowInTaskbar = false; f.TopMost = false; f.Opacity = 1;
                f.Show(); Application.DoEvents();
                var content = new Bitmap(f.ClientSize.Width, f.ClientSize.Height);
                f.DrawToBitmap(content, new Rectangle(Point.Empty, f.ClientSize));
                f.Hide();
                return Frame(content, title, true);
            }
        }

        /// <summary>Windows-11-artiger Fensterrahmen (dunkel) um einen Inhalt.</summary>
        static Bitmap Frame(Bitmap content, string title, bool dark, bool controls = true)
        {
            int tb = 34, w = content.Width, h = content.Height + tb;
            var b = new Bitmap(w, h);
            using (var g = G(b))
            {
                var bg = dark ? Color.FromArgb(32, 32, 34) : Color.FromArgb(243, 243, 243);
                var fg = dark ? Color.FromArgb(230, 230, 235) : Color.FromArgb(30, 30, 30);
                g.Clear(bg);
                using (var ico = TrayApp.MakeIcon()) g.DrawIcon(ico, new Rectangle(10, 9, 16, 16));
                TextOut(g, title, 12.5f, FontStyle.Regular, fg, new RectangleF(34, 0, w - 180, tb), -1);
                if (controls)
                {
                    TextOut(g, "—", 11, FontStyle.Regular, fg, new RectangleF(w - 138, 0, 46, tb), 0);
                    TextOut(g, "☐", 12, FontStyle.Regular, fg, new RectangleF(w - 92, 0, 46, tb), 0);
                    TextOut(g, "✕", 12, FontStyle.Regular, fg, new RectangleF(w - 46, 0, 46, tb), 0);
                }
                g.DrawImage(content, 0, tb, content.Width, content.Height);
            }
            content.Dispose();
            return b;
        }

        static Bitmap Preview()
        {
            var s = Settings.Defaults().NoSave(); s.Profile = "studium";
            var e = new Engine(s); e.TimeOffset = 100000;
            var m = e.Find("fokus"); e.ShowForPhoto(m); m.Demo(0); e.RenderOnly();
            var f = new PreviewForm(e);
            f.SetStatus(L.T("Touch Bar verbunden  ·  Touch aktiv (11 Finger)  ·  Profil: Studium"));
            f.ClientSize = new Size(1400, 1400 * Bar.H / Bar.W + 30);
            return Capture(f);
        }

        // ------------------------------------------------------------ gezeichnete Szenen
        static Bitmap Explorer()
        {
            int w = 980, h = 430;
            var c = new Bitmap(w, h);
            using (var g = G(c))
            {
                g.Clear(Color.FromArgb(25, 25, 27));
                g.FillRectangle(B(Color.FromArgb(32, 32, 34)), 0, 0, w, 50);
                Bar.FillRound(g, Color.FromArgb(45, 45, 48), new RectangleF(110, 10, 560, 30), 6);
                TextOut(g, L.T("›  Desktop  ›  BarX"), 13, FontStyle.Regular, Color.Gainsboro, new RectangleF(124, 10, 540, 30), -1);
                Bar.FillRound(g, Color.FromArgb(45, 45, 48), new RectangleF(690, 10, 270, 30), 6);
                TextOut(g, L.T("BarX durchsuchen"), 12, FontStyle.Regular, Color.Gray, new RectangleF(704, 10, 250, 30), -1);
                TextOut(g, L.T("Name"), 12, FontStyle.Regular, Color.Silver, new RectangleF(60, 64, 300, 24), -1);
                TextOut(g, L.T("Typ"), 12, FontStyle.Regular, Color.Silver, new RectangleF(560, 64, 200, 24), -1);
                TextOut(g, L.T("Größe"), 12, FontStyle.Regular, Color.Silver, new RectangleF(820, 64, 120, 24), -1);
                var rows = new[] { new[] { "📁", "src", L.T("Dateiordner"), "" }, new[] { "📁", L.T("Vorstellung"), L.T("Dateiordner"), "" }, new[] { "📄", "ANLEITUNG.md", L.T("Markdown-Datei"), L.T("8 KB") }, new[] { "", "BarX-Fotos.exe", L.T("Anwendung"), L.T("290 KB") }, new[] { "", "BarX-Setup.exe", L.T("Anwendung"), L.T("290 KB") } };
                float y = 96;
                for (int i = 0; i < rows.Length; i++)
                {
                    bool sel = i == 4;
                    if (sel) { Bar.FillRound(g, Color.FromArgb(48, 70, 110), new RectangleF(16, y, w - 32, 40), 6); Bar.StrokeRound(g, Color.FromArgb(90, 140, 220), new RectangleF(16, y, w - 32, 40), 6, 1.5f); }
                    if (rows[i][0] == "") using (var ico = TrayApp.MakeIcon()) g.DrawIcon(ico, new Rectangle(26, (int)y + 8, 24, 24));
                    else TextOut(g, rows[i][0], 15, FontStyle.Regular, Color.Gold, new RectangleF(24, y, 30, 40), 0, true);
                    TextOut(g, rows[i][1], 14, sel ? FontStyle.Bold : FontStyle.Regular, Color.White, new RectangleF(60, y, 480, 40), -1);
                    TextOut(g, rows[i][2], 13, FontStyle.Regular, Color.Silver, new RectangleF(560, y, 240, 40), -1);
                    TextOut(g, rows[i][3], 13, FontStyle.Regular, Color.Silver, new RectangleF(820, y, 120, 40), -1);
                    y += 48;
                }
                // Mauszeiger + Hinweis
                DrawCursor(g, 300, y - 26);
                Bar.FillRound(g, Acc, new RectangleF(340, y + 6, 190, 36), 18);
                TextOut(g, L.T("Doppelklick"), 14, FontStyle.Bold, Color.White, new RectangleF(340, y + 6, 190, 36), 0);
            }
            return Frame(c, "BarX", true);
        }

        static void DrawCursor(Graphics g, float x, float y)
        {
            var pts = new[] { new PointF(x, y), new PointF(x, y + 30), new PointF(x + 8, y + 23), new PointF(x + 14, y + 36), new PointF(x + 19, y + 34), new PointF(x + 13, y + 21), new PointF(x + 23, y + 21) };
            g.FillPolygon(Brushes.White, pts); using (var p = new Pen(Color.Black, 1.5f)) g.DrawPolygon(p, pts);
        }

        static string[] MenuItems = { L.T("Vorschau anzeigen"), L.T("Profil  ›"), L.T("Modus  ›"), "—", L.T("Touch-Bar-Helligkeit  ›"), L.T("✓ Automatisch: Präsentation"), L.T("✓ Automatisch: Meeting"), L.T("Touch spiegeln (falls links/rechts vertauscht)"), L.T("✓ Mit Windows starten"), L.T("Treiber entfernen (zurück zu F-Tasten) …"), L.T("Touch Bar einrichten …"), L.T("Einstellungen bearbeiten …"), L.T("Einstellungen neu laden"), "—", L.T("Beenden") };
        static readonly string[] MenuV2 = { L.T("Vorschau anzeigen"), L.T("Profil  ›"), L.T("Modus  ›"), "—", L.T("Touch-Bar-Helligkeit  ›"), L.T("✓ Automatisch: Präsentation"), L.T("✓ Automatisch: Meeting"), L.T("Touch spiegeln (falls links/rechts vertauscht)"), L.T("✓ Mit Windows starten"), L.T("Touch Bar einrichten …"), L.T("Touch-Bar-Treiber neu zuweisen …"), L.T("Treiber entfernen (zurück zu F-Tasten) …"), L.T("Einstellungen bearbeiten …"), L.T("Einstellungen neu laden"), "—", L.T("BarX Beta V2"), L.T("Beenden") };

        /// <summary>Taskleisten-Ausschnitt mit BarX-Symbol und geöffnetem Kontextmenü.</summary>
        static Bitmap TrayMenu(int highlight) { return TrayMenu(highlight, MenuItems); }
        static Bitmap TrayMenu(int highlight, string[] MenuItems)
        {
            int w = 980, h = 720;
            var c = new Bitmap(w, h);
            using (var g = G(c))
            {
                g.Clear(Color.FromArgb(12, 16, 28));
                using (var br = new LinearGradientBrush(new Rectangle(0, 0, w, h), Color.FromArgb(30, 40, 80), Color.FromArgb(10, 10, 16), 60f)) g.FillRectangle(br, 0, 0, w, h);
                // Menü
                float mw = 440, ih = 34, mh = MenuItems.Sum(i => i == "—" ? 10f : ih) + 12, mx = w - mw - 90, my = h - 60 - mh - 10;
                using (var sh = Bar.Round(new RectangleF(mx + 4, my + 6, mw, mh), 10)) g.FillPath(B(Color.FromArgb(90, 0, 0, 0)), sh);
                Bar.FillRound(g, Color.FromArgb(44, 44, 46), new RectangleF(mx, my, mw, mh), 10);
                Bar.StrokeRound(g, Color.FromArgb(70, 70, 75), new RectangleF(mx, my, mw, mh), 10, 1);
                float y = my + 6;
                for (int i = 0; i < MenuItems.Length; i++)
                {
                    string t = MenuItems[i];
                    if (t == "—") { g.FillRectangle(B(Color.FromArgb(70, 70, 75)), mx + 12, y + 4, mw - 24, 1); y += 10; continue; }
                    if (i == highlight) Bar.FillRound(g, Color.FromArgb(62, 90, 140), new RectangleF(mx + 6, y + 1, mw - 12, ih - 2), 6);
                    bool chk = t.StartsWith("✓ "); if (chk) t = t.Substring(2);
                    if (chk) TextOut(g, "✓", 13, FontStyle.Bold, Color.White, new RectangleF(mx + 12, y, 24, ih), 0);
                    TextOut(g, t, 13.5f, i == highlight ? FontStyle.Bold : FontStyle.Regular, Color.White, new RectangleF(mx + 40, y, mw - 50, ih), -1);
                    y += ih;
                }
                // Untermenü Helligkeit
                if (highlight == 4)
                {
                    float sy = my + 6 + 3 * ih + 10, sx = mx - 290;
                    var subs = new[] { L.T("Normal"), L.T("✓ Hell"), L.T("Maximal"), "—", L.T("✓ Scharfe Schrift (halbfett)") };
                    float sh2 = subs.Sum(i => i == "—" ? 10f : ih) + 12;
                    Bar.FillRound(g, Color.FromArgb(44, 44, 46), new RectangleF(sx, sy, 280, sh2), 10);
                    Bar.StrokeRound(g, Color.FromArgb(70, 70, 75), new RectangleF(sx, sy, 280, sh2), 10, 1);
                    float yy = sy + 6;
                    foreach (var t0 in subs)
                    {
                        string t = t0;
                        if (t == "—") { g.FillRectangle(B(Color.FromArgb(70, 70, 75)), sx + 12, yy + 4, 256, 1); yy += 10; continue; }
                        bool chk = t.StartsWith("✓ "); if (chk) t = t.Substring(2);
                        if (t == L.T("Hell")) Bar.FillRound(g, Color.FromArgb(62, 90, 140), new RectangleF(sx + 6, yy + 1, 268, ih - 2), 6);
                        if (chk) TextOut(g, "✓", 13, FontStyle.Bold, Color.White, new RectangleF(sx + 12, yy, 24, ih), 0);
                        TextOut(g, t, 13.5f, FontStyle.Regular, Color.White, new RectangleF(sx + 40, yy, 230, ih), -1);
                        yy += ih;
                    }
                }
                // Taskleiste
                g.FillRectangle(B(Color.FromArgb(235, 28, 28, 30)), 0, h - 60, w, 60);
                g.FillRectangle(B(Color.FromArgb(60, 60, 64)), 0, h - 60, w, 1);
                float tx = w - 330;
                foreach (var gl in new[] { "⌃", "☁", "🛡" }) { TextOut(g, gl, 15, FontStyle.Regular, Color.Silver, new RectangleF(tx, h - 60, 36, 60), 0, true); tx += 40; }
                Bar.FillRound(g, Color.FromArgb(70, 70, 76), new RectangleF(tx - 4, h - 52, 44, 44), 6);
                Bar.StrokeRound(g, Acc, new RectangleF(tx - 4, h - 52, 44, 44), 6, 2);
                using (var ico = TrayApp.MakeIcon()) g.DrawIcon(ico, new Rectangle((int)tx + 2, h - 46, 32, 32));
                Bar.FillRound(g, Acc, new RectangleF(30, h - 50, 170, 40), 20); TextOut(g, L.T("Rechtsklick  →"), 14, FontStyle.Bold, Color.White, new RectangleF(30, h - 50, 170, 40), 0);
                tx += 56;
                TextOut(g, "📶  🔊  🔋", 14, FontStyle.Regular, Color.Silver, new RectangleF(tx, h - 60, 110, 60), 0, true);
                TextOut(g, DateTime.Now.ToString("HH:mm") + "\n" + DateTime.Now.ToString("dd.MM.yyyy"), 11.5f, FontStyle.Regular, Color.White, new RectangleF(w - 100, h - 60, 96, 60), 0);
            }
            return Frame(c, L.T("Windows – Infobereich der Taskleiste"), true, false);
        }

        static Bitmap Editor()
        {
            int w = 980, h = 560;
            var c = new Bitmap(w, h);
            using (var g = G(c))
            {
                g.Clear(Color.FromArgb(30, 30, 32));
                g.FillRectangle(B(Color.FromArgb(38, 38, 40)), 0, 0, w, 34);
                TextOut(g, L.T("Datei     Bearbeiten     Ansicht"), 12.5f, FontStyle.Regular, Color.Gainsboro, new RectangleF(14, 0, 500, 34), -1);
                var lines = new[] {
                    "{", "  \"Profile\": \"studium\",", "  \"WordGoal\": 1000,", "  \"PomodoroMinutes\": 25,", "  \"City\": \"Berlin\",",
                    "  \"Snippets\": [", "    { \"Label\": \"MfG\", \"Text\": \"Mit freundlichen Grüßen\\n\" },", "    { \"Label\": \"Termin\", \"Text\": \"Passt Ihnen ein kurzer Call …\" }", "  ],",
                    "  \"Deadlines\": [", "    { \"Name\": \"Hausarbeit\", \"Due\": \"2026-11-23 23:59\" }", "  ],",
                    "  \"Projects\": [ \"Kunde A\", \"Kunde B\", \"Intern\" ],", "  \"Stocks\": [ \"AAPL\", \"MSFT\", \"SAP.DE\" ],", "  \"AnthropicKey\": \"\",", "  …" };
                var mono = new Font("Consolas", 16, GraphicsUnit.Pixel);
                float y = 46;
                for (int i = 0; i < lines.Length; i++)
                {
                    g.DrawString(L.T((i + 1).ToString().PadLeft(2)), mono, B(Color.FromArgb(110, 110, 120)), 12, y);
                    float x = 56; string l = lines[i];
                    // einfache Hervorhebung: Schlüssel blau, Werte orange
                    var parts = System.Text.RegularExpressions.Regex.Split(l, "(\"[^\"]*\")");
                    bool afterColon = false;
                    foreach (var p in parts)
                    {
                        if (p.Length == 0) continue;
                        Color col = Color.FromArgb(212, 212, 212);
                        if (p.StartsWith("\"")) col = afterColon ? Color.FromArgb(206, 145, 120) : Color.FromArgb(156, 220, 254);
                        else if (System.Text.RegularExpressions.Regex.IsMatch(p.Trim(), @"^:?\s*\d")) col = Color.FromArgb(181, 206, 168);
                        g.DrawString(L.T(p), mono, B(col), x, y, StringFormat.GenericTypographic);
                        x += g.MeasureString(p, mono, PointF.Empty, StringFormat.GenericTypographic).Width;
                        if (p.Contains(":")) afterColon = true;
                        if (p.Contains(",") || p.Contains("{")) afterColon = p.TrimEnd(' ', '\t').EndsWith(":");
                    }
                    y += 28;
                }
            }
            return Frame(c, "settings.json – Editor", true);
        }

        // ------------------------------------------------------------ Seite zusammensetzen
        static void Step(string dir, int n, string title, string[] bullets, Bitmap shot, string file = null, string kicker = null, string badge = null)
        {
            const int W = 1920, H = 1080;
            using (shot)
            using (var b = new Bitmap(W, H))
            {
                using (var g = G(b))
                {
                    using (var br = new LinearGradientBrush(new Rectangle(0, 0, W, H), Color.FromArgb(18, 20, 30), Color.FromArgb(6, 6, 10), 90f)) g.FillRectangle(br, 0, 0, W, H);
                    using (var path = new GraphicsPath())
                    {
                        path.AddEllipse(W * 0.35f, -H * 0.2f, W * 0.9f, H * 1.3f);
                        using (var pb = new PathGradientBrush(path) { CenterColor = Color.FromArgb(55, Acc), SurroundColors = new[] { Color.FromArgb(0, Acc) } }) g.FillPath(pb, path);
                    }
                    Logo(g, 80, 64);
                    TextOut(g, file != null ? (file.StartsWith("V4") ? L.T("Neu in Beta V4") : file.StartsWith("V3") ? L.T("Neu in Beta V3") : L.T("Neu in Beta V2")) : L.T("Einrichtung in Windows"), 20, FontStyle.Regular, file != null ? Color.FromArgb(120, 220, 160) : Color.FromArgb(160, 170, 190), new RectangleF(W - 480, 60, 400, 34), 1);
                    // Schritt-Nummer bzw. Abzeichen
                    if (badge != null)
                    {
                        Bar.FillRound(g, Color.FromArgb(48, 170, 100), new RectangleF(80, 180, 150, 64), 32);
                        TextOut(g, badge, 30, FontStyle.Bold, Color.White, new RectangleF(80, 180, 150, 64), 0);
                    }
                    else
                    {
                        g.FillEllipse(B(Acc), 80, 170, 84, 84);
                        TextOut(g, n.ToString(), 42, FontStyle.Bold, Color.White, new RectangleF(80, 170, 84, 84), 0);
                    }
                    TextOut(g, kicker ?? (L.T("Schritt ") + n + L.T(" von 9")), 20, FontStyle.Regular, Color.FromArgb(150, 160, 180), new RectangleF(80, 270, 520, 30), -1);
                    var tf = new Font("Segoe UI", 50, FontStyle.Bold, GraphicsUnit.Pixel);
                    g.DrawString(L.T(title), tf, Brushes.White, new RectangleF(76, 304, 600, 200));
                    float y = 500;
                    foreach (var bl in bullets)
                    {
                        g.FillEllipse(B(Acc), 84, y + 12, 12, 12);
                        g.DrawString(L.T(bl), new Font("Segoe UI", 24, GraphicsUnit.Pixel), B(Color.FromArgb(220, 224, 232)), new RectangleF(110, y, 560, 120));
                        y += 110;
                    }
                    // Screenshot rechts mit Schatten (sehr breite Fenster: unten in voller Breite + Lupe)
                    bool wide = shot.Width > shot.Height * 5;
                    float maxW = wide ? 1760 : 1100, maxH = wide ? 200 : 820, sc = Math.Min(wide ? 2f : 1.25f, Math.Min(maxW / shot.Width, maxH / shot.Height));
                    float sw = shot.Width * sc, shh = shot.Height * sc, sx = wide ? 80 + (maxW - sw) / 2 : 720 + (maxW - sw) / 2, sy = wide ? 850 : 150 + (maxH - shh) / 2;
                    if (wide)
                    {
                        float z = 2.2f; var src = new RectangleF(0, 0, Math.Min(shot.Width, 1100 / z), shot.Height);
                        var dstR = new RectangleF(720, 260, src.Width * z, src.Height * z);
                        for (int i = 18; i > 0; i -= 3) using (var p = Bar.Round(new RectangleF(dstR.X - i + 6, dstR.Y - i + 14, dstR.Width + 2 * i, dstR.Height + 2 * i), 14 + i)) g.FillPath(B(Color.FromArgb(10, 0, 0, 0)), p);
                        using (var clip = Bar.Round(dstR, 10)) { g.SetClip(clip); g.DrawImage(shot, dstR, src, GraphicsUnit.Pixel); g.ResetClip(); using (var pen = new Pen(Color.FromArgb(120, Acc), 2)) g.DrawPath(pen, clip); }
                        TextOut(g, L.T("Ausschnitt vergrößert"), 18, FontStyle.Regular, Color.FromArgb(150, 160, 180), new RectangleF(720, dstR.Bottom + 10, 400, 30), -1);
                        TextOut(g, L.T("Ganzes Fenster"), 18, FontStyle.Regular, Color.FromArgb(150, 160, 180), new RectangleF(80, sy - 36, 400, 30), -1);
                    }
                    for (int i = 18; i > 0; i -= 3) using (var p = Bar.Round(new RectangleF(sx - i + 6, sy - i + 14, sw + 2 * i, shh + 2 * i), 14 + i)) g.FillPath(B(Color.FromArgb(10, 0, 0, 0)), p);
                    using (var clip = Bar.Round(new RectangleF(sx, sy, sw, shh), 10))
                    {
                        g.SetClip(clip); g.DrawImage(shot, sx, sy, sw, shh); g.ResetClip();
                        using (var pen = new Pen(Color.FromArgb(70, 255, 255, 255), 1)) g.DrawPath(pen, clip);
                    }
                    // Fortschritt
                    if (file == null) for (int i = 1; i <= 9; i++) g.FillEllipse(B(i == n ? Acc : i < n ? Color.FromArgb(90, Acc) : Color.FromArgb(50, 255, 255, 255)), W / 2 - 9 * 14 + (i - 1) * 28, H - 50, 12, 12);
                }
                b.Save(Path.Combine(dir, file ?? string.Format("Einrichtung_{0:00}_{1}.png", n, Safe(title))), ImageFormat.Png);
            }
        }

        static void Overview(string dir)
        {
            const int W = 1920, H = 1080;
            using (var b = new Bitmap(W, H))
            {
                using (var g = G(b))
                {
                    using (var br = new LinearGradientBrush(new Rectangle(0, 0, W, H), Color.FromArgb(18, 20, 30), Color.FromArgb(6, 6, 10), 90f)) g.FillRectangle(br, 0, 0, W, H);
                    Logo(g, 80, 64);
                    TextOut(g, L.T("In 3 Schritten zur eigenen Touch Bar"), 58, FontStyle.Bold, Color.White, new RectangleF(80, 150, 1760, 90), -1);
                    TextOut(g, L.T("Eine Datei, ein Klick, ein Neustart – der Treiber ist eingebaut."), 28, FontStyle.Regular, Color.FromArgb(200, 205, 215), new RectangleF(80, 240, 1760, 50), -1);
                    var cards = new[] {
                        new[] { "1", L.T("Starten"), "BarX-Setup.exe doppelklicken" },
                        new[] { "2", L.T("Einrichten"), L.T("„Alles einrichten“ klicken und die Admin-Abfrage bestätigen") },
                        new[] { "3", L.T("Neu starten"), L.T("Profil wählen – fertig. BarX startet ab jetzt mit Windows.") } };
                    float cw = (W - 160 - 2 * 40) / 3f;
                    for (int i = 0; i < 3; i++)
                    {
                        var r = new RectangleF(80 + i * (cw + 40), 360, cw, 420);
                        Bar.FillRound(g, Color.FromArgb(28, 30, 40), r, 24); Bar.StrokeRound(g, Color.FromArgb(120, Acc), r, 24, 2);
                        g.FillEllipse(B(Acc), r.X + 40, r.Y + 40, 96, 96);
                        TextOut(g, cards[i][0], 48, FontStyle.Bold, Color.White, new RectangleF(r.X + 40, r.Y + 40, 96, 96), 0);
                        TextOut(g, cards[i][1], 40, FontStyle.Bold, Color.White, new RectangleF(r.X + 40, r.Y + 170, cw - 80, 60), -1);
                        g.DrawString(L.T(cards[i][2]), new Font("Segoe UI", 26, GraphicsUnit.Pixel), B(Color.FromArgb(205, 210, 220)), new RectangleF(r.X + 40, r.Y + 240, cw - 80, 160));
                    }
                    TextOut(g, L.T("Voraussetzung: MacBook Pro mit T2-Chip (2018–2019), Windows 10/11 über Boot Camp, Secure Boot aus (Startsicherheitsdienstprogramm)."), 20, FontStyle.Regular, Color.FromArgb(150, 155, 170), new RectangleF(80, 840, 1760, 40), -1);
                    TextOut(g, L.T("Zurück zum Original jederzeit: Menü → „Treiber entfernen“."), 20, FontStyle.Regular, Color.FromArgb(150, 155, 170), new RectangleF(80, 880, 1760, 40), -1);
                }
                b.Save(Path.Combine(dir, "Einrichtung_00_Ueberblick.png"), ImageFormat.Png);
            }
        }

        // ------------------------------------------------------------ Helfer
        static Graphics G(Bitmap b)
        {
            var g = Graphics.FromImage(b);
            g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            return g;
        }
        static SolidBrush B(Color c) { return Bar.B(c); }
        static void TextOut(Graphics g, string s, float px, FontStyle st, Color c, RectangleF r, int align, bool emoji = false)
        {
            using (var f = new Font(emoji ? "Segoe UI Emoji" : "Segoe UI", px, st, GraphicsUnit.Pixel))
            using (var sf = new StringFormat { Alignment = align == 0 ? StringAlignment.Center : align < 0 ? StringAlignment.Near : StringAlignment.Far, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter })
                g.DrawString(L.T(s), f, B(c), r, sf);
        }
        static void Logo(Graphics g, float x, float y)
        {
            using (var br = new LinearGradientBrush(new RectangleF(x, y, 60, 22), Bar.Accent, Bar.Purple, 0f))
            using (var p = Bar.Round(new RectangleF(x, y, 60, 22), 8)) g.FillPath(br, p);
            g.FillRectangle(Brushes.White, x + 10, y + 10, 8, 3); g.FillRectangle(Brushes.White, x + 24, y + 10, 12, 3); g.FillRectangle(Brushes.White, x + 42, y + 10, 8, 3);
            TextOut(g, "BarX", 22, FontStyle.Bold, Color.White, new RectangleF(x + 70, y - 6, 120, 34), -1);
        }
        static string Safe(string s) { foreach (var c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_'); return s.Replace(' ', '_').Replace("„", "").Replace("“", "").Replace("&", "und"); }
    }
}
