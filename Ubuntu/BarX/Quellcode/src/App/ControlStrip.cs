using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace BarX
{
    /// <summary>A persistent optional dock: compact controls or expanded system/media controls beside the current mode.</summary>
    public sealed class ControlStrip
    {
        sealed class Button { public string Id, Text; public RectangleF Bounds; public Action Click; }
        readonly Engine engine; readonly List<Button> buttons = new List<Button>();
        readonly Dictionary<int, string> gestures = new Dictionary<int, string>();
        public bool Expanded, MediaPage;
        public int Width { get { return engine.S.ControlStripOff ? 0 : Expanded ? 980 : 320; } }
        public int Left { get { return Bar.W - Width; } }
        public bool Contains(float x) { return Width > 0 && x >= Left; }
        public float ContentX(float x)
        {
            if (x < Bar.CX || Width == 0) return x;
            return Bar.CX + Math.Max(0, Math.Min(1, (x - Bar.CX) / (Bar.W - Width - Bar.CX))) * (Bar.W - Bar.CX - 1);
        }
        public ControlStrip(Engine value) { engine = value; }
        static string TimeText(long ticks)
        {
            var time = TimeSpan.FromTicks(Math.Max(0, ticks));
            return (time.TotalHours >= 1 ? ((int)time.TotalHours).ToString() + ":" + time.Minutes.ToString("00") : ((int)time.TotalMinutes).ToString()) + ":" + time.Seconds.ToString("00");
        }
        void ButtonAt(Graphics g, string id, string text, float x, float width, Action action)
        {
            var bounds = new RectangleF(x + 3, 4, width - 6, 52);
            bool pressed = gestures.Values.Contains(id);
            Bar.FillRound(g, pressed ? Bar.KeyHi : Bar.Key, bounds, 7);
            Bar.Text(g, text, Bar.Ui(17, FontStyle.Bold), Bar.Txt, bounds);
            buttons.Add(new Button { Id = id, Text = text, Bounds = bounds, Click = action });
        }
        void SystemAction(string action)
        {
            Action<string> feedback = text => engine.Post(() => engine.Toast(text, 4));
            if (action == "screen-") SystemControls.Run(() => SystemControls.AdjustScreen(-10), feedback);
            else if (action == "screen+") SystemControls.Run(() => SystemControls.AdjustScreen(10), feedback);
            else if (action == "keyboard-") SystemControls.Run(() => SystemControls.AdjustKeyboard(-10), feedback);
            else if (action == "keyboard+") SystemControls.Run(() => SystemControls.AdjustKeyboard(10), feedback);
            else Sim.Tap(action == "volume-" ? 0xAE : action == "volume+" ? 0xAF : 0xAD);
        }
        public void Draw(Graphics g)
        {
            buttons.Clear(); if (Width == 0) return;
            g.FillRectangle(Brushes.Black, Left, 0, Width, Bar.H);
            g.DrawLine(Pens.DimGray, Left, 7, Left, Bar.H - 7);
            ButtonAt(g, "expand", Expanded ? "›" : "‹", Left + 4, 38, () => { Expanded = !Expanded; engine.ApplyChromeLayout(); });
            if (!Expanded)
            {
                var ids = (engine.S.ControlStripButtons ?? new List<string> { "screen", "volume", "play" })
                    .Where(x => new[] { "screen", "keyboard", "volume", "play", "media" }.Contains(x)).Distinct().Take(3).ToArray();
                float width = 270f / Math.Max(1, ids.Length);
                for (int i = 0; i < ids.Length; i++)
                {
                    string id = ids[i];
                    string label = id == "screen" ? L.T("Bild") : id == "keyboard" ? L.T("Tastatur") : id == "volume" ? L.T("Ton") : id == "media" ? L.T("Medien") : engine.Player.State.Playing ? "Ⅱ" : "▶";
                    ButtonAt(g, id, label, Left + 44 + i * width, width, () =>
                    {
                        if (id == "play") engine.Player.Transport("toggle");
                        else { Expanded = true; MediaPage = id == "media"; engine.ApplyChromeLayout(); }
                    });
                }
                return;
            }
            ButtonAt(g, "page", MediaPage ? L.T("System") : L.T("Medien"), Left + 44, 104, () => MediaPage = !MediaPage);
            float start = Left + 151, available = Bar.W - start - 4;
            if (!MediaPage)
            {
                string[] ids = { "screen-", "screen+", "keyboard-", "keyboard+", "volume-", "volume+", "mute" };
                string[] labels = { L.T("Bild −"), L.T("Bild +"), L.T("Tasten −"), L.T("Tasten +"), L.T("Ton −"), L.T("Ton +"), L.T("Stumm") };
                for (int i = 0; i < ids.Length; i++) { string id = ids[i]; ButtonAt(g, id, labels[i], start + i * available / ids.Length, available / ids.Length, () => SystemAction(id)); }
            }
            else
            {
                string[] ids = { "back", "previous", "toggle", "next", "forward" };
                string[] labels = { "−10s", "|◀", engine.Player.State.Playing ? "Ⅱ" : "▶", "▶|", "+10s" };
                for (int i = 0; i < ids.Length; i++)
                {
                    string id = ids[i]; ButtonAt(g, id, labels[i], start + i * 70, 70, () =>
                    { if (id == "back") engine.Player.SkipSeconds(-10); else if (id == "forward") engine.Player.SkipSeconds(10); else engine.Player.Transport(id); });
                }
                var state = engine.Player.State;
                float sx = start + 356, sw = Bar.W - sx - 12;
                Bar.Text(g, state.Available ? state.Title : L.T("Keine Medien-Sitzung"), Bar.Ui(15), Bar.Txt, new RectangleF(sx, 0, state.CanSeek ? sw - 120 : sw, 26), -1);
                if (state.CanSeek) Bar.Text(g, TimeText(state.Position - state.Start) + " / " + TimeText(state.End - state.Start), Bar.Ui(12), Bar.Dim, new RectangleF(sx + sw - 120, 0, 120, 26));
                Bar.FillRound(g, Color.FromArgb(45, 45, 50), new RectangleF(sx, 32, sw, 16), 6);
                Bar.FillRound(g, state.CanSeek ? Bar.Accent : Color.DimGray, new RectangleF(sx, 32, Math.Max(1, sw * (float)state.Fraction), 16), 6);
                if (!state.CanSeek) Bar.Text(g, L.T("Zeitleiste nicht verfügbar"), Bar.Ui(11), Bar.Dim, new RectangleF(sx, 29, sw, 25));
                buttons.Add(new Button { Id = "seek", Bounds = new RectangleF(sx, 26, sw, 34), Click = null });
            }
        }
        public void Down(Touches.T touch)
        {
            var button = buttons.LastOrDefault(b => b.Bounds.Contains(touch.X, touch.Y));
            if (button != null) gestures[touch.Id] = button.Id;
        }
        public void Up(Touches.T touch)
        {
            string id; if (!gestures.TryGetValue(touch.Id, out id)) return;
            gestures.Remove(touch.Id);
            var button = buttons.LastOrDefault(b => b.Id == id);
            if (button == null) return;
            if (id == "seek") { engine.Player.Seek(Math.Max(0, Math.Min(1, (touch.X - button.Bounds.Left) / button.Bounds.Width))); return; }
            if (!touch.Moved && !touch.LongFired && button.Bounds.Contains(touch.X, touch.Y) && button.Click != null) button.Click();
        }
        public void Cancel() { gestures.Clear(); }
    }
}
