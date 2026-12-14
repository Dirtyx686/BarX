using System;
using System.Collections.Generic;

namespace BarX
{
    /// <summary>A small original additive piano voice bank, including sustain and release envelopes.</summary>
    public sealed class PianoSound
    {
        sealed class Voice { public int Token; public double Phase, Age, Level, Gain, Frequency; public bool Released; }
        readonly List<Voice> voices = new List<Voice>(); readonly object gate = new object();
        bool sustain;
        public void On(int token, int note, int velocity)
        {
            lock (gate)
            {
                // A reused touch ID can still have released notes ringing under the pedal.
                voices.RemoveAll(v => v.Token == token && !v.Released);
                if (voices.Count >= 48) voices.RemoveAt(0);
                voices.Add(new Voice { Token = token, Frequency = 440 * Math.Pow(2, (Math.Max(0, Math.Min(127, note)) - 69) / 12.0), Gain = Math.Max(1, Math.Min(127, velocity)) / 127.0, Level = 1 });
            }
        }
        public void Off(int token) { lock (gate) foreach (var voice in voices) if (voice.Token == token) voice.Released = true; }
        public void Sustain(bool value) { lock (gate) sustain = value; }
        public void Clear() { lock (gate) { voices.Clear(); sustain = false; } }
        public void Render(float[] samples)
        {
            lock (gate)
            {
                for (int i = 0; i < samples.Length; i++)
                {
                    double sum = 0;
                    foreach (var voice in voices)
                    {
                        voice.Age += 1.0 / WaveOut.Rate;
                        voice.Phase += voice.Frequency / WaveOut.Rate; voice.Phase -= Math.Floor(voice.Phase);
                        double p = voice.Phase * Math.PI * 2;
                        double attack = Math.Min(1, voice.Age * 200);
                        sum += (Math.Sin(p) + 0.3 * Math.Sin(2 * p) * Math.Exp(-voice.Age * 2) + 0.16 * Math.Sin(3 * p) * Math.Exp(-voice.Age * 4)) * voice.Level * voice.Gain * attack * 0.16;
                        voice.Level *= voice.Released && !sustain ? 0.9985 : 0.99998;
                    }
                    samples[i] = (float)Math.Tanh(sum);
                }
                voices.RemoveAll(v => v.Level < 0.0001);
            }
        }
    }
}
