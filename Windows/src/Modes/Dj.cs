using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace BarX.Modes
{
    /// <summary>Ein DJ-Programm mit seinen Tastenkürzeln (aus dj-tasten.txt).</summary>
    public sealed class DjApp
    {
        public string Name;
        public readonly List<string> Procs = new List<string>();
        public readonly Dictionary<string, string> Keys = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public readonly Dictionary<string, string> Labels = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>Anzahl Decks (Zeile „decks = 4“, sonst aus den Endungen .b/.c/.d abgeleitet).</summary>
        public int Decks = 1;
        public static readonly string[] Suffix = { "", ".b", ".c", ".d" };
        /// <summary>Aktionen ohne Deck-Bezug: gelten für jedes Deck.</summary>
        static readonly string[] Global = { "crossfade_left", "crossfade_right", "crossfade_center", "zoom_in", "zoom_out", "undo", "redo", "record" };

        /// <summary>Taste für Deck 0–3 (A–D). Deck B–D nehmen ihre eigene Taste (.b/.c/.d); hat das Programm
        /// nur ein Deck, gilt die Taste von Deck A. null = keine Taste (dann MIDI).</summary>
        public string Key(string action, int deck)
        {
            string k;
            if (deck > 0 && deck < 4 && Keys.TryGetValue(action + Suffix[deck], out k) && k.Length > 0) return k == "-" ? null : k;
            if (deck > 0 && Decks > 1 && Array.IndexOf(Global, action) < 0) return null;
            if (Keys.TryGetValue(action, out k) && k.Length > 0) return k == "-" ? null : k;
            return null;
        }

        /// <summary>„aktion = -“: gibt es in diesem Programm nicht (auch nicht per MIDI).</summary>
        public bool Off(string action) { string k; return Keys.TryGetValue(action, out k) && k == "-"; }

        /// <summary>Hat das Programm für eine Aktion mit diesem Anfang (z. B. „sample“) echte Tasten?</summary>
        public bool HasKeys(string prefix)
        {
            foreach (var kv in Keys) if (kv.Key.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) && kv.Value.Length > 0 && kv.Value != "-") return true;
            return false;
        }

        public bool Matches(string proc) { return MatchLength(proc) > 0; }

        public int MatchLength(string proc)
        {
            if (string.IsNullOrEmpty(proc)) return 0;
            proc = proc.ToLowerInvariant(); int best = 0;
            foreach (var p in Procs) if (p.Length > best && proc.Contains(p)) best = p.Length;
            return best;
        }
    }

    /// <summary>Tastenbelegungen der DJ-Programme: %AppData%\BarX\dj-tasten.txt (wird beim ersten Start angelegt,
    /// Änderungen werden ohne Neustart übernommen). Sendet Tastenkürzel an das DJ-Programm.</summary>
    public static class DjKeys
    {
        public static string FilePath { get { return Path.Combine(Settings.Dir, "dj-tasten.txt"); } }
        public static List<DjApp> Apps = new List<DjApp>();
        public static string MidiPort = "";
        public static string LastError;
        static DateTime stamp;

        public static void Load()
        {
            try
            {
                if (!File.Exists(FilePath)) { Directory.CreateDirectory(Settings.Dir); File.WriteAllText(FilePath, DefaultText.Replace("\n", "\r\n"), new UTF8Encoding(true)); }
                var t = File.GetLastWriteTimeUtc(FilePath);
                if (t == stamp && Apps.Count > 0) return;
                string text = File.ReadAllText(FilePath, Encoding.UTF8);
                if (text.IndexOf("[DJ Studio X]", StringComparison.OrdinalIgnoreCase) < 0)
                {
                    File.AppendAllText(FilePath, ("\n" + DjxSection).Replace("\n", "\r\n"), new UTF8Encoding(false));
                    text = File.ReadAllText(FilePath, Encoding.UTF8); t = File.GetLastWriteTimeUtc(FilePath);
                }
                int sx = text.IndexOf("[DJ Studio X]", StringComparison.OrdinalIgnoreCase);
                int nx = sx < 0 ? -1 : text.IndexOf("\n[", sx + 5, StringComparison.Ordinal);
                string sec = sx < 0 ? "" : (nx < 0 ? text.Substring(sx) : text.Substring(sx, nx - sx));
                if (sx >= 0 && sec.IndexOf("decks", StringComparison.OrdinalIgnoreCase) < 0)
                {
                    int pb = text.IndexOf("play.b = F2", sx, StringComparison.Ordinal);
                    if (pb >= 0 && (nx < 0 || pb < nx))
                    {
                        int eol = text.IndexOf('\n', pb); if (eol < 0) eol = text.Length;
                        string nl = text.IndexOf("\r\n", StringComparison.Ordinal) >= 0 ? "\r\n" : "\n";
                        text = text.Substring(0, eol + (eol < text.Length ? 1 : 0)) + "decks = 4" + nl + "play.c = F3" + nl + "play.d = F4" + nl + text.Substring(Math.Min(text.Length, eol + 1));
                        File.WriteAllText(FilePath, text, new UTF8Encoding(true)); t = File.GetLastWriteTimeUtc(FilePath);
                    }
                }
                Apps = Parse(text.Split('\n')); stamp = t; LastError = null;
            }
            catch (Exception ex)
            {
                LastError = ex.Message;
                if (Apps.Count == 0) Apps = Parse(DefaultText.Split('\n'));
            }
        }

        /// <summary>Programm zum Prozessnamen; bei mehreren Treffern gewinnt der längste (djstudiox vor djstudio).</summary>
        public static DjApp Find(string proc)
        {
            DjApp best = null; int len = 0;
            foreach (var a in Apps) { int l = a.MatchLength(proc); if (l > len) { len = l; best = a; } }
            return best;
        }

        /// <summary>true, wenn gerade ein bekanntes DJ-Programm im Vordergrund ist (für die Automatik).</summary>
        public static bool InFront()
        {
            Load();
            return Find(Sim.ForegroundProcess()) != null;
        }

        static List<DjApp> Parse(IEnumerable<string> lines)
        {
            var list = new List<DjApp>(); DjApp cur = null; bool midi = false; string port = "";
            foreach (var raw in lines)
            {
                string s = raw.Trim();
                if (s.Length == 0 || s[0] == '#') continue;
                if (s[0] == '[' && s.Length > 2 && s[s.Length - 1] == ']')
                {
                    string n = s.Substring(1, s.Length - 2).Trim();
                    midi = n.Equals("MIDI", StringComparison.OrdinalIgnoreCase);
                    cur = midi ? null : new DjApp { Name = n };
                    if (cur != null) list.Add(cur);
                    continue;
                }
                int eq = s.IndexOf('=');
                if (eq <= 0) continue;
                string k = s.Substring(0, eq).Trim(), v = s.Substring(eq + 1).Trim();
                if (midi) { if (k.Equals("port", StringComparison.OrdinalIgnoreCase)) port = v; continue; }
                if (cur == null) continue;
                if (k.Equals("prozess", StringComparison.OrdinalIgnoreCase) || k.Equals("process", StringComparison.OrdinalIgnoreCase))
                {
                    foreach (var p in v.Split(',')) { string q = p.Trim().ToLowerInvariant(); if (q.Length > 0) cur.Procs.Add(q); }
                    continue;
                }
                if (v.StartsWith("|", StringComparison.Ordinal)) v = " " + v;
                int bar = v.LastIndexOf(" | ", StringComparison.Ordinal);
                if (bar >= 0) { string lab = v.Substring(bar + 3).Trim(); v = v.Substring(0, bar).Trim(); if (lab.Length > 0) cur.Labels[k] = lab; }
                cur.Keys[k] = v;
            }
            MidiPort = port;
            foreach (var a in list)
            {
                string d; int n;
                if (a.Keys.TryGetValue("decks", out d) && int.TryParse(d, out n)) { a.Decks = Math.Max(1, Math.Min(4, n)); a.Keys.Remove("decks"); continue; }
                int max = 1;
                foreach (var k in a.Keys.Keys) for (int i = 1; i < 4; i++) if (k.EndsWith(DjApp.Suffix[i], StringComparison.OrdinalIgnoreCase)) max = Math.Max(max, i + 1);
                a.Decks = max;
            }
            return list;
        }

        // ---------- Tasten senden ----------
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern short VkKeyScanW(char c);

        static readonly Dictionary<string, int> Named = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase) {
            { "ctrl", 0x11 }, { "strg", 0x11 }, { "control", 0x11 }, { "shift", 0x10 }, { "umschalt", 0x10 }, { "alt", 0x12 }, { "win", 0x5B },
            { "space", 0x20 }, { "leertaste", 0x20 }, { "enter", 0x0D }, { "return", 0x0D }, { "esc", 0x1B }, { "escape", 0x1B }, { "tab", 0x09 },
            { "back", 0x08 }, { "backspace", 0x08 }, { "del", 0x2E }, { "delete", 0x2E }, { "entf", 0x2E }, { "ins", 0x2D }, { "einfg", 0x2D },
            { "home", 0x24 }, { "pos1", 0x24 }, { "end", 0x23 }, { "ende", 0x23 }, { "pgup", 0x21 }, { "bildauf", 0x21 }, { "pgdn", 0x22 }, { "bildab", 0x22 },
            { "left", 0x25 }, { "links", 0x25 }, { "up", 0x26 }, { "hoch", 0x26 }, { "right", 0x27 }, { "rechts", 0x27 }, { "down", 0x28 }, { "runter", 0x28 },
            { "numplus", 0x6B }, { "numminus", 0x6D }, { "nummal", 0x6A }, { "nummul", 0x6A }, { "numgeteilt", 0x6F }, { "numdiv", 0x6F }
        };

        /// <summary>Wandelt z. B. "Ctrl+E", "Alt+Left", "Space", "[" oder "Ctrl++" in Tasten um und sendet sie.
        /// Zeichen werden über das aktuelle Tastaturlayout aufgelöst (z. B. "[" = AltGr+8 auf Deutsch).</summary>
        public static bool Send(string spec)
        {
            var vks = Resolve(spec);
            if (vks == null) return false;
            Sim.Combo(vks.ToArray());
            return true;
        }

        public static List<int> Resolve(string spec)
        {
            if (string.IsNullOrEmpty(spec)) return null;
            var parts = new List<string>(); var sb = new StringBuilder();
            foreach (char c in spec)
            {
                if (c == '+' && sb.ToString().Trim().Length > 0) { parts.Add(sb.ToString().Trim()); sb.Length = 0; }
                else sb.Append(c);
            }
            string last = sb.ToString().Trim(); if (last.Length > 0) parts.Add(last);
            if (parts.Count == 0) return null;
            var mods = new List<int>(); var keys = new List<int>();
            foreach (var p in parts)
            {
                int vk;
                if (Named.TryGetValue(p, out vk)) { if (vk == 0x11 || vk == 0x10 || vk == 0x12 || vk == 0x5B) { if (!mods.Contains(vk)) mods.Add(vk); } else keys.Add(vk); continue; }
                int fn;
                if (p.Length >= 2 && (p[0] == 'F' || p[0] == 'f') && int.TryParse(p.Substring(1), out fn) && fn >= 1 && fn <= 24) { keys.Add(0x6F + fn); continue; }
                if (p.Length >= 4 && p.StartsWith("num", StringComparison.OrdinalIgnoreCase) && p.Length == 4 && char.IsDigit(p[3])) { keys.Add(0x60 + (p[3] - '0')); continue; }
                if (p.Length == 1)
                {
                    short r = VkKeyScanW(p[0]);
                    if (r == -1 || (r & 0xFF) == 0xFF) return null;
                    int st = (r >> 8) & 0xFF;
                    if ((st & 1) != 0 && !mods.Contains(0x10)) mods.Add(0x10);
                    if ((st & 2) != 0 && !mods.Contains(0x11)) mods.Add(0x11);
                    if ((st & 4) != 0 && !mods.Contains(0x12)) mods.Add(0x12);
                    keys.Add(r & 0xFF);
                    continue;
                }
                return null; // unbekannter Tastenname
            }
            if (keys.Count == 0) return null;
            mods.AddRange(keys);
            return mods;
        }

        // ---------- Fenster nach vorne holen ----------
        [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll")] static extern bool BringWindowToTop(IntPtr h);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int cmd);
        [DllImport("user32.dll")] static extern bool AttachThreadInput(uint a, uint b, bool attach);
        [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();

        /// <summary>Sorgt dafür, dass das DJ-Programm die Tasten bekommt. false = Programm läuft nicht oder ließ sich nicht nach vorne holen.</summary>
        public static bool Focus(DjApp app)
        {
            if (app == null) return false;
            if (Find(Sim.ForegroundProcess()) == app) return true;
            IntPtr h = IntPtr.Zero;
            foreach (var p in Process.GetProcesses())
            {
                try { if (h == IntPtr.Zero && Find(p.ProcessName) == app && p.MainWindowHandle != IntPtr.Zero) h = p.MainWindowHandle; }
                catch { }
                finally { p.Dispose(); }
            }
            if (h == IntPtr.Zero) return false;
            if (IsIconic(h)) ShowWindow(h, 9);
            IntPtr fg = Native.GetForegroundWindow(); uint pid;
            uint ft = Native.GetWindowThreadProcessId(fg, out pid), me = GetCurrentThreadId();
            bool att = ft != 0 && ft != me && AttachThreadInput(me, ft, true);
            SetForegroundWindow(h); BringWindowToTop(h);
            if (att) AttachThreadInput(me, ft, false);
            Thread.Sleep(40);
            return Native.GetForegroundWindow() == h;
        }

        /// <summary>Ist ein Prozess dieses Programms gestartet?</summary>
        public static DjApp Running()
        {
            DjApp found = null;
            foreach (var p in Process.GetProcesses())
            {
                try { if (found == null) found = Find(p.ProcessName); }
                catch { }
                finally { p.Dispose(); }
            }
            return found;
        }

        /// <summary>MIDI-Notennummern der Aktionen (Kanal 1 = Deck A, Kanal 2 = Deck B).</summary>
        public static readonly string[] MidiActions = {
            "", "play", "cue", "stop", "loop", "loop_half", "loop_double", "sync", "cut", "scrub_left", "scrub_right",
            "loop_in", "loop_out", "prev_cue", "next_cue", "zoom_in", "zoom_out", "undo", "redo", "record", "center",
            "fx1", "fx2", "fx3", "fx4", "crossfade_left", "crossfade_right", "crossfade_center"
        };

        public static int NoteOf(string action)
        {
            if (action.StartsWith("sample", StringComparison.Ordinal)) { int n; if (int.TryParse(action.Substring(6), out n) && n >= 1 && n <= 8) return 35 + n; }
            return Array.IndexOf(MidiActions, action);
        }

        public const int CcCrossfader = 8, CcFilter = 9;

        const string DefaultHead =
@"# BarX – DJ-Leiste: Tastenkürzel je DJ-Programm
# Änderungen werden sofort übernommen (Datei speichern genügt).
#
# [Name]              beginnt ein Programm
# prozess = a, b      Teil des Prozessnamens (Task-Manager → Details), mehrere mit Komma
# aktion = Tasten     z. B. Space, Ctrl+E, Alt+Left, F9, [, Ctrl++, Num5
# aktion.b = Tasten   eigene Taste für Deck B (sonst gilt die Taste von Deck A)
# aktion = Tasten | Beschriftung   eigener Text auf der Touch Bar
#
# Aktionen:
#   Deck:       play cue stop loop loop_half loop_double sync cut scrub_left scrub_right
#   FX:         crossfade_left crossfade_right crossfade_center fx1 fx2 fx3 fx4
#   Sampler:    sample1 … sample8
#   Werkzeuge:  zoom_in zoom_out loop_in loop_out prev_cue next_cue undo redo record center
#
# Fehlt eine Taste, schickt BarX stattdessen MIDI (wenn ein MIDI-Port da ist, siehe [MIDI] unten).
# Tastennamen: Ctrl/Strg, Shift, Alt, Win, Space, Enter, Esc, Tab, Back, Del, Home/Pos1, End,
#   PgUp, PgDn, Left, Right, Up, Down, F1–F24, Num0–Num9, NumPlus, NumMinus – oder ein einzelnes Zeichen.
#
# Weiteres Programm hinzufügen: Abschnitt kopieren, Namen und prozess anpassen.

";

        const string DjxSection =
@"[DJ Studio X]
# Dein eigenes Programm (DJStudioX.exe). F1/F2 = Play Deck A/B, alles andere per MIDI:
# Decks A–D über den Deck-Knopf. loopMIDI-Port „BarX“ anlegen, in DJ Studio X unter Controller den Port wählen und
# „BarX.djx-controller.json“ (BarX-Ordner\DJ Studio X) dem Gerät zuweisen.
prozess = djstudiox
decks = 4
play = F1
play.b = F2
play.c = F3
play.d = F4
cut = | Cut zum Deck
prev_cue = | −16 Beats
next_cue = | +16 Beats
center = | Reloop
fx1 = | FX 1
fx2 = | FX 2
fx3 = | Rückwärts
fx4 = | Master-FX
zoom_in = -
zoom_out = -
undo = -
redo = -
record = -
sample1 = | Pad 1
sample2 = | Pad 2
sample3 = | Pad 3
sample4 = | Pad 4
sample5 = | Pad 5
sample6 = | Pad 6
sample7 = | Pad 7
sample8 = | Pad 8
";

        const string DefaultText = DefaultHead + DjxSection + "\n" +
@"[DJ.Studio]
prozess = dj.studio
play = Space
stop = Home | Anfang
cue = Alt+Left | ◀ Cue
center = Esc | Mitte
cut = Ctrl+E | Cut
scrub_left = Left
scrub_right = Right
loop_in = [
loop_out = ]
prev_cue = Alt+Left
next_cue = Alt+Right
zoom_in = +
zoom_out = -
undo = Ctrl+Z
redo = Ctrl+Y
record = F9
sample1 = Ctrl+1 | Drums
sample2 = Ctrl+2 | Bass
sample3 = Ctrl+3 | Melodie
sample4 = Ctrl+4 | Vocals
sample5 = Ctrl+5 | Instrumental
sample6 = Ctrl+6 | Drums+Bass
sample7 = Ctrl+L | Auswahl
sample8 = Ctrl+D | Duplizieren

[VirtualDJ]
prozess = virtualdj
play = Alt+1
play.b = Alt+7
cue = Alt+2
cue.b = Alt+8
stop = Alt+3
stop.b = Alt+9
loop = Alt+4
loop.b = Alt+0
loop_half = Alt+5
loop_half.b = Alt+-
loop_double = Alt+6
loop_double.b = Alt+=
sync = Alt+Q
sync.b = Alt+U
scrub_left = Alt+W
scrub_left.b = Alt+I
scrub_right = Alt+E
scrub_right.b = Alt+O
crossfade_left = Alt+Left
crossfade_right = Alt+Right
sample1 = Alt+A | Pad 1
sample1.b = Alt+J
sample2 = Alt+S | Pad 2
sample2.b = Alt+K
sample3 = Alt+D | Pad 3
sample3.b = Alt+L
sample4 = Alt+F | Pad 4
sample4.b = Alt+;
sample5 = Alt+Z | Pad 5
sample5.b = Alt+M
sample6 = Alt+X | Pad 6
sample6.b = Alt+,
sample7 = Alt+C | Pad 7
sample7.b = Alt+.
sample8 = Alt+V | Pad 8
sample8.b = Alt+/

[Mixxx]
# Standard-Tasten der englischen Tastaturbelegung von Mixxx
prozess = mixxx
play = D
play.b = L
cue = F
cue.b = ;
loop = Q
loop.b = U
loop_half = W
loop_half.b = I
loop_double = E
loop_double.b = O
loop_in = 2
loop_in.b = 7
loop_out = 3
loop_out.b = 8
sync = 1
sync.b = 6
scrub_left = A
scrub_left.b = J
scrub_right = S
scrub_right.b = K
crossfade_left = G
crossfade_right = H
fx1 = 5 | Quick FX
fx1.b = 0
sample1 = Z | Hotcue 1
sample1.b = M
sample2 = X | Hotcue 2
sample2.b = ,
sample3 = C | Hotcue 3
sample3.b = .
sample4 = V | Hotcue 4
sample4.b = /
record = Ctrl+R

[MIDI]
# Optional: virtueller MIDI-Port (z. B. loopMIDI, Port „BarX“ nennen) für Crossfader, Filter, Effekte.
# Leer = automatisch (Name enthält „BarX“, „loopMIDI“ oder „Loopback“).
# Belegung: Kanal 1 = Deck A, Kanal 2 = Deck B. Crossfader = CC 8 (Kanal 1), Filter = CC 9.
#   Noten: play 1, cue 2, stop 3, loop 4, loop_half 5, loop_double 6, sync 7, cut 8, scrub_left 9, scrub_right 10,
#   loop_in 11, loop_out 12, prev_cue 13, next_cue 14, zoom_in 15, zoom_out 16, undo 17, redo 18, record 19, center 20,
#   fx1–fx4 21–24, crossfade_left 25, crossfade_right 26, crossfade_center 27, sample1–8 36–43
# Im DJ-Programm per „MIDI lernen“ zuordnen (VirtualDJ: Einstellungen → Controller, Mixxx: Einstellungen → Controller → Lernassistent).
port =
";
    }

    /// <summary>Gemeinsamer WinMM-Ausgang für Piano, Synth und DJ.</summary>
    public sealed class MidiOut : IDisposable
    {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct MIDIOUTCAPS
        {
            public ushort wMid, wPid; public uint vDriverVersion;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string szPname;
            public ushort wTechnology, wVoices, wNotes, wChannelMask; public uint dwSupport;
        }
        [DllImport("winmm.dll")] static extern int midiOutGetNumDevs();
        [DllImport("winmm.dll", CharSet = CharSet.Unicode, EntryPoint = "midiOutGetDevCapsW", ExactSpelling = true)] static extern int midiOutGetDevCaps(UIntPtr id, ref MIDIOUTCAPS caps, int size);
        [DllImport("winmm.dll")] static extern int midiOutOpen(out IntPtr h, uint id, IntPtr cb, IntPtr inst, int flags);
        [DllImport("winmm.dll", CharSet = CharSet.Unicode, ExactSpelling = true)] static extern int midiOutGetErrorTextW(int error, StringBuilder text, int length);
        [DllImport("winmm.dll")] static extern int midiOutShortMsg(IntPtr h, int msg);
        [DllImport("winmm.dll")] static extern int midiOutClose(IntPtr h);
        [DllImport("winmm.dll")] static extern int midiOutReset(IntPtr h);

        IntPtr h; public string Name;

        sealed class Port
        {
            public uint Id;
            public string Name;
            public ushort Technology;
        }

        static IEnumerable<Port> Devices()
        {
            int count = midiOutGetNumDevs();
            for (uint id = 0; id < count; id++)
            {
                var caps = new MIDIOUTCAPS();
                if (midiOutGetDevCaps((UIntPtr)id, ref caps, Marshal.SizeOf(typeof(MIDIOUTCAPS))) == 0 && !string.IsNullOrWhiteSpace(caps.szPname))
                    yield return new Port { Id = id, Name = caps.szPname, Technology = caps.wTechnology };
            }
        }

        public static string[] Ports()
        {
            try { return Devices().Select(p => p.Name).Distinct(StringComparer.OrdinalIgnoreCase).ToArray(); }
            catch { return new string[0]; }
        }

        static int AutoPriority(Port port, string inputName)
        {
            if (string.Equals(port.Name, inputName, StringComparison.OrdinalIgnoreCase)) return -1;
            string name = port.Name.ToLowerInvariant();
            var words = name.Split(' ', '-', '_', '.', ':', '(', ')', '[', ']');
            if (words.Contains("in") || words.Contains("input") || words.Contains("eingang")) return -1;
            bool output = words.Contains("out") || words.Contains("output") || words.Contains("ausgang");
            if (name.Contains("barx")) return output ? 0 : 1;
            if (name.Contains("loopmidi") || name.Contains("loopback")) return output ? 2 : 3;
            // MOD_MIDIPORT is a cable. A built-in synthesizer cannot route to a DAW.
            return port.Technology == 1 ? 4 : -1;
        }

        static string ErrorText(int result)
        {
            var text = new StringBuilder(256);
            string code = "WinMM " + result;
            return midiOutGetErrorTextW(result, text, text.Capacity) == 0 ? code + ": " + text : code;
        }

        static IEnumerable<Port> Candidates(string pref, bool allowPartial, string inputName, out string advice)
        {
            advice = null;
            if (pref == "-off-") return Enumerable.Empty<Port>();
            if (!string.IsNullOrEmpty(pref))
            {
                return Devices().Where(p => string.Equals(p.Name, pref, StringComparison.OrdinalIgnoreCase) ||
                    (allowPartial && p.Name.IndexOf(pref, StringComparison.OrdinalIgnoreCase) >= 0))
                    .OrderByDescending(p => string.Equals(p.Name, pref, StringComparison.OrdinalIgnoreCase));
            }
            var ranked = Devices().Select(p => new { Port = p, Rank = AutoPriority(p, inputName) })
                .Where(p => p.Rank >= 0).OrderBy(p => p.Rank).ToList();
            if (ranked.Count == 0)
            {
                advice = L.T("Virtuellen MIDI-Port für die DAW einrichten");
                return Enumerable.Empty<Port>();
            }
            var best = ranked.Where(p => p.Rank == ranked[0].Rank).Select(p => p.Port).ToList();
            if (best.Count > 1)
            {
                advice = L.T("MIDI-Ausgang im Menü auswählen");
                return Enumerable.Empty<Port>();
            }
            return best;
        }

        public bool Available(string pref, bool allowPartial, string inputName)
        {
            string ignored;
            return Candidates(pref, allowPartial, inputName, out ignored).Any(p => string.Equals(p.Name, Name, StringComparison.OrdinalIgnoreCase));
        }

        public static MidiOut Open(string pref, bool allowPartial = false)
        {
            string ignored;
            try { return Open(pref, allowPartial, null, out ignored); } catch { return null; }
        }

        public static MidiOut Open(string pref, bool allowPartial, string inputName, out string error)
        {
            foreach (var port in Candidates(pref, allowPartial, inputName, out error))
            {
                IntPtr handle;
                int result = midiOutOpen(out handle, port.Id, IntPtr.Zero, IntPtr.Zero, 0);
                if (result == 0) { error = null; return new MidiOut { h = handle, Name = port.Name }; }
                if (error == null) error = port.Name + " · " + ErrorText(result);
            }
            if (error == null && !string.IsNullOrEmpty(pref)) error = pref + " · " + L.T("Nicht verbunden");
            return null;
        }

        void Msg(int status, int d1, int d2) { if (h != IntPtr.Zero) midiOutShortMsg(h, status | ((d1 & 0x7F) << 8) | ((d2 & 0x7F) << 16)); }
        public void Send(int packed)
        {
            if (h == IntPtr.Zero) throw new ObjectDisposedException("MidiOut");
            int result = midiOutShortMsg(h, packed);
            if (result != 0) throw new InvalidOperationException(ErrorText(result));
        }
        /// <summary>Tastendruck: Note an (127) und gleich wieder aus.</summary>
        public void Tap(int note, int channel) { Msg(0x90 | channel, note, 127); Msg(0x80 | channel, note, 0); }
        public void Cc(int cc, int value, int channel) { Msg(0xB0 | channel, cc, Math.Max(0, Math.Min(127, value))); }
        public void Dispose() { if (h != IntPtr.Zero) { midiOutReset(h); midiOutClose(h); h = IntPtr.Zero; } }
    }

    /// <summary>DJ-Leiste: Transport, Scrubben, Crossfader/Effekte, Sampler und Werkzeuge für
    /// DJ.Studio, VirtualDJ, Mixxx – und jedes weitere Programm über dj-tasten.txt.</summary>
    public sealed class Dj : Mode
    {
        public override string Id { get { return "dj"; } }
        public override string Name { get { return L.T("DJ"); } }
        public override string Glyph { get { return Gl.Speaker; } }
        public override string Hint { get { return L.T("DJ-Programm lang drücken = Tasten bearbeiten"); } }

        static readonly Color[] DeckColors = { Color.FromArgb(0, 80, 160), Color.FromArgb(150, 80, 0), Color.FromArgb(20, 120, 60), Color.FromArgb(110, 40, 150) };
        static readonly string[] Pages = { "Deck", "FX", "Sampler", "Werkzeuge" };
        static readonly string[][] OwnSounds = {
            new[] { "airhorn", "📢 Airhorn" }, new[] { "sirene", "🚨 Sirene" }, new[] { "rewind", "⏪ Rewind" }, new[] { "scratch", "💿 Scratch" },
            new[] { "drop", "💥 Drop" }, new[] { "laser", "🔫 Laser" }, new[] { "applaus", "👏 Applaus" }, new[] { "gong", "🥢 Gong" } };

        int page; int deck; bool ownSounds = true; int manual = -1;
        DjApp detected; double nextScan; double nextMidiTry;
        MusicMidi midi { get { return E.Midi.OutputReady ? E.Midi : null; } }
        float scrubAcc, xfade = 0.5f, filter = 0.5f; float xfadeSentStep;
        readonly bool[] fxOn = new bool[4];
        readonly double[] padHit = { -9, -9, -9, -9, -9, -9, -9, -9 };
        RectangleF strip, xfRect, filterRect; readonly RectangleF[] pads = new RectangleF[8];

        float X0 { get { return CX + 372; } }
        float W0 { get { return Bar.W - 6 - X0; } }

        public override void Enter()
        {
            DjKeys.Load();
            Detect(true);
            OpenMidi();
            ownSounds = !AppPads(detected);
        }

        public override void Leave()
        {
            if (string.IsNullOrEmpty(E.Midi.LegacyOutputPort)) return;
            E.Midi.LegacyOutputPort = "";
            E.Midi.Ensure(Now);
        }

        public override void Demo(int variant) { DjKeys.Load(); page = variant % Pages.Length; if (DjKeys.Apps.Count > 0) detected = DjKeys.Apps[0]; nextScan = double.MaxValue; }

        void OpenMidi()
        {
            nextMidiTry = Now + 5;
            E.Midi.LegacyOutputPort = DjKeys.MidiPort ?? "";
            E.Midi.Ensure(Now);
        }

        public override void Midi(int status, int note, int value)
        {
            int kind = status & 0xF0, channel = status & 15;
            if (kind == 0xB0 && note == DjKeys.CcCrossfader && channel == 0) { xfade = value / 127f; xfadeSentStep = (float)Math.Round(xfade * 10); }
            if (channel != deck) return;
            if (kind == 0xB0 && note == DjKeys.CcFilter) filter = value / 127f;
            if (kind == 0x90 && value > 0)
                for (int i = 0; i < OwnSounds.Length; i++)
                    if (note == DjKeys.NoteOf("sample" + (i + 1))) { padHit[i] = Now; if (ownSounds && !S.InstrumentsMuted) Sfx.Play(OwnSounds[i][0]); }
        }

        static bool HasAny(DjApp a, string prefix) { foreach (var k in a.Keys.Keys) if (k.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return true; return false; }

        void Detect(bool force)
        {
            if (!force && Now < nextScan) return;
            nextScan = Now + 1.5;
            DjKeys.Load();
            var fg = DjKeys.Find(Sim.ForegroundProcess());
            if (fg != null) { detected = fg; return; }
            if (detected == null || force) detected = DjKeys.Running();
        }

        DjApp Target
        {
            get
            {
                if (manual >= 0 && manual < DjKeys.Apps.Count) return DjKeys.Apps[manual];
                return detected;
            }
        }

        public override void Tick(float dt)
        {
            Detect(false);
            if (midi == null && Now > nextMidiTry) OpenMidi();
        }

        /// <summary>Kann die Aktion ausgeführt werden (Taste vorhanden oder MIDI-Port offen)?</summary>
        bool Can(string action)
        {
            var a = Target;
            if (a != null && a.Off(action)) return false;
            return (a != null && a.Key(action, deck) != null) || midi != null;
        }

        bool AppPads(DjApp a) { return a != null && (a.HasKeys("sample") || (midi != null && HasAny(a, "sample") && !a.Off("sample1"))); }

        string LabelOf(string action, string fallback)
        {
            var a = Target; string l;
            if (a != null && a.Labels.TryGetValue(action, out l)) return l;
            return L.T(fallback);
        }

        void Do(string action, bool quiet = false)
        {
            var app = Target;
            string key = app != null ? app.Key(action, deck) : null;
            if (key != null)
            {
                if (!DjKeys.Focus(app)) { if (!quiet) E.Toast(app.Name + L.T(" läuft nicht – bitte starten")); return; }
                if (!DjKeys.Send(key) && !quiet) E.Toast(L.T("Unbekannte Taste in dj-tasten.txt: ") + key);
                return;
            }
            int note = DjKeys.NoteOf(action);
            if (app != null && app.Off(action)) { if (!quiet) E.Toast(L.T("In ") + app.Name + L.T(" nicht vorhanden")); return; }
            if (midi != null && note > 0) { midi.Tap(note, deck); return; }
            if (quiet) return;
            if (app == null) E.Toast(L.T("Kein DJ-Programm gefunden – DJ Studio X, DJ.Studio, VirtualDJ oder Mixxx starten"));
            else E.Toast(L.T("In ") + app.Name + L.T(" nicht belegt – MIDI-Port „BarX“ fehlt oder Taste in dj-tasten.txt eintragen"), 3.2);
        }

        void KeyBtn(Graphics g, RectangleF r, string action, string label, string glyph, Color? bg = null)
        {
            bool ok = Can(action);
            Btn(g, r, LabelOf(action, label), glyph, () => Do(action), bg, ok ? (Color?)null : Color.FromArgb(110, 110, 118), 17);
        }

        protected override void Paint(Graphics g)
        {
            // Seite
            Btn(g, R(CX, 112), L.T(Pages[page]), null, () => { page = (page + 1) % Pages.Length; }, Color.FromArgb(40, 70, 130), null, 17);
            // Programm (antippen = wechseln, lang = Tasten bearbeiten)
            var ra = R(CX + 118, 170);
            var app = Target;
            Bar.FillRound(g, Pressed(ra) ? Bar.KeyHi : Color.FromArgb(34, 34, 38), ra, 8);
            string nm = app != null ? app.Name : L.T("Kein DJ-Programm");
            string sub = (manual >= 0 ? L.T("fest") : L.T("automatisch")) + (midi != null ? " · MIDI" : "");
            Bar.Text(g, nm, Bar.Ui(16), app != null ? Bar.Txt : Bar.Orange, new RectangleF(ra.X + 6, ra.Y + 2, ra.Width - 12, 28));
            Bar.Text(g, sub, Bar.Ui(11), Bar.Dim, new RectangleF(ra.X + 6, ra.Y + 28, ra.Width - 12, 20));
            Region(ra, () =>
            {
                DjKeys.Load();
                manual++; if (manual >= DjKeys.Apps.Count) manual = -1;
                E.Toast(manual < 0 ? L.T("DJ-Programm: automatisch") : DjKeys.Apps[manual].Name);
            });
            LongRegion(ra, () =>
            {
                DjKeys.Load();
                try { Process.Start("notepad.exe", "\"" + DjKeys.FilePath + "\""); } catch { }
                E.Toast(DjKeys.LastError != null ? L.T("Fehler: ") + DjKeys.LastError : L.T("dj-tasten.txt geöffnet"));
            });
            // Deck A/B
            int decks = app != null ? app.Decks : 2;
            if (deck >= decks) deck = 0;
            var rd = R(CX + 294, 70);
            Btn(g, rd, decks > 1 ? "ABCD".Substring(deck, 1) : "A", null, () =>
            {
                if (decks <= 1) { E.Toast((app != null ? app.Name : "") + L.T(" hat nur ein Deck")); return; }
                deck = (deck + 1) % decks;
                E.Toast(L.T("Deck ") + "ABCD".Substring(deck, 1));
            }, DeckColors[deck], null, 22);
            if (decks > 2) // kleine Punkte: welches von 4 Decks
                for (int i = 0; i < decks; i++)
                    Bar.FillRound(g, i == deck ? Bar.Txt : Bar.Alpha(Bar.Txt, 0.3f), new RectangleF(rd.X + 15 + i * 12, rd.Bottom - 9, 6, 4), 2);

            switch (page)
            {
                case 0: PaintDeck(g); break;
                case 1: PaintFx(g); break;
                case 2: PaintSampler(g); break;
                default: PaintTools(g); break;
            }
        }

        void PaintDeck(Graphics g)
        {
            float bw = 1060;
            string[][] k = {
                new[] { "play", "Play", Gl.Play }, new[] { "cue", "Cue", null }, new[] { "stop", "Stop", Gl.Stop }, new[] { "loop", "Loop", Gl.Refresh },
                new[] { "loop_half", "½", null }, new[] { "loop_double", "×2", null }, new[] { "sync", "Sync", Gl.Link }, new[] { "cut", "Cut", null } };
            for (int i = 0; i < k.Length; i++)
                KeyBtn(g, Cell(i, k.Length, X0, bw, 6), k[i][0], k[i][1], k[i][2], k[i][0] == "play" ? Color.FromArgb(20, 110, 50) : k[i][0] == "cut" ? Color.FromArgb(130, 30, 40) : (Color?)null);
            // Scrub-Streifen
            strip = new RectangleF(X0 + bw + 10, 4, W0 - bw - 10, Bar.H - 8);
            bool on = Pressed(strip);
            Bar.FillRound(g, on ? Color.FromArgb(40, 60, 90) : Color.FromArgb(26, 26, 30), strip, 8);
            float ph = (float)(Now * 3);
            for (float x = strip.X + 6; x < strip.Right - 6; x += 5)
            {
                float hgt = (float)(Math.Abs(Math.Sin(x * 0.037 + ph * 0.2)) * 0.6 + Math.Abs(Math.Sin(x * 0.11)) * 0.4) * (strip.Height - 14) + 3;
                g.FillRectangle(Bar.B(Bar.Alpha(Bar.Teal, on ? 0.75f : 0.4f)), x, strip.Y + (strip.Height - hgt) / 2, 3, hgt);
            }
            Bar.Text(g, Can("scrub_left") ? L.T("◀  wischen = spulen  ▶") : L.T("Scrubben nicht belegt"), Bar.Ui(15), Bar.Txt, strip);
        }

        void PaintFx(Graphics g)
        {
            float x = X0;
            Btn(g, R(x, 84), L.T("◀ Cut"), null, () => Cut(0), Color.FromArgb(130, 30, 40), null, 16); x += 90;
            xfRect = new RectangleF(x, 4, 520, Bar.H - 8); x += 526;
            Btn(g, R(x, 84), L.T("Cut ▶"), null, () => Cut(1), Color.FromArgb(130, 30, 40), null, 16); x += 100;
            Slider(g, xfRect, xfade, L.T("Crossfader"), true);
            for (int i = 0; i < 4; i++)
            {
                var r = R(x + i * 136, 130); int k = i; string a = "fx" + (i + 1);
                bool ok = Can(a);
                Btn(g, r, LabelOf(a, "FX " + (i + 1)), null, () => { fxOn[k] = !fxOn[k]; Do(a); }, fxOn[i] ? Color.FromArgb(120, 50, 170) : (Color?)null, ok ? (Color?)null : Color.FromArgb(110, 110, 118), 17);
            }
            x += 4 * 136 + 10;
            filterRect = new RectangleF(x, 4, Bar.W - 6 - x, Bar.H - 8);
            Slider(g, filterRect, filter, midi != null ? L.T("Filter") : L.T("Filter (nur MIDI)"), false);
        }

        void Slider(Graphics g, RectangleF r, float v, string label, bool center)
        {
            Bar.FillRound(g, Color.FromArgb(30, 30, 34), r, 8);
            if (center) g.FillRectangle(Bar.B(Color.FromArgb(70, 255, 255, 255)), r.X + r.Width / 2 - 1, r.Y + 8, 2, r.Height - 16);
            Bar.Text(g, label, Bar.Ui(13), Bar.Dim, new RectangleF(r.X + 10, r.Y, r.Width - 20, 18), -1);
            float kx = r.X + 14 + v * (r.Width - 28);
            Bar.FillRound(g, Bar.Lerp(Bar.Accent, Bar.Orange, v), new RectangleF(kx - 14, r.Y + 6, 28, r.Height - 12), 6);
        }

        void PaintSampler(Graphics g)
        {
            var app = Target;
            bool appPads = AppPads(app);
            if (!appPads) ownSounds = true;
            Btn(g, R(X0, 110), ownSounds ? L.T("BarX-Sounds") : (app != null ? app.Name : L.T("App")), null,
                () => { ownSounds = !ownSounds; if (!ownSounds && !appPads) { ownSounds = true; E.Toast(L.T("Programm-Pads brauchen Tasten oder MIDI – BarX-Sounds")); } },
                ownSounds ? Color.FromArgb(90, 40, 140) : Color.FromArgb(40, 70, 130), null, 15);
            float px = X0 + 118, pw = Bar.W - 6 - px;
            for (int i = 0; i < 8; i++)
            {
                var r = Cell(i, 8, px, pw, 6); pads[i] = r;
                bool lit = Now - padHit[i] < 0.25;
                Bar.FillRound(g, lit ? Bar.Accent : Pressed(r) ? Bar.KeyHi : Bar.Key, r, 8);
                if (ownSounds) Bar.Text(g, L.T(OwnSounds[i][1]), Bar.Emoji(16), Bar.Txt, r);
                else Bar.Text(g, LabelOf("sample" + (i + 1), "Pad " + (i + 1)), Bar.Ui(16), Can("sample" + (i + 1)) ? Bar.Txt : Bar.Dim, r);
            }
        }

        void PaintTools(Graphics g)
        {
            string[][] k = {
                new[] { "zoom_out", "Zoom −", null }, new[] { "zoom_in", "Zoom +", null }, new[] { "loop_in", "Loop In", null }, new[] { "loop_out", "Loop Out", null },
                new[] { "prev_cue", "◀ Cue", null }, new[] { "next_cue", "Cue ▶", null }, new[] { "center", "Mitte", null },
                new[] { "undo", "Rückgängig", null }, new[] { "redo", "Wiederholen", null }, new[] { "record", "Aufnahme", null } };
            for (int i = 0; i < k.Length; i++)
                KeyBtn(g, Cell(i, k.Length, X0, W0, 6), k[i][0], k[i][1], k[i][2], k[i][0] == "record" ? Color.FromArgb(130, 30, 40) : (Color?)null);
        }

        // ---------- Touch: Scrubben, Schieberegler, Pads ----------
        static bool In(RectangleF r, float x) { return r.Width > 0 && r.Left <= x && x <= r.Right; }

        public override void Down(Touches.T t)
        {
            if (page == 0 && In(strip, t.X)) { scrubAcc = 0; return; }
            if (page == 1 && In(xfRect, t.X)) { SetXfade(t.X); return; }
            if (page == 1 && In(filterRect, t.X)) { SetFilter(t.X); return; }
            if (page == 2) for (int i = 0; i < 8; i++) if (In(pads[i], t.X)) { Pad(i); return; }
        }

        public override void Move(Touches.T t)
        {
            if (page == 0 && In(strip, t.DownX))
            {
                scrubAcc += t.X - t.LastX;
                while (scrubAcc > 22) { scrubAcc -= 22; Do("scrub_right", true); }
                while (scrubAcc < -22) { scrubAcc += 22; Do("scrub_left", true); }
            }
            else if (page == 1 && In(xfRect, t.DownX)) SetXfade(t.X);
            else if (page == 1 && In(filterRect, t.DownX)) SetFilter(t.X);
        }

        public override void Up(Touches.T t)
        {
            if (page == 2) { foreach (var r in pads) if (In(r, t.DownX)) return; }
            base.Up(t);
        }

        void SetXfade(float x)
        {
            float v = Bar.Clamp01((x - xfRect.X - 14) / (xfRect.Width - 28));
            xfade = v;
            if (midi != null) { midi.Cc(DjKeys.CcCrossfader, (int)Math.Round(v * 127), 0); return; }
            // ohne MIDI: je 10 % ein Tastendruck in die jeweilige Richtung
            float step = (float)Math.Round(v * 10);
            while (step > xfadeSentStep) { xfadeSentStep++; Do("crossfade_right", true); }
            while (step < xfadeSentStep) { xfadeSentStep--; Do("crossfade_left", true); }
        }

        void SetFilter(float x)
        {
            filter = Bar.Clamp01((x - filterRect.X - 14) / (filterRect.Width - 28));
            if (midi != null) midi.Cc(DjKeys.CcFilter, (int)Math.Round(filter * 127), deck);
        }

        void Cut(int side)
        {
            xfade = side; xfadeSentStep = side * 10;
            if (midi != null) midi.Cc(DjKeys.CcCrossfader, side * 127, 0);
            Do(side == 0 ? "crossfade_left" : "crossfade_right");
        }

        void Pad(int i)
        {
            padHit[i] = Now;
            if (ownSounds) { if (!S.InstrumentsMuted) Sfx.Play(OwnSounds[i][0]); if (midi != null) midi.Tap(DjKeys.NoteOf("sample" + (i + 1)), deck); return; }
            Do("sample" + (i + 1));
        }
    }
}
