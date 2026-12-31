// Femija ne desktop: ndertimi i dordolecit, topat e bores, vaditja, gjethet, pellgjet dhe xixellonjat.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

/// <summary>Qendrimi i femijes. Kendet e krahut ne grade: 0 poshte, 90 perpara, 180 lart.</summary>
struct Stance
{
    public double Step, Stride, Near, Far, Bend, Lean, Crouch, Tilt, Level;
    public int Holds, Dress;
    public bool Left, Happy, Dizzy, Angry;
    /// <summary>I rrezuar: 1 = pertoke nga ana ku shikon, -1 = mbrapsht.</summary>
    public double Roll;

    /// <summary>E njejta poze me hapa te trashe, qe figurat te perdoren serish.</summary>
    public Stance Rounded()
    {
        Stance p = this;
        p.Step = Math.Round((Step / (2 * Math.PI) - Math.Floor(Step / (2 * Math.PI))) * 16) % 16 * Math.PI / 8;
        p.Stride = Math.Round(Stride * 4) / 4;
        p.Near = Math.Round(Near / 6) * 6;
        p.Far = Math.Round(Far / 6) * 6;
        p.Bend = Math.Round(Bend / 10) * 10;
        p.Lean = Math.Round(Lean / 4) * 4;
        p.Crouch = Math.Round(Crouch / 2) * 2;
        p.Tilt = Math.Round(Tilt / 8) * 8;
        p.Level = Math.Round(Level * 8) / 8;
        p.Roll = Math.Round(Roll * 8) / 8;
        return p;
    }
}

static partial class Figure
{
    public const int Wide = 170, Tall = 180, Middle = 85, Sole = 176;
    public const int Nothing = 0, Can = 1, Rake = 2, Umbrella = 3, Jar = 4, Hat = 5, Bouquet = 6;

    static readonly int[] Coats = { 0x2F7DD1, 0x5FB04A, 0xDB7430, 0xFFCF30, 0x5558B8 }, Trousers = { 0x2B3A55, 0x4A6FA8, 0x4B3B6B, 0x35507A, 0x2B3A55 };
    static readonly int[] Caps = { 0xD83B3B, 0xE9C46A, 0x3E7C59, 0xFFCF30, 0x7B82E0 }, Boots = { 0x5A3B28, 0xD84A4A, 0x5A3B28, 0xD83B3B, 0x3A2F4A }, Scarfs = { 0xF2C230, 0, 0x9E3434, 0, 0 };

    static PointF Toward(PointF from, double angle, double far)
    {
        double a = angle * Math.PI / 180;
        return new PointF((float)(from.X + far * Math.Sin(a)), (float)(from.Y + far * Math.Cos(a)));
    }

    static PointF Hip(Stance p) { return new PointF(Middle, (float)(Sole - 34 + p.Crouch)); }

    static PointF Shoulder(Stance p) { return Toward(Hip(p), 180 - p.Lean, 25); }

    static PointF Reach(Stance p, double arm) { return Toward(Toward(Shoulder(p), arm, 13), arm + p.Bend, 14); }

    /// <summary>Dora e afert, ne njesi nga kembet: x perpara, y lart.</summary>
    public static PointF Hand(Stance p)
    {
        PointF at = Reach(p, p.Near);
        return new PointF((p.Left ? -1 : 1) * (at.X - Middle), Sole - at.Y);
    }

    static void Leg(Graphics g, Stance p, double phase, int color, int boot)
    {
        PointF hip = Hip(p);
        double swing = p.Stride * Math.Sin(p.Step + phase), up = p.Stride * Math.Max(0, Math.Cos(p.Step + phase)) * 8;
        double footX = hip.X + 14 * swing + (p.Stride == 0 ? (phase == 0 ? 3 : -4) : 0), footY = Sole - 5 - up, dx = footX - hip.X, dy = footY - hip.Y, far = Math.Sqrt(dx * dx + dy * dy);
        // gjuri: dy pjese nga 17, i perkulur perpara
        double half = Math.Min(16.9, far / 2), bend = Math.Sqrt(17 * 17 - half * half);
        float kneeX = (float)(hip.X + dx / 2 + dy / Math.Max(1, far) * bend), kneeY = (float)(hip.Y + dy / 2 - dx / Math.Max(1, far) * bend);
        Sprite.Line(g, color, 9.5, hip.X, hip.Y, kneeX, kneeY, (float)footX, (float)footY - 2);
        Sprite.Oval(g, boot, footX, footY - 1, 10, 10);
        Sprite.Oval(g, boot, footX + 3, footY + 1.4, 15, 7.4);
    }

    static void Arm(Graphics g, Stance p, double arm, int color, int mitten)
    {
        PointF from = Shoulder(p), elbow = Toward(from, arm, 13), hand = Toward(elbow, arm + p.Bend, 14);
        Sprite.Line(g, color, 8, from.X, from.Y + 2, elbow.X, elbow.Y, hand.X, hand.Y);
        Sprite.Oval(g, mitten, hand.X, hand.Y, 8.6, 8.6);
    }

    /// <summary>Mesi i kokes, ne njesi nga kembet, edhe kur femija eshte i rrezuar: x ne ekran, y lart.</summary>
    public static PointF Crown(Stance p)
    {
        PointF at = Toward(Shoulder(p), 180 - p.Lean * 0.6, 17);
        double turn = p.Roll * Math.PI / 2, x = at.X - Middle, y = at.Y - Sole, cos = Math.Cos(turn), sin = Math.Sin(turn);
        return new PointF((float)((p.Left ? -1 : 1) * (x * cos - y * sin - 47 * p.Roll)), (float)(13 * Math.Abs(p.Roll) - x * sin - y * cos));
    }

    /// <summary>Shenja e nervozes, si ne vizatimet komike.</summary>
    public static Sprite Vein(double scale)
    {
        return new Sprite(26, 26, scale, g =>
        {
            g.TranslateTransform(13, 13);
            for (int i = 0; i < 4; i++)
            {
                Sprite.Line(g, 0xFFFFFF, 6, 3, 10, 3.6f, 3.6f, 10, 3);
                g.RotateTransform(90);
            }
            for (int i = 0; i < 4; i++)
            {
                Sprite.Line(g, 0xE0262B, 3.2, 3, 10, 3.6f, 3.6f, 10, 3);
                g.RotateTransform(90);
            }
        });
    }

