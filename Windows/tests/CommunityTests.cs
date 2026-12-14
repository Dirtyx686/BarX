using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Web.Script.Serialization;
using BarX;
using BarX.Modes;

static class CommunityTests
{
    static int checks;
    static void Check(bool value, string message) { if (!value) throw new Exception(message); checks++; }
    static object Field(object target, string name) { return target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(target); }
    static void Reject(Action action, string message) { try { action(); } catch (ArgumentOutOfRangeException) { checks++; return; } throw new Exception(message); }
    sealed class Probe : Mode
    {
        public float X, Y; public int Downs, Ups;
        public override string Id { get { return "probe"; } }
        public override string Name { get { return "Probe"; } }
        public override string Glyph { get { return "+"; } }
        public override void Down(Touches.T t) { X = t.X; Y = t.Y; Downs++; }
        public override void Up(Touches.T t) { X = t.X; Y = t.Y; Ups++; }
        protected override void Paint(Graphics g) { g.FillRectangle(Brushes.Lime, Bar.CX, 0, Bar.CW, Bar.H); g.FillRectangle(Brushes.Magenta, Bar.W - 50, 0, 50, Bar.H); }
    }
    static float Raw(Engine engine, float content) { return Bar.CX + (content - Bar.CX) * (engine.Dock.Left - Bar.CX) / (Bar.W - Bar.CX - 1); }
    static void Tap(Engine engine, float x, float y = 30) { engine.OnTouch(9, x, y, TouchPhase.Down); engine.OnTouch(9, x, y, TouchPhase.Up); }
    static void Snapshot(Engine engine, string dir, string name) { engine.RenderOnly(); if (dir != "") engine.Frame.Save(Path.Combine(dir, name + ".png"), ImageFormat.Png); }

