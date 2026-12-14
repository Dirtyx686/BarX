using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace BarX
{
    /// <summary>Touch-Bar-Geometrie, Farben, Schriften und Zeichenhelfer.</summary>
    public static class Bar
    {
        public const int W = 2170, H = 60;
        public static bool HideEscape { get; internal set; }
        public static int EscW { get { return HideEscape ? 0 : 104; } }
        public const int ModeW = 84;
        public static int ModeX { get { return EscW + 6; } }
        public static int CX { get { return ModeX + ModeW + 8; } }
        public static int CW { get { return W - CX - 6; } }

        public static readonly Color Key = Color.FromArgb(62, 62, 66);
        public static readonly Color KeyHi = Color.FromArgb(110, 110, 116);
        public static readonly Color Txt = Color.FromArgb(255, 255, 255);
        public static readonly Color Dim = Color.FromArgb(185, 185, 195);
        public static readonly Color Accent = Color.FromArgb(10, 132, 255);
        public static readonly Color Green = Color.FromArgb(48, 209, 88);
        public static readonly Color Yellow = Color.FromArgb(255, 214, 10);
        public static readonly Color Orange = Color.FromArgb(255, 159, 10);
        public static readonly Color Red = Color.FromArgb(255, 69, 58);
        public static readonly Color Purple = Color.FromArgb(191, 90, 242);
        public static readonly Color Pink = Color.FromArgb(255, 55, 95);
        public static readonly Color Teal = Color.FromArgb(100, 210, 255);

        /// <summary>Schärfere Darstellung (halbfette Schrift, pixelgenaue Kanten).</summary>
        public static bool Sharp = true;
        static readonly Dictionary<string, Font> fonts = new Dictionary<string, Font>();
        static string iconFamily;

        public static Font Ui(float size, FontStyle st = FontStyle.Regular)
        {
            string k = "ui" + size + st;
            Font f;
            if (!fonts.TryGetValue(k, out f)) { f = (st == FontStyle.Regular && Sharp) ? new Font("Segoe UI Semibold", size, FontStyle.Regular, GraphicsUnit.Pixel) : new Font("Segoe UI", size, st, GraphicsUnit.Pixel); fonts[k] = f; }
            return f;
        }

        public static Font Emoji(float size)
        {
            string k = "em" + size;
            Font f;
            if (!fonts.TryGetValue(k, out f)) { f = new Font("Segoe UI Emoji", size, FontStyle.Regular, GraphicsUnit.Pixel); fonts[k] = f; }
            return f;
        }

        public static Font Icon(float size)
        {
            if (iconFamily == null)
            {
                iconFamily = "Segoe MDL2 Assets";
                using (var col = new InstalledFontCollection())
                    foreach (var fam in col.Families)
                        if (fam.Name == "Segoe Fluent Icons") { iconFamily = fam.Name; break; }
            }
            string k = "ic" + size;
            Font f;
            if (!fonts.TryGetValue(k, out f)) { f = new Font(iconFamily, size, FontStyle.Regular, GraphicsUnit.Pixel); fonts[k] = f; }
            return f;
        }

        static readonly Dictionary<int, SolidBrush> brushes = new Dictionary<int, SolidBrush>();
        public static SolidBrush B(Color c)
        {
            SolidBrush b;
            int k = c.ToArgb();
            if (!brushes.TryGetValue(k, out b)) { b = new SolidBrush(c); if (brushes.Count < 4000) brushes[k] = b; }
            return b;
        }

        public static GraphicsPath Round(RectangleF r, float rad)
        {
            var p = new GraphicsPath();
            float d = Math.Min(rad * 2, Math.Min(r.Width, r.Height));
            if (d <= 0.5f) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static void FillRound(Graphics g, Color c, RectangleF r, float rad = 8)
        {
            using (var p = Round(r, rad)) g.FillPath(B(c), p);
        }

        public static void StrokeRound(Graphics g, Color c, RectangleF r, float rad = 8, float w = 2)
        {
            using (var p = Round(r, rad)) using (var pen = new Pen(c, w)) g.DrawPath(pen, p);
        }

        static readonly StringFormat sfC = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
        static readonly StringFormat sfL = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
        static readonly StringFormat sfR = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
        static readonly StringFormat sfWrap = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisWord };

        public static void Text(Graphics g, string s, Font f, Color c, RectangleF r, int align = 0)
        { s = L.T(s);
            if (string.IsNullOrEmpty(s)) return;
            g.DrawString(s, f, B(c), r, align == 0 ? sfC : align < 0 ? sfL : sfR);
        }

        public static void TextWrap(Graphics g, string s, Font f, Color c, RectangleF r)
        { s = L.T(s);
            if (string.IsNullOrEmpty(s)) return;
            g.DrawString(s, f, B(c), r, sfWrap);
        }

        public static float Measure(Graphics g, string s, Font f)
        { s = L.T(s);
            return g.MeasureString(s, f).Width;
        }

        /// <summary>Standard-Touch-Bar-Taste (dunkelgrau, abgerundet) mit Icon und/oder Text.</summary>
        public static void Button(Graphics g, RectangleF r, string label, string glyph = null, bool pressed = false, Color? bg = null, Color? fg = null, float fontSize = 19)
        { label = L.T(label);
            FillRound(g, pressed ? KeyHi : (bg ?? Key), r, 8);
            Color f = fg ?? Txt;
            if (glyph != null && !string.IsNullOrEmpty(label))
            {
                var fnt = Ui(fontSize);
                float tw = Measure(g, label, fnt);
                float total = 26 + tw;
                float x0 = r.X + Math.Max(6, (r.Width - total) / 2);
                Text(g, glyph, Icon(20), f, new RectangleF(x0, r.Y, 24, r.Height));
                Text(g, label, fnt, f, new RectangleF(x0 + 28, r.Y, r.Right - x0 - 30, r.Height), -1);
            }
            else if (glyph != null) Text(g, glyph, Icon(22), f, r);
            else Text(g, label, Ui(fontSize), f, r);
        }

        public static Color Hsv(float h, float s, float v, int a = 255)
        {
            h = ((h % 360) + 360) % 360;
            float c = v * s, x = c * (1 - Math.Abs((h / 60) % 2 - 1)), m = v - c;
            float r = 0, gg = 0, b = 0;
            if (h < 60) { r = c; gg = x; } else if (h < 120) { r = x; gg = c; } else if (h < 180) { gg = c; b = x; }
            else if (h < 240) { gg = x; b = c; } else if (h < 300) { r = x; b = c; } else { r = c; b = x; }
            return Color.FromArgb(Clamp(a), Clamp((int)((r + m) * 255)), Clamp((int)((gg + m) * 255)), Clamp((int)((b + m) * 255)));
        }

        public static Color Lerp(Color a, Color b, float t)
        {
            t = Math.Max(0, Math.Min(1, t));
            return Color.FromArgb((int)(a.A + (b.A - a.A) * t), (int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
        }

        public static Color Alpha(Color c, float a) { return Color.FromArgb(Clamp((int)(a * 255)), c.R, c.G, c.B); }
        public static int Clamp(int v) { return v < 0 ? 0 : v > 255 ? 255 : v; }
        public static float Clamp01(float v) { return v < 0 ? 0 : v > 1 ? 1 : v; }

        /// <summary>Fortschrittsbalken (abgerundet).</summary>
        public static void Progress(Graphics g, RectangleF r, float t, Color fill, Color? back = null)
        {
            FillRound(g, back ?? Color.FromArgb(38, 38, 42), r, r.Height / 2);
            t = Clamp01(t);
            if (t > 0.001f) FillRound(g, fill, new RectangleF(r.X, r.Y, Math.Max(r.Height, r.Width * t), r.Height), r.Height / 2);
        }

        public static string Mmss(double seconds)
        {
            bool neg = seconds < 0; seconds = Math.Abs(seconds);
            int s = (int)seconds;
            string t = s >= 3600 ? string.Format("{0}:{1:00}:{2:00}", s / 3600, (s / 60) % 60, s % 60) : string.Format("{0:00}:{1:00}", s / 60, s % 60);
            return neg ? "-" + t : t;
        }

        public static void Setup(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.InterpolationMode = InterpolationMode.HighQualityBilinear;
            g.PixelOffsetMode = Sharp ? PixelOffsetMode.None : PixelOffsetMode.Half;
        }
    }

    /// <summary>Segoe-MDL2/Fluent-Icon-Codes.</summary>
    public static class Gl
    {
        public const string Play = "", Pause = "", Stop = "", Prev = "", Next = "";
        public const string Mic = "", MicOff = "", Paste = "", Copy = "", Link = "";
        public const string Heart = "", Music = "", Bulb = "", Flash = "", Clock = "";
        public const string Calendar = "", Slides = "", Phone = "", People = "", Edit = "";
        public const string Pin = "", Refresh = "", Add = "", Remove = "", Cancel = "";
        public const string Accept = "", Volume = "", VolDown = "", VolUp = "", Mute = "";
        public const string Settings = "", Grid = "", Star = "", Flag = "", Book = "";
        public const string Font = "", Color = "", Timer = "", Money = "", Megaphone = "";
        public const string Chart = "", Sun = "", Cloud = "", Game = "", Robot = "";
        public const string Bell = "", Scroll = "", Cpu = "", Tag = "", Picture = "";
        public const string Emoji = "", Speaker = "", Vote = "", Eye = "", Quote = "";
        public const string Hash = "", Lock = "", Brightness = "", Text = "", Up = "", Down = "";
    }
}
