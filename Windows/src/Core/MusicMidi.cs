using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using BarX.Modes;

namespace BarX
{
    /// <summary>Tracks the note actually sent by each finger; duplicate fingers share one Note On/Off pair.</summary>
    public sealed class MidiNotes
    {
        readonly Action<int> send;
        readonly Dictionary<int, int> tokens = new Dictionary<int, int>(), counts = new Dictionary<int, int>();
        public MidiNotes(Action<int> sender) { send = sender; }
        public static int Message(int status, int data1, int data2) { return (status & 255) | ((data1 & 127) << 8) | ((data2 & 127) << 16); }
        public void On(int token, int note, int channel, int velocity)
        {
            note = Math.Max(0, Math.Min(127, note)); channel = Math.Max(0, Math.Min(15, channel));
            int key = channel * 128 + note, previous;
            if (tokens.TryGetValue(token, out previous) && previous == key) return;
            Off(token); tokens[token] = key;
            int count; counts.TryGetValue(key, out count); counts[key] = count + 1;
            if (count == 0) send(Message(0x90 | channel, note, Math.Max(1, Math.Min(127, velocity))));
        }
        public void Off(int token)
        {
            int key; if (!tokens.TryGetValue(token, out key)) return;
            tokens.Remove(token);
            if (--counts[key] == 0) { counts.Remove(key); send(Message(0x80 | key / 128, key % 128, 0)); }
        }
        public void Clear() { foreach (int token in new List<int>(tokens.Keys)) Off(token); }
    }

    public sealed class MidiInput : IDisposable
    {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct Caps
        { public ushort manufacturer, product; public uint version; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string name; public uint support; }
        delegate void Callback(IntPtr handle, uint message, IntPtr instance, UIntPtr parameter, UIntPtr timestamp);
        [DllImport("winmm.dll")] static extern uint midiInGetNumDevs();
        [DllImport("winmm.dll", CharSet = CharSet.Unicode, EntryPoint = "midiInGetDevCapsW", ExactSpelling = true)] static extern int midiInGetDevCaps(UIntPtr id, ref Caps caps, uint size);
        [DllImport("winmm.dll")] static extern int midiInOpen(out IntPtr handle, uint id, Callback callback, IntPtr instance, uint flags);
        [DllImport("winmm.dll")] static extern int midiInStart(IntPtr handle);
        [DllImport("winmm.dll")] static extern int midiInStop(IntPtr handle);
        [DllImport("winmm.dll")] static extern int midiInReset(IntPtr handle);
        [DllImport("winmm.dll")] static extern int midiInClose(IntPtr handle);
        IntPtr handle; Callback callback; volatile bool closing;
        public static string[] Ports()
        {
            var ports = new List<string>();
            try { for (uint i = 0; i < midiInGetNumDevs(); i++) { var caps = new Caps(); if (midiInGetDevCaps((UIntPtr)i, ref caps, (uint)Marshal.SizeOf(typeof(Caps))) == 0 && caps.name != null) ports.Add(caps.name); } } catch { }
            return ports.ToArray();
        }
        public static MidiInput Open(string name, Action<int> received)
        {
            if (string.IsNullOrEmpty(name)) return null;
            for (uint i = 0; i < midiInGetNumDevs(); i++)
            {
                var caps = new Caps();
                if (midiInGetDevCaps((UIntPtr)i, ref caps, (uint)Marshal.SizeOf(typeof(Caps))) != 0 || !string.Equals(caps.name, name, StringComparison.OrdinalIgnoreCase)) continue;
                var input = new MidiInput();
                input.callback = (h, message, instance, data, time) => { if (!input.closing && message == 0x3C3) received((int)(data.ToUInt64() & 0xFFFFFF)); };
                if (midiInOpen(out input.handle, i, input.callback, IntPtr.Zero, 0x30000) != 0) return null;
                if (midiInStart(input.handle) != 0) { input.Dispose(); return null; }
                return input;
            }
            return null;
        }
        public void Dispose() { closing = true; if (handle != IntPtr.Zero) { midiInStop(handle); midiInReset(handle); midiInClose(handle); handle = IntPtr.Zero; } }
    }