    static void Notes()
    {
        var sent = new List<int>(); var notes = new MidiNotes(sent.Add);
        notes.On(1, 60, 2, 100); notes.On(1, 60, 2, 100); notes.On(2, 60, 2, 70);
        Check(sent.SequenceEqual(new[] { MidiNotes.Message(0x92, 60, 100) }), "Shared notes must have exactly one Note On.");
        notes.On(1, 62, 2, 90); notes.Off(2); notes.Off(1); notes.Off(1);
        Check(sent.SequenceEqual(new[] { MidiNotes.Message(0x92,60,100), MidiNotes.Message(0x92,62,90), MidiNotes.Message(0x82,60,0), MidiNotes.Message(0x82,62,0) }), "A slide and duplicate-finger release must balance all notes.");
        sent.Clear();
        for (int channel = 0; channel < 16; channel++) notes.On(channel, 60, channel, 127);
        notes.Clear(); notes.Clear(); Check(sent.Count == 32, "Panic must clear each channel exactly once.");
        for (int channel = 0; channel < 16; channel++) Check(sent[channel + 16] == MidiNotes.Message(0x80 | channel, 60, 0), "Note Off must retain its original channel.");
        sent.Clear(); notes.On(1, 900, 20, 0); notes.Off(1);
        Check(sent[0] == MidiNotes.Message(0x9F,127,1) && sent[1] == MidiNotes.Message(0x8F,127,0), "MIDI ranges must be bounded.");
        var settings = Settings.Defaults(); settings.MidiChannel = 12;
        var midi = new MusicMidi(() => settings, action => action()); int status = 0;
        midi.Received = (s,n,v) => status = s; midi.Panic();
        Check(status == 0xBB && midi.Channel == 11, "Panic must stop local notes on the selected channel.");
        midi.Dispose();
    }
    static void PianoKeysAndAudio()
    {
        int[] white = { 0,2,4,5,7,9,11 };
        for (int i = 0; i < 14; i++) Check(Piano.Hit(100 + i * 100 + 50, 50, 100, 1400, 48) == 48 + i/7*12 + white[i%7], "White-key hit test.");
        int wi = 0;
        for (int i = 0; i < 24; i++)
            if (Piano.Black(i)) Check(Piano.Hit(100 + wi * 100, 10, 100,1400,48) == 48+i, "Black keys must win only in the top row."); else wi++;
        Check(Piano.Hit(99,20,100,1400,48) == -1 && Piano.Hit(1500,20,100,1400,48) == -1, "Outside keys must not sound.");
        var audio = new PianoSound(); var samples = new float[44100];
        audio.On(1,60,100); audio.Render(samples);
        Check(samples.Any(s => Math.Abs(s) > .01f) && samples.All(s => !float.IsNaN(s) && Math.Abs(s) <= 1), "Piano audio must be finite and bounded.");
        audio.Sustain(true); audio.Off(1); audio.Render(samples);
        Check(samples.Skip(43000).Any(s => Math.Abs(s) > .001f), "Sustain must keep a released note audible.");
        audio.Sustain(false); audio.Render(samples);
        Check(samples.Skip(43000).All(s => Math.Abs(s) < .0001f), "Releasing sustain must stop the note.");
        audio.Clear(); audio.Render(samples); Check(samples.All(s => s == 0), "Panic must produce silence.");
    }
    static void PianoSustainReuse()
    {
        var piano = new PianoSound(); var single = new PianoSound();
        var voices = (IList)Field(piano, "voices");
        var chord = new float[8192]; var reference = new float[chord.Length];
        piano.Sustain(true); piano.On(7, 60, 100); piano.Off(7);
        piano.On(7, 64, 100); single.On(7, 64, 100);
        piano.Render(chord); single.Render(reference);
        Check(voices.Count == 2 && chord.Zip(reference, (a,b) => Math.Abs(a-b)).Max() > .01f,
            "Reusing a finger under sustain must keep the first note sounding with the second.");
        piano.Sustain(false); piano.Render(chord); single.Render(reference);
        piano.Render(chord); single.Render(reference);
        Check(voices.Count == 1 && chord.SequenceEqual(reference),
            "Pedal release must fade the old note while the second key keeps sounding.");
        piano.Off(7); piano.On(7, 67, 100);
        Check(voices.Count == 2, "Reusing a released finger must also preserve a normal release tail.");
        piano.Off(7); piano.Render(chord);
        Check(voices.Count == 0, "Both release tails must end.");
        piano.Sustain(true);
        for (int i = 0; i < 80; i++) { piano.On(7, 36 + i % 36, 100); piano.Off(7); }
        Check(voices.Count == 48, "Repeated strikes under sustain must stay within the 48-voice limit.");
        piano.Sustain(false); piano.Render(chord);
        Check(voices.Count == 0, "Releasing the pedal must drain the full voice bank.");
    }