    public static Sprite Child(Stance p, double scale)
    {
        return new Sprite(Wide, Tall, scale, g =>
        {
            if (p.Left)
            {
                g.TranslateTransform(2 * Middle, 0);
                g.ScaleTransform(-1, 1);
            }
            if (p.Roll != 0)
            {
                // rrotullohet rreth kembeve dhe afrohet ne mes, qe trupi te shtrihet mbi toke
                g.TranslateTransform((float)(Middle - 47 * p.Roll), (float)(Sole - 13 * Math.Abs(p.Roll)));
                g.RotateTransform((float)(90 * p.Roll));
                g.TranslateTransform(-Middle, -Sole);
            }
            int coat = Coats[p.Dress], cap = Caps[p.Dress], skin = 0xF7CFA8, mitten = p.Dress == 0 || p.Dress == 2 ? cap : skin;
            PointF hip = Hip(p), neck = Shoulder(p), head = Toward(neck, 180 - p.Lean * 0.6, 17), hand = Reach(p, p.Near);
            Arm(g, p, p.Far, Sprite.Mix(coat, 0, 0.22), Sprite.Mix(mitten, 0, 0.15));
            Leg(g, p, Math.PI, Sprite.Mix(Trousers[p.Dress], 0, 0.2), Sprite.Mix(Boots[p.Dress], 0, 0.2));
            Leg(g, p, 0, Trousers[p.Dress], Boots[p.Dress]);
            // palltoja me fund pak me te gjere
            Sprite.Line(g, coat, 21, hip.X, hip.Y - 5, neck.X, neck.Y + 6);
            Sprite.Oval(g, coat, hip.X, hip.Y - 2, 25, 15);
            Sprite.Line(g, Sprite.Mix(coat, 0xFFFFFF, 0.35), 1.6, hip.X + 7, hip.Y + 1, neck.X + 6, neck.Y + 7);
            if (Scarfs[p.Dress] != 0)
            {
                Sprite.Line(g, Sprite.Mix(Scarfs[p.Dress], 0, 0.15), 5.5, neck.X - 7, neck.Y, neck.X - 15, neck.Y + 9 - (float)(5 * p.Stride));
                Sprite.Line(g, Scarfs[p.Dress], 7, neck.X - 7, neck.Y - 1, neck.X + 7, neck.Y - 1);
            }
            Face(g, p, head, cap, skin);
            if (p.Holds != Nothing)
            {
                Tool(g, p, hand);
            }
            Arm(g, p, p.Near, coat, mitten);
        });
    }

    static void Face(Graphics g, Stance p, PointF at, int cap, int skin)
    {
        skin = p.Angry ? Sprite.Mix(skin, 0xF0523E, 0.42) : skin;
        float x = at.X, y = at.Y;
        if (p.Dress == 3)
        {
            Sprite.Oval(g, cap, x - 1, y - 1, 35, 35); // kapuçi i mushamase
        }
        else
        {
            Sprite.Oval(g, 0x6B4326, x - 3, y + 1, 29, 28);
        }
        Sprite.Oval(g, skin, x + 2, y + 1, 26, 27);
        Sprite.Oval(g, 0xF29C94, x + 7, y + 6.5, 6.5, 4.5, 170);
        Sprite.Oval(g, 0xF0BC92, x + 15, y + 2, 5, 4.5);
        if (p.Dizzy)
        {
            Sprite.Line(g, 0x33261E, 1.6, x + 6.5f, y - 3, x + 11.5f, y + 2);
            Sprite.Line(g, 0x33261E, 1.6, x + 11.5f, y - 3, x + 6.5f, y + 2);
            Sprite.Oval(g, 0x8E3A34, x + 9.5, y + 8, 5, 6);
        }
        else if (p.Angry)
        {
            Sprite.Oval(g, 0x33261E, x + 9, y + 0.5, 3.8, 4.2);
            Sprite.Line(g, 0x33261E, 2.6, x + 3, y - 6.5f, x + 13, y - 2);
            Sprite.Oval(g, 0x5E1F1C, x + 9.5, y + 8, 9, 5.5);
            Sprite.Line(g, 0xFFFFFF, 2, x + 6.5f, y + 7.6f, x + 12.5f, y + 7.6f); // dhembet e shtrenguar
        }
        else if (p.Happy)
        {
            Sprite.Line(g, 0x33261E, 1.7, x + 7, y + 0.5f, x + 9, y - 1.8f, x + 11, y + 0.5f);
            Sprite.Oval(g, 0xB5443C, x + 9.5, y + 8, 7, 5.5);
        }
        else
        {
            Sprite.Oval(g, 0x33261E, x + 9, y - 0.5, 3.6, 4.6);
            Sprite.Line(g, 0xB5605A, 1.4, x + 7, y + 7.5f, x + 10, y + 8.6f, x + 13, y + 7);
        }
        if (p.Dress == 3)
        {
            Sprite.Line(g, Sprite.Mix(cap, 0, 0.12), 3, x - 6, y - 12, x + 4, y - 14, x + 12, y - 9);
        }
        else if (p.Dress == 1)
        {
            Sprite.Oval(g, cap, x, y - 12, 25, 16);
            Sprite.Oval(g, 0xCFA646, x, y - 7.5, 43, 7);
            Sprite.Line(g, 0xD84A4A, 2.6, x - 11, y - 10.5f, x + 11, y - 10.5f);
        }
        else
        {
            using (var brush = new SolidBrush(Color.FromArgb(255, Color.FromArgb(cap))))
            {
                g.FillPie(brush, x - 15.5f, y - 18, 32, 32, 180, 180);
            }
            Sprite.Line(g, Sprite.Mix(cap, 0xFFFFFF, 0.55), 5.5, x - 14, y - 3.5f, x + 14, y - 3.5f);
            Sprite.Oval(g, 0xFFFFFF, x - 1, y - 19, 9.5, 9.5);
        }
    }

