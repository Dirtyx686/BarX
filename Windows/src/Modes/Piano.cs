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

        const int MinKeys = 7, MaxKeys = 70, MidiWhiteKeys = 75;
        static readonly int[] WhitePitches = { 0, 2, 4, 5, 7, 9, 11 };
        static readonly string[] WhiteNames = { "C", "D", "E", "F", "G", "A", "B" };
        readonly PianoSound sound = new PianoSound();
        readonly Dictionary<int, int> fingers = new Dictionary<int, int>();
        readonly Dictionary<int, Keyboard> heldLayouts = new Dictionary<int, Keyboard>();
        readonly HashSet<int> incoming = new HashSet<int>();
        WaveOut audio;
        bool sustain;
        int? dialFinger;
        bool octaveDial;
        int initialCount, initialFirst;

        public static bool Black(int pitch)
        {
            int p = pitch % 12;
            return p == 1 || p == 3 || p == 6 || p == 8 || p == 10;
        }
        static int WhiteNote(int index) { return index / 7 * 12 + WhitePitches[index % 7]; }
        static int Clamp(int value, int min, int max) { return Math.Min(max, Math.Max(min, value)); }

        struct Keyboard
        {
            public readonly float X, Width;
            public readonly int First, Count;
            public float WhiteWidth { get { return Width / Count; } }
            public Keyboard(float x, float width, int first, int count)
            { X = x; Width = width; First = first; Count = count; }
            public RectangleF BlackBounds(int slot)
            { return new RectangleF(X + (slot + 0.7f) * WhiteWidth, 3, WhiteWidth * 0.6f, 31); }
            public bool HasBlackAfter(int slot)
            { return slot >= 0 && slot < Count - 1 && Black(WhiteNote(First + slot) + 1); }
            public int Hit(float x, float y)
            {
                if (x < X || x >= X + Width || y < 0 || y >= Bar.H) return -1;
                int slot = Math.Min(Count - 1, (int)((x - X) / WhiteWidth));
                if (y < 34)
                {
                    int left = (x - X) < (slot + 0.5f) * WhiteWidth ? slot - 1 : slot;
                    if (HasBlackAfter(left))
                    {
                        var bounds = BlackBounds(left);
                        if (x >= bounds.Left && x < bounds.Right) return WhiteNote(First + left) + 1;
                    }
                }
                return WhiteNote(First + slot);
            }
        }
        // Two-octave hit test retained for callers using a transposed base note.
        public static int Hit(float x, float y, float start, float width, int baseNote)
        {
            int relative = new Keyboard(start, width, 0, 14).Hit(x, y);
            return relative < 0 ? -1 : baseNote + relative;
        }
        float KeysX { get { return CX + 410; } }
        Keyboard Layout
        {
            get
            {
                int count = Clamp(S.PianoVisibleWhiteKeys, MinKeys, MaxKeys);
                return new Keyboard(KeysX, Bar.W - KeysX - 8, Clamp(S.PianoFirstWhiteKey, 0, MidiWhiteKeys - count), count);
            }
        }
        RectangleF OctaveDial { get { return R(CX + 88, 106); } }
        RectangleF WidthDial { get { return R(CX + 198, 124); } }

        public override void Enter()
        {
            if (!S.InstrumentsMuted)
            {
                audio = new WaveOut(sound.Render);
                if (!audio.Start()) { audio = null; E.Toast(L.T("Keine Audioausgabe verfügbar")); }
            }
        }
        public override void Leave()
        {
            dialFinger = null; heldLayouts.Clear(); fingers.Clear(); incoming.Clear();
            sound.Clear(); sustain = false; E.Midi.Notes.Clear(); E.Midi.Cc(64, 0, E.Midi.Channel);
            if (audio != null) { audio.Dispose(); audio = null; }
        }
        void Note(Touches.T touch, Keyboard keyboard)
        {
            int note = keyboard.Hit(touch.X, touch.Y), previous;
            if (fingers.TryGetValue(touch.Id, out previous) && previous == note) return;
            sound.Off(touch.Id); E.Midi.Notes.Off(touch.Id); fingers.Remove(touch.Id);
            if (note < 0) return;
            fingers[touch.Id] = note;
            sound.On(touch.Id, note, E.Midi.Velocity);
            E.Midi.Notes.On(touch.Id, note, E.Midi.Channel, E.Midi.Velocity);
        }
        public override void Down(Touches.T touch)
        {
            if (touch.X >= KeysX)
            {
                var keyboard = Layout;
                // A second finger can pan or zoom while this finger holds or slides a note.
                heldLayouts[touch.Id] = keyboard;
                Note(touch, keyboard);
            }
            else if (!dialFinger.HasValue && (OctaveDial.Contains(touch.X, touch.Y) || WidthDial.Contains(touch.X, touch.Y)))
            {
                dialFinger = touch.Id;
                octaveDial = OctaveDial.Contains(touch.X, touch.Y);
                initialCount = Layout.Count; initialFirst = Layout.First;
            }
        }
        public override void Move(Touches.T touch)
        {
            Keyboard keyboard;
            if (heldLayouts.TryGetValue(touch.Id, out keyboard)) Note(touch, keyboard);
            else if (dialFinger == touch.Id) AdjustDial(touch, false);
        }
        public override void Up(Touches.T touch)
        {
            if (touch.DownX >= KeysX)
            {
                heldLayouts.Remove(touch.Id);
                sound.Off(touch.Id); E.Midi.Notes.Off(touch.Id); fingers.Remove(touch.Id);
            }
            else if (dialFinger == touch.Id)
            {
                AdjustDial(touch, true);
                dialFinger = null;
                if (Layout.Count != initialCount || Layout.First != initialFirst) S.Save();
            }
            else base.Up(touch);
        }
        void AdjustDial(Touches.T touch, bool released)
        {
            var bounds = octaveDial ? OctaveDial : WidthDial;
            int steps = (int)Math.Round((touch.X - touch.DownX) / 32.0, MidpointRounding.AwayFromZero);
            if (released && !touch.Moved && !touch.LongFired && bounds.Contains(touch.X, touch.Y))
                steps = touch.X < bounds.Left + bounds.Width / 2 ? -1 : 1;
            int count = initialCount;
            if (octaveDial && steps != 0)
            {
                // Start from the next full octave in the direction of travel after a fine adjustment.
                count = ((steps > 0 ? initialCount / 7 : (initialCount + 6) / 7) + steps) * 7;
            }
            if (!octaveDial) count -= steps;
            S.PianoVisibleWhiteKeys = Clamp(count, MinKeys, MaxKeys);
            S.PianoFirstWhiteKey = Clamp(initialFirst, 0, MidiWhiteKeys - S.PianoVisibleWhiteKeys);
        }
        void Pan(int direction)
        {
            var keyboard = Layout;
            // Return to a C boundary when stepping back from the final, partly overlapping page.
            int octave = direction > 0 ? keyboard.First / 7 + 1 : Math.Max(0, keyboard.First - 1) / 7;
            int first = Math.Min(octave * 7, MidiWhiteKeys - keyboard.Count);
            if (first == keyboard.First) return;
            S.PianoFirstWhiteKey = first;
            if (dialFinger.HasValue) initialFirst = first;
            S.Save();
        }
        public override void Midi(int status, int note, int value)
        {
            if ((status & 15) != E.Midi.Channel) return;
            int kind = status & 0xF0, token = 1000 + note;
            if (kind == 0x90 && value > 0) { incoming.Add(note); sound.On(token, note, value); }
            else if (kind == 0x80 || kind == 0x90) { incoming.Remove(note); sound.Off(token); }
            else if (kind == 0xB0 && note == 64) { sustain = value >= 64; sound.Sustain(sustain); }
            else if (kind == 0xB0 && (note == 120 || note == 123))
            {
                dialFinger = null; heldLayouts.Clear(); sustain = false;
                sound.Clear(); fingers.Clear(); incoming.Clear();
            }
        }
        void DrawDial(Graphics g, RectangleF r, string label, string value, float fraction, bool pressed)
        {
            Bar.FillRound(g, pressed ? Bar.KeyHi : Bar.Key, r);
            var arc = new RectangleF(r.X + 7, r.Y + 12, 26, 26);
            using (var track = new Pen(Bar.Dim, 2)) g.DrawArc(track, arc, 135, 270);
            double angle = (135 + fraction * 270) * Math.PI / 180;
            float cx = arc.X + 13, cy = arc.Y + 13;
            using (var pointer = new Pen(Bar.Accent, 3)) g.DrawLine(pointer, cx, cy, cx + 12 * (float)Math.Cos(angle), cy + 12 * (float)Math.Sin(angle));
            Bar.Text(g, label, Bar.Ui(13), Bar.Dim, new RectangleF(r.X + 36, 6, r.Width - 38, 21));
            Bar.Text(g, value, Bar.Ui(17), Bar.Txt, new RectangleF(r.X + 36, 27, r.Width - 38, 25));
        }
        protected override void Paint(Graphics g)
        {
            var keyboard = Layout;
            Btn(g, R(CX, 40), "‹", null, () => Pan(-1));
            Btn(g, R(CX + 44, 40), "›", null, () => Pan(1));
            float zoom = (keyboard.Count - MinKeys) / (float)(MaxKeys - MinKeys);
            DrawDial(g, OctaveDial, L.T("Oktaven"), (keyboard.Count / 7.0).ToString("0.#"), zoom, dialFinger.HasValue && octaveDial);
            DrawDial(g, WidthDial, L.T("Tastenbreite"), Math.Round(1400.0 / keyboard.Count) + "%", 1 - zoom, dialFinger.HasValue && !octaveDial);
            Btn(g, R(CX + 326, 77), L.T("Sustain"), null, () => { sustain = !sustain; sound.Sustain(sustain); E.Midi.Cc(64, sustain ? 127 : 0, E.Midi.Channel); }, sustain ? Bar.Accent : (Color?)null, null, 15);
            for (int i = 0; i < keyboard.Count; i++)
            {
                int index = keyboard.First + i, note = WhiteNote(index);
                var bounds = new RectangleF(keyboard.X + i * keyboard.WhiteWidth + 1, 3, keyboard.WhiteWidth - 2, 54);
                bool pressed = fingers.ContainsValue(note) || incoming.Contains(note);
                Bar.FillRound(g, pressed ? Color.FromArgb(80, 175, 245) : Color.FromArgb(235, 235, 240), bounds, 3);
                string label = WhiteNames[index % 7];
                if (index % 7 == 0 || i == 0) label += (index / 7 - 1).ToString();
                Bar.Text(g, label, Bar.Ui(12), Color.FromArgb(65, 65, 70), new RectangleF(bounds.X, 39, bounds.Width, 18));
            }
            for (int i = 0; i < keyboard.Count - 1; i++)
            {
                if (!keyboard.HasBlackAfter(i)) continue;
                int note = WhiteNote(keyboard.First + i) + 1;
                Bar.FillRound(g, fingers.ContainsValue(note) || incoming.Contains(note) ? Bar.Accent : Color.FromArgb(24, 24, 28), keyboard.BlackBounds(i), 3);
            }
        }
    }
}
