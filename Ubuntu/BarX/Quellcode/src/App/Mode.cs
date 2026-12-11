using System;
using System.Collections.Generic;
using System.Drawing;

namespace BarX
{
    /// <summary>
    /// Basis für alle Touch-Bar-Modi. Buttons werden "immediate mode" beim Zeichnen registriert
    /// (Btn/Region) und beim Antippen automatisch ausgelöst.
    /// </summary>
    public abstract class Mode
    {
        public Engine E;
        public abstract string Id { get; }
        public abstract string Name { get; }
        public abstract string Glyph { get; }
        public virtual string Hint { get { return ""; } }
        /// <summary>Zeichnet über die gesamte Leiste (Esc/Modus-Knopf werden darübergelegt).</summary>
        public virtual bool FullBleed { get { return false; } }

        protected Settings S { get { return E.S; } }
        protected double Now { get { return E.Now; } }
        protected static float CX { get { return Bar.CX; } }
        protected static float CW { get { return Bar.CW; } }

        readonly List<KeyValuePair<RectangleF, Action>> hits = new List<KeyValuePair<RectangleF, Action>>();
        readonly List<KeyValuePair<RectangleF, Action>> longHits = new List<KeyValuePair<RectangleF, Action>>();

        public virtual void Init() { }
        /// <summary>Füllt den Modus mit Beispieldaten (für Vorstellungs-Fotos).</summary>
        public virtual void Demo(int variant) { }
        public virtual void Enter() { }
        public virtual void Leave() { }
        public virtual void Tick(float dt) { }
        public virtual void Background(float dt) { }
        public virtual void Key(KeyInfo k) { }
        public virtual void Midi(int status, int data1, int data2) { }
        protected abstract void Paint(Graphics g);

        public void Draw(Graphics g) { hits.Clear(); longHits.Clear(); Paint(g); }

        public virtual void Down(Touches.T t) { }
        public virtual void Move(Touches.T t) { }
        public virtual void Up(Touches.T t)
        {
            if (t.Moved || t.LongFired) return;
            for (int i = hits.Count - 1; i >= 0; i--)
                if (hits[i].Key.Left <= t.X && t.X <= hits[i].Key.Right) { if (hits[i].Value != null) hits[i].Value(); return; }
        }
        public virtual void Long(Touches.T t)
        {
            for (int i = longHits.Count - 1; i >= 0; i--)
                if (longHits[i].Key.Left <= t.X && t.X <= longHits[i].Key.Right) { longHits[i].Value(); return; }
        }

        protected bool Pressed(RectangleF r)
        {
            foreach (var t in E.Tr.All) if (t.Tag == (object)this && r.Left <= t.X && t.X <= r.Right) return true;
            return false;
        }

        protected void Region(RectangleF r, Action a) { hits.Add(new KeyValuePair<RectangleF, Action>(r, a)); }
        protected void LongRegion(RectangleF r, Action a) { longHits.Add(new KeyValuePair<RectangleF, Action>(r, a)); }

        protected void Btn(Graphics g, RectangleF r, string label, string glyph, Action a, Color? bg = null, Color? fg = null, float fs = 19)
        {
            Bar.Button(g, r, label, glyph, Pressed(r), bg, fg, fs);
            Region(r, a);
        }

        /// <summary>Gleichmäßig verteilte Kacheln im Inhaltsbereich.</summary>
        protected static RectangleF Cell(int i, int n, float x0 = -1, float w = -1, float gap = 8)
        {
            if (x0 < 0) x0 = Bar.CX; if (w < 0) w = Bar.CW;
            float cw = (w - gap * (n - 1)) / n;
            return new RectangleF(x0 + i * (cw + gap), 4, cw, Bar.H - 8);
        }

        protected static RectangleF R(float x, float w) { return new RectangleF(x, 4, w, Bar.H - 8); }

        protected void Info(Graphics g, string text, string glyph = null)
        {
            if (glyph != null) Bar.Text(g, glyph, Bar.Icon(22), Bar.Dim, new RectangleF(CX + 10, 0, 30, Bar.H));
            Bar.Text(g, text, Bar.Ui(19), Bar.Dim, new RectangleF(CX + (glyph != null ? 48 : 12), 0, CW - 60, Bar.H), -1);
        }
    }
}