    static void Tool(Graphics g, Stance p, PointF h)
    {
        switch (p.Holds)
        {
            case Can:
                GraphicsState before = g.Save();
                g.TranslateTransform(h.X, h.Y);
                g.RotateTransform((float)p.Tilt);
                Sprite.Line(g, 0x2E8C86, 3.4, 18, 18, 31, 3);
                Sprite.Oval(g, 0x267570, 32, 2, 5, 9);
                Sprite.Shape(g, 0x3FB0A8, -7, 5, 17, 5, 19, 24, -9, 24);
                Sprite.Shape(g, 0x5CC7BF, -5, 5, 1, 5, 0, 24, -7, 24);
                Sprite.Line(g, 0x267570, 2.6, -7, 7, -3, -1, 9, -1, 14, 6);
                g.Restore(before);
                break;
            case Rake:
                float end = Middle + 58;
                Sprite.Line(g, 0xA8743C, 3.2, h.X - (end - h.X) * 0.35f, h.Y - (Sole - 8 - h.Y) * 0.35f, end, Sole - 8);
                for (int i = 0; i < 4; i++)
                {
                    Sprite.Line(g, 0x59616E, 1.9, end, Sole - 8, end + 4 + i * 1.5f, Sole - 7 + i * 2);
                }
                break;
            case Umbrella:
                Sprite.Line(g, 0x5A4636, 2.4, h.X, h.Y + 5, h.X, h.Y - 48);
                var dome = new RectangleF(h.X - 42, h.Y - 76, 84, 62);
                for (int i = 0; i < 5; i++)
                {
                    using (var brush = new SolidBrush(Color.FromArgb(255, Color.FromArgb(i % 2 == 0 ? 0xE2453F : 0xF7F1E6))))
                    using (var part = new GraphicsPath())
                    {
                        // pjesa mes dy brinjeve: dy gjysmelipse me te njejten maje
                        float a = 1 - i * 0.4f, b = 1 - (i + 1) * 0.4f;
                        part.AddArc(dome.X + 42 - 42 * Math.Max(0.01f, Math.Abs(a)), dome.Y, 84 * Math.Max(0.01f, Math.Abs(a)), 62, a > 0 ? 180 : 0, a > 0 ? 90 : -90);
                        part.AddArc(dome.X + 42 - 42 * Math.Max(0.01f, Math.Abs(b)), dome.Y, 84 * Math.Max(0.01f, Math.Abs(b)), 62, 270, b > 0 ? -90 : 90);
                        part.CloseFigure();
                        g.FillPath(brush, part);
                    }
                }
                Sprite.Line(g, 0x5A4636, 2.4, h.X, h.Y - 76, h.X, h.Y - 81);
                break;
            case Jar:
                Sprite.Oval(g, 0xE1FF6E, h.X + 6, h.Y - 6, 13, 15, (int)(230 * Math.Min(1, p.Level)));
                using (var glass = new SolidBrush(Color.FromArgb(90, 200, 230, 255)))
                using (var edge = new Pen(Color.FromArgb(220, 225, 240, 255), 1.5f))
                {
                    g.FillRectangle(glass, h.X - 3, h.Y - 16, 18, 21);
                    g.DrawRectangle(edge, h.X - 3, h.Y - 16, 18, 21);
                }
                if (p.Tilt < 1)
                {
                    Sprite.Line(g, 0x9A7B4F, 4, h.X - 1, h.Y - 17, h.X + 13, h.Y - 17);
                }
                break;
            case Rod:
                double up = p.Tilt * Math.PI / 180;
                Sprite.Line(g, 0x8A5A2B, 2.8, h.X - (float)(9 * Math.Cos(up)), h.Y + (float)(9 * Math.Sin(up)), h.X + (float)(RodLong * 0.5 * Math.Cos(up)), h.Y - (float)(RodLong * 0.5 * Math.Sin(up)));
                Sprite.Line(g, 0xC48A4A, 1.7, h.X + (float)(RodLong * 0.5 * Math.Cos(up)), h.Y - (float)(RodLong * 0.5 * Math.Sin(up)), h.X + (float)(RodLong * Math.Cos(up)), h.Y - (float)(RodLong * Math.Sin(up)));
                Sprite.Oval(g, 0x33384A, h.X + 3, h.Y + 3, 6, 6);
                break;
            case Hat: TopHat(g, h.X + 6, h.Y - 2); break;
            case Bouquet:
                int many = (int)Math.Round(p.Level * 8);
                int[] colors = { 0xF2668B, 0xF7D046, 0x9A7BF0, 0xFF8552, 0xE85DB8, 0xFFFFFF, 0xF2668B, 0xF7D046 };
                for (int i = 0; i < many; i++)
                {
                    float x = h.X + (i % 2 == 0 ? 1 : -1) * (i + 1) / 2 * 5.5f, y = h.Y - 22 + Math.Abs(x - h.X) * 0.45f - i % 3 * 3;
                    Sprite.Line(g, 0x3F9142, 1.6, h.X, h.Y + 6, x, y);
                    for (int k = 0; k < 5; k++)
                    {
                        Sprite.Oval(g, colors[i], x + 3.2 * Math.Cos(k * 1.257), y + 3.2 * Math.Sin(k * 1.257), 5, 5);
                    }
                    Sprite.Oval(g, 0xF2A81E, x, y, 4, 4);
                }
                break;
        }
    }

    /// <summary>Kapela e dordolecit; y = buza e poshtme.</summary>
    public static void TopHat(Graphics g, float x, float y)
    {
        Sprite.Line(g, 0x23262F, 4, x - 20, y, x + 20, y);
        Sprite.Shape(g, 0x2E3240, x - 13, y, x - 12, y - 24, x + 12, y - 24, x + 13, y);
        Sprite.Line(g, 0xD03A3A, 4, x - 11, y - 5.5f, x + 11, y - 5.5f);
    }

    public static Sprite FlyingHat(double turn, double scale)
    {
        return new Sprite(60, 60, scale, g =>
        {
            g.TranslateTransform(30, 30);
            g.RotateTransform((float)turn);
            TopHat(g, 0, 12);
        });
    }

    /// <summary>Topi i bores qe rrokulliset: hijet mbi te kthehen bashke me te.</summary>
    public static Sprite Snowball(double size, double turn, double scale)
    {
        double side = size + 4, c = side / 2;
        return new Sprite(side, side, scale, g =>
        {
            Sprite.Ball(g, c, c + size / 2, Math.Max(1, size));
            for (int i = 0; i < 5; i++)
            {
                double a = turn + i * 1.2566, far = size * (0.2 + 0.09 * (i % 3));
                Sprite.Oval(g, 0xB9CBE4, c + far * Math.Cos(a), c + far * Math.Sin(a), size * 0.16, size * 0.1, 190);
            }
        });
    }

