using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Forms;
using Microsoft.Win32;

namespace BarX
{
    /// <summary>Vorschaufenster: zeigt die Touch Bar auf dem Bildschirm; Maus = Finger. Nimmt keinen Fokus (Einfügen klappt).</summary>
    public sealed class PreviewForm : Form
    {
        readonly Engine e; readonly Label status; readonly CheckBox fn; bool down;
        public void SetStatus(string t) { status.Text = t; }
        protected override CreateParams CreateParams { get { var cp = base.CreateParams; cp.ExStyle |= 0x08000000; return cp; } } // WS_EX_NOACTIVATE
        protected override bool ShowWithoutActivation { get { return true; } }

        public PreviewForm(Engine engine)
        { Load += (o_, e_) => L.Form(this);
            e = engine;
            Text = L.T("BarX – Touch-Bar-Vorschau"); TopMost = true; DoubleBuffered = true; BackColor = Color.FromArgb(18, 18, 20);
            FormBorderStyle = FormBorderStyle.SizableToolWindow;
            int w = Math.Min(Screen.PrimaryScreen.WorkingArea.Width - 40, 1450);
            ClientSize = new Size(w, w * Bar.H / Bar.W + 30);
            StartPosition = FormStartPosition.Manual;
            Location = new Point(Screen.PrimaryScreen.WorkingArea.Left + 20, Screen.PrimaryScreen.WorkingArea.Bottom - Height - 10);
            status = new Label { Dock = DockStyle.Bottom, Height = 26, ForeColor = Color.Gray, Padding = new Padding(6, 4, 0, 0), Font = new Font("Segoe UI", 9) };
            fn = new CheckBox { Text = L.T("Fn halten"), ForeColor = Color.Gainsboro, Dock = DockStyle.Right, Width = 100, Appearance = Appearance.Button, FlatStyle = FlatStyle.Flat };
            fn.CheckedChanged += (a, b) => e.Fn = fn.Checked;
            status.Controls.Add(fn);
            Controls.Add(status);
            e.FrameReady += () => Invalidate(new Rectangle(0, 0, ClientSize.Width, ClientSize.Height - 26));
            e.StatusChanged += UpdateStatus;
            UpdateStatus();
            MouseDown += (a, b) => { if (b.Button == MouseButtons.Left) { down = true; Capture = true; e.OnTouch(99, ToBar(b.X), ToBarY(b.Y), TouchPhase.Down); } };
            MouseMove += (a, b) => { if (down) e.OnTouch(99, ToBar(b.X), ToBarY(b.Y), TouchPhase.Move); };
            MouseUp += (a, b) => { if (down) { down = false; Capture = false; e.OnTouch(99, ToBar(b.X), ToBarY(b.Y), TouchPhase.Up); } };
            MouseCaptureChanged += (a, b) => { if (down && !Capture) { down = false; e.CancelTouches(); } };
            Resize += (a, b) => Invalidate();
        }

        void UpdateStatus()
        {
            if (InvokeRequired) { BeginInvoke(new Action(UpdateStatus)); return; }
            status.Text = e.DisplayStatus + "  ·  " + e.TouchStatus + L.T("  ·  Profil: ") + e.CurrentProfile.Name;
        }

        float ToBar(int x) { return Math.Max(0, Math.Min(Bar.W - 1, x * (float)Bar.W / ClientSize.Width)); }
        float ToBarY(int y) { return Math.Max(0, Math.Min(Bar.H - 1, y * (float)Bar.H / Math.Max(1, ClientSize.Height - 26))); }

        protected override void OnPaint(PaintEventArgs pe)
        {
            var g = pe.Graphics;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            int h = ClientSize.Height - 26;
            g.DrawImage(e.Frame, new Rectangle(0, 0, ClientSize.Width, h));
        }

        protected override void OnFormClosing(FormClosingEventArgs ev) { if (ev.CloseReason == CloseReason.UserClosing) { ev.Cancel = true; Hide(); e.S.ShowPreview = false; } base.OnFormClosing(ev); }
    }

