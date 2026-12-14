using System;
using System.Collections.Generic;
using System.IO;
using System.Web.Script.Serialization;

namespace BarX
{
    public class Snippet { public string Label { get; set; } public string Text { get; set; } }
    public class Deadline { public string Name { get; set; } public string Due { get; set; } /* yyyy-MM-dd HH:mm */ }
    public class DayEvent { public string Title { get; set; } public string Start { get; set; } public string End { get; set; } /* HH:mm */ }

    /// <summary>Alle Einstellungen, gespeichert als %AppData%\BarX\settings.json.</summary>
    public class Settings
    {
        public static string Dir { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "BarX"); } }
        public static string FilePath { get { return Path.Combine(Dir, "settings.json"); } }

        public string Language { get; set; }                 // "de", "en" oder leer = Windows-Sprache
        public string Profile { get; set; }                  // studium, business, office, marketing, fun, alles
        public string LastMode { get; set; }
        public bool AutoPresentation { get; set; }
        public bool AutoMeeting { get; set; }
        public bool AutoDjOff { get; set; }                  // DJ-Leiste nicht automatisch öffnen
        public bool InvertTouchX { get; set; }
        public bool ShowPreview { get; set; }
        public bool HideEscape { get; set; }                 // Esc-Taste auf der Touch Bar ausblenden; Standard = sichtbar
        public int TouchBarWidth { get; set; }               // 0 = Mac-Modell erkennen, sonst 2008 oder 2170 Pixel
        public bool ControlStripOff { get; set; }
        public List<string> ControlStripButtons { get; set; }
        public List<string> FavoriteModes { get; set; }
        public string MidiOutputPort { get; set; }           // empty = auto; -off- = disabled
        public string MidiInputPort { get; set; }            // empty = disabled; incoming data is never echoed
        public int MidiChannel { get; set; }
        public int MidiVelocity { get; set; }
        public bool InstrumentsMuted { get; set; }
        public int PianoVisibleWhiteKeys { get; set; }
        public int PianoFirstWhiteKey { get; set; }         // counting white keys from MIDI note 0
        public bool SetupDismissed { get; set; }
        public int SetupVersion { get; set; }
        public int Brightness { get; set; }      // 0 normal, 1 hell, 2 maximal
        public bool SharpOff { get; set; }

        // Fokus / Haustier
        public int WordGoal { get; set; }
        public int WordsToday { get; set; }
        public string WordsDate { get; set; }
        public int PomodoroMinutes { get; set; }
        public int BreakMinutes { get; set; }
        public List<string> DistractionSites { get; set; }
        public string PetName { get; set; }
        public int PetXp { get; set; }
        public int PomodorosDone { get; set; }

        // Präsentation / Meeting
        public int TalkMinutes { get; set; }

        // Zwischenablage
        public List<string> PinnedClips { get; set; }

        // Texte
        public List<Snippet> Snippets { get; set; }
        public List<Snippet> Citations { get; set; }
        public List<string> Symbols { get; set; }
        public List<string> Markers { get; set; }

        // Termine
        public List<Deadline> Deadlines { get; set; }
        public List<DayEvent> DayEvents { get; set; }

        // Zeiterfassung
        public List<string> Projects { get; set; }
        public Dictionary<string, double> TrackedSeconds { get; set; }
        public string TrackedDate { get; set; }

        // Ticker / Wetter / KI
        public List<string> Crypto { get; set; }
        public List<string> Stocks { get; set; }
        public string City { get; set; }
        /// <summary>Gespeicherte Form des API-Schlüssels: "dpapi:" + Base64 (verschlüsselt). Klartext wird beim Laden umgewandelt.</summary>
        public string AnthropicKey { get; set; }
        public string AiModel { get; set; }

        // Abstimmung
        public List<string> PollOptions { get; set; }

        public Settings()
        {
            PianoVisibleWhiteKeys = 14;
            PianoFirstWhiteKey = 28;    // C3
        }

        public static Settings Defaults()
        {
            return new Settings
            {
                Language = "", Profile = "", LastMode = "", Brightness = 1, AutoPresentation = true, AutoMeeting = true, ShowPreview = false,
                ControlStripButtons = new List<string> { "screen", "volume", "play" }, FavoriteModes = new List<string> { "clipboard", "fokus", "visualizer", "piano", "dj", "synth" }, MidiOutputPort = "", MidiInputPort = "", MidiChannel = 1, MidiVelocity = 100,
                WordGoal = 1000, WordsToday = 0, WordsDate = "", PomodoroMinutes = 25, BreakMinutes = 5,
                DistractionSites = new List<string> { L.T("YouTube"), L.T("Instagram"), L.T("TikTok"), L.T("Netflix"), L.T("Twitch"), L.T("Reddit"), L.T("Facebook"), "9GAG", L.T("Prime Video"), L.T("Disney+") },
                PetName = "Bit", PetXp = 0, PomodorosDone = 0, TalkMinutes = 15,
                PinnedClips = new List<string>(),
                Snippets = new List<Snippet> {
                    new Snippet { Label = L.T("MfG"), Text = L.T("Mit freundlichen Grüßen\n") },
                    new Snippet { Label = L.T("Danke"), Text = L.T("Vielen Dank für Ihre Nachricht! ") },
                    new Snippet { Label = L.T("Rückmeldung"), Text = L.T("Ich melde mich bis morgen bei Ihnen zurück.") },
                    new Snippet { Label = L.T("Termin"), Text = L.T("Passt Ihnen ein kurzer Call diese Woche? Ich bin Di–Do flexibel.") },
                    new Snippet { Label = L.T("#Hashtags"), Text = "#marketing #business #startup #growth #socialmedia" },
                    new Snippet { Label = L.T("Signatur"), Text = L.T("\n--\nVorname Nachname\nPosition | Firma\nTel. +49 000 000000") }
                },
                Citations = new List<Snippet> {
                    new Snippet { Label = L.T("(Autor, Jahr)"), Text = L.T("(Autor, Jahr)") },
                    new Snippet { Label = L.T("(Autor, Jahr, S. )"), Text = L.T("(Autor, Jahr, S. )") },
                    new Snippet { Label = "vgl.", Text = L.T("(vgl. Autor, Jahr, S. )") },
                    new Snippet { Label = "ebd.", Text = L.T("(ebd., S. )") },
                    new Snippet { Label = L.T("et al."), Text = L.T("(Autor et al., Jahr)") },
                    new Snippet { Label = L.T("Zitat „“"), Text = "„“" },
                    new Snippet { Label = "[…]", Text = "[…]" },
                    new Snippet { Label = L.T("Quelle"), Text = L.T("Quelle: ") }
                },
                Symbols = new List<string> { "€", "→", "✓", "✗", "„", "“", "–", "—", "•", "…", "©", "®", "™", "°", "±", "×", "≈", "≠", "§", "½", "🚀", "🔥", "👍", "✅", "💡", "📈", "🎯", "⭐", "❤️", "👉", "🙌", "😊" },
                Markers = new List<string> { L.T("⭐ Wichtig"), L.T("❗ Prüfungsrelevant"), L.T("❓ Nachfragen"), L.T("📌 Merken"), L.T("🔁 Wiederholen"), L.T("✅ Erledigt") },
                Deadlines = new List<Deadline> { new Deadline { Name = L.T("Hausarbeit"), Due = DateTime.Today.AddDays(14).ToString("yyyy-MM-dd") + " 23:59" } },
                DayEvents = new List<DayEvent> {
                    new DayEvent { Title = L.T("Vorlesung"), Start = "10:00", End = "11:30" },
                    new DayEvent { Title = L.T("Mittag"), Start = "12:30", End = "13:15" },
                    new DayEvent { Title = L.T("Team-Call"), Start = "15:00", End = "15:45" }
                },
                Projects = new List<string> { L.T("Kunde A"), L.T("Kunde B"), L.T("Intern"), L.T("Weiterbildung") },
                TrackedSeconds = new Dictionary<string, double>(), TrackedDate = "",
                Crypto = new List<string> { "bitcoin", "ethereum", "solana" },
                Stocks = new List<string> { "AAPL", "MSFT", "NVDA", "SAP.DE" },
                City = "Berlin", AnthropicKey = "", AiModel = "claude-haiku-5-5",
                PollOptions = new List<string> { L.T("Ja"), L.T("Nein"), L.T("Vielleicht") }
            };
        }

        /// <summary>Letzter Ladefehler (null = alles gut). Wird beim Start und bei „Neu laden“ angezeigt.</summary>
        public static string LoadError;
        public static string BackupPath { get { return FilePath + ".bak"; } }
        // nicht serialisiert (privat): Standardwerte nach einem Ladefehler dürfen die Datei nicht überschreiben
        bool guardOriginal;
        public bool IsGuarded { get { return guardOriginal; } }
        /// <summary>Für Foto-/Demo-Läufe: diese Instanz schreibt nie auf die Platte.</summary>
        public Settings NoSave() { guardOriginal = true; return this; }

        static Settings Parse(string path, out string err)
        {
            err = null;
            try
            {
                string raw = File.ReadAllText(path, System.Text.Encoding.UTF8);
                if (raw.Trim().Length == 0) { err = L.T("Die Datei ist leer."); return null; }
                var s = new JavaScriptSerializer().Deserialize<Settings>(raw);
                if (s == null) { err = L.T("Kein gültiger Inhalt."); return null; }
                Merge(s, Defaults());
                if (!raw.Contains("\"Brightness\"")) s.Brightness = 1;
                return s;
            }
            catch (Exception ex) { err = ex.Message; return null; }
        }

        /// <summary>Lädt die Einstellungen. Ist die Datei kaputt: Sicherung (.bak) verwenden, sonst Standardwerte –
        /// in beiden Fällen bleibt die kaputte Datei erhalten (Kopie *.kaputt-*.json) und wird nicht still überschrieben.</summary>
        public static Settings Load()
        {
            LoadError = null;
            if (!File.Exists(FilePath))
            {
                if (File.Exists(BackupPath)) { string e0; var b0 = Parse(BackupPath, out e0); if (b0 != null) { LoadError = "settings.json fehlte – die Sicherung wurde wiederhergestellt."; b0.Save(); return b0; } }
                return Defaults();
            }
            string err; var s = Parse(FilePath, out err);
            if (s != null) return Secure(s);

            string keep = Path.Combine(Dir, "settings.kaputt-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".json");
            try { File.Copy(FilePath, keep, true); } catch { keep = FilePath; }
            string be; var b = File.Exists(BackupPath) ? Parse(BackupPath, out be) : null;
            if (b != null)
            {
                LoadError = L.T("Die Einstellungsdatei ist fehlerhaft:\n") + err + L.T("\n\nDie letzte funktionierende Sicherung wurde geladen. Deine fehlerhafte Datei liegt unter:\n") + keep;
                return b;
            }
            ScrubPlainKeys();
            var d = Defaults(); d.guardOriginal = true;
            LoadError = L.T("Die Einstellungsdatei ist fehlerhaft:\n") + err + L.T("\n\nBarX nutzt vorerst Standardwerte und überschreibt deine Datei NICHT. Bitte korrigieren und „Einstellungen neu laden“ wählen. Kopie:\n") + keep;
            return d;
        }

        /// <summary>Fehlende Felder (z. B. nach Update) mit Standardwerten füllen.</summary>
        static void Merge(Settings s, Settings d)
        {
            foreach (var p in typeof(Settings).GetProperties())
            {
                if (!p.CanWrite) continue;
                var v = p.GetValue(s, null);
                if (v == null) p.SetValue(s, p.GetValue(d, null), null);
                else if (v is int && (int)v == 0 && (p.Name == "WordGoal" || p.Name == "PomodoroMinutes" || p.Name == "BreakMinutes" || p.Name == "TalkMinutes"))
                    p.SetValue(s, p.GetValue(d, null), null);
            }
        }

        // ---- API-Schlüssel: Windows DPAPI (CryptProtectData), gebunden an das Windows-Benutzerkonto ----
        const string DpapiPrefix = "dpapi:";
        static readonly byte[] KeyEntropy = System.Text.Encoding.UTF8.GetBytes("BarX-AnthropicKey-v1");

        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        struct DataBlob { public int cbData; public IntPtr pbData; }
        [System.Runtime.InteropServices.DllImport("crypt32.dll", SetLastError = true, CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
        static extern bool CryptProtectData(ref DataBlob dataIn, string desc, ref DataBlob entropy, IntPtr reserved, IntPtr prompt, int flags, ref DataBlob dataOut);
        [System.Runtime.InteropServices.DllImport("crypt32.dll", SetLastError = true, CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
        static extern bool CryptUnprotectData(ref DataBlob dataIn, IntPtr desc, ref DataBlob entropy, IntPtr reserved, IntPtr prompt, int flags, ref DataBlob dataOut);
        [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern IntPtr LocalFree(IntPtr h);
        const int CRYPTPROTECT_UI_FORBIDDEN = 1;

        static DataBlob Blob(byte[] b)
        {
            var p = System.Runtime.InteropServices.Marshal.AllocHGlobal(Math.Max(1, b.Length));
            System.Runtime.InteropServices.Marshal.Copy(b, 0, p, b.Length);
            return new DataBlob { cbData = b.Length, pbData = p };
        }

        static byte[] Dpapi(byte[] data, bool protect)
        {
            DataBlob inp = Blob(data), ent = Blob(KeyEntropy), outp = new DataBlob();
            try
            {
                bool ok = protect ? CryptProtectData(ref inp, "BarX", ref ent, IntPtr.Zero, IntPtr.Zero, CRYPTPROTECT_UI_FORBIDDEN, ref outp)
                                  : CryptUnprotectData(ref inp, IntPtr.Zero, ref ent, IntPtr.Zero, IntPtr.Zero, CRYPTPROTECT_UI_FORBIDDEN, ref outp);
                if (!ok) throw new System.ComponentModel.Win32Exception(System.Runtime.InteropServices.Marshal.GetLastWin32Error());
                var r = new byte[outp.cbData];
                System.Runtime.InteropServices.Marshal.Copy(outp.pbData, r, 0, outp.cbData);
                return r;
            }
            finally
            {
                // Klartext im Speicher überschreiben, dann freigeben
                if (inp.pbData != IntPtr.Zero) { System.Runtime.InteropServices.Marshal.Copy(new byte[inp.cbData], 0, inp.pbData, inp.cbData); System.Runtime.InteropServices.Marshal.FreeHGlobal(inp.pbData); }
                System.Runtime.InteropServices.Marshal.FreeHGlobal(ent.pbData);
                if (outp.pbData != IntPtr.Zero) LocalFree(outp.pbData);
            }
        }

        /// <summary>Selbsttest (läuft beim Foto-Lauf): DPAPI hin und zurück, ohne echte Daten.</summary>
        public static string SelfTestDpapi()
        {
            try
            {
                var t = new Settings(); t.SetApiKey("sk-test-123-äöü");
                bool enc = t.AnthropicKey.StartsWith(DpapiPrefix) && !t.AnthropicKey.Contains("sk-test");
                string back = t.ApiKey();
                return (enc && back == "sk-test-123-äöü") ? "DPAPI OK (" + t.AnthropicKey.Length + " Zeichen verschlüsselt)" : "DPAPI FEHLER: enc=" + enc + " back=" + back;
            }
            catch (Exception ex) { return "DPAPI FEHLER: " + ex.Message; }
        }

        public bool HasApiKey { get { return !string.IsNullOrWhiteSpace(AnthropicKey); } }
        bool IsProtectedKey { get { return AnthropicKey != null && AnthropicKey.StartsWith(DpapiPrefix, StringComparison.Ordinal); } }

        /// <summary>Entschlüsselter Schlüssel für die Anfrage (null, wenn keiner da ist oder er nicht entschlüsselt werden kann,
        /// z. B. nach Umzug auf ein anderes Windows-Konto).</summary>
        public string ApiKey()
        {
            if (!HasApiKey) return null;
            if (!IsProtectedKey) return AnthropicKey.Trim();      // noch nicht umgewandelt
            try { return System.Text.Encoding.UTF8.GetString(Dpapi(Convert.FromBase64String(AnthropicKey.Substring(DpapiPrefix.Length)), false)); }
            catch { return null; }
        }

        public void SetApiKey(string plain)
        {
            AnthropicKey = string.IsNullOrEmpty(plain) ? "" : DpapiPrefix + Convert.ToBase64String(Dpapi(System.Text.Encoding.UTF8.GetBytes(plain), true));
        }

        /// <summary>Klartext-Schlüssel (z. B. von Hand in settings.json eingetragen) verschlüsseln.</summary>
        bool MigrateApiKey()
        {
            if (!HasApiKey || IsProtectedKey) return false;
            try { SetApiKey(AnthropicKey.Trim()); return true; } catch { return false; }
        }

        /// <summary>Klartext-Schlüssel aus Sicherungen und Kopien entfernen (settings.json.bak, settings.kaputt-*.json, .tmp).</summary>
        static void ScrubPlainKeys()
        {
            try
            {
                var rx = new System.Text.RegularExpressions.Regex("(\"AnthropicKey\"\\s*:\\s*\")(?!dpapi:)([^\"]+)(\")");
                foreach (var f in Directory.GetFiles(Dir, "settings*"))
                {
                    if (string.Equals(f, FilePath, StringComparison.OrdinalIgnoreCase)) continue;
                    string t = File.ReadAllText(f, System.Text.Encoding.UTF8);
                    if (!rx.IsMatch(t)) continue;
                    File.WriteAllText(f, rx.Replace(t, "$1$3"), new System.Text.UTF8Encoding(true));
                }
            }
            catch { }
        }

        /// <summary>Nach dem Laden: Klartext-Schlüssel verschlüsseln und überall entfernen.</summary>
        static Settings Secure(Settings s)
        {
            if (s.MigrateApiKey() && !s.guardOriginal) { s.Save(); }
            ScrubPlainKeys();
            return s;
        }

        public static string SaveError;
        /// <summary>Wird bei jedem fehlgeschlagenen Speichern ausgelöst (Text = Grund). Die Oberfläche zeigt es an –
        /// so muss nicht jede aufrufende Stelle den Rückgabewert prüfen.</summary>
        public static event Action<string> SaveFailed;
        static readonly object saveLock = new object();

        static bool Failed(string msg)
        {
            SaveError = msg;
            var h = SaveFailed; if (h != null) try { h(msg); } catch { }
            return false;
        }

        /// <summary>Sicheres Speichern: erst in eine Temp-Datei schreiben, dann atomar ersetzen; die vorige Version wird zu .bak.
        /// Kein Rückfall auf direktes Überschreiben: klappt das Ersetzen nicht, bleibt die alte Datei unverändert und der Fehler wird gemeldet.</summary>
        public bool Save() { return Save(FilePath); }

        bool Save(string path)
        {
            if (guardOriginal) return Failed(L.T("Nicht gespeichert – die Einstellungsdatei ist fehlerhaft und wird nicht überschrieben. Bitte korrigieren und „Einstellungen neu laden“ wählen."));
            lock (saveLock)
            {
                string tmp = path + ".tmp";
                try
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(path));
                    var json = Pretty(new JavaScriptSerializer().Serialize(this));
                    using (var fs = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None))
                    using (var w = new StreamWriter(fs, new System.Text.UTF8Encoding(true)))
                    { w.Write(json); w.Flush(); fs.Flush(true); }
                }
                catch (Exception ex) { try { File.Delete(tmp); } catch { } return Failed(L.T("Einstellungen konnten nicht gespeichert werden: ") + ex.Message); }

                Exception last = null;
                for (int i = 0; i < 5; i++)   // z. B. kurz von Editor oder Virenscanner gesperrt
                {
                    try
                    {
                        if (File.Exists(path)) File.Replace(tmp, path, path + ".bak", true);
                        else File.Move(tmp, path);
                        SaveError = null; return true;
                    }
                    catch (Exception ex) { last = ex; System.Threading.Thread.Sleep(150); }
                }
                try { File.Delete(tmp); } catch { }
                return Failed(L.T("Einstellungen konnten nicht gespeichert werden (Datei gesperrt?): ") + last.Message + L.T("\nDie bisherige Datei ist unverändert."));
            }
        }

        static string Pretty(string json)
        {
            var sb = new System.Text.StringBuilder(); int ind = 0; bool q = false;
            for (int i = 0; i < json.Length; i++)
            {
                char c = json[i];
                if (q)
                {
                    sb.Append(c);
                    // Copy each JSON escape as a pair, including a literal backslash.
                    if (c == '\\' && i + 1 < json.Length) sb.Append(json[++i]);
                    else if (c == '"') q = false;
                    continue;
                }
                if (c == '"') { q = true; sb.Append(c); }
                else if (c == '{' || c == '[') { sb.Append(c).Append('\n').Append(' ', ++ind * 2); }
                else if (c == '}' || c == ']') { sb.Append('\n').Append(' ', --ind * 2).Append(c); }
                else if (c == ',') { sb.Append(c).Append('\n').Append(' ', ind * 2); }
                else if (c == ':') sb.Append(": ");
                else sb.Append(c);
            }
            return sb.ToString();
        }
    }
}