    /// <summary>Syte, hunda dhe buzeqeshja per topin e trete qe vendos perdoruesi.</summary>
    public static Sprite SnowFace(double size, double scale)
    {
        return new Sprite(size * 1.6, size, scale, g =>
        {
            g.TranslateTransform((float)(size * 0.8), (float)(size / 2));
            g.ScaleTransform((float)(size / 36), (float)(size / 36));
            Sprite.Oval(g, 0x23262F, -5, -5, 3.8, 4.4);
            Sprite.Oval(g, 0x23262F, 7, -5, 3.8, 4.4);
            Sprite.Shape(g, 0xF08A24, 0, -2, 0, 3, 19, 3);
            Sprite.Line(g, 0x23262F, 1.5, -7, 6, -3, 8, 2, 8.5f, 7, 7);
        });
    }

    public const int PileWide = 150, PileTall = 74;

    /// <summary>Grumbulli i gjetheve; part = sa eshte mbledhur (0..1).</summary>
    public static Sprite Pile(double part, int[] colors, double scale)
    {
        return new Sprite(PileWide, PileTall, scale, g =>
        {
            var random = new Random(4);
            double wide = 26 + 46 * part, tall = 10 + 50 * part;
            for (int i = 0; i < 40 + 260 * part; i++)
            {
                double u = 2 * random.NextDouble() - 1, v = random.NextDouble(), x = 75 + u * wide, y = PileTall - 3 - v * tall * (1 - u * u);
                GraphicsState before = g.Save();
                g.TranslateTransform((float)x, (float)y);
                g.RotateTransform(random.Next(360));
                int color = Sprite.Mix(colors[random.Next(colors.Length)], 0, 0.25 * random.NextDouble());
                Sprite.Shape(g, color, -8, 0, -2, -4, 4, -3, 9, 0, 4, 3, -2, 4);
                g.Restore(before);
            }
        });
    }

    public static Sprite Sun(double turn, double scale)
    {
        return new Sprite(120, 120, scale, g =>
        {
            g.TranslateTransform(60, 60);
            for (int i = 0; i < 12; i++)
            {
                double a = turn + i * Math.PI / 6, b = 0.13;
                float far = i % 2 == 0 ? 54 : 46;
                Sprite.Shape(g, 0xFFC93C, (float)(33 * Math.Cos(a - b)), (float)(33 * Math.Sin(a - b)), (float)(far * Math.Cos(a)), (float)(far * Math.Sin(a)), (float)(33 * Math.Cos(a + b)), (float)(33 * Math.Sin(a + b)));
            }
            Sprite.Oval(g, 0xFFB92E, 0, 0, 62, 62);
            Sprite.Oval(g, 0xFFD968, -2, -2, 52, 52);
            Sprite.Line(g, 0x8A5A12, 2.6, -11, -4, -8, -7, -5, -4);
            Sprite.Line(g, 0x8A5A12, 2.6, 5, -4, 8, -7, 11, -4);
            Sprite.Line(g, 0x8A5A12, 2.6, -9, 7, -4, 11, 4, 11, 9, 7);
            Sprite.Oval(g, 0xF58B5A, -15, 4, 8, 5, 150);
            Sprite.Oval(g, 0xF58B5A, 15, 4, 8, 5, 150);
        });
    }
}

public sealed partial class Scenery
{
    IEnumerator<int> act; // çka po ben femija tani; çdo hap i saj eshte nje kuader
    bool kids, kid, played;
    Stance pose;
    double tick, clock, kidX, lift, dress, wave, melt, sun, pile, pileX;
    int round;
    readonly Dictionary<Stance, Sprite> poses = new Dictionary<Stance, Sprite>();
    readonly Dictionary<int, Sprite> pieces = new Dictionary<int, Sprite>();
    // topi ose kapela ne levizje
    double ballX, ballY, ballSize, ballTurn, hatX, hatY, hatTurn;
    bool hat;

    void BeginActs()
    {
        act = null;
        kid = played = hat = false;
        poses.Clear();
        pieces.Clear();
        dress = wave = melt = sun = pile = ballSize = lift = clock = 0;
        round = 0;
    }

    void Start(IEnumerable<int> what, bool canBreak = false)
    {
        breakable = canBreak;
        tumble = 0;
        act = what.GetEnumerator();
        clock = 0;
        lift = 0;
    }

    void Play(double dt)
    {
        tick = dt;
        if (tumble > 0)
        {
            tumble -= dt; // pertoke: ngjarja e pret te ngrihet
            return;
        }
        if (act != null && !act.MoveNext())
        {
            act = null;
            kid = false;
        }
    }

    // ---- levizjet; secila kthen true kur ka mbaruar

    void Enter(double x, int clothes, int holds = Figure.Nothing)
    {
        kid = true;
        kidX = x;
        pose = new Stance { Dress = clothes, Holds = holds, Bend = 20 };
    }

    /// <summary>Kohe qe kalon: part shkon nga 0 ne 1.</summary>
    bool Passes(double seconds, out double part)
    {
        clock += tick * (kid ? Haste(kidX) : 1);
        part = Math.Min(1, clock / seconds);
        if (clock < seconds)
        {
            return false;
        }
        clock = 0;
        return true;
    }

    /// <summary>Ecen deri te nje vend; arms = krahet lekunden vete.</summary>
    bool Walk(double to, double speed, bool arms = true)
    {
        double way = to - kidX, step = speed * large * tick * Haste(kidX);
        pose.Left = way < 0;
        bool there = Math.Abs(way) <= step;
        kidX = there ? to : kidX + Math.Sign(way) * step;
        // kembet levizin aq sa ecen, qe te mos rreshqasin
        pose.Step += step / large * Math.PI / 28;
        pose.Stride = there ? 0 : 1;
        if (arms)
        {
            double swing = 30 * Math.Sin(pose.Step);
            pose.Far = there ? 0 : swing;
            if (pose.Holds == Figure.Nothing)
            {
                pose.Near = there ? 0 : -swing;
            }
        }
        return there;
    }

    static double Ease(double t) { return t * t * (3 - 2 * t); }

    static double Blend(double from, double to, double t) { return from + (to - from) * Ease(Math.Max(0, Math.Min(1, t))); }

    double Footing(double x) { return floor - 0.7 * heap[Math.Max(0, Math.Min(width - 1, (int)x))]; }

