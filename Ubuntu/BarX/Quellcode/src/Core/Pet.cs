using System;
using System.Collections.Generic;
using System.Drawing;

namespace BarX
{
    /// <summary>
    /// "Bit" – das Touch-Bar-Haustier. Läuft herum, reagiert auf Tasten, Touch und Laune,
    /// wächst mit Erfahrungspunkten (Level schaltet Accessoires frei).
    /// </summary>
    public sealed class Pet
    {
        static readonly string[] Body = {
            "..D..........D..",
            ".DBD........DBD.",
            ".DBBD......DBBD.",
            ".DBBBDDDDDDBBBD.",
            "DBBBBBBBBBBBBBBD",
            "DBBBEWBBBBEWBBBD",
            "DBBBEEBBBBEEBBBD",
            "DBPPBBBDDBBBPPBD",
            "DBBBBBBBBBBBBBBD",
            ".DBBBBBBBBBBBBD.",
            "..DDDDDDDDDDDD.."
        };
        static readonly string FeetA = "..DF.DF..DF.DF..", FeetB = "...DF.DF..DF.DF.", FeetIdle = "..DF..DF.DF..DF.";
        const int S = 3; // Pixelgröße

        public enum St { Walk, Idle, Sleep, Jump, Startle, Petted, Drag, Eat, Sad, Celebrate }
        public St State = St.Idle;
        public float X = 800, Y, Vx, Vy, Target = -1;
        public float MinX = Bar.CX + 10, MaxX = Bar.W - 60;
        public bool FaceLeft;
        public float Mood = 0.3f;        // −1 traurig … +1 glücklich
        public int Xp; public int Level { get { return 1 + (int)Math.Sqrt(Math.Max(0, Xp) / 40.0); } }
        public string Name = "Bit";
        public string Bubble; float bubbleT;
        float stateT, animT, idleTimer, blink;
        public readonly Particles Fx = new Particles { Gravity = 0 };
        readonly List<float> crumbs = new List<float>(); readonly List<float> crumbAge = new List<float>();
        static readonly Random R = new Random();
        public double LastKey;

        public float Width { get { return 16 * S; } }

        public void Say(string s, float sec = 2.5f) { Bubble = s; bubbleT = sec; }
        public void AddCrumb(float x) { if (crumbs.Count < 12) { crumbs.Add(Math.Max(MinX, Math.Min(MaxX, x))); crumbAge.Add(0); } }

        public void Set(St s) { State = s; stateT = 0; }

        public void Key(KeyInfo k)
        {
            idleTimer = 0;
            if (State == St.Sleep) { Set(St.Startle); Say(L.T("Huch?!")); return; }
            if (k.IsSpace && Y == 0) { Vy = -150; Set(St.Jump); }
            else if (k.IsBackspace && R.NextDouble() < 0.35) { Set(St.Startle); if (R.NextDouble() < 0.3) Say(R.NextDouble() < 0.5 ? L.T("Ups!") : L.T("Nochmal?")); }
            else if (k.IsEnter && R.NextDouble() < 0.2) { Fx.Burst(X + Width / 2, 10, 2, 340, 30, 10, -90, 40, 3, 1.4f, 1); }
            FaceLeft = k.X < X + Width / 2;
        }

        public bool Hit(float x) { return x >= X - 20 && x <= X + Width + 20; }

        public void TouchDown(float x)
        {
            idleTimer = 0;
            if (Hit(x))
            {
                Set(St.Petted); Mood = Math.Min(1, Mood + 0.1f); Xp += 1;
                Fx.Burst(X + Width / 2, 8, 3, 340, 40, 15, -90, 50, 3, 1.5f, 1);
                if (R.NextDouble() < 0.4) Say(R.NextDouble() < 0.5 ? L.T("Hihi ♥") : L.T("Mehr!"));
            }
            else { Target = Math.Max(MinX, Math.Min(MaxX, x - Width / 2)); if (State == St.Sleep) Set(St.Startle); else Set(St.Walk); }
        }