    /// <summary>Profilauswahl beim ersten Start.</summary>
    public sealed class ProfileForm : Form
    {
        public string Choice;
        public ProfileForm(string current)
        { Load += (o_, e_) => L.Form(this);
            AutoScaleDimensions = new SizeF(96F, 96F); AutoScaleMode = AutoScaleMode.Dpi;
            Text = L.T("BarX – Wofür nutzt du deine Touch Bar?"); FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen; BackColor = Color.FromArgb(24, 24, 28); ForeColor = Color.White;
            Font = new Font("Segoe UI", 10); ClientSize = new Size(620, 470); TopMost = true;
            Controls.Add(new Label { Text = L.T("Willkommen bei BarX 👋\nWähle ein Profil – es bestimmt, welche Modi auf deiner Touch Bar erscheinen.\nDu kannst es jederzeit über den Modus-Knopf ändern."), Location = new Point(20, 14), Size = new Size(580, 70) });
            int y = 92;
            foreach (var p in Engine.Profiles)
            {
                var pp = p;
                var b = new Button
                {
                    Text = p.Name + "\n" + p.Desc, TextAlign = ContentAlignment.MiddleLeft, Location = new Point(20, y), Size = new Size(580, 56),
                    FlatStyle = FlatStyle.Flat, BackColor = p.Id == current ? Color.FromArgb(10, 90, 180) : Color.FromArgb(44, 44, 48), ForeColor = Color.White, Padding = new Padding(10, 0, 0, 0)
                };
                b.FlatAppearance.BorderSize = 0;
                b.Click += (a, ev) => { Choice = pp.Id; DialogResult = DialogResult.OK; Close(); };
                Controls.Add(b); y += 62;
            }
        }
    }

    /// <summary>Taskleisten-Symbol mit Menü – BarX läuft im Hintergrund.</summary>
    /// <summary>Eingabe des Anthropic-API-Schlüssels. Gespeichert wird er nur verschlüsselt (DPAPI, an das Windows-Konto gebunden).</summary>
    public static class KeyDialog
    {
        public static Form Build(bool hasKey, out TextBox box)
        {
            var f = new Form { Text = "BarX – " + L.T("KI-Schlüssel (API-Key) eingeben …").TrimEnd(' ', '…'), FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false,
                                      StartPosition = FormStartPosition.CenterScreen, ClientSize = new Size(520, 190), BackColor = Color.FromArgb(24, 24, 28), ForeColor = Color.White,
                                      Font = new Font("Segoe UI", 10), TopMost = true, AutoScaleMode = AutoScaleMode.Dpi, AutoScaleDimensions = new SizeF(96F, 96F) };
            {
                var info = new Label { Text = L.T("Anthropic-API-Schlüssel eingeben. Er wird verschlüsselt für dein Windows-Konto gespeichert (DPAPI)."), Location = new Point(16, 14), Size = new Size(488, 44) };
                box = new TextBox { Location = new Point(16, 66), Size = new Size(488, 28), UseSystemPasswordChar = true, BackColor = Color.FromArgb(40, 40, 46), ForeColor = Color.White };
                var ok = new Button { Text = L.T("Speichern"), Location = new Point(16, 140), Size = new Size(150, 34), DialogResult = DialogResult.OK, FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(10, 110, 220) };
                var del = new Button { Text = L.T("Schlüssel entfernen"), Location = new Point(176, 140), Size = new Size(170, 34), DialogResult = DialogResult.Abort, FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(70, 40, 40) };
                var cancel = new Button { Text = L.T("Abbrechen"), Location = new Point(356, 140), Size = new Size(148, 34), DialogResult = DialogResult.Cancel, FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(60, 60, 66) };
                del.Enabled = hasKey;
                f.Controls.AddRange(new Control[] { info, box, ok, del, cancel });
                f.AcceptButton = ok; f.CancelButton = cancel;
            }
            return f;
        }

        public static bool Ask(Engine e)
        {
            TextBox box;
            using (var f = Build(e.S.HasApiKey, out box))
            {
                var r = f.ShowDialog();
                if (r == DialogResult.OK && box.Text.Trim().Length > 0)
                {
                    e.S.SetApiKey(box.Text.Trim());
                    if (e.S.Save()) { e.Toast(L.T("API-Schlüssel gespeichert (verschlüsselt)"), 2.5); return true; }
                }
                else if (r == DialogResult.Abort)
                {
                    e.S.SetApiKey("");
                    if (e.S.Save()) e.Toast(L.T("API-Schlüssel entfernt"), 2);
                }
                return false;
            }
        }
    }