    void Puff(double x, double y, int many, int color, double strong = 1)
    {
        for (int i = 0; i < many; i++)
        {
            Throw(x + Between(-12, 12) * large, y + Between(-8, 8) * large, Between(-130, 130) * strong, -Between(20, 170) * strong, Between(1.4, 4), color, 1);
        }
    }

    /// <summary>Hidhet nga gezimi me krahet lart.</summary>
    IEnumerable<int> Cheer(int times)
    {
        double part;
        pose.Happy = true;
        for (int i = 0; i < times; i++)
        {
            while (!Passes(0.5, out part))
            {
                lift = 17 * Math.Sin(Math.PI * part);
                pose.Near = 122 + 16 * Math.Sin(part * 12);
                pose.Far = 205 - 16 * Math.Sin(part * 12); // njeri para, tjetri prapa fytyres
                pose.Crouch = 5 * Math.Max(0, 1 - 5 * part);
                yield return 0;
            }
        }
        lift = pose.Crouch = pose.Near = pose.Far = 0;
        pose.Happy = false;
    }

    /// <summary>Del nga ekrani nga ana e djathte duke pershendetur.</summary>
    IEnumerable<int> Leave(double speed = 80)
    {
        double from = clock = 0;
        pose.Tilt = pose.Lean = pose.Crouch = 0;
        while (!Walk(width + 80 * large, speed))
        {
            from += tick;
            if (from < 1.6 && pose.Holds == Figure.Nothing)
            {
                pose.Near = 155 + 22 * Math.Sin(from * 14);
            }
            yield return 0;
        }
        kid = false;
    }

    // ---- dimri

    /// <summary>Rrokullis tre topa, i vendos njerin mbi tjetrin dhe e vesh dordolecin.</summary>
    IEnumerable<int> Build(bool here = false)
    {
        double part;
        double[] sizes = { 68, 50, 36 }, bottoms = { 5, 63.5, 106.5 }, starts = { 330, 270, 230 };
        if (!here)
        {
            Enter(width + 70 * large, 0);
        }
        for (int i = 0; i < 3; i++)
        {
            double full = sizes[i], begin = Snowman - starts[i] * large, end = i == 0 ? Snowman - (24 + full / 2) * large : Snowman - (44 + full) * large;
            while (!Walk(begin, i == 0 ? 95 : 80))
            {
                yield return 0;
            }
            pose.Left = false;
            // mbledh nje grusht bore
            while (!Passes(1, out part))
            {
                pose.Crouch = 15 * Math.Sin(Math.PI * Math.Min(0.5, part * 1.2));
                pose.Lean = 38 * Math.Min(1, 3 * part);
                pose.Near = 48 + 16 * Math.Sin(part * 20);
                pose.Far = 48 - 16 * Math.Sin(part * 20);
                ballSize = 13 * part;
                ballX = kidX + (26 + ballSize / 2) * large;
                ballY = Footing(ballX) - ballSize / 2 * large;
                yield return 0;
            }
            double last = kidX;
            while (!Walk(end, 58, false))
            {
                double done = (kidX - begin) / (end - begin), now = 13 + (full - 13) * Math.Pow(done, 0.75);
                ballSize = now;
                ballX = kidX + (24 + now / 2) * large;
                ballY = Footing(ballX) - now / 2 * large;
                ballTurn += (kidX - last) / large / (now / 2);
                last = kidX;
                // sa me i madh topi, aq me drejt rri femija
                pose.Lean = 34 - 16 * done;
                pose.Crouch = 11 * (1 - done);
                pose.Near = 74 + 14 * done;
                pose.Far = 84 + 14 * done;
                pose.Bend = 0;
                Trail(ballX, now * 0.35);
                yield return 0;
            }
            pose.Bend = 20;
            pose.Lean = 0;
            if (i > 0)
            {
                double fromX = ballX, fromY = ballY, overX = kidX + 14 * large, overY = Footing(kidX) - (90 + full / 2) * large, topY = floor - (bottoms[i] + full / 2) * large;
                while (!Passes(0.7, out part))
                {
                    ballX = Blend(fromX, overX, part);
                    ballY = Blend(fromY, overY, part);
                    pose.Crouch = 12 * Math.Sin(Math.PI * part);
                    pose.Near = Blend(70, 172, part);
                    pose.Far = Blend(80, 184, part);
                    pose.Bend = 0;
                    yield return 0;
                }
                while (!Passes(0.25, out part))
                {
                    pose.Crouch = 9 * part; // merr vrull
                    ballY = overY + 9 * part * large;
                    yield return 0;
                }
                while (!Passes(0.55, out part))
                {
                    lift = 20 * Math.Sin(Math.PI * part);
                    pose.Crouch = 0;
                    pose.Near = Blend(172, 95, part);
                    pose.Far = Blend(184, 105, part);
                    ballX = overX + (Snowman - overX) * part;
                    ballY = overY + (topY - overY) * part - 46 * large * Math.Sin(Math.PI * part);
                    yield return 0;
                }
                lift = 0;
                pose.Bend = 20;
            }
            ballSize = 0;
            grown = i == 0 ? 0.3 : i == 1 ? 0.6 : 0.85;
            Puff(Snowman, floor - bottoms[i] * large, 22, 0xFFFFFF);
            pose.Near = pose.Far = 0;
            while (!Passes(0.35, out part))
            {
                yield return 0;
            }
        }
        // krahet, fytyra dhe shalli
        while (!Walk(Snowman - 52 * large, 60))
        {
            yield return 0;
        }
        pose.Left = false;
        for (int i = 1; i <= 3; i++)
        {
            while (!Passes(0.6, out part))
            {
                pose.Near = Blend(20, 105 + 10 * i, 1.6 * Math.Sin(Math.PI * part));
                pose.Far = pose.Near * 0.8;
                lift = i > 1 ? 9 * Math.Sin(Math.PI * part) : 0;
                if (part > 0.5 && dress < i)
                {
                    dress = i;
                    Puff(Snowman, floor - (i == 1 ? 90 : 120) * large, 5, 0xFFFFFF, 0.6);
                }
                yield return 0;
            }
        }
        lift = 0;
        grown = 1;
        while (!Walk(Snowman - 92 * large, 60))
        {
            yield return 0;
        }
        foreach (int i in TossHat())
        {
            yield return i;
        }
        foreach (int i in Cheer(4))
        {
            wave = 1;
            yield return i;
        }
        wave = 2;
        foreach (int i in Leave())
        {
            yield return i;
        }
    }