    public sealed class MusicMidi : IDisposable
    {
        readonly Func<Settings> settings; readonly Action<Action> post;
        MidiOut output; MidiInput input; string outputChoice, inputChoice; double nextRetry; int generation;
        bool legacyChoice;
        string outputError;
        public readonly MidiNotes Notes;
        public Action<int, int, int> Received;
        public string LegacyOutputPort = "";
        public bool OutputReady { get { return output != null; } }
        public bool InputReady { get { return input != null; } }
        public string OutputName { get { return output == null ? L.T("Kein MIDI-Ausgang") : output.Name; } }
        public string OutputStatus
        {
            get
            {
                if (settings().MidiOutputPort == "-off-") return L.T("Aus");
                return string.IsNullOrEmpty(outputError) ? OutputName : OutputName + " · " + outputError;
            }
        }
        public int Channel { get { return Math.Max(1, Math.Min(16, settings().MidiChannel == 0 ? 1 : settings().MidiChannel)) - 1; } }
        public int Velocity { get { return Math.Max(1, Math.Min(127, settings().MidiVelocity == 0 ? 100 : settings().MidiVelocity)); } }
        public MusicMidi(Func<Settings> getSettings, Action<Action> dispatch) { settings = getSettings; post = dispatch; Notes = new MidiNotes(Send); }
        public void Ensure(double now)
        {
            var s = settings(); string outName = s.MidiOutputPort ?? "", inName = s.MidiInputPort ?? "";
            bool legacy = outName.Length == 0 && !string.IsNullOrEmpty(LegacyOutputPort);
            if (legacy) outName = LegacyOutputPort;
            if (outName != outputChoice || inName != inputChoice || legacy != legacyChoice)
            {
                Dispose(); outputChoice = outName; inputChoice = inName; legacyChoice = legacy; outputError = null; nextRetry = 0;
            }
            if (now < nextRetry) return; nextRetry = now + 5;
            try
            {
                if (output != null && !output.Available(outName, legacy, inName)) { Panic(); CloseOutput(); }
                if (output == null && outName != "-off-")
                {
                    string error;
                    var opened = MidiOut.Open(outName, legacy, inName, out error);
                    if (opened != null)
                    {
                        // Discard notes from the previous route before attaching the new handle.
                        Notes.Clear();
                        output = opened;
                        outputError = null;
                    }
                    else if (error != null) outputError = error;
                }
            }
            catch (Exception ex) { outputError = ex.Message; CloseOutput(); }
            try
            {
                int currentGeneration = generation;
                if (input == null && inName.Length > 0) input = MidiInput.Open(inName, packed => post(() =>
                { var handler = Received; if (currentGeneration == generation && handler != null) handler(packed & 255, (packed >> 8) & 127, (packed >> 16) & 127); }));
            }
            catch { input = null; }
        }
        public void Refresh(double now) { nextRetry = 0; Ensure(now); }
        public void Reconnect(double now) { Dispose(); Refresh(now); }
        void CloseOutput()
        {
            var closing = output;
            output = null;
            if (closing != null) closing.Dispose();
        }
        void Send(int packed)
        {
            if (output == null) return;
            try { output.Send(packed); }
            catch (Exception ex) { outputError = output.Name + " · " + ex.Message; CloseOutput(); nextRetry = 0; }
        }
        public void Tap(int note, int channel) { Send(MidiNotes.Message(0x90 | channel, note, Velocity)); Send(MidiNotes.Message(0x80 | channel, note, 0)); }
        public void Cc(int cc, int value, int channel) { Send(MidiNotes.Message(0xB0 | channel, cc, Math.Max(0, Math.Min(127, value)))); }
        public void Panic() { Notes.Clear(); for (int channel = 0; channel < 16; channel++) { Cc(64, 0, channel); Cc(123, 0, channel); } var received = Received; if (received != null) received(0xB0 | Channel, 123, 0); }
        public void Dispose() { generation++; Panic(); if (input != null) { input.Dispose(); input = null; } CloseOutput(); }
    }
}
