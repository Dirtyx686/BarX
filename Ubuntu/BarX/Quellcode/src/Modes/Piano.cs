using System;
using System.Collections.Generic;
using System.Drawing;

namespace BarX.Modes
{
    public sealed class Piano : Mode
    {
        public override string Id { get { return "piano"; } }
        public override string Name { get { return L.T("Piano"); } }
        public override string Glyph { get { return Gl.Music; } }
        readonly PianoSound sound = new PianoSound(); WaveOut audio;
        readonly Dictionary<int, int> fingers = new Dictionary<int, int>();
        readonly HashSet<int> incoming = new HashSet<int>();
        int octave = 3; bool sustain;
        public static bool Black(int pitch) { int p = pitch % 12; return p == 1 || p == 3 || p == 6 || p == 8 || p == 10; }
        public static int Hit(float x, float y, float start, float width, int baseNote)
        {
            if (x < start || x >= start + width) return -1;
            float white = width / 14; int whiteIndex = 0;
            if (y < 34)
                for (int semitone = 0; semitone < 24; semitone++)
                    if (Black(semitone)) { float at = start + whiteIndex * white - white * 0.3f; if (x >= at && x < at + white * 0.6f) return baseNote + semitone; }
                    else whiteIndex++;
            int index = Math.Min(13, (int)((x - start) / white));
            int[] notes = { 0, 2, 4, 5, 7, 9, 11 };
            return baseNote + index / 7 * 12 + notes[index % 7];
        }
        float KeysX { get { return CX + 346; } }
        float KeysWidth { get { return Bar.W - KeysX - 8; } }
        public override void Enter() { if (!S.InstrumentsMuted) { audio = new WaveOut(sound.Render); if (!audio.Start()) { audio = null; E.Toast(L.T("Keine Audioausgabe verfügbar")); } } }
        public override void Leave() { LeaveNotes(); if (audio != null) { audio.Dispose(); audio = null; } }
        void Note(Touches.T touch)
        {
            int note = Hit(touch.X, touch.Y, KeysX, KeysWidth, (octave + 1) * 12), previous;
            if (fingers.TryGetValue(touch.Id, out previous) && previous == note) return;
            sound.Off(touch.Id); E.Midi.Notes.Off(touch.Id); fingers.Remove(touch.Id);
            if (note < 0) return;
            fingers[touch.Id] = note; sound.On(touch.Id, note, E.Midi.Velocity); E.Midi.Notes.On(touch.Id, note, E.Midi.Channel, E.Midi.Velocity);
        }
        public override void Down(Touches.T touch) { if (touch.X >= KeysX) Note(touch); }
        public override void Move(Touches.T touch) { if (touch.DownX >= KeysX) Note(touch); }
        public override void Up(Touches.T touch)
        { if (touch.DownX >= KeysX) { sound.Off(touch.Id); E.Midi.Notes.Off(touch.Id); fingers.Remove(touch.Id); } else base.Up(touch); }
        public override void Midi(int status, int note, int value)
        {
            if ((status & 15) != E.Midi.Channel) return;
            int kind = status & 0xF0, token = 1000 + note;
            if (kind == 0x90 && value > 0) { incoming.Add(note); sound.On(token, note, value); }
            else if (kind == 0x80 || kind == 0x90) { incoming.Remove(note); sound.Off(token); }
            else if (kind == 0xB0 && note == 64) { sustain = value >= 64; sound.Sustain(sustain); }
            else if (kind == 0xB0 && (note == 120 || note == 123)) { sustain = false; sound.Clear(); fingers.Clear(); incoming.Clear(); }
        }
        protected override void Paint(Graphics g)
        {
            Btn(g, R(CX, 65), "−", null, () => { octave = Math.Max(0, octave - 1); LeaveNotes(); });
            Btn(g, R(CX + 70, 86), "C" + octave, null, null);
            Btn(g, R(CX + 161, 65), "+", null, () => { octave = Math.Min(7, octave + 1); LeaveNotes(); });
            Btn(g, R(CX + 232, 104), L.T("Sustain"), null, () => { sustain = !sustain; sound.Sustain(sustain); E.Midi.Cc(64, sustain ? 127 : 0, E.Midi.Channel); }, sustain ? Bar.Accent : (Color?)null, null, 15);
            float white = KeysWidth / 14; int whiteIndex = 0, baseNote = (octave + 1) * 12;
            int[] notes = { 0, 2, 4, 5, 7, 9, 11 };
            for (int i = 0; i < 14; i++)
            {
                int note = baseNote + i / 7 * 12 + notes[i % 7];
                var bounds = new RectangleF(KeysX + i * white + 1, 3, white - 2, 54);
                bool pressed = fingers.ContainsValue(note) || incoming.Contains(note);
                Bar.FillRound(g, pressed ? Color.FromArgb(80, 175, 245) : Color.FromArgb(235, 235, 240), bounds, 3);
                Bar.Text(g, new[] { "C", "D", "E", "F", "G", "A", "B" }[i % 7] + (i % 7 == 0 ? (octave + i / 7).ToString() : ""), Bar.Ui(12), Color.FromArgb(65, 65, 70), new RectangleF(bounds.X, 39, bounds.Width, 18));
            }
            for (int semitone = 0; semitone < 24; semitone++)
                if (Black(semitone))
                {
                    var bounds = new RectangleF(KeysX + whiteIndex * white - white * 0.3f, 3, white * 0.6f, 31);
                    Bar.FillRound(g, fingers.ContainsValue(baseNote + semitone) || incoming.Contains(baseNote + semitone) ? Bar.Accent : Color.FromArgb(24, 24, 28), bounds, 3);
                }
                else whiteIndex++;
        }
        void LeaveNotes() { fingers.Clear(); incoming.Clear(); sound.Clear(); sustain = false; E.Midi.Notes.Clear(); E.Midi.Cc(64, 0, E.Midi.Channel); }
    }
}
