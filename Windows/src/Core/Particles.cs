using System;
using System.Collections.Generic;
using System.Drawing;

namespace BarX
{
    /// <summary>Kleines Partikelsystem für Funken, Feuerwerk, Herzen usw.</summary>
    public sealed class Particles
    {
        public struct P { public float X, Y, Vx, Vy, Life, Max, Size, Hue, Sat; public byte Kind; }
        public readonly List<P> List = new List<P>();
        public float Gravity = 160;
        static readonly Random R = new Random();
        public static float Rnd(float a, float b) { return a + (float)R.NextDouble() * (b - a); }

        /// <summary>Explosion bei (x,y). Winkel in Grad (−90 = nach oben), spread = Streuung.</summary>
        public void Burst(float x, float y, int n, float hue, float speed = 220, float hueSpread = 30, float angle = -90, float spread = 70, float size = 3.2f, float life = 0.9f, byte kind = 0)
        {
            for (int i = 0; i < n && List.Count < 2500; i++)
            {
                double a = (angle + Rnd(-spread, spread)) * Math.PI / 180;
                float sp = speed * Rnd(0.35f, 1.0f);
                List.Add(new P { X = x, Y = y, Vx = (float)Math.Cos(a) * sp, Vy = (float)Math.Sin(a) * sp, Life = life * Rnd(0.6f, 1.2f), Max = life, Size = size * Rnd(0.6f, 1.3f), Hue = hue + Rnd(-hueSpread, hueSpread), Sat = Rnd(0.7f, 1f), Kind = kind });
            }
        }

        public void Add(P p) { if (List.Count < 2500) List.Add(p); }

        public void Update(float dt)
        {
            for (int i = List.Count - 1; i >= 0; i--)
            {
                var p = List[i];
                p.Life -= dt;
                if (p.Life <= 0 || p.X < -20 || p.X > Bar.W + 20 || p.Y > Bar.H + 30) { List.RemoveAt(i); continue; }
                if (p.Kind == 1) { p.Vy -= 10 * dt; p.Vx *= 0.98f; } // Herzen/Text schweben
                else { p.Vy += Gravity * dt; p.Vx *= (float)Math.Pow(0.4, dt); }
                p.X += p.Vx * dt; p.Y += p.Vy * dt;
                if (p.Y > Bar.H - 1 && p.Kind == 0 && p.Vy > 0) { p.Y = Bar.H - 1; p.Vy *= -0.35f; }
                List[i] = p;
            }
        }

        public void Draw(Graphics g)
        {
            foreach (var p in List)
            {
                float t = Math.Max(0, p.Life / p.Max);
                if (p.Kind == 1)
                {
                    Bar.Text(g, "♥", Bar.Ui(14 + p.Size * 2), Bar.Hsv(p.Hue, p.Sat, 1, (int)(255 * Math.Min(1, t * 1.5f))), new RectangleF(p.X - 15, p.Y - 15, 30, 30));
                    continue;
                }
                var c = Bar.Hsv(p.Hue, p.Sat * (0.4f + 0.6f * t), 1, (int)(255 * Math.Min(1, t * 1.6f)));
                float s = p.Size * (0.5f + 0.5f * t);
                g.FillEllipse(Bar.B(c), p.X - s, p.Y - s, s * 2, s * 2);
                if (s > 2.5f) g.FillEllipse(Bar.B(Color.FromArgb((int)(200 * t), 255, 255, 240)), p.X - s * 0.4f, p.Y - s * 0.4f, s * 0.8f, s * 0.8f);
            }
        }

        public void Clear() { List.Clear(); }
    }

    /// <summary>Doom-artiges Pixelfeuer, das am unteren Rand brennt. heat[x] wird von außen angefacht.</summary>
    public sealed class Fire
    {
        const int GW = 434, GH = 24;
        readonly float[] grid = new float[GW * GH];
        public readonly float[] Heat = new float[GW];
        readonly Bitmap bmp = new Bitmap(GW, GH, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        readonly int[] px = new int[GW * GH];
        static readonly Random R = new Random();
        static readonly int[] pal = BuildPalette();

        static int[] BuildPalette()
        {
            var p = new int[256];
            for (int i = 0; i < 256; i++)
            {
                float t = i / 255f;
                Color c = t < 0.25f ? Bar.Lerp(Color.FromArgb(0, 0, 0, 0), Color.FromArgb(200, 120, 10, 0), t / 0.25f)
                        : t < 0.5f ? Bar.Lerp(Color.FromArgb(200, 120, 10, 0), Color.FromArgb(255, 230, 60, 0), (t - 0.25f) / 0.25f)
                        : t < 0.8f ? Bar.Lerp(Color.FromArgb(255, 230, 60, 0), Color.FromArgb(255, 255, 170, 20), (t - 0.5f) / 0.3f)
                        : Bar.Lerp(Color.FromArgb(255, 255, 170, 20), Color.FromArgb(255, 255, 255, 220), (t - 0.8f) / 0.2f);
                p[i] = c.ToArgb();
            }
            return p;
        }

        public void Ignite(float barX, float amount, float width = 60)
        {
            int cx = (int)(barX / Bar.W * GW); int r = Math.Max(1, (int)(width / Bar.W * GW));
            for (int i = -r; i <= r; i++)
            {
                int x = cx + i; if (x < 0 || x >= GW) continue;
                float f = 1 - Math.Abs(i) / (float)(r + 1);
                Heat[x] = Math.Min(1.4f, Heat[x] + amount * f);
            }
        }

        public void Update(float dt)
        {
            for (int x = 0; x < GW; x++) { Heat[x] *= (float)Math.Pow(0.25, dt); grid[(GH - 1) * GW + x] = Math.Min(1, Heat[x] * (0.75f + 0.25f * (float)R.NextDouble())); }
            for (int y = 0; y < GH - 1; y++)
                for (int x = 0; x < GW; x++)
                {
                    int sx = Math.Min(GW - 1, Math.Max(0, x + R.Next(-1, 2)));
                    float v = grid[(y + 1) * GW + sx] - (float)R.NextDouble() * 0.09f;
                    grid[y * GW + x] = v < 0 ? 0 : v;
                }
        }

        public void Draw(Graphics g, float alpha = 1)
        {
            for (int i = 0; i < px.Length; i++) px[i] = pal[(int)(Math.Min(1, grid[i]) * 255)];
            var d = bmp.LockBits(new Rectangle(0, 0, GW, GH), System.Drawing.Imaging.ImageLockMode.WriteOnly, bmp.PixelFormat);
            System.Runtime.InteropServices.Marshal.Copy(px, 0, d.Scan0, px.Length);
            bmp.UnlockBits(d);
            g.DrawImage(bmp, new Rectangle(0, 0, Bar.W, Bar.H));
        }
    }
}
