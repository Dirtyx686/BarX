using System;
using System.Runtime.InteropServices;
using BarX;

static class PianoRouting
{
    [DllImport("winmm.dll")] static extern int fixture_port();
    [DllImport("winmm.dll")] static extern int fixture_count();
    [DllImport("winmm.dll")] static extern int fixture_message(int index);
    [DllImport("winmm.dll")] static extern void fixture_clear();
    [DllImport("winmm.dll")] static extern void fixture_fail_next();

    static void Check(bool success, string message)
    {
        if (!success) throw new Exception(message);
    }

    static void Expect(params int[] messages)
    {
        Check(fixture_count() == messages.Length,
              "Expected " + messages.Length + " WinMM messages, received " + fixture_count());
        for (int i = 0; i < messages.Length; ++i)
            Check(fixture_message(i) == messages[i],
                  "WinMM message " + i + ": expected 0x" + messages[i].ToString("X6")
                  + ", received 0x" + fixture_message(i).ToString("X6"));
        fixture_clear();
    }

    [STAThread] static void Main()
    {
        var settings = Settings.Defaults();
        settings.NoSave();
        settings.MidiChannel = 3;
        settings.MidiVelocity = 85;
        settings.InstrumentsMuted = true;
        settings.ControlStripOff = true;
        using (var engine = new Engine(settings))
        {
            engine.ShowForPhoto(engine.Find("piano"));
            engine.Midi.Ensure(0);
            Check(engine.Midi.OutputReady && fixture_port() == 2,
                  "Auto must open BarX Out even when BarX In is enumerated first.");
            fixture_clear();

            // C3 and D3, with two fingers sharing C3 before one slides to D3.
            // These lower-row points lie on the same keys in the V4.5 and current layouts.
            float c = Bar.CX + 435, d = Bar.CX + 550;
            engine.OnTouch(4, c, 50, TouchPhase.Down);
            engine.OnTouch(7, c, 50, TouchPhase.Down);
            engine.OnTouch(4, d, 50, TouchPhase.Move);
            engine.OnTouch(7, c, 50, TouchPhase.Up);
            engine.OnTouch(4, d, 50, TouchPhase.Up);
            // WinMM uses packed little-endian bytes: status, note, velocity.
            Expect(0x553092, 0x553292, 0x003082, 0x003282);

            settings.MidiOutputPort = "Studio Cable";
            engine.Midi.Ensure(1);
            Check(fixture_port() == 3, "The selected cable must override automatic routing.");
            fixture_clear();
            engine.OnTouch(4, c, 50, TouchPhase.Down);
            engine.OnTouch(4, c, 50, TouchPhase.Up);
            Expect(0x553092, 0x003082);

            // The receiver disappears on a Note On. After reconnect, a second finger
            // on the same key must produce a fresh, balanced pair on the new handle.
            fixture_fail_next();
            engine.OnTouch(4, c, 50, TouchPhase.Down);
            Check(!engine.Midi.OutputReady, "WinMM send failure must drop the stale handle.");
            engine.Midi.Ensure(10);
            Check(fixture_port() == 3, "Reconnect must keep the requested output.");
            fixture_clear();
            engine.OnTouch(7, c, 50, TouchPhase.Down);
            engine.OnTouch(7, c, 50, TouchPhase.Up);
            engine.OnTouch(4, c, 50, TouchPhase.Up);
            Expect(0x553092, 0x003082);

            settings.MidiOutputPort = "Missing Cable";
            engine.Midi.Ensure(20);
            Check(!engine.Midi.OutputReady && fixture_port() == -1,
                  "A missing explicit output must not route to a different device.");
        }
        Console.WriteLine("PASS: Piano touch routing, WinMM messages, port selection and reconnect.");
    }
}