        public void TouchMove(float x, float dx)
        {
            if (State == St.Petted || State == St.Drag) { Set(St.Drag); X = Math.Max(MinX, Math.Min(MaxX, x - Width / 2)); Vx = dx * 30; }
        }

        public void TouchUp() { if (State == St.Drag) { Set(St.Walk); Target = -1; if (Math.Abs(Vx) > 200) Say(L.T("Wiiie!")); } else if (State == St.Petted) Set(St.Idle); }

        public void Update(float dt)
        {
            stateT += dt; animT += dt; idleTimer += dt; blink -= dt;
            if (bubbleT > 0) { bubbleT -= dt; if (bubbleT <= 0) Bubble = null; }
            Fx.Update(dt);
            for (int i = crumbAge.Count - 1; i >= 0; i--) { crumbAge[i] += dt; if (crumbAge[i] > 8) { crumbs.RemoveAt(i); crumbAge.RemoveAt(i); } }

            // Physik
            if (Y < 0 || Vy != 0) { Vy += 420 * dt; Y += Vy * dt; if (Y >= 0) { Y = 0; Vy = 0; if (State == St.Jump || State == St.Celebrate && stateT > 2.5f) Set(St.Idle); } }
            if (State != St.Drag && Math.Abs(Vx) > 1 && State != St.Walk) { X += Vx * dt; Vx *= (float)Math.Pow(0.05, dt); if (X < MinX || X > MaxX) { Vx = -Vx * 0.6f; X = Math.Max(MinX, Math.Min(MaxX, X)); } }

            switch (State)
            {
                case St.Idle:
                    if (crumbs.Count > 0) { Target = crumbs[0]; Set(St.Walk); }
                    else if (idleTimer > 45) { Set(St.Sleep); Say(L.T("Zzz"), 3); }
                    else if (stateT > 2 + R.NextDouble() * 4 && Mood > -0.3f) { Target = MinX + (float)R.NextDouble() * (MaxX - MinX); Set(St.Walk); }
                    break;
                case St.Walk:
                    if (Target < 0) { Set(St.Idle); break; }
                    float sp = (Mood < -0.3f ? 45 : 95) * dt;
                    if (Math.Abs(Target - X) <= sp) { X = Target; Target = -1; Set(crumbs.Count > 0 && Math.Abs(crumbs[0] - X) < 30 ? St.Eat : St.Idle); }
                    else { FaceLeft = Target < X; X += Math.Sign(Target - X) * sp; }
                    break;
                case St.Eat:
                    if (stateT > 0.6f && crumbs.Count > 0) { crumbs.RemoveAt(0); crumbAge.RemoveAt(0); Xp++; Mood = Math.Min(1, Mood + 0.03f); if (R.NextDouble() < 0.25) Say(L.T("Mjam!")); Set(St.Idle); }
                    break;
                case St.Startle: if (stateT > 0.6f) Set(St.Idle); break;
                case St.Petted: if (stateT > 1.2f) Set(St.Idle); break;
                case St.Sleep:
                    if (R.NextDouble() < dt * 0.6) Fx.Add(new Particles.P { X = X + Width - 6, Y = 6, Vx = 8, Vy = -6, Life = 2, Max = 2, Size = 2, Hue = 200, Sat = 0.3f, Kind = 2 });
                    break;
                case St.Celebrate:
                    if (Y == 0 && stateT < 2.5f) Vy = -170;
                    if (stateT > 3) Set(St.Idle);
                    break;
                case St.Sad: if (Mood > -0.2f) Set(St.Idle); break;
            }
            if (Mood < -0.5f && State == St.Idle) Set(St.Sad);
            if (blink < -3 - R.NextDouble() * 3) blink = 0.15f;
        }

        public void Celebrate() { Set(St.Celebrate); Vy = -170; Say(L.T("JUHU!!"), 3); Fx.Burst(X + Width / 2, 10, 6, 340, 50, 20, -90, 80, 3, 1.6f, 1); }