    static void HardwareReportsAndSeek()
    {
        foreach (int value in new[] {0,100,14660,1000000})
        {
            var report = SystemControls.KeyboardLevelReport(value);
            Check(report.Length == 9 && report[0] == 1 && BitConverter.ToInt32(report,1) == value && BitConverter.ToInt32(report,5) == 0x5E, "Brightness report payload and padding.");
        }
        foreach (bool on in new[] {true,false})
        {
            var report = SystemControls.KeyboardPowerReport(on);
            Check(report.Length == 9 && report[0] == 3 && report[1] == (on?1:0) && BitConverter.ToInt32(report,2) == 0x5E && report.Skip(6).All(b => b == 0), "Power report layout.");
        }
        Reject(() => SystemControls.KeyboardLevelReport(-1), "Negative HID values must be rejected.");
        Check(SystemControls.ValidKeyboardCaps(0xFF00,15,9,true,true,true,true,100,14660), "Known descriptor must pass.");
        Check(!SystemControls.ValidKeyboardCaps(0xFF01,15,9,true,true,true,true,100,14660), "Wrong page must fail.");
        Check(!SystemControls.ValidKeyboardCaps(0xFF00,14,9,true,true,true,true,100,14660), "Wrong usage must fail.");
        Check(!SystemControls.ValidKeyboardCaps(0xFF00,15,8,true,true,true,true,100,14660), "Wrong report length must fail.");
        for (int missing = 0; missing < 4; missing++) Check(!SystemControls.ValidKeyboardCaps(0xFF00,15,9,missing!=0,missing!=1,missing!=2,missing!=3,100,14660), "Incomplete descriptors must not receive writes.");
        Check(!SystemControls.ValidKeyboardCaps(0xFF00,15,9,true,true,true,true,10,9), "Invalid ranges must fail.");
        Check(MediaState.SeekTarget(100,1100,100,1100,.25) == 350, "Seek uses an absolute timeline offset.");
        Check(MediaState.SeekTarget(100,1100,300,900,-2) == 300 && MediaState.SeekTarget(100,1100,300,900,2) == 900, "Seek clamps to the supported interval.");
        Reject(() => MediaState.SeekTarget(1,1,1,1,.5), "Zero-duration seeks must fail.");
        Reject(() => MediaState.SeekTarget(0,100,200,300,.5), "Disjoint seek ranges must fail.");
        Reject(() => MediaState.SeekTarget(0,100,0,100,double.NaN), "Invalid seek positions must fail.");
    }
    static void PianoNavigation(Engine engine, float keysX, Dictionary<int, int> fingers)
    {
        foreach (int count in new[] { 7, 8, 14, 70 })
        {
            engine.S.PianoVisibleWhiteKeys = count;
            engine.S.PianoFirstWhiteKey = 0;
            float keyWidth = (Bar.W - 8 - keysX) / count;
            foreach (int direction in new[] { 1, -1 })
            {
                var played = new HashSet<int>();
                for (int page = 0; page < 12; page++)
                {
                    // White key centres and the boundaries where black keys can be played.
                    for (int half = 1; half < 2 * count; half++)
                    {
                        float x = Raw(engine, keysX + half * keyWidth / 2);
                        engine.OnTouch(4, x, 20, TouchPhase.Down);
                        played.Add(fingers[4]);
                        engine.OnTouch(4, x, 20, TouchPhase.Up);
                    }
                    int previous = engine.S.PianoFirstWhiteKey;
                    Tap(engine, Raw(engine, Bar.CX + (direction > 0 ? 64 : 20)));
                    if (engine.S.PianoFirstWhiteKey == previous) break;
                }
                Check(played.SetEquals(Enumerable.Range(0, 128)),
                    "Every MIDI note must be reachable when paging in either direction at width " + count + ".");
            }
        }
    }