    public sealed class TrayApp : ApplicationContext
    {
        readonly Engine e; readonly NotifyIcon icon; PreviewForm preview;

        public TrayApp()
        {
            // Neuere BarX-Setup.exe gestartet? Installierte Version still aktualisieren.
            try
            {
                string me = Path.GetFullPath(Application.ExecutablePath);
                if (File.Exists(Setup.InstalledExe) && !string.Equals(me, Path.GetFullPath(Setup.InstalledExe), StringComparison.OrdinalIgnoreCase)
                    && new FileInfo(me).LastWriteTimeUtc > File.GetLastWriteTimeUtc(Setup.InstalledExe))
                    Setup.InstallApp();
            }
            catch { }
            var s = Settings.Load();
            Bar.Sharp = !s.SharpOff;
            e = new Engine(s);
            e.Start();
            icon = new NotifyIcon { Icon = MakeIcon(), Text = L.T("BarX Beta V4.6 – Touch Bar"), Visible = true };
            icon.DoubleClick += (a, b) => ShowPreview();
            BuildMenu();
            // Jeder fehlgeschlagene Speichervorgang wird sichtbar – auf der Leiste und als Windows-Hinweis (gedrosselt).
            Settings.SaveFailed += msg => e.Post(() =>
            {
                e.Toast(L.T("⚠ Einstellungen nicht gespeichert"), 4);
                if (msg != lastSaveMsg || (DateTime.UtcNow - lastSaveWarn).TotalSeconds > 60)
                {
                    lastSaveMsg = msg; lastSaveWarn = DateTime.UtcNow;
                    icon.ShowBalloonTip(6000, L.T("BarX – nicht gespeichert"), msg, ToolTipIcon.Warning);
                }
            });
            if (Settings.LoadError != null) SettingsProblem(Settings.LoadError);
            if (string.IsNullOrEmpty(s.Profile))
            {
                using (var f = new ProfileForm(s.Profile)) if (f.ShowDialog() == DialogResult.OK) e.SetProfile(f.Choice);
                if (string.IsNullOrEmpty(s.Profile)) e.SetProfile("alles");
                BuildMenu();
            }
            var st = Setup.Check();
            // Einrichtung zeigen: beim ersten Mal – und einmalig, um auf den Weg ohne Testmodus umzustellen
            if (!st.AllGood && (!s.SetupDismissed || (s.SetupVersion < 4 && st.TouchBarFound)))
            {
                using (var f = new SetupForm()) f.ShowDialog();
                s.SetupDismissed = Setup.Check().Installed; s.SetupVersion = 4; s.Save();
            }
            // T1: WinUSB eingerichtet, aber die Leiste antwortet nicht → Ausweichlösung mit Testmodus anbieten
            var st2 = Setup.Check();
            if (st2.Model == 1 && st2.WinUsbReady && e.Display == null)
            {
                Setup.MarkWinUsb(false);
                if (L.Box(L.T("Die Touch Bar (T1) antwortet ohne Testmodus nicht.\n\nAuf die Ausweichlösung mit Treiber + Testmodus umstellen? (Danach Neustart.)"), "BarX", MessageBoxButtons.YesNo) == DialogResult.Yes)
                {
                    Elevated("--klassisch", L.T("Umgestellt. Jetzt neu starten?"));
                }
            }
            if (e.Display == null || s.ShowPreview) ShowPreview();
            icon.ShowBalloonTip(4000, L.T("BarX läuft"), e.DisplayStatus + "\n" + e.TouchStatus, ToolTipIcon.Info);
        }

        string lastSaveMsg; DateTime lastSaveWarn;

