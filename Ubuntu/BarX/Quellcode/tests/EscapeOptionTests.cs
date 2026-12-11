using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Web.Script.Serialization;
using BarX;

static class EscapeOptionTests
{
    sealed class ProbeMode : Mode
    {
        public int Downs, Ups;
        public override string Id { get { return "test"; } }
        public override string Name { get { return "Test"; } }
        public override string Glyph { get { return "+"; } }
        public override void Down(Touches.T t) { Downs++; }
        public override void Up(Touches.T t) { Ups++; }
        protected override void Paint(Graphics g) { g.FillRectangle(Brushes.Lime, Bar.CX, 0, Bar.CW, Bar.H); }
    }

    static int checks;
    static void Check(bool value, string message)
    {
        if (!value) throw new Exception(message);
        checks++;
    }

    // Exercise the same long-press dispatch as the render loop, without starting
    // device connections, keyboard hooks, timers or user settings writes.
    static void LongPress(Engine engine, float x)
    {
        engine.OnTouch(7, x, TouchPhase.Down);
        foreach (var touch in engine.Tr.LongPresses(engine.Now + 1))
            typeof(Engine).GetMethod("LongTouch", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(engine, new object[] { touch });
        engine.OnTouch(7, x, TouchPhase.Up);
    }

    [STAThread]
    static int Main(string[] args)
    {
        try
        {
            L.Code = "de";
            var json = new JavaScriptSerializer();
            Check(!Settings.Defaults().HideEscape, "New settings must keep Escape visible.");
            Check(!json.Deserialize<Settings>("{\"Profile\":\"alles\"}").HideEscape, "Old settings must keep Escape visible.");
            var settings = Settings.Defaults();
            settings.Profile = "alles";
            settings.HideEscape = true;
            settings = json.Deserialize<Settings>(json.Serialize(settings));
            Check(settings.HideEscape, "HideEscape must survive the settings JSON round trip.");

            var engine = new Engine(settings);
            var probe = new ProbeMode { E = engine };
            engine.Current = probe;
            Check(Bar.EscW == 0 && Bar.ModeX == 6 && Bar.CX == 98, "Hidden Escape must release its width to the content.");
            engine.OnTouch(1, 45, TouchPhase.Down);
            Check("mode".Equals(engine.Tr.Get(1).Tag), "The former Escape area must be Mode, not an invisible Escape key.");
            engine.OnTouch(1, 45, TouchPhase.Up);
            Check(engine.PickerOpen, "Mode must still open the picker.");
            engine.PickerOpen = false;
            engine.OnTouch(2, 150, TouchPhase.Down);
            engine.OnTouch(2, 150, TouchPhase.Up);
            Check(probe.Downs == 1 && probe.Ups == 1, "The reclaimed content area must accept touches.");
            LongPress(engine, 45);
            Check(engine.Fn && !engine.PickerOpen, "Long Mode must show function keys without also opening the picker.");
            LongPress(engine, 45);
            Check(!engine.Fn && !engine.PickerOpen, "Long Mode must return from function keys.");

            engine.RenderOnly();
            Check(engine.Frame.GetPixel(150, 30).ToArgb() == Color.Lime.ToArgb(), "Content must render in the reclaimed area.");
            if (args.Length > 0) { Directory.CreateDirectory(args[0]); engine.Frame.Save(Path.Combine(args[0], "escape-hidden.png"), ImageFormat.Png); }
            engine.OnTouch(3, 45, TouchPhase.Down);
            engine.S.HideEscape = false;
            engine.ApplyChromeLayout();
            Check(engine.Tr.Get(3) == null, "Changing layout must clear in-progress touches.");
            Check(Bar.EscW == 104 && Bar.ModeX == 110 && Bar.CX == 202, "Showing Escape must restore the original layout.");
            engine.OnTouch(4, 45, TouchPhase.Down);
            Check("esc".Equals(engine.Tr.Get(4).Tag), "Escape hit testing must return when enabled.");
            // Do not release this short Escape touch: a real key would be sent.
            engine.Tr.Clear();
            LongPress(engine, 45);
            Check(engine.Fn, "The original long-Escape function-key shortcut must remain available.");
            LongPress(engine, 45);
            Check(!engine.Fn, "Long Escape must toggle function keys off.");
            engine.RenderOnly();
            Check(engine.Frame.GetPixel(150, 30).ToArgb() != Color.Lime.ToArgb(), "The visible layout must reserve space for Mode.");
            if (args.Length > 0) engine.Frame.Save(Path.Combine(args[0], "escape-visible.png"), ImageFormat.Png);
            engine.ProfileOpen = true;
            engine.OnTouch(5, 150, TouchPhase.Down);
            engine.OnTouch(5, 150, TouchPhase.Up);
            Check(!engine.ProfileOpen, "Mode must also close the profile picker.");

            engine.S.HideEscape = true;
            engine.ApplyChromeLayout();
            engine.PickerOpen = engine.ProfileOpen = true;
            LongPress(engine, 45);
            Check(engine.Fn && !engine.PickerOpen && !engine.ProfileOpen, "Long Mode must make function keys visible from either picker.");
            LongPress(engine, 45);
            Check(!engine.Fn, "The function-key overlay must close again after leaving a picker.");

            L.Code = "en";
            Check(L.T("Esc-Taste ausblenden") == "Hide Escape key", "The menu option must have an English translation.");
            Console.WriteLine("PASS: " + checks + " Escape layout, touch, function-key, settings and translation checks.");
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }
}