        public void Draw(Graphics g)
        {
            // Krümel
            foreach (var c in crumbs) g.FillEllipse(Bar.B(Color.FromArgb(230, 180, 110)), c + Width / 2 - 3, Bar.H - 8, 6, 5);

            float baseY = Bar.H - 12 * S - 2 + Y;
            float squash = State == St.Startle ? (float)Math.Sin(stateT * 40) * 2 : 0;
            Color body = Bar.Lerp(Color.FromArgb(120, 150, 210), Color.FromArgb(255, 196, 60), (Mood + 1) / 2);
            if (State == St.Sleep) body = Bar.Lerp(body, Color.FromArgb(90, 100, 140), 0.5f);
            var dark = Color.FromArgb(30, 24, 20);
            bool walking = State == St.Walk || State == St.Drag;
            string feet = walking ? ((int)(animT * 8) % 2 == 0 ? FeetA : FeetB) : FeetIdle;

            for (int row = 0; row < 12; row++)
            {
                string line = row < 11 ? Body[row] : feet;
                for (int col = 0; col < 16; col++)
                {
                    char ch = line[FaceLeft ? 15 - col : col];
                    if (ch == '.') continue;
                    Color c;
                    switch (ch)
                    {
                        case 'D': c = dark; break;
                        case 'B': c = body; break;
                        case 'P': c = Color.FromArgb(255, 120, 140); break;
                        case 'F': c = Color.FromArgb(60, 50, 40); break;
                        case 'W': c = (State == St.Sleep || blink > 0) ? body : Color.White; break;
                        case 'E':
                            if (State == St.Sleep || blink > 0) c = (row == 6) ? dark : body;
                            else if ((State == St.Petted || State == St.Celebrate) && row == 6) c = body; // ^^-Augen
                            else c = dark;
                            break;
                        default: c = body; break;
                    }
                    g.FillRectangle(Bar.B(c), X + col * S + squash, baseY + row * S, S, S);
                }
            }
            // Mund bei Traurigkeit: Träne
            if (State == St.Sad || Mood < -0.5f) g.FillEllipse(Bar.B(Color.FromArgb(100, 180, 255)), X + (FaceLeft ? 4 : 11) * S, baseY + 7 * S, 4, 6);

            // Accessoires nach Level
            int lv = Level;
            if (lv >= 2) { g.FillRectangle(Bar.B(Color.FromArgb(220, 40, 60)), X + 4 * S, baseY + 2 * S, 8 * S, 2); }            // Halsband/Schleife oben
            if (lv >= 3) { g.FillRectangle(Bar.B(Color.FromArgb(20, 20, 20)), X + 3 * S, baseY + 5 * S, 10 * S, 3); }             // Sonnenbrillen-Steg
            if (lv >= 4) { g.FillPolygon(Bar.B(Color.FromArgb(255, 210, 40)), new[] { new PointF(X + 5 * S, baseY + 1), new PointF(X + 6 * S, baseY - 8), new PointF(X + 8 * S, baseY - 2), new PointF(X + 10 * S, baseY - 8), new PointF(X + 11 * S, baseY + 1) }); } // Krone
            if (lv >= 5) { var hue = (float)(Environment.TickCount / 10 % 360); g.DrawEllipse(new Pen(Bar.Hsv(hue, 0.6f, 1, 120), 2), X - 4, baseY - 4, Width + 8, 12 * S + 6); } // Aura

            Fx.Draw(g);
            foreach (var p in Fx.List) if (p.Kind == 2) Bar.Text(g, "z", Bar.Ui(12, FontStyle.Bold), Color.FromArgb(180, 200, 255), new RectangleF(p.X, p.Y - 8, 14, 16));

            if (Bubble != null)
            {
                var f = Bar.Ui(15, FontStyle.Bold);
                float tw = Bar.Measure(g, Bubble, f) + 16;
                float bx = FaceLeft ? X - tw - 4 : X + Width + 4;
                if (bx < Bar.CX) bx = X + Width + 4; if (bx + tw > Bar.W) bx = X - tw - 4;
                Bar.FillRound(g, Color.FromArgb(240, 240, 245), new RectangleF(bx, 6, tw, 24), 10);
                Bar.Text(g, Bubble, f, Color.FromArgb(30, 30, 35), new RectangleF(bx, 6, tw, 24));
            }
        }
    }
}