        static void SettingsProblem(string msg)
        {
            if (L.Box(msg + L.T("\n\nEinstellungsdatei jetzt öffnen?"), L.T("BarX – Einstellungen"), MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
                try { System.Diagnostics.Process.Start("notepad.exe", "\"" + Settings.FilePath + "\""); } catch { }
        }

        /// <summary>Erhöhten Schritt ausführen; Fehler klar melden und Wiederholen anbieten – nie als Erfolg ausgeben.</summary>
        static void Elevated(string arg, string rebootQuestion)
        {
            while (true)
            {
                int c = Setup.RunElevated(arg);
                string err = Setup.Describe(c);
                if (err == null)
                {
                    if (c == Setup.NeedReboot) { if (L.Box(rebootQuestion, "BarX", MessageBoxButtons.YesNo) == DialogResult.Yes) Setup.Reboot(); }
                    else L.Box(L.T("Erledigt – die Touch Bar ist aktiv."), "BarX");
                    return;
                }
                if (c == -1) { L.Box(err, "BarX", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                if (L.Box(err + L.T("\n\nErneut versuchen?"), "BarX", MessageBoxButtons.YesNo, MessageBoxIcon.Error) != DialogResult.Yes) return;
            }
        }

        void BuildMenu()
        {
            var m = new ContextMenuStrip();
            m.Items.Add(L.T("Vorschau anzeigen"), null, (a, b) => ShowPreview());
            var prof = new ToolStripMenuItem(L.T("Profil"));
            foreach (var p in Engine.Profiles) { var pp = p; var it = new ToolStripMenuItem(p.Name, null, (a, b) => { e.SetProfile(pp.Id); BuildMenu(); }) { Checked = e.S.Profile == p.Id }; prof.DropDownItems.Add(it); }
            m.Items.Add(prof);
            var modes = new ToolStripMenuItem(L.T("Modus"));
            foreach (var md in e.VisibleModes()) { var mm = md; modes.DropDownItems.Add(new ToolStripMenuItem(md.Name, null, (a, b) => e.SetMode(mm, true))); }
            m.Items.Add(modes);
            AddCommunityMenus(m);
            m.Items.Add(new ToolStripSeparator());
            var autoP = new ToolStripMenuItem(L.T("Automatisch: Präsentation"), null, (a, b) => { e.S.AutoPresentation = !e.S.AutoPresentation; e.S.Save(); BuildMenu(); }) { Checked = e.S.AutoPresentation };
            var autoM = new ToolStripMenuItem(L.T("Automatisch: Meeting"), null, (a, b) => { e.S.AutoMeeting = !e.S.AutoMeeting; e.S.Save(); BuildMenu(); }) { Checked = e.S.AutoMeeting };
            var autoDj = new ToolStripMenuItem(L.T("Automatisch: DJ-Programm"), null, (a, b) => { e.S.AutoDjOff = !e.S.AutoDjOff; e.S.Save(); BuildMenu(); }) { Checked = !e.S.AutoDjOff };
            var djKeys = new ToolStripMenuItem(L.T("DJ-Tasten bearbeiten …"), null, (a, b) => { BarX.Modes.DjKeys.Load(); try { System.Diagnostics.Process.Start("notepad.exe", "\"" + BarX.Modes.DjKeys.FilePath + "\""); } catch { } });
            var inv = new ToolStripMenuItem(L.T("Touch spiegeln (falls links/rechts vertauscht)"), null, (a, b) => { e.S.InvertTouchX = !e.S.InvertTouchX; if (e.Touch != null) e.Touch.InvertX = e.S.InvertTouchX; e.S.Save(); BuildMenu(); }) { Checked = e.S.InvertTouchX };
            var hideEsc = new ToolStripMenuItem(L.T("Esc-Taste ausblenden"), null, (a, b) => { e.S.HideEscape = !e.S.HideEscape; e.ApplyChromeLayout(); e.S.Save(); BuildMenu(); }) { Checked = e.S.HideEscape };
            var auto = new ToolStripMenuItem(L.T("Mit Windows starten"), null, (a, b) => { Setup.SetAutostart(!Setup.IsAutostart()); BuildMenu(); }) { Checked = Setup.IsAutostart() };
            var hell = new ToolStripMenuItem(L.T("Touch-Bar-Helligkeit"));
            string[] stufen = { L.T("Normal"), L.T("Hell"), L.T("Maximal") };
            for (int i = 0; i < 3; i++) { int k = i; hell.DropDownItems.Add(new ToolStripMenuItem(stufen[i], null, (a, b) => { e.S.Brightness = k; if (e.Display != null) e.Display.SetBrightness(k); e.S.Save(); BuildMenu(); }) { Checked = e.S.Brightness == i }); }
            hell.DropDownItems.Add(new ToolStripSeparator());
            hell.DropDownItems.Add(new ToolStripMenuItem(L.T("Scharfe Schrift (halbfett)"), null, (a, b) => { e.S.SharpOff = !e.S.SharpOff; e.S.Save(); L.Box(L.T("Wird beim nächsten Start von BarX übernommen."), "BarX"); BuildMenu(); }) { Checked = !e.S.SharpOff });
            m.Items.Add(hell);
            var resolution = new ToolStripMenuItem(L.T("Touch-Bar-Auflösung (DFR)"));
            int[] widths = { 0, 2008, 2170 };
            string[] widthLabels = { L.T("Automatisch (Mac-Modell)"), "2008 x 60", "2170 x 60" };
            for (int i = 0; i < widths.Length; i++)
            {
                int width = widths[i];
                resolution.DropDownItems.Add(new ToolStripMenuItem(widthLabels[i], null, (a, b) =>
                {
                    e.S.TouchBarWidth = width;
                    if (e.S.Save()) L.Box(L.T("Wird beim nächsten Start von BarX übernommen."), "BarX");
                    BuildMenu();
                }) { Checked = e.S.TouchBarWidth == width });
            }
            m.Items.Add(resolution);
            m.Items.Add(L.T("Touch-Bar-Protokoll öffnen"), null, (a, b) =>
            {
                DisplayTrace.Start();
                try { System.Diagnostics.Process.Start("notepad.exe", "\"" + DisplayTrace.FilePath + "\""); }
                catch (Exception ex) { L.Box(ex.Message, "BarX"); }
            });
            m.Items.Add(autoP); m.Items.Add(autoM); m.Items.Add(autoDj); m.Items.Add(djKeys); m.Items.Add(hideEsc); m.Items.Add(inv); m.Items.Add(auto);
            m.Items.Add(L.T("Touch Bar einrichten …"), null, (a, b) => { using (var f = new SetupForm()) f.ShowDialog(); BuildMenu(); });
            m.Items.Add(L.T("Touch-Bar-Treiber neu zuweisen …"), null, (a, b) =>
            {
                if (L.Box(L.T("Touch-Bar-Treiber neu installieren und zuweisen?\n(Hilft, wenn die Leiste schwarz bleibt.)"), "BarX", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
                Elevated("--klassisch", L.T("Erledigt. Jetzt neu starten?"));
            });
            m.Items.Add(L.T("Treiber entfernen (zurück zu F-Tasten) …"), null, (a, b) =>
            {
                if (L.Box(L.T("Touch-Bar-Einrichtung entfernen? Nach einem Neustart zeigt die Touch Bar wieder die normalen Boot-Camp-F-Tasten."), "BarX", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
                Elevated("--treiber-entfernen", L.T("Entfernt. Jetzt neu starten?"));
            });
            var lang = new ToolStripMenuItem(L.Code == "de" || L.Code == "en" ? "Sprache / Language" : L.T("Sprache") + " / Language");
            foreach (var lc in L.Languages)
            {
                string code = lc[0];
                lang.DropDownItems.Add(new ToolStripMenuItem(lc[1], null, (a, b) =>
                {
                    if (code == L.Code) return;
                    string prev = L.Code;
                    e.S.Language = code;
                    if (!e.S.Save()) { e.S.Language = prev; return; }   // Fehler wird über Settings.SaveFailed angezeigt
                    L.Code = code;             // damit die Frage schon in der neuen Sprache erscheint
                    if (L.Box("Sprache wird beim nächsten Start übernommen. Jetzt neu starten?", "BarX", MessageBoxButtons.YesNo) == DialogResult.Yes)
                    {
                        try { System.Diagnostics.Process.Start(Application.ExecutablePath); } catch { }
                        Quit();
                    }
                    else L.Code = prev;
                }) { Checked = L.Code == code });
            }
            m.Items.Add(lang);
            m.Items.Add(L.T("KI-Schlüssel (API-Key) eingeben …"), null, (a, b) => KeyDialog.Ask(e));
            m.Items.Add(L.T("Einstellungen bearbeiten …"), null, (a, b) => { e.S.Save(); try { System.Diagnostics.Process.Start("notepad.exe", "\"" + Settings.FilePath + "\""); } catch { } });
            m.Items.Add(L.T("Einstellungen neu laden"), null, (a, b) =>
            {
                var n = Settings.Load();
                // Kaputte Datei: aktuelle Einstellungen behalten statt Standardwerte zu übernehmen
                if (n.IsGuarded) { SettingsProblem(Settings.LoadError); return; }
                e.S = n; e.ApplyChromeLayout(); BuildMenu(); e.Toast(L.T("Einstellungen geladen"));
                if (Settings.LoadError != null) SettingsProblem(Settings.LoadError);
            });
            m.Items.Add(new ToolStripSeparator());
            m.Items.Add(new ToolStripMenuItem("BarX Beta V4.6") { Enabled = false });
            m.Items.Add(L.T("Beenden"), null, (a, b) => Quit());
            L.Menu(m.Items);
            var old = icon.ContextMenuStrip; icon.ContextMenuStrip = m; if (old != null) old.Dispose();
        }

        void AddCommunityMenus(ContextMenuStrip menu)
        {
            var favorites = new ToolStripMenuItem(L.T("Favoriten"));
            foreach (var mode in e.All)
            {
                var selected = mode;
                favorites.DropDownItems.Add(new ToolStripMenuItem(mode.Name, null, (a, b) =>
                {
                    if (e.S.FavoriteModes == null) e.S.FavoriteModes = new List<string>();
                    if (!e.S.FavoriteModes.Remove(selected.Id)) e.S.FavoriteModes.Add(selected.Id);
                    e.ApplyChromeLayout(); e.S.Save(); BuildMenu();
                }) { Checked = e.S.FavoriteModes != null && e.S.FavoriteModes.Contains(mode.Id) });
            }
            menu.Items.Add(favorites);
            var strip = new ToolStripMenuItem(L.T("Steuerleiste"));
            strip.DropDownItems.Add(new ToolStripMenuItem(L.T("Steuerleiste anzeigen"), null, (a, b) => { e.S.ControlStripOff = !e.S.ControlStripOff; e.ApplyChromeLayout(); e.S.Save(); BuildMenu(); }) { Checked = !e.S.ControlStripOff });
            string[] ids = { "screen", "keyboard", "volume", "play", "media" };
            string[] labels = { "Bildschirm", "Tastaturbeleuchtung", "Lautstärke", "Wiedergabe", "Medien" };
            for (int i = 0; i < ids.Length; i++)
            {
                string id = ids[i];
                strip.DropDownItems.Add(new ToolStripMenuItem(L.T(labels[i]), null, (a, b) =>
                {
                    if (e.S.ControlStripButtons == null) e.S.ControlStripButtons = new List<string>();
                    if (!e.S.ControlStripButtons.Remove(id))
                    {
                        if (e.S.ControlStripButtons.Count >= 3) { e.Toast(L.T("Maximal drei Schnellaktionen auswählen")); return; }
                        e.S.ControlStripButtons.Add(id);
                    }
                    e.ApplyChromeLayout(); e.S.Save(); BuildMenu();
                }) { Checked = e.S.ControlStripButtons != null && e.S.ControlStripButtons.Contains(id) });
            }
            menu.Items.Add(strip);
            var music = new ToolStripMenuItem("MIDI / " + L.T("Instrumente"));
            var output = new ToolStripMenuItem(L.T("MIDI-Ausgang"));
            var input = new ToolStripMenuItem(L.T("MIDI-Eingang"));
            music.DropDownItems.Add(output); music.DropDownItems.Add(input);
            var outputStatus = new ToolStripMenuItem { Enabled = false };
            var inputStatus = new ToolStripMenuItem { Enabled = false };
            music.DropDownItems.Add(outputStatus); music.DropDownItems.Add(inputStatus);
            Action refreshMidiMenu = () =>
            {
                e.Midi.Refresh(e.Now);
                FillMidiChoices(output, false);
                FillMidiChoices(input, true);
                outputStatus.Text = L.T("MIDI-Ausgang") + ": " + e.Midi.OutputStatus;
                inputStatus.Text = L.T("MIDI-Eingang") + ": " + L.T(e.Midi.InputReady ? "Verbunden" : "Nicht verbunden");
            };
            refreshMidiMenu();
            music.DropDownOpening += (sender, args) => refreshMidiMenu();
            var channel = new ToolStripMenuItem(L.T("MIDI-Kanal"));
            for (int i = 1; i <= 16; i++)
            {
                int value = i;
                channel.DropDownItems.Add(new ToolStripMenuItem(i.ToString(), null, (a, b) => { e.Midi.Panic(); e.S.MidiChannel = value; e.RestartCurrent(); e.S.Save(); BuildMenu(); }) { Checked = e.Midi.Channel == i - 1 });
            }
            music.DropDownItems.Add(channel);
            music.DropDownItems.Add(new ToolStripMenuItem(L.T("Lokalen Instrumentklang abspielen"), null, (a, b) => { e.S.InstrumentsMuted = !e.S.InstrumentsMuted; e.RestartCurrent(); e.S.Save(); BuildMenu(); }) { Checked = !e.S.InstrumentsMuted });
            music.DropDownItems.Add(L.T("Alle Noten aus (Panic)"), null, (a, b) => e.Midi.Panic());
            string routingHelp = L.T("Für DAWs: virtuelle MIDI-Ports einrichten");
            music.DropDownItems.Add(routingHelp, null, (sender, args) =>
                L.Box(L.T("Einen virtuellen MIDI-Port anlegen, zum Beispiel „BarX Out“.\n\nIn BarX unter MIDI-Ausgang diesen Port wählen. In Ableton Live für den gleichen MIDI-Eingang „Track“ aktivieren. Auf einer MIDI-Spur mit Instrument diesen Eingang wählen und den Monitor auf „In“ stellen, oder „Auto“ wählen und die Spur scharf schalten.\n\nFür den Klang aus Live kann der lokale Instrumentklang in BarX ausgeschaltet werden."),
                      routingHelp, MessageBoxButtons.OK, MessageBoxIcon.Information));
            menu.Items.Add(music);
        }

        void FillMidiChoices(ToolStripMenuItem menu, bool input)
        {
            foreach (ToolStripItem old in menu.DropDownItems.Cast<ToolStripItem>().ToArray()) old.Dispose();
            if (!input) AddMidiChoice(menu, L.T("Automatisch"), "", false);
            AddMidiChoice(menu, L.T("Aus"), input ? "" : "-off-", input);
            foreach (string port in input ? MidiInput.Ports() : BarX.Modes.MidiOut.Ports())
                AddMidiChoice(menu, port, port, input);
        }

        void AddMidiChoice(ToolStripMenuItem menu, string label, string port, bool input)
        {
            menu.DropDownItems.Add(new ToolStripMenuItem(label, null, (a, b) =>
            {
                if (input) e.S.MidiInputPort = port; else e.S.MidiOutputPort = port;
                e.Midi.Reconnect(e.Now); e.RestartCurrent(); e.S.Save(); BuildMenu();
            }) { Checked = string.Equals((input ? e.S.MidiInputPort : e.S.MidiOutputPort) ?? "", port, StringComparison.OrdinalIgnoreCase) });
        }

        void ShowPreview()
        {
            if (preview == null || preview.IsDisposed) preview = new PreviewForm(e);
            preview.Show(); e.S.ShowPreview = true;
        }

        internal static Icon MakeIcon()
        {
            var b = new Bitmap(32, 32);
            using (var g = Graphics.FromImage(b))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias; g.Clear(Color.Transparent);
                using (var br = new LinearGradientBrush(new Rectangle(0, 10, 32, 12), Color.FromArgb(10, 132, 255), Color.FromArgb(191, 90, 242), 0f))
                using (var p = Bar.Round(new RectangleF(1, 10, 30, 12), 5)) g.FillPath(br, p);
                g.FillRectangle(Brushes.White, 6, 15, 4, 2); g.FillRectangle(Brushes.White, 13, 15, 6, 2); g.FillRectangle(Brushes.White, 22, 15, 4, 2);
            }
            return Icon.FromHandle(b.GetHicon());
        }

        void Quit() { icon.Visible = false; e.Dispose(); ExitThread(); }
        protected override void Dispose(bool disposing) { if (disposing) { icon.Dispose(); } base.Dispose(disposing); }
    }

    static class Program
    {
        [STAThread]
        static int Main(string[] args)
        {
            L.Init(L.Peek());
            if (args.Length > 0 && args[0] == "--treiber-installieren") return Setup.InstallDriverElevated();
            if (args.Length > 0 && args[0] == "--treiber-entfernen") return Setup.UninstallDriverElevated();
            if (args.Length > 0 && args[0] == "--testmodus-aus") return Setup.TestModeOffElevated();
            if (args.Length > 0 && args[0] == "--klassisch") return Setup.RestoreClassicElevated();
            bool fotos = (args.Length > 0 && args[0] == "--fotos") || Path.GetFileNameWithoutExtension(Application.ExecutablePath).IndexOf("Fotos", StringComparison.OrdinalIgnoreCase) >= 0;
            if (fotos)
            {
                try { SetProcessDpiAwareness(2); } catch { }
                string dir = args.Length > 1 ? args[1] : Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "Vorstellung");
                string exeName = Path.GetFileNameWithoutExtension(Application.ExecutablePath);
                bool v4 = exeName.IndexOf("V4", StringComparison.OrdinalIgnoreCase) >= 0 || (args.Length > 2 && args[2] == "v4");
                bool v3 = !v4 && (exeName.IndexOf("V3", StringComparison.OrdinalIgnoreCase) >= 0 || (args.Length > 2 && args[2] == "v3"));
                bool v2 = !v4 && !v3 && (exeName.IndexOf("V2", StringComparison.OrdinalIgnoreCase) >= 0 || (args.Length > 2 && args[2] == "v2"));
                if (v2) dir = Path.Combine(dir, "Beta-V2");
                if (v3) dir = Path.Combine(dir, "Beta-V3");
                if (v4) dir = Path.Combine(dir, "Beta-V4");
                // Bilder in beiden Sprachen: Deutsch hier, Englisch in einem zweiten Lauf (eigener Prozess, damit alle Texte neu entstehen)
                bool enRun = args.Length > 3 && args[3] == "en";
                if (!enRun)
                    try
                    {
                        string st = Path.Combine(Settings.Dir, "selbsttest.txt");
                        Directory.CreateDirectory(Settings.Dir);
                        File.WriteAllText(st, DateTime.Now.ToString("s") + "\r\n" + Settings.SelfTestDpapi() + "\r\nSprachpakete: " + L.SelfTestPacks() + "\r\n", new System.Text.UTF8Encoding(true));
                    }
                    catch { }
                L.En = enRun;
                if (enRun) dir = Path.Combine(dir, "EN");
                try
                {
                    if (v4) SetupPhotos.RunV4(dir); else if (v3) SetupPhotos.RunV3(dir); else if (v2) SetupPhotos.RunV2(dir); else { Photos.Run(dir); SetupPhotos.Run(dir); }
                    if (!enRun)
                    {
                        string baseDir = args.Length > 1 ? args[1] : Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "Vorstellung");
                        var p = System.Diagnostics.Process.Start(Application.ExecutablePath, "--fotos \"" + baseDir + "\" " + (v4 ? "v4" : v3 ? "v3" : v2 ? "v2" : "alle") + " en");
                        p.WaitForExit();
                        System.Diagnostics.Process.Start("explorer.exe", "\"" + dir + "\"");
                    }
                    return 0;
                }
                catch (Exception ex) { Log(ex); L.Box("Fotos konnten nicht erstellt werden: " + ex.Message, "BarX"); return 1; }
            }
            bool created;
            using (var mx = new System.Threading.Mutex(true, "BarX-TouchBar-Single", out created))
            {
                if (!created)
                {
                    // Läuft schon eine (ältere) BarX? Dann beenden und diese starten.
                    Setup.KillOthers();
                    try { created = mx.WaitOne(4000); } catch (System.Threading.AbandonedMutexException) { created = true; }
                    if (!created) { L.Box(L.T("BarX läuft bereits (Symbol unten rechts in der Taskleiste)."), "BarX"); return 0; }
                }
                try { SetProcessDpiAwareness(2); } catch { }
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.ThreadException += (a, b) => Log(b.Exception);
                AppDomain.CurrentDomain.UnhandledException += (a, b) => Log(b.ExceptionObject as Exception);
                Application.Run(new TrayApp());
            }
            return 0;
        }

        [System.Runtime.InteropServices.DllImport("shcore.dll")] static extern int SetProcessDpiAwareness(int v);

        static void Log(Exception ex)
        {
            try { Directory.CreateDirectory(Settings.Dir); File.AppendAllText(Path.Combine(Settings.Dir, "fehler.log"), DateTime.Now + "  " + ex + "\r\n\r\n"); } catch { }
        }
    }
}