    /// <summary>Hedh kapelen, qe sillet ne ajer dhe bie mbi koke.</summary>
    IEnumerable<int> TossHat()
    {
        double part;
        pose.Left = false;
        pose.Holds = Figure.Hat;
        hat = false;
        while (!Passes(0.9, out part))
        {
            pose.Near = Blend(20, 70, part * 2) - (part > 0.6 ? 80 * Ease((part - 0.6) / 0.4) : 0);
            yield return 0;
        }
        pose.Holds = Figure.Nothing;
        hat = true;
        double fromX = kidX + 16 * large, fromY = Footing(kidX) - 50 * large, toY = floor - 136.5 * large + 12 * large;
        while (!Passes(0.95, out part))
        {
            pose.Near = Blend(0, 160, part * 4);
            hatX = fromX + (Snowman - fromX) * part;
            hatY = fromY + (toY - 24 * large - fromY) * part - 74 * large * Math.Sin(Math.PI * part);
            hatTurn = 720 * part;
            yield return 0;
        }
        hat = false;
        dress = 4;
        Puff(Snowman, floor - 140 * large, 8, 0xFFFFFF, 0.7);
    }

    /// <summary>Topi qe rrokulliset e merr boren me vete dhe le gjurme.</summary>
    void Trail(double x, double wide)
    {
        int from = Math.Max(0, (int)(x - wide * large)), to = Math.Min(width, (int)(x + 2));
        for (int i = from; i < to; i++)
        {
            heap[i] -= (float)(heap[i] * Math.Min(0.5, 1.1 * tick));
        }
        if (to > from)
        {
            stale.Add(new Rectangle(from, stripTop, to - from, floor - stripTop));
        }
    }

    /// <summary>Tri topa bore; i treti ia rrezon kapelen, dhe femija ia kthen.</summary>
    IEnumerable<int> Snowballs()
    {
        double part;
        Enter(width + 70 * large, 0);
        while (!Walk(Snowman - 250 * large, 105))
        {
            yield return 0;
        }
        for (int i = 0; i < 3; i++)
        {
            pose.Left = false;
            while (!Passes(0.7, out part))
            {
                pose.Crouch = 15 * Math.Sin(Math.PI * part);
                pose.Lean = 30 * Math.Sin(Math.PI * part);
                pose.Near = 45 + 20 * Math.Sin(part * 24);
                pose.Far = 45 - 20 * Math.Sin(part * 24);
                yield return 0;
            }
            pose.Crouch = pose.Lean = 0;
            while (!Passes(0.35, out part))
            {
                pose.Near = Blend(40, 230, part); // krahu mbrapa
                pose.Far = Blend(40, 80, part);
                pose.Lean = -10 * part;
                PointF hand = Figure.Hand(pose);
                Hold(kidX + hand.X * large, Footing(kidX) - (hand.Y + 3) * large);
                yield return 0;
            }
            double fromX = ballX, fromY = ballY, toX = Snowman - (i == 1 ? 26 : 14) * large, toY = floor - (i == 0 ? 90 : i == 1 ? 45 : 142) * large;
            while (!Passes(0.6, out part))
            {
                pose.Near = Blend(230, 60, part * 3);
                pose.Lean = Blend(-10, 16, part * 3);
                Hold(fromX + (toX - fromX) * part, fromY + (toY - fromY) * part - 38 * large * Math.Sin(Math.PI * part));
                yield return 0;
            }
            ballSize = 0;
            pose.Lean = 0;
            Puff(toX, toY, 24, 0xFFFFFF);
            cover = 0;
        }
        foreach (int i in LoseHat(true))
        {
            yield return i;
        }
    }

    /// <summary>Kapela bie majtas dhe femija e kthen; here = femija eshte tashme aty.</summary>
    IEnumerable<int> LoseHat(bool here)
    {
        double part;
        dress = 3;
        hat = true;
        double restX = Snowman - 104 * large;
        while (!Passes(0.8, out part))
        {
            hatX = Snowman + (restX - Snowman) * part;
            hatY = floor - 148 * large + (Footing(restX) - 14 * large - floor + 148 * large) * part * part - 26 * large * Math.Sin(Math.PI * part);
            hatTurn = -360 * part;
            pose.Near = pose.Far = 0;
            yield return 0;
        }
        if (!here)
        {
            Enter(width + 70 * large, 0);
        }
        else
        {
            foreach (int i in Cheer(3))
            {
                yield return i;
            }
        }
        while (!Walk(restX - 22 * large, 95))
        {
            yield return 0;
        }
        while (!Passes(0.6, out part))
        {
            pose.Left = false;
            pose.Crouch = 14 * Math.Sin(Math.PI * part);
            pose.Lean = 34 * Math.Sin(Math.PI * part);
            pose.Near = 40;
            if (part > 0.5)
            {
                hat = false;
                pose.Holds = Figure.Hat;
            }
            yield return 0;
        }
        pose.Crouch = pose.Lean = 0;
        foreach (int i in TossHat())
        {
            yield return i;
        }
        wave = 2;
        foreach (int i in Cheer(2))
        {
            yield return i;
        }
        foreach (int i in Leave())
        {
            yield return i;
        }
    }

    void Hold(double x, double y)
    {
        ballSize = 12;
        ballX = x;
        ballY = y;
    }

    /// <summary>Del dielli, dordoleci shkrin dhe femija ben nje te ri.</summary>
    IEnumerable<int> Thaw()
    {
        double part;
        kid = false;
        while (!Passes(2.5, out part))
        {
            sun = Ease(part);
            yield return 0;
        }
        wave = 2;
        while (!Passes(9, out part))
        {
            melt = part;
            cover = Math.Max(0, cover - tick);
            if (random.NextDouble() < 9 * tick)
            {
                Throw(Snowman + Between(-30, 30) * large, floor - Between(20, 120) * (1 - part) * large, Between(-8, 8), 0, Between(1.4, 2.6), 0x9CCBF2, 0.9);
            }
            for (int x = 0; x < width; x++)
            {
                heap[x] = (float)Math.Max(2 * unit, heap[x] - 3 * large * tick * shape[x]);
            }
            fresh += 3 * large * tick;
            yield return 0;
        }
        grown = dress = melt = wave = 0;
        while (!Passes(2, out part))
        {
            sun = 1 - Ease(part);
            yield return 0;
        }
        sun = 0;
        foreach (int i in Build())
        {
            yield return i;
        }
    }

    // ---- pranvera