    static void Surface(string dir)
    {
        var settings = new JavaScriptSerializer().Deserialize<Settings>("{\"Profile\":\"alles\"}");
        typeof(Settings).GetMethod("Merge", BindingFlags.NonPublic|BindingFlags.Static).Invoke(null, new object[] { settings, Settings.Defaults() });
        settings.NoSave(); settings.InstrumentsMuted = true;
        Check(!settings.ControlStripOff && settings.ControlStripButtons.Count == 3 && settings.FavoriteModes.Contains("piano"), "Old settings must receive the new defaults.");
        var engine = new Engine(settings); var probe = new Probe { E = engine }; engine.ShowForPhoto(probe);
        Check(engine.All.Count == 31, "All 31 modes must remain registered.");
        engine.RenderOnly();
        foreach (bool expanded in new[] {false,true})
        {
            engine.Dock.Expanded = expanded; engine.RenderOnly();
            Check(engine.Frame.GetPixel(engine.Dock.Left - 8,30).ToArgb() == Color.Magenta.ToArgb(), "Scaling must retain the right edge of existing modes.");
            float raw = engine.Dock.Left - 20, expected = engine.Dock.ContentX(raw);
            Tap(engine, raw, 48); Check(Math.Abs(probe.X - expected) < .1 && probe.Y == 48, "Mode touch coordinates must follow the scaled image.");
            int downs = probe.Downs;
            engine.OnTouch(5, engine.Dock.Left + 20,30,TouchPhase.Down); engine.OnTouch(5, engine.Dock.Left + 20,30,TouchPhase.Up);
            Check(probe.Downs == downs && engine.Dock.Expanded != expanded, "The dock must receive its own touches and expand/collapse.");
        }
        engine.Dock.Expanded = false; engine.RenderOnly();
        engine.OnTouch(2, Raw(engine,1000),50,TouchPhase.Down); engine.OnTouch(2,Bar.W-1,50,TouchPhase.Up);
        Check(probe.X > Bar.W-3 && probe.Ups >= 3, "A mode gesture crossing the dock must still release in the mode.");
        engine.S.ControlStripOff = true; engine.ApplyChromeLayout(); Check(engine.Dock.Width == 0 && engine.Dock.ContentX(1000) == 1000, "The control strip must be optional.");
        engine.S.ControlStripOff = false; engine.ApplyChromeLayout();
        engine.PickerOpen = true; engine.RenderOnly();
        var picker = (IList)Field(engine,"pickerList"); Check(picker.Count == 6, "Favorites must reduce the initial navigation.");
        Tap(engine,Raw(engine,Bar.CX + 230)); engine.RenderOnly(); Check(((IList)Field(engine,"pickerList")).Count == 31, "All modes must remain reachable.");
        engine.S.FavoriteModes.Clear(); Tap(engine,Raw(engine,Bar.CX + 230)); engine.RenderOnly(); Check(((IList)Field(engine,"pickerList")).Count == 0, "An intentionally empty favorite list must stay empty.");
        Tap(engine,Raw(engine,Bar.CX + 230)); engine.RenderOnly(); Check(((IList)Field(engine,"pickerList")).Count == 31, "An empty favorite list must still expose All modes.");
        engine.S.FavoriteModes = Settings.Defaults().FavoriteModes;
        Snapshot(engine,dir,"all-modes");
        var piano = engine.Find("piano"); engine.ShowForPhoto(piano);
        const int keyboardOffset = 410;
        float keyX = Bar.CX + keyboardOffset + 20;
        engine.OnTouch(1,Raw(engine,keyX),50,TouchPhase.Down);
        var fingers = (Dictionary<int,int>)Field(piano,"fingers");
        Check(settings.PianoFirstWhiteKey == 28 && settings.PianoVisibleWhiteKeys == 14 && fingers[1] == 48, "Legacy settings must show two octaves from C3.");
        engine.RenderOnly();
        Tap(engine, Raw(engine, Bar.CX + 64));
        Check(settings.PianoFirstWhiteKey == 35 && fingers[1] == 48, "Panning must preserve an already pressed C3.");
        float octaveKnob = Raw(engine, Bar.CX + 170), widthKnob = Raw(engine, Bar.CX + 280);
        Tap(engine, octaveKnob);
        Check(settings.PianoVisibleWhiteKeys == 21, "Octave dial tap adds one full octave.");
        engine.OnTouch(7, widthKnob, 30, TouchPhase.Down);
        engine.OnTouch(7, Raw(engine, Bar.CX + 344), 30, TouchPhase.Move);
        engine.OnTouch(7, Raw(engine, Bar.CX + 344), 30, TouchPhase.Up);
        Check(settings.PianoVisibleWhiteKeys == 19, "Dragging the width dial must adjust the keyboard by single white keys.");
        engine.OnTouch(1,Raw(engine,keyX + 2),50,TouchPhase.Move);
        Check(fingers[1] == 48, "Jitter after a viewport change must not transpose a held note.");
        engine.OnTouch(2,Raw(engine,keyX),50,TouchPhase.Down);
        Check(fingers[2] == 60, "New notes must use the changed viewport during play.");
        engine.OnTouch(2,Raw(engine,keyX),50,TouchPhase.Up);
        engine.OnTouch(1,Raw(engine,keyX),50,TouchPhase.Up);
        Check(((IDictionary)Field(piano,"fingers")).Count == 0 && ((IDictionary)Field(engine.Midi.Notes,"tokens")).Count == 0, "Piano release must clear its local and outgoing note.");
        var outgoing = (IDictionary)Field(engine.Midi.Notes, "tokens");
        foreach (int cc in new[] {120, 123})
        {
            engine.OnTouch(4, Raw(engine, keyX), 50, TouchPhase.Down);
            piano.Midi(0xB0 | engine.Midi.Channel, cc, 0);
            Check(fingers.Count == 0 && outgoing.Contains(4), "Incoming all-notes/all-sound-off must silence local audio and leave outgoing ownership with the physical finger.");
            engine.OnTouch(4, Raw(engine, Bar.CX + 64), 30, TouchPhase.Up);
            Check(outgoing.Count == 0, "Lifting a finger outside the keybed after an incoming stop must release its outgoing note.");
        }
        for (int i = 0; i < 12; i++) Tap(engine, Raw(engine, Bar.CX + 64));
        engine.OnTouch(3, Raw(engine, Bar.W - 15), 50, TouchPhase.Down);
        Check(fingers[3] == 127, "The upper navigation limit must expose G9 without sending invalid MIDI notes.");
        engine.OnTouch(3, Raw(engine, Bar.W - 15), 50, TouchPhase.Up);
        for (int i = 0; i < 12; i++) Tap(engine, Raw(engine, Bar.CX + 20));
        engine.OnTouch(3, Raw(engine, keyX), 50, TouchPhase.Down);
        Check(fingers[3] == 0, "The lower navigation limit must expose MIDI note 0.");
        engine.OnTouch(3, Raw(engine, keyX), 50, TouchPhase.Up);
        PianoNavigation(engine, Bar.CX + keyboardOffset, fingers);
        settings.PianoFirstWhiteKey = 28; settings.PianoVisibleWhiteKeys = 14;
        engine.S.MidiChannel = 3; piano.Midi(0x92,60,100); piano.Midi(0xB2,64,127); engine.Midi.Panic();
        Check(((IList)Field(Field(piano,"sound"),"voices")).Count == 0 && !(bool)Field(piano,"sustain"), "Panic must clear incoming sustain and local sound.");
        Snapshot(engine,dir,"piano-compact");
        engine.Dock.Expanded = true; Snapshot(engine,dir,"piano-system");
        engine.Player.State = new MediaState { Available=true, Playing=true, CanSeek=true, Title="BarX · Community demo", Artist="Garage Lab AI", Start=0,End=2400000000,MaxSeek=2400000000,Position=900000000 };
        engine.Dock.MediaPage = true; Snapshot(engine,dir,"piano-media");
        var synth = engine.Find("synth"); engine.ShowForPhoto(synth);
        for (int note=60;note<73;note++) synth.Midi(0x92,note,100);
        int count = ((IDictionary)Field(synth,"voiceSlots")).Count; Check(count == 12, "Synth voice stealing must be bounded.");
        int stolen = 60 + (1000+72) % 12;
        synth.Midi(0x82,stolen,0); Check(((IDictionary)Field(synth,"voiceSlots")).Count == 12, "Old note-off must not release a stolen voice.");
        engine.Midi.Panic(); Check(((IDictionary)Field(synth,"voiceSlots")).Count == 0, "Panic must release all synth voices.");
        foreach (var mode in engine.All)
        {
            engine.ShowForPhoto(mode);
            using (var bitmap = new Bitmap(Bar.W,Bar.H)) using (var g=Graphics.FromImage(bitmap)) { Bar.Setup(g); mode.Draw(g); }
            Snapshot(engine,dir,"mode-" + mode.Id); Check(true,"Render " + mode.Id);
        }
        engine.ShowForPhoto(engine.Find("visualizer")); engine.Current.Demo(0); Snapshot(engine,dir,"visualizer-media");
        engine.Dispose();
    }
    [STAThread] static int Main(string[] args)
    {
        try
        {
            L.Code="en"; Check(L.T("Steuerleiste") == "Control strip" && L.T("MIDI-Eingang") == "MIDI input", "New controls must have English labels.");
            string language = Environment.GetEnvironmentVariable("BARX_TEST_LANGUAGE"); if (!string.IsNullOrEmpty(language)) L.Code=language;
            Notes(); PianoKeysAndAudio(); PianoSustainReuse(); HardwareReportsAndSeek();
            string dir=args.Length>0?args[0]:""; if(dir!="") Directory.CreateDirectory(dir);
            Surface(dir); Console.WriteLine("PASS: " + checks + " community controls, MIDI lifecycle, piano audio, HID validation, seek and render checks."); return 0;
        }
        catch(Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }
}