    /// <summary>I ujit lulet nje nga nje; secila rritet kur merr uje.</summary>
    IEnumerable<int> WaterFlowers()
    {
        double part;
        Enter(-60 * large, 1, Figure.Can);
        pose.Near = 62;
        foreach (Flower f in new List<Flower>(flowers))
        {
            while (!Walk(f.X - 66 * large, 85))
            {
                yield return 0;
            }
            pose.Left = false;
            while (!Passes(1, out part))
            {
                double pour = Math.Min(1, 4 * Math.Min(part, 1 - part));
                pose.Tilt = 42 * pour;
                pose.Near = 62 + 14 * pour;
                pose.Lean = 8 * pour;
                if (pour > 0.8)
                {
                    PointF hand = Figure.Hand(pose);
                    for (int i = 0; i < 2; i++)
                    {
                        Throw(kidX + (hand.X + 25 + Between(-2, 5)) * large, Footing(kidX) - (hand.Y - 24) * large, Between(4, 34), Between(10, 50), Between(1.1, 2), 0x9AD4FF, 0.7);
                    }
                    f.Wet = true;
                }
                yield return 0;
            }
            pose.Tilt = pose.Lean = 0;
            pose.Near = 62;
        }
        foreach (int i in Leave(95))
        {
            yield return i;
        }
    }

    /// <summary>I mbledh lulet ne nje buqete.</summary>
    IEnumerable<int> PickFlowers()
    {
        double part;
        Enter(-60 * large, 1, Figure.Bouquet);
        pose.Near = 95;
        int picked = 0, all = flowers.Count;
        foreach (Flower f in new List<Flower>(flowers))
        {
            while (!Walk(f.X - 24 * large, 95))
            {
                yield return 0;
            }
            pose.Left = false;
            while (!Passes(0.55, out part))
            {
                double down = Math.Sin(Math.PI * part);
                pose.Crouch = 12 * down;
                pose.Lean = 26 * down;
                pose.Far = 62 * down;
                if (part > 0.5 && !f.Picked)
                {
                    f.Picked = true;
                    pose.Level = Math.Max(0.13, ++picked / (double)all);
                }
                yield return 0;
            }
            pose.Crouch = pose.Lean = pose.Far = 0;
        }
        pose.Happy = true;
        foreach (int i in Leave(95))
        {
            yield return i;
        }
        flowers.Clear();
        goal = null;
        since = 0;
        played = false;
    }

    // ---- vjeshta

    /// <summary>I mbledh gjethet me grabuje dhe hidhet ne grumbull.</summary>
    IEnumerable<int> RakeLeaves()
    {
        double part, stop = Home.Left + Home.Width * 0.6, head = -20 * large;
        Enter(-90 * large, 2, Figure.Rake);
        pileX = head;
        while (!Walk(stop, 78 * (0.6 + 0.4 * Math.Sin(time * 5)), false))
        {
            pose.Near = 58 + 9 * Math.Sin(time * 5);
            pose.Far = pose.Near - 14;
            pose.Lean = 12;
            double now = kidX + 60 * large;
            int from = Math.Max(0, (int)head), to = Math.Min(width, (int)now);
            if (to > from)
            {
                for (int x = from; x < to; x++)
                {
                    pile = Math.Min(1, pile + heap[x] / (5200 * large * large));
                    if (random.NextDouble() < heap[x] / (420 * large))
                    {
                        Throw(x, floor - heap[x], Between(20, 120), -Between(60, 200), Between(8, 13), LeafColors[random.Next(LeafColors.Length)], 1.1);
                    }
                }
                Clear(from, to);
                head = to;
            }
            pileX = now + (18 + 40 * pile) * large;
            yield return 0;
        }
        pile = Math.Max(0.35, pile);
        Clear((int)Math.Max(0, pileX - 75 * large), (int)Math.Min(width, pileX + 75 * large));
        while (!Passes(0.5, out part))
        {
            pose.Lean = 0;
            yield return 0;
        }
        pose.Holds = Figure.Nothing;
        while (!Walk(pileX - 260 * large, 110))
        {
            yield return 0;
        }
        pose.Happy = true;
        while (!Walk(pileX - 105 * large, 190))
        {
            yield return 0;
        }
        bool landed_ = false;
        while (!Passes(0.75, out part))
        {
            kidX += 140 * large * tick;
            lift = 78 * Math.Sin(Math.PI * Math.Min(1, part * 1.05));
            pose.Near = 150;
            pose.Far = 165;
            pose.Crouch = 10;
            pose.Stride = 1;
            pose.Step = 1.4;
            if (part > 0.9 && !landed_)
            {
                landed_ = true;
                for (int i = 0; i < 90; i++)
                {
                    Throw(pileX + Between(-60, 60) * large, floor - Between(5, 50) * large, Between(-260, 260), -Between(140, 460), Between(9, 16), LeafColors[random.Next(LeafColors.Length)], 2);
                }
                pile = 0.18;
            }
            yield return 0;
        }
        lift = pose.Stride = 0;
        while (!Passes(1.1, out part))
        {
            pose.Crouch = 18; // ulur mes gjetheve
            pose.Near = 140 + 20 * Math.Sin(part * 22);
            pose.Far = 160 - 20 * Math.Sin(part * 22);
            yield return 0;
        }
        foreach (int i in Cheer(2))
        {
            yield return i;
        }
        foreach (int i in Leave())
        {
            pile = Math.Max(0, pile - tick * 0.05);
            yield return i;
        }
        pile = 0;
        since = 0;
        round++;
    }

    void Clear(int from, int to)
    {
        if (to <= from)
        {
            return;
        }
        Array.Clear(heap, from, to - from);
        for (int y = stripTop; y < floor; y++)
        {
            Array.Clear(ground, (y - stripTop) * width + from, to - from);
        }
        stale.Add(new Rectangle(from, stripTop, to - from, floor - stripTop));
    }

    // ---- shiu

    /// <summary>Kalon me çader dhe kercen ne pellgje.</summary>
    IEnumerable<int> Puddles()
    {
        double part;
        Enter(-70 * large, 3, Figure.Umbrella);
        pose.Near = 78;
        pose.Bend = 50;
        for (double next_ = 120 * large; next_ < width; next_ += 210 * large)
        {
            while (!Walk(next_, 90))
            {
                yield return 0;
            }
            pose.Happy = true;
            for (int i = 0; i < 2; i++)
            {
                while (!Passes(0.55, out part))
                {
                    lift = 34 * Math.Sin(Math.PI * part);
                    pose.Crouch = 8 * Math.Max(0, 1 - 6 * part);
                    pose.Far = 30 + 110 * Math.Sin(Math.PI * part);
                    kidX += 24 * large * tick;
                    yield return 0;
                }
                lift = 0;
                for (int k = 0; k < 26; k++)
                {
                    double side = Between(-1, 1);
                    Throw(kidX + side * 16 * large, Bottom(kidX), side * 190, -Between(90, 290), Between(1.4, 3.6), 0xBFE0FF, 0.9);
                }
            }
            pose.Crouch = 0;
            pose.Happy = false;
        }
        foreach (int i in Leave(90))
        {
            yield return i;
        }
        // uji zbrazet
        while (level > 0.05)
        {
            level = Math.Max(0, level - tick / 6);
            yield return 0;
        }
        since = 0;
        round++;
    }

    // ---- vera

    /// <summary>I mbledh xixellonjat ne nje kavanoz dhe pastaj i leshon te gjitha.</summary>
    IEnumerable<int> CatchLights()
    {
        double part;
        Enter(-60 * large, 4, Figure.Jar);
        pose.Near = 80;
        for (int i = 1; i <= 5; i++)
        {
            while (!Walk(width * (0.06 + 0.12 * i), 70))
            {
                yield return 0;
            }
            Sparkle(kidX + 40 * large, floor - 112 * large, 1, 0);
            while (!Passes(0.9, out part))
            {
                double up = Math.Sin(Math.PI * part);
                pose.Near = 80 + 80 * up;
                pose.Far = 40 * up;
                lift = 26 * Math.Max(0, Math.Sin(Math.PI * (part * 1.6 - 0.3)));
                if (part > 0.5)
                {
                    pose.Level = i * 0.2;
                }
                yield return 0;
            }
            lift = 0;
            pose.Near = 80;
        }
        while (!Passes(1.2, out part))
        {
            pose.Near = Blend(80, 160, part);
            yield return 0;
        }
        pose.Tilt = 8; // kapaku i hequr
        pose.Happy = true;
        while (!Passes(3, out part))
        {
            pose.Level = 1 - part;
            pose.Far = 120 + 25 * Math.Sin(part * 30);
            if (random.NextDouble() < 11 * tick)
            {
                PointF hand = Figure.Hand(pose);
                Sparkle(kidX + (hand.X + 6) * large, Footing(kidX) - (hand.Y + 14) * large, 1, 60);
            }
            yield return 0;
        }
        pose.Level = 0;
        pose.Near = 60;
        foreach (int i in Leave())
        {
            yield return i;
        }
        since = 0;
        round++;
    }

    /// <summary>Drita qe ngjiten ngadale; Rising = pa rende.</summary>
    void Sparkle(double x, double y, int many, double fast)
    {
        for (int i = 0; i < many; i++)
        {
            extra.Add(new Thing { X = (float)x, Y = (float)y, SpeedX = (float)(Between(-0.7, 0.7) * fast * unit), SpeedY = (float)(-fast * Between(0.6, 1.3) * unit), Size = Between(9, 14), Life = fast == 0 ? 0.6f : Between(3, 6), Rising = true, Color = 0xE1FF6E, Depth = 1, Phase = Between(0, 6.28) });
        }
    }

    // ---- vizatimi

    Sprite Piece(int key, Func<Sprite> draw)
    {
        Sprite picture;
        if (!pieces.TryGetValue(key, out picture))
        {
            if (pieces.Count > 160)
            {
                pieces.Clear();
            }
            pieces[key] = picture = draw();
        }
        return picture;
    }

    void PaintActs(float clear)
    {
        if (sun > 0)
        {
            double x = Snowman - 40 * large, y = floor - (120 + 190 * sun) * large;
            Shine(x, y, 105 * large, 0xFFD25A, (float)(0.5 * sun * clear));
            int turn = (int)(time * 8) % 16;
            Put(Piece(4000 + turn, () => Figure.Sun(turn * Math.PI / 48, large)), (int)(x - 60 * large), (int)(y - 60 * large), (float)(sun * clear));
        }
        if (pile > 0)
        {
            int part = (int)Math.Ceiling(pile * 12);
            Put(Piece(3000 + part, () => Figure.Pile(part / 12.0, LeafColors, large)), (int)(pileX - Figure.PileWide / 2 * large), floor - (int)((Figure.PileTall - 2) * large), clear);
        }
        if (kid)
        {
            Stance now = pose.Rounded();
            now.Happy |= laugh > 0; // e goditi nje top i perdoruesit
            double lying = Lying, high = lift * (1 - lying);
            if (tumble > 0)
            {
                now = new Stance { Dress = pose.Dress, Left = pose.Left, Bend = 20, Near = 120 * lying, Far = 60 * lying, Dizzy = true, Roll = Math.Round(lying * 8) / 8 * (pose.Left ? -tumbleWay : tumbleWay) };
            }
            Sprite child;
            if (!poses.TryGetValue(now, out child))
            {
                if (poses.Count > 120)
                {
                    poses.Clear();
                }
                poses[now] = child = Figure.Child(now, large);
            }
            double ground_ = Stand - high * large;
            Put(child, (int)(kidX - Figure.Middle * large), (int)(ground_ - Figure.Sole * large), clear);
            PaintStars(ground_, clear);
            if (tumble <= 0 && pose.Holds == Figure.Jar && pose.Level > 0)
            {
                PointF hand = Figure.Hand(now);
                Shine(kidX + (hand.X + 6) * large, ground_ - (hand.Y + 6) * large, (22 + 34 * pose.Level) * large, 0xE1FF6E, (float)(0.75 * clear * Math.Min(1, pose.Level * 2)));
            }
        }
        PaintShip(clear);
        if (ballSize > 1)
        {
            PaintBall(ballX, tumble > 0 ? Footing(ballX) - ballSize / 2 * large : ballY, ballSize, ballTurn, clear);
        }
        PaintBalls(clear);
        if (hat)
        {
            int turn = (int)Math.Floor((hatTurn % 360 + 360) % 360 / 15);
            Put(Piece(2000 + turn, () => Figure.FlyingHat(turn * 15, large)), (int)(hatX - 30 * large), (int)(hatY - 30 * large), clear);
        }
    }
}
