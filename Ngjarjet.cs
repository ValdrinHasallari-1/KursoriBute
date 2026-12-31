// Ngjarjet e skenave: çka mblidhet ne fund te desktopit dhe kush vjen ta largoje.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

/// <summary>Nje figure e gatshme, e vizatuar nje here dhe e vendosur sa here duhet.</summary>
sealed class Sprite
{
    public readonly int Width, Height;
    /// <summary>Pjesa e figures qe mbahet ne memorie; jashte saj eshte bosh.</summary>
    public readonly Rectangle Drawn;
    /// <summary>Pikat e Drawn, rresht pas rreshti.</summary>
    public readonly int[] Pixels;

    /// <summary>E zbrazet, per t'u mbushur pike per pike.</summary>
    public Sprite(int width, int height)
    {
        Width = width;
        Height = height;
        Drawn = new Rectangle(0, 0, width, height);
        Pixels = new int[width * height];
    }

    /// <summary>
    /// Permasat jane ne njesi te vizatimit; scale = pika per njesi. Hapesira bosh rreth figures s'ruhet: pozat e femijes jane me qindra
    /// dhe me shume se gjysma e secilës eshte bosh. whole = ruaje krejt, per ata qe i lexojne vete pikat.
    /// </summary>
    public Sprite(double width, double height, double scale, Action<Graphics> draw, bool whole = false)
    {
        Width = Math.Max(1, (int)Math.Ceiling(width * scale));
        Height = Math.Max(1, (int)Math.Ceiling(height * scale));
        using (var image = new Bitmap(Width, Height, PixelFormat.Format32bppPArgb))
        {
            using (var g = Graphics.FromImage(image))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.ScaleTransform((float)scale, (float)scale);
                draw(g);
            }
            BitmapData data = image.LockBits(new Rectangle(0, 0, Width, Height), ImageLockMode.ReadOnly, image.PixelFormat);
            Drawn = whole ? new Rectangle(0, 0, Width, Height) : Used(data);
            Pixels = new int[Drawn.Width * Drawn.Height];
            for (int y = 0; y < Drawn.Height; y++)
            {
                Marshal.Copy(IntPtr.Add(data.Scan0, (Drawn.Y + y) * data.Stride + Drawn.X * 4), Pixels, y * Drawn.Width, Drawn.Width);
            }
            image.UnlockBits(data);
        }
    }

    /// <summary>Drejtkendeshi me i vogel me gjithçka qe eshte vizatuar.</summary>
    static Rectangle Used(BitmapData data)
    {
        var row = new int[data.Width];
        int left = data.Width, right = 0, top = data.Height, bottom = 0;
        for (int y = 0; y < data.Height; y++)
        {
            Marshal.Copy(IntPtr.Add(data.Scan0, y * data.Stride), row, 0, row.Length);
            int first = 0, last = row.Length;
            while (first < last && row[first] == 0)
            {
                first++;
            }
            if (first == last)
            {
                continue;
            }
            while (row[last - 1] == 0)
            {
                last--;
            }
            left = Math.Min(left, first);
            right = Math.Max(right, last);
            top = Math.Min(top, y);
            bottom = y + 1;
        }
        return right == 0 ? Rectangle.Empty : Rectangle.FromLTRB(left, top, right, bottom);
    }

    /// <summary>Vendi i pjeses se vizatuar kur figura vendoset ne x, y.</summary>
    public Rectangle At(int x, int y) { return new Rectangle(x + Drawn.X, y + Drawn.Y, Drawn.Width, Drawn.Height); }

    // ---- figurat; te gjitha shikojne djathtas

    internal static void Oval(Graphics g, int color, double x, double y, double w, double h, int alpha = 255)
    {
        using (var brush = new SolidBrush(Color.FromArgb(alpha, Color.FromArgb(color))))
        {
            g.FillEllipse(brush, (float)(x - w / 2), (float)(y - h / 2), (float)w, (float)h);
        }
    }

    internal static void Shape(Graphics g, int color, params float[] at)
    {
        var points = new PointF[at.Length / 2];
        for (int i = 0; i < points.Length; i++)
        {
            points[i] = new PointF(at[2 * i], at[2 * i + 1]);
        }
        using (var brush = new SolidBrush(Color.FromArgb(255, Color.FromArgb(color))))
        {
            g.FillPolygon(brush, points);
        }
    }

    internal static void Line(Graphics g, int color, double wide, params float[] at)
    {
        using (var pen = new Pen(Color.FromArgb(255, Color.FromArgb(color)), (float)wide) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
        {
            for (int i = 0; i + 3 < at.Length; i += 2)
            {
                g.DrawLine(pen, at[i], at[i + 1], at[i + 2], at[i + 3]);
            }
        }
    }

    static double Part(double value, double from, double to) { return Math.Max(0, Math.Min(1, (value - from) / (to - from))); }

    internal static void Ball(Graphics g, double x, double bottom, double size)
    {
        if (size < 1)
        {
            return;
        }
        Oval(g, 0x9DB4D2, x, bottom - size / 2, size + 1.6, size + 1.6);
        Oval(g, 0xDCE8F6, x, bottom - size / 2, size, size);
        Oval(g, 0xFFFFFF, x - size * 0.07, bottom - size * 0.55, size * 0.82, size * 0.82);
    }

    public const int SnowmanWidth = 120, SnowmanHeight = 160;

    /// <summary>Dordoleci i bores: grown = sa eshte ndertuar, cover = sa bore i ka rene siper (0..1), dress = 1 krahet, 2 fytyra, 3 shalli, 4 kapela;
    /// hand = sa e ka ngritur doren (0..1), melt = sa ka shkrire (0..1).</summary>
    public static Sprite Snowman(double grown, double cover, int dress, double hand, double melt, double scale)
    {
        return new Sprite(SnowmanWidth, SnowmanHeight, scale, g =>
        {
            if (melt > 0)
            {
                g.TranslateTransform((float)(-60 * 0.35 * melt), (float)(158 * 0.93 * melt));
                g.ScaleTransform((float)(1 + 0.35 * melt), (float)(1 - 0.93 * melt));
            }
            double low = 68 * Part(grown, 0, 0.3), mid = 50 * Part(grown, 0.3, 0.6), top = 36 * Part(grown, 0.6, 0.85);
            float belly = (float)(158 - low * 0.86), neck = (float)(belly - mid * 0.86), crown = (float)(neck - top);
            bool dressed = dress >= 4;
            if (dress >= 1)
            {
                Line(g, 0x6B4A2E, 2.6, 40, belly - 26, 14, belly - 44, 6, belly - 42);
                Line(g, 0x6B4A2E, 2.2, 14, belly - 44, 12, belly - 53);
                float up = (float)(34 * hand), side = (float)(8 * hand);
                Line(g, 0x6B4A2E, 2.6, 80, belly - 26, 106 - side, belly - 40 - up, 114 - side, belly - 37 - 1.35f * up);
                Line(g, 0x6B4A2E, 2.2, 106 - side, belly - 40 - up, 109 - 2.2f * side, belly - 49 - 1.2f * up);
            }
            Ball(g, 60, 158, low);
            Ball(g, 60, belly, mid);
            Ball(g, 60, neck, top);
            if (dress >= 1)
            {
                for (int i = 0; i < 3; i++)
                {
                    Oval(g, 0x2B2F3A, 61, belly - 12 - i * 10, 4, 4);
                }
            }
            if (dress >= 3)
            {
                Line(g, 0xD03A3A, 6.5, 45, neck - 1, 60, neck + 2, 75, neck - 1);
                Line(g, 0xB02E2E, 6, 71, neck + 2, 75, neck + 19);
            }
            if (dress >= 2)
            {
                Oval(g, 0x23262F, 55, neck - 21, 3.8, 4.4);
                Oval(g, 0x23262F, 67, neck - 21, 3.8, 4.4);
                Shape(g, 0xF08A24, 60, neck - 18, 60, neck - 13, 79, neck - 13);
                Line(g, 0x23262F, 1.5, 53, neck - 10, 57, neck - 8, 62, neck - 7.5f, 67, neck - 9);
            }
            if (dressed)
            {
                Figure.TopHat(g, 60, crown + 6);
            }
            if (cover > 0.05)
            {
                double c = cover, hat = dressed ? crown - 18 : crown + 3;
                Oval(g, 0xFFFFFF, 60, hat - 2 * c, dressed ? 28 : 26 * top / 36, 15 * c);
                if (dressed)
                {
                    Oval(g, 0xFFFFFF, 43, crown + 3, 13, 8 * c);
                    Oval(g, 0xFFFFFF, 77, crown + 3, 13, 8 * c);
                    Oval(g, 0xFFFFFF, 22, belly - 42, 20, 7 * c);
                    Oval(g, 0xFFFFFF, 98, belly - 39, 20, 7 * c);
                }
            }
        });
    }

    public const int PlowWidth = 190, PlowHeight = 100;

    /// <summary>Makina qe largon boren; turn = rrotullimi i rrotave ne radiane.</summary>
    public static Sprite Plow(double turn, double scale)
    {
        return new Sprite(PlowWidth, PlowHeight, scale, g =>
        {
            Line(g, 0x4A4F5C, 6, 138, 78, 164, 78);
            Shape(g, 0xF08C1E, 8, 40, 92, 40, 92, 80, 8, 80); // karroceria me kripe
            Shape(g, 0xC96F10, 8, 66, 92, 66, 92, 80, 8, 80);
            Shape(g, 0xE9EDF3, 14, 40, 30, 30, 70, 30, 86, 40);
            Shape(g, 0xFFA62B, 96, 14, 128, 14, 142, 44, 146, 46, 146, 80, 96, 80); // kabina
            Shape(g, 0xBFE3FA, 102, 20, 125, 20, 136, 44, 102, 44);
            Shape(g, 0xE6F6FF, 108, 20, 115, 20, 108, 44, 102, 44);
            Line(g, 0x8C4B08, 1.6, 118, 48, 118, 76);
            Oval(g, 0xFFF3B0, 143, 58, 7, 9);
            Shape(g, 0x3A3F4A, 107, 8, 119, 8, 121, 14, 105, 14);
            Oval(g, 0xFFB020, 113, 7, 11, 9);
            foreach (int x in new[] { 28, 62, 122 })
            {
                Oval(g, 0x23262E, x, 82, 30, 30);
                Oval(g, 0xAEB5C2, x, 82, 15, 15);
                for (int i = 0; i < 3; i++)
                {
                    double a = turn + i * Math.PI / 3;
                    Line(g, 0x5A606E, 1.8, (float)(x - 6 * Math.Cos(a)), (float)(82 - 6 * Math.Sin(a)), (float)(x + 6 * Math.Cos(a)), (float)(82 + 6 * Math.Sin(a)));
                }
            }
            // lopata
            using (var path = new GraphicsPath())
            using (var brush = new LinearGradientBrush(new Rectangle(155, 46, 34, 54), Color.FromArgb(255, 214, 60), Color.FromArgb(214, 140, 10), 90f))
            {
                path.AddBezier(172, 48, 156, 62, 156, 84, 186, 97);
                path.AddLine(186, 97, 170, 97);
                path.AddBezier(170, 97, 148, 86, 150, 60, 166, 46);
                path.CloseFigure();
                g.FillPath(brush, path);
            }
        });
    }

    public const int HedgehogWidth = 92, HedgehogHeight = 56;

    public static Sprite Hedgehog(double step, bool lamp, double scale)
    {
        return new Sprite(HedgehogWidth, HedgehogHeight, scale, g =>
        {
            float swing = (float)(4 * Math.Sin(step));
            foreach (int x in new[] { 24, 36, 50, 62 })
            {
                float move = x == 24 || x == 50 ? swing : -swing;
                Line(g, 0x8A6A4C, 4.5, x, 45, x + move, 53);
            }
            // gjembat: dy rreshta trekendeshash rreth shpines
            foreach (int row in new[] { 0, 1 })
            {
                for (int i = 0; i <= 15; i++)
                {
                    double a = Math.PI * (1.04 - i * 0.066), inner = row == 0 ? 17 : 10, outer = row == 0 ? 27 : 20;
                    Func<double, double, float> px = (r, b) => (float)(38 + r * 1.28 * Math.Cos(b)), py = (r, b) => (float)(46 - r * 1.35 * Math.Sin(b));
                    Shape(g, row == 0 ? 0x5B4331 : 0x7A5B42, px(inner, a - 0.12), py(inner, a - 0.12), px(outer, a + 0.03), py(outer, a + 0.03), px(inner, a + 0.12), py(inner, a + 0.12));
                }
                using (var body = new SolidBrush(row == 0 ? Color.FromArgb(91, 67, 49) : Color.FromArgb(110, 82, 60)))
                {
                    float r = row == 0 ? 19 : 12;
                    g.FillPie(body, 38 - r * 1.28f, 46 - r * 1.35f, r * 2.56f, r * 2.7f, 180, 180);
                }
            }
            Shape(g, 0xE8C9A2, 58, 26, 66, 27, 86, 41, 82, 46, 54, 47);
            Oval(g, 0xE8C9A2, 62, 38, 18, 19);
            Oval(g, 0xC9A57C, 58, 29, 8, 8);
            Oval(g, 0x23201E, 68, 35, 4, 4.6);
            Oval(g, 0xFFFFFF, 69, 34, 1.4, 1.4);
            Oval(g, 0x23201E, 85.5, 41.5, 5.5, 5);
            if (lamp)
            {
                Line(g, 0x6B4A2E, 2, 70, 46, 82, 20);
                Line(g, 0x3A3F4A, 1.4, 82, 20, 84, 24);
                Shape(g, 0xFFE27A, 80, 25, 88, 25, 89, 36, 79, 36);
                Line(g, 0x3A3F4A, 1.4, 80, 25, 88, 25, 89, 36, 79, 36, 80, 25);
            }
        });
    }

    public const int BoatWidth = 78, BoatHeight = 52;

    public static Sprite Boat(double scale)
    {
        return new Sprite(BoatWidth, BoatHeight, scale, g =>
        {
            Shape(g, 0xFDFDFD, 39, 3, 58, 32, 20, 32);
            Shape(g, 0xD5DEEA, 39, 3, 58, 32, 39, 32);
            Shape(g, 0xF4F7FB, 3, 25, 75, 25, 60, 49, 18, 49);
            Shape(g, 0xC6D2E2, 39, 35, 75, 25, 60, 49, 18, 49);
            Line(g, 0x9FB0C6, 1, 39, 3, 58, 28);
            Line(g, 0x9FB0C6, 1, 39, 3, 20, 28);
            Line(g, 0x9FB0C6, 1, 3, 25, 18, 49, 60, 49, 75, 25, 39, 35, 3, 25);
        });
    }

    public const int ButterflyWidth = 40, ButterflyHeight = 34;

    /// <summary>open = sa te hapur jane krahet (0..1).</summary>
    public static Sprite Butterfly(double open, double scale)
    {
        return new Sprite(ButterflyWidth, ButterflyHeight, scale, g =>
        {
            foreach (int side in new[] { -1, 1 })
            {
                Oval(g, 0x3B2A6B, 20 + side * 9 * open, 11, 17 * open + 1, 18);
                Oval(g, 0x8C6CF0, 20 + side * 9 * open, 11, 13 * open, 14);
                Oval(g, 0x3B2A6B, 20 + side * 7 * open, 24, 12 * open + 1, 13);
                Oval(g, 0xF39AD0, 20 + side * 7 * open, 24, 9 * open, 9.5);
                Line(g, 0x2A2340, 1, 20, 7, 20 + side * 5, 1);
            }
            Oval(g, 0x2A2340, 20, 16, 3.6, 21);
        });
    }

    public const int FlowerWidth = 50, FlowerHeight = 110;

    /// <summary>Lule: grown = gjatesia e kercellit, open = sa jane hapur petalet (0..1); toka eshte ne fund te figures.</summary>
    public static Sprite Flower(double tall, double grown, double open, int color, double scale)
    {
        return new Sprite(FlowerWidth, FlowerHeight, scale, g =>
        {
            float top = (float)(FlowerHeight - tall * grown), lean = (float)(3 * Math.Sin(tall));
            Line(g, 0x3F9142, 2.4, 25, FlowerHeight, 25 + lean * 0.6f, (FlowerHeight + top) / 2, 25 + lean, top);
            if (grown > 0.4)
            {
                float leaf = (float)(FlowerHeight - tall * grown * 0.35), wide = (float)(13 * Part(grown, 0.4, 1));
                Shape(g, 0x55A84F, 25, leaf, 25 + wide * 0.6f, leaf - 8, 25 + wide, leaf - 7, 25 + wide * 0.7f, leaf - 1);
                Shape(g, 0x4A9A47, 25, leaf - 7, 25 - wide * 0.6f, leaf - 15, 25 - wide, leaf - 14, 25 - wide * 0.7f, leaf - 8);
            }
            double x = 25 + lean, bud = 9 * Part(grown, 0.5, 1);
            if (open <= 0.02)
            {
                Oval(g, 0x3F9142, x, top + 1, bud * 0.8, bud);
                Oval(g, color, x, top - bud * 0.3, bud * 0.7, bud);
                return;
            }
            for (int i = 0; i < 8; i++)
            {
                double a = i * Math.PI / 4, far = 9 * open;
                Oval(g, i % 2 == 0 ? color : Mix(color, 0xFFFFFF, 0.25), x + far * Math.Cos(a), top + far * Math.Sin(a), 6 + 5.5 * open, 6 + 5.5 * open);
            }
            Oval(g, 0xF2A81E, x, top, 11, 11);
            Oval(g, 0xFFD257, x - 1, top - 1, 7, 7);
        });
    }

    internal static int Mix(int a, int b, double part)
    {
        int sum = 0;
        for (int shift = 0; shift < 24; shift += 8)
        {
            sum |= (int)((a >> shift & 255) * (1 - part) + (b >> shift & 255) * part) << shift;
        }
        return sum;
    }

    /// <summary>Rresht bari per gjithe gjeresine e ekranit.</summary>
    public static Sprite Grass(double width, double height, double scale, Random random)
    {
        return new Sprite(width, height, scale, g =>
        {
            int[] greens = { 0x1F4D2B, 0x2A6638, 0x357A44 };
            for (double x = 0; x < width; x += 2.6)
            {
                float at = (float)x, tall = (float)(height * (0.35 + 0.6 * random.NextDouble() * (0.75 + 0.25 * Math.Sin(x * 0.02)))), lean = (float)(random.NextDouble() * 12 - 6), low = (float)height;
                Shape(g, greens[random.Next(3)], at - 1.7f, low, at + lean, low - tall, at + 1.7f, low);
            }
        });
    }
}

public sealed partial class Scenery
{
    /// <summary>Lartesia e shiritit ne fund qe mban çka eshte mbledhur, ne njesi.</summary>
    const int Strip = 190;
    const double SnowDeep = 44, LeavesDeep = 30, WaterDeep = 30;

    sealed class Flower
    {
        public double X, Tall, Grown, Open;
        public int Color, Drawn = -1;
        public bool Visited, Wet, Picked;
        public Sprite Picture;
    }

    int floor, stripTop; // toka: mbi shiritin e detyrave
    int[] ground;        // çka rri vetem: bora e mbledhur, dordoleci, gjethet, lulet, bari
    float[] heap, shape; // lartesia e mbledhur per çdo kolone
    readonly List<Rectangle> stale = new List<Rectangle>();
    readonly List<Thing> landed = new List<Thing>(), extra = new List<Thing>();
    readonly List<Flower> flowers = new List<Flower>();
    readonly Sprite[] walker = new Sprite[8];
    Sprite snowman, grass;
    long snowmanDrawn = -1;
    double large, since, fresh, grown, cover, traveller, walked, level;
    bool story, travels, wiped;
    float seenThrough = -1;
    // flutura
    double wingX, wingY, wait, flap;
    Flower goal;

    /// <summary>Gjendja fillestare e ngjarjes se skenes; thirret kur ndryshon skena, madhesia ose zgjedhja.</summary>
    void Begin(double size)
    {
        large = size;
        stripTop = Math.Max(0, floor - (int)(Strip * large));
        ground = new int[width * (floor - stripTop)];
        heap = new float[width];
        shape = new float[width];
        double seed = random.NextDouble() * 9;
        for (int x = 0; x < width; x++)
        {
            double u = x / unit, near = (x - Snowman) / (62 * large);
            shape[x] = (float)(0.72 + 0.13 * Math.Sin(u * 0.011 + seed) + 0.09 * Math.Sin(u * 0.029 + 2 * seed) + 0.04 * Math.Sin(u * 0.083) + 0.45 * Math.Exp(-near * near));
        }
        Array.Clear(walker, 0, walker.Length);
        landed.Clear();
        extra.Clear();
        flowers.Clear();
        goal = null;
        snowman = grass = null;
        snowmanDrawn = -1;
        since = fresh = grown = cover = level = walked = 0;
        travels = false;
        BeginActs();
        ForgetMouse();
        wiped = true;
        stale.Clear();
        stale.Add(new Rectangle(0, stripTop, width, floor - stripTop));
    }

    double Snowman { get { return Home.Left + Home.Width * 0.84; } }

    /// <summary>Ku ndalet ajo qe bie ne kete kolone.</summary>
    double Bottom(double x)
    {
        return story ? floor - heap[Math.Max(0, Math.Min(width - 1, (int)x))] : height + 40 * large;
    }

    void Tell(double dt, Settings s)
    {
        double period = 150 * 50.0 / Math.Max(5, s.Often);
        since += dt / period;
        kids = s.Has(7) && !fighting;
        if (!kids && act != null)
        {
            Begin(large);
        }
        switch (fighting ? Scene.Season : scene)
        {
            case Scene.Season: Battle(dt); break;
            case Scene.Snow: Snowfall(dt, period, s.Plow); break;
            case Scene.Leaves: LeafPile(dt); break;
            case Scene.Rain: Flood(dt, period); break;
            case Scene.Petals: Garden(dt, period); break;
            case Scene.Fireflies: Night(dt); break;
        }
        Play(dt);
        for (int i = extra.Count - 1; i >= 0; i--)
        {
            Thing it = extra[i];
            it.Age += (float)dt;
            if (it.Rising)
            {
                it.X += (float)(Math.Sin(it.Age * 3 + it.Phase) * 16 * unit * dt);
            }
            else
            {
                it.SpeedY += (float)(520 * unit * dt);
            }
            it.X += (float)(it.SpeedX * dt);
            it.Y += (float)(it.SpeedY * dt);
            it.Spin += it.Turn * (float)dt;
            if (it.Written && it.SpeedY > 0 && it.Y >= Bottom(it.X))
            {
                Land(it); // gjethe qe e shtyu miu
                extra.RemoveAt(i);
            }
            else if (it.Age > it.Life || it.Y > floor + 4 * unit)
            {
                extra.RemoveAt(i);
            }
            else
            {
                extra[i] = it;
            }
        }
    }

    void Throw(double x, double y, double speedX, double speedY, double size, int color, double life = 1.4)
    {
        if (extra.Count < 260)
        {
            extra.Add(new Thing
            {
                X = (float)x, Y = (float)y, SpeedX = (float)(speedX * unit), SpeedY = (float)(speedY * unit), Size = (float)size, Color = color, Life = (float)life,
                Depth = 1, Spin = Between(0, 6.28), Turn = Between(-7, 7), Phase = Between(0, 6.28)
            });
        }
    }

    /// <summary>Rri ne lejim deri sa te dale nga ana tjeter; kthen true ne kuadrin kur mbaron.</summary>
    bool Travel(double dt, double speed, double long_)
    {
        if (!travels)
        {
            travels = true;
            traveller = -long_ * large;
        }
        if (stun > 0)
        {
            return false; // e goditi dicka: ndalet nje çast
        }
        speed *= Haste(traveller + 90 * large);
        traveller += speed * unit * dt;
        walked += speed * unit * dt / large;
        if (traveller > width + 20 * large)
        {
            travels = false;
            since = 0;
            return true;
        }
        return false;
    }

    void Snowfall(double dt, double period, bool plow)
    {
        double full = SnowDeep * large, rise = full / period * dt;
        for (int x = 0; x < width; x++)
        {
            // pirgu qe ka bere miu ulet ngadale, bora tjeter rritet
            double most = full * shape[x];
            heap[x] = (float)(heap[x] > most ? Math.Max(most, heap[x] - 1.5 * large * dt) : Math.Min(most, heap[x] + rise * shape[x]));
        }
        fresh += rise;
        if (!kids)
        {
            grown = Math.Min(1, grown + dt / (period * 0.55));
            dress = grown >= 0.99 ? 4 : 0;
        }
        else if (act == null && !travels && !played && since > 0.1)
        {
            played = true;
            Start(grown < 1 ? Build() : round % 2 == 1 ? Snowballs() : Thaw(), grown >= 1 && round % 2 == 1);
        }
        if (dress >= 4 && act == null)
        {
            cover = Math.Min(1, cover + dt / (period * 0.6));
        }
        // pershendet kur dikush eshte afer, dhe hera-heres vete
        if (dress >= 1 && act == null && (travels && Math.Abs(traveller - Snowman) < 330 * large || random.NextDouble() < dt / 14))
        {
            wave = Math.Max(wave, 2);
        }
        wave = Math.Max(0, wave - dt);
        if (kids && !plow && since > 1.5 && act == null)
        {
            since = 0;
            played = false;
            round++;
        }
        if (fresh > 0.5 && since < 1.2)
        {
            fresh = 0;
            stale.Add(new Rectangle(0, stripTop, width, floor - stripTop));
        }
        if (!plow || act != null || since < 1 && !travels)
        {
            return;
        }
        double before = traveller + 178 * large;
        bool first = !travels;
        if (Travel(dt, 130, Sprite.PlowWidth))
        {
            played = false;
            round++;
        }
        int from = first ? 0 : Math.Max(0, (int)before), to = Math.Min(width, (int)(traveller + 178 * large));
        for (int x = from; x < to; x++)
        {
            if (heap[x] > 3 * unit && random.NextDouble() < 0.4 / unit)
            {
                Throw(x + Between(0, 10) * large, floor - heap[x] * Between(0.3, 1.2), Between(60, 230), -Between(60, 250), Between(1.6, 4.4), 0xFFFFFF);
            }
            heap[x] = Math.Min(heap[x], (float)(2 * unit));
        }
        if (to > from)
        {
            stale.Add(new Rectangle(from, stripTop, to - from, floor - stripTop));
        }
        if (cover > 0.2 && traveller + 90 * large > Snowman)
        {
            ShakeOff(1);
        }
    }

    void LeafPile(double dt)
    {
        if (act != null || since < 1 && !travels)
        {
            return;
        }
        if (kids && !travels && round % 2 == 0)
        {
            Start(RakeLeaves());
            return;
        }
        double before = traveller + 80 * large;
        bool first = !travels;
        if (Travel(dt, 62, Sprite.HedgehogWidth))
        {
            round++;
        }
        int from = first ? 0 : Math.Max(0, (int)before), to = Math.Min(width, (int)(traveller + 80 * large));
        if (to <= from)
        {
            return;
        }
        for (int x = from; x < to; x++)
        {
            if (random.NextDouble() < heap[x] / (90 * large))
            {
                Throw(x, floor - heap[x], Between(-90, 190), -Between(120, 330), Between(9, 16), LeafColors[random.Next(LeafColors.Length)], 1.8);
            }
            heap[x] = 0;
        }
        for (int y = stripTop; y < floor; y++)
        {
            Array.Clear(ground, (y - stripTop) * width + from, to - from);
        }
        stale.Add(new Rectangle(from, stripTop, to - from, floor - stripTop));
    }

    /// <summary>Gjethja mbetet aty ku ra, mbi te tjerat.</summary>
    void Land(Thing it)
    {
        int x = (int)it.X, half = (int)(it.Size * large * 0.7);
        if (scene != Scene.Leaves || x < 0 || x >= width || heap[x] > LeavesDeep * large)
        {
            return;
        }
        it.Y = (float)Bottom(x) - 2 * (float)large;
        it.Depth = Math.Max(0.6f, it.Depth);
        landed.Add(it);
        for (int i = Math.Max(0, x - half); i < Math.Min(width, x + half); i++)
        {
            heap[i] += (float)(1.7 * large * (1 - Math.Abs(i - x) / (double)Math.Max(1, half)));
        }
    }

    void Flood(double dt, double period)
    {
        bool leaving = travels && traveller > width * 0.92;
        level = act != null ? level : leaving ? Math.Max(0, level - dt / 6) : travels ? level : Math.Min(1, level + dt / (period * 0.8));
        Sea(dt);
        if (act != null)
        {
            return;
        }
        if (kids && since >= 0.5 && !travels && round % 3 < 2)
        {
            Start(round % 3 == 0 ? Fishing() : Puddles());
        }
        else if (since >= 1 || travels)
        {
            if (Travel(dt, 70, Sprite.BoatWidth))
            {
                level = Math.Max(0, level - 0.2);
                round++;
            }
        }
    }

    /// <summary>Uji ne lartesine e tanishme, me vale dhe peshq.</summary>
    void Sea(double dt)
    {
        for (int x = 0; x < width; x++)
        {
            heap[x] = (float)(level * WaterDeep * large + Math.Min(1, level * 4) * 2 * large * (Math.Sin(x / (34 * large) + time * 1.7) + 0.6 * Math.Sin(x / (15 * large) - time * 2.3)));
        }
        Waves(dt);
        SwimFish(dt);
    }

    void Garden(double dt, double period)
    {
        if (flowers.Count == 0)
        {
            int many = Math.Max(3, (int)(width / (130 * large)));
            for (int i = 0; i < many; i++)
            {
                flowers.Add(new Flower { X = (i + Between(0.2, 0.8)) * width / many, Tall = Between(38, 92), Color = new[] { 0xF2668B, 0xE85DB8, 0xFFFFFF, 0xF7D046, 0x9A7BF0, 0xFF8552 }[random.Next(6)] });
            }
            wingX = -40 * large;
            wingY = floor - 150 * large;
        }
        if (kids && act == null && !played && since > 0.02)
        {
            played = true;
            Start(WaterFlowers());
        }
        else if (kids && act == null && since > 2.2)
        {
            Start(PickFlowers());
        }
        bool wither = !kids && since > 2.2;
        foreach (Flower f in flowers)
        {
            f.Grown = f.Picked ? 0 : Math.Max(0, Math.Min(1, f.Grown + dt * (wither ? -0.25 : kids ? (f.Wet ? 0.4 : f.Grown < 0.18 ? 0.1 : 0) : 1 / (period * 0.12) * (0.6 + f.Tall / 150))));
            f.Open = Math.Max(0, Math.Min(f.Grown, f.Open + (f.Visited && !wither ? dt * 1.1 : wither ? -dt * 0.6 : 0)));
            int now = (int)(f.Grown * 40) * 100 + (int)(f.Open * 24);
            if (now != f.Drawn)
            {
                f.Drawn = now;
                f.Picture = Sprite.Flower(f.Tall, f.Grown, f.Open, f.Color, large);
                stale.Add(new Rectangle((int)(f.X - 25 * large), stripTop, (int)(52 * large), floor - stripTop));
            }
        }
        if (wither && flowers.TrueForAll(f => f.Grown <= 0))
        {
            flowers.Clear();
            goal = null;
            since = 0;
            played = false;
            return;
        }

        // flutura shkon te lulja me e afert ende e mbyllur; ku ndalet, lulja hapet
        flap += dt * (wait > 0 ? 5 : 16);
        if (goal == null || wait > 0 && (wait -= dt) <= 0)
        {
            goal = null;
            double best = 1e9;
            foreach (Flower f in flowers)
            {
                double far = Math.Abs(f.X - wingX) + (f.Visited ? 5000 + 900 * random.NextDouble() : 0);
                if (f.Grown > 0.95 && far < best && Math.Abs(f.X - wingX) > 4)
                {
                    best = far;
                    goal = f;
                }
            }
            wait = 0;
        }
        if (goal != null && wait <= 0)
        {
            double toX = goal.X - wingX, toY = floor - (goal.Tall + 12) * large - wingY, far = Math.Sqrt(toX * toX + toY * toY), step = Math.Min(far, 95 * unit * dt);
            if (far < 3 * unit)
            {
                goal.Visited = true;
                wait = 1.6;
            }
            else
            {
                wingX += toX / far * step;
                wingY += toY / far * step + Math.Sin(time * 5) * 34 * unit * dt * Math.Min(1, far / (60 * unit));
            }
        }
    }

    void Night(double dt)
    {
        if (grass == null)
        {
            grass = Sprite.Grass(width / large, 34, large, random);
            stale.Add(new Rectangle(0, stripTop, width, floor - stripTop));
        }
        if (act != null)
        {
            return;
        }
        if (kids && !travels && since > 0.15 && round % 2 == 0)
        {
            Start(CatchLights());
        }
        else if ((since > 0.35 || travels) && Travel(dt, 40, Sprite.HedgehogWidth))
        {
            round++;
        }
    }

    // ---- vizatimi

    /// <summary>Fshin nje vend deri te toka e mbledhur.</summary>
    void Restore(Rectangle part)
    {
        for (int y = part.Top; y < part.Bottom; y++)
        {
            if (story && y >= stripTop && y < floor)
            {
                if (view == 0)
                {
                    Array.Copy(ground, (y - stripTop) * width + part.X, target, y * width + part.X, part.Width);
                    continue;
                }
                for (int x = part.Left, from = (y - stripTop) * width; x < part.Right; x++)
                {
                    target[y * width + x] = ground[from + columns[x]];
                }
            }
            else
            {
                Array.Clear(target, y * width + part.X, part.Width);
            }
        }
    }

    bool slid; // kamera leviz: toka e ekranit te lojes vendoset e tera

    /// <summary>Rifreskon token ku ka ndryshuar dhe vizaton ata qe kalojne.</summary>
    void PaintStory(float clear)
    {
        if (seenThrough != clear)
        {
            seenThrough = clear;
            stale.Add(new Rectangle(0, stripTop, width, floor - stripTop));
        }
        if (scene == Scene.Snow)
        {
            double hand = wave > 0 ? Math.Min(1, 2 * wave) * (0.72 + 0.28 * Math.Sin(time * 11)) : 0;
            int up = (int)Math.Round(hand * 8), gone = (int)(melt * 60);
            long now = (((long)(grown * 60) * 20 + (long)(cover * 14)) * 10 + up) * 70 * 5 + gone * 5 + (int)dress;
            if (now != snowmanDrawn)
            {
                snowmanDrawn = now;
                snowman = Sprite.Snowman(grown, cover, (int)dress, up / 8.0, gone / 60.0, large);
                stale.Add(new Rectangle((int)(Snowman - 60 * large), stripTop, (int)(122 * large), floor - stripTop));
            }
        }
        slid |= view != 0 && stale.Count + landed.Count > 0;
        foreach (Rectangle wide in stale)
        {
            for (int i = 0; i < places.Length; i++)
            {
                Rectangle part = Rectangle.Intersect(wide, new Rectangle(places[i].X, stripTop, places[i].Width, floor - stripTop));
                if (!seen[i] || part.Width <= 0 || part.Height <= 0)
                {
                    continue;
                }
                if (scene != Scene.Leaves)
                {
                    Compose(part, clear);
                }
                Restore(part);
                marks.Add(part);
            }
        }
        stale.Clear();

        // gjethet qe sapo rane behen pjese e tokes
        if (landed.Count > 0)
        {
            int[] screen = target;
            var parts = new List<Rectangle>();
            target = ground;
            topRow = stripTop;
            foreach (Thing leaf in landed)
            {
                Thing it = leaf;
                float size = it.Size * (float)large;
                int half = (int)Math.Ceiling(size * 1.25f) + 1;
                Rectangle one = Rectangle.Intersect(new Rectangle(0, stripTop, width, floor - stripTop), new Rectangle((int)it.X - half, (int)it.Y - half, 2 * half + 1, 2 * half + 1));
                if (one.Width > 0 && one.Height > 0)
                {
                    Paint(ref it, one, size, (float)large, clear);
                    parts.Add(one);
                }
            }
            target = screen;
            topRow = 0;
            landed.Clear();
            foreach (Rectangle part in parts)
            {
                Restore(part);
                marks.Add(part);
            }
        }

        if (slid)
        {
            slid = false;
            var strip = new Rectangle(Home.Left, stripTop, Home.Width, floor - stripTop);
            Restore(strip);
            marks.Add(strip);
        }
        lens = view;
        foreach (Fish f in fish)
        {
            PaintFish(f.X, FishY(f), f.Color, f.Phase, f.Way < 0, 1, (float)(clear * Math.Min(1, f.Age)));
        }
        if (fighting)
        {
            PaintFighters(clear);
        }
        else if (scene != Scene.Petals)
        {
            PaintActs(clear);
        }
        if (scene == Scene.Rain && level > 0)
        {
            Water(clear);
        }
        if (scene == Scene.Petals && flowers.Count > 0)
        {
            double open = 0.25 + 0.75 * Math.Abs(Math.Sin(flap));
            int frame = (int)(open * 7.99);
            Sprite wings = walker[frame] ?? (walker[frame] = Sprite.Butterfly((frame + 0.5) / 8, large));
            Put(wings, (int)(wingX - 20 * large), (int)(wingY - 17 * large), clear);
        }
        if (scene == Scene.Petals)
        {
            PaintActs(clear);
        }
        if (travels)
        {
            PaintTraveller(clear);
        }
        foreach (Thing thing in extra)
        {
            Thing it = thing;
            float size = it.Size * (float)large, fade = Math.Min(1, 3 * (1 - it.Age / it.Life)) * clear;
            int half = (int)Math.Ceiling(size * 1.25f) + 1;
            Rectangle one = Rectangle.Intersect(Frame, new Rectangle((int)it.X - lens - half, (int)it.Y - half, 2 * half + 1, 2 * half + 1));
            if (one.Width <= 0 || one.Height <= 0 || !Shows(one))
            {
                continue;
            }
            if (it.Rising)
            {
                Shine(it.X, it.Y, size, it.Color, fade * (float)(0.7 + 0.3 * Math.Sin(it.Age * 6 + it.Phase)));
                continue;
            }
            it.X -= lens;
            marks.Add(one);
            if (scene == Scene.Leaves)
            {
                Paint(ref it, one, size, (float)large, fade);
                continue;
            }
            for (int y = one.Top; y < one.Bottom; y++)
            {
                for (int x = one.Left; x < one.Right; x++)
                {
                    float dx = x + 0.5f - it.X, dy = y + 0.5f - it.Y;
                    Over(y * width + x, it.Color >> 16 & 255, it.Color >> 8 & 255, it.Color & 255, fade * Cover((float)Math.Sqrt(dx * dx + dy * dy) - size));
                }
            }
        }
        PaintWords(clear);
        if (fighting)
        {
            PaintBattle(clear);
        }
        lens = 0;
    }

    void PaintTraveller(float clear)
    {
        int left = (int)traveller, frame;
        if (stun > 0 && scene != Scene.Snow)
        {
            // hidhet perpjete dhe bie permbys
            double t = StunTime - stun, hop = t < 0.45 ? Math.Sin(Math.PI * t / 0.45) : stun < 0.4 ? Math.Sin(Math.PI * stun / 0.4) : 0;
            bool over = t > 0.2 && stun > 0.2;
            Sprite one = scene == Scene.Rain ? Piece(7000 + (over ? 1 : 0), () => Turned(Sprite.Boat(large), over)) : Piece(7002 + (over ? 1 : 0), () => Turned(Sprite.Hedgehog(0, scene == Scene.Fireflies, large), over));
            double under = scene == Scene.Rain ? Math.Max(0, heap[Math.Max(0, Math.Min(width - 1, left + one.Width / 2))]) - (over ? 16 : 12) * large : over ? -3 * large : -2 * large;
            Put(one, left, (int)(floor - under - one.Height - 34 * large * hop), clear);
            return;
        }
        if (stun > 0)
        {
            left += (int)(2.5 * large * Math.Sin(stun * 40) * stun / StunTime);
        }
        switch (scene)
        {
            case Scene.Snow:
                frame = (int)(walked / 15 / (Math.PI / 3) * 8) & 7;
                Put(walker[frame] ?? (walker[frame] = Sprite.Plow(frame * Math.PI / 24, large)), left, floor - (int)(97 * large), clear);
                if (time * 2.2 % 1 < 0.5)
                {
                    Shine(traveller + 113 * large, floor - 90 * large, 30 * large, 0xFFB020, 0.8f * clear);
                }
                break;
            case Scene.Rain:
                Sprite boat = walker[0] ?? (walker[0] = Sprite.Boat(large));
                Put(boat, left, (int)(floor - Math.Max(0, heap[Math.Max(0, Math.Min(width - 1, left + boat.Width / 2))]) - 40 * large), clear);
                break;
            default:
                frame = (int)(walked / 34 * 8) & 7;
                Put(walker[frame] ?? (walker[frame] = Sprite.Hedgehog(frame * Math.PI / 4, scene == Scene.Fireflies, large)), left, floor - (int)(54 * large), clear);
                if (scene == Scene.Fireflies)
                {
                    Shine(traveller + 84 * large, floor - 24 * large, 58 * large, 0xFFD25A, 0.5f * clear);
                }
                break;
        }
    }

    static Sprite Turned(Sprite from, bool over)
    {
        if (!over)
        {
            return from;
        }
        var to = new Sprite(from.Width, from.Height);
        Rectangle drawn = from.Drawn;
        int first = drawn.Y + Math.Max(0, Array.FindIndex(from.Pixels, p => (uint)p >> 24 > 60)) / drawn.Width; // pa hapesiren bosh siper
        for (int y = first; y < drawn.Bottom; y++)
        {
            Array.Copy(from.Pixels, (y - drawn.Y) * drawn.Width, to.Pixels, (from.Height - 1 - y + first) * from.Width + drawn.X, drawn.Width);
        }
        return to;
    }

    /// <summary>Kur kamera leviz, figurat e lojes s'dalin te ekrani ngjitur.</summary>
    Rectangle Frame { get { return lens != 0 ? Home : box; } }

    void Shine(double x, double y, double size, int color, float strong)
    {
        x -= lens;
        int half = (int)size + 1;
        Rectangle one = Rectangle.Intersect(Frame, new Rectangle((int)x - half, (int)y - half, 2 * half, 2 * half));
        if (one.Width <= 0 || one.Height <= 0 || !Shows(one))
        {
            return;
        }
        marks.Add(one);
        for (int py = one.Top; py < one.Bottom; py++)
        {
            for (int px = one.Left; px < one.Right; px++)
            {
                Glow(py * width + px, (float)(px - x), (float)(py - y), (float)size, strong, color >> 16 & 255, color >> 8 & 255, color & 255);
            }
        }
    }

    void Water(float clear)
    {
        int top = Math.Max(0, (int)(floor - (WaterDeep + (ripples.Count > 0 ? 24 : 6)) * large));
        for (int i = 0; i < places.Length; i++)
        {
            if (seen[i])
            {
                Water(clear, top, places[i].Left, places[i].Right);
            }
        }
    }

    uint[] tint;
    float tintClear;

    void Water(float clear, int top, int from, int to)
    {
        // ngjyra varet vetem nga thellesia, prandaj llogaritet nje here, me hap 1/16 pike
        int steps = (int)(3 * WaterDeep * large) * 16;
        if (tint == null || tint.Length != steps || tintClear != clear)
        {
            tint = new uint[steps];
            tintClear = clear;
            for (int i = 0; i < steps; i++)
            {
                float below = i / 16f - 1, line = Math.Max(0, 1 - Math.Abs(below - 1) / (1.6f * (float)large));
                float strong = Math.Min(1, clear * Math.Min(1, below + 1) * (0.42f + 0.25f * below / (float)(WaterDeep * large) + 0.3f * line));
                tint[i] = (uint)(strong * 255 + 0.5f) << 24 | (uint)((70 + 120 * line) * strong) << 16 | (uint)((140 + 90 * line) * strong) << 8 | (uint)((215 + 35 * line) * strong);
            }
        }
        // rresht pas rreshti: keshtu memoria lexohet me radhe
        for (int y = top; y < floor; y++)
        {
            for (int x = from, at = y * width + from; x < to; x++, at++)
            {
                int below = (int)((y - floor + 1 + Math.Max(0, heap[view == 0 ? x : columns[x]])) * 16);
                if (below <= 0)
                {
                    continue;
                }
                uint over = tint[Math.Min(below, steps - 1)], under = (uint)target[at];
                if (under != 0)
                {
                    uint keep = 255 - (over >> 24);
                    over += ((under & 0xFF00FF) * keep >> 8 & 0xFF00FF) + ((under >> 8 & 0xFF00FF) * keep & 0xFF00FF00);
                }
                target[at] = (int)over;
            }
        }
        marks.Add(new Rectangle(from, top, to - from, floor - top));
    }

    /// <summary>Rivizaton nje pjese te tokes nga gjendja e tanishme.</summary>
    void Compose(Rectangle part, float clear)
    {
        for (int y = part.Top; y < part.Bottom; y++)
        {
            Array.Clear(ground, (y - stripTop) * width + part.X, part.Width);
        }
        int[] screen = target;
        target = ground;
        topRow = stripTop;
        if (scene == Scene.Snow && snowman != null)
        {
            Blit(snowman, (int)(Snowman - 60 * large), floor - snowman.Height - (int)(3 * large), clear, part);
        }
        if (grass != null)
        {
            Blit(grass, 0, floor - grass.Height, clear, part);
        }
        foreach (Flower f in flowers)
        {
            if (f.Picture != null)
            {
                Blit(f.Picture, (int)(f.X - 25 * large), floor - f.Picture.Height, clear, part);
            }
        }
        if (scene == Scene.Snow)
        {
            for (int x = part.Left; x < part.Right; x++)
            {
                float surface = floor - heap[x];
                for (int y = Math.Max(part.Top, (int)surface - 1); y < part.Bottom; y++)
                {
                    float d = y + 0.5f - surface, low = Math.Max(0, Math.Min(1, d / (float)(SnowDeep * large))), at = Math.Max(0, Math.Min(1, d + 0.5f));
                    // buza paksa e kalter e ndan nga nje sfond i bardhe
                    float edge = Math.Max(0, 1 - Math.Abs(d) / 1.5f) * 0.55f;
                    Over((y - stripTop) * width + x, 255 - 34 * low - 70 * edge, 255 - 20 * low - 42 * edge, 255 - 6 * low - 14 * edge, clear * at);
                }
            }
        }
        target = screen;
        topRow = 0;
    }

    /// <summary>Vendos nje figure te levizshme ne ekran.</summary>
    void Put(Sprite picture, int x, int y, float clear)
    {
        x -= lens;
        Rectangle one = Rectangle.Intersect(Frame, picture.At(x, y));
        if (one.Width > 0 && one.Height > 0 && Shows(one))
        {
            Blit(picture, x, y, clear, one);
            marks.Add(one);
        }
    }

    void Blit(Sprite picture, int x, int y, float clear, Rectangle part)
    {
        Rectangle all = picture.At(x, y), one = Rectangle.Intersect(part, all);
        uint strong = (uint)Math.Max(0, Math.Min(256, (int)(clear * 256)));
        int[] from_ = picture.Pixels;
        for (int py = one.Top; py < one.Bottom; py++)
        {
            int from = (py - all.Y) * all.Width + one.X - all.X, at = (py - topRow) * width + one.X;
            for (int px = one.Left; px < one.Right; px++, from++, at++)
            {
                uint over = (uint)from_[from];
                if (over == 0)
                {
                    continue;
                }
                // dy kanale me nje shumezim; keep eshte rrumbullakosur poshte, ndaj shuma s'del kurre mbi 255
                uint rb = (over & 0xFF00FF) * strong >> 8 & 0xFF00FF, ag = (over >> 8 & 0xFF00FF) * strong >> 8 & 0xFF00FF, under = (uint)target[at];
                if (under != 0)
                {
                    uint keep = 255 - (ag >> 16);
                    rb += (under & 0xFF00FF) * keep >> 8 & 0xFF00FF;
                    ag += (under >> 8 & 0xFF00FF) * keep >> 8 & 0xFF00FF;
                }
                target[at] = (int)(ag << 8 | rb);
            }
        }
    }

    // ---- urimi me shkendija

    static string Greeting(DateTime day)
    {
        return day.Month == 12 ? "Gëzuar " + (day.Year + 1) + "!" : day.Month == 1 ? "Gëzuar " + day.Year + "!" : "Gëzuar!";
    }

    /// <summary>Shkendijat nisen nga nje pike dhe ndalen aty ku formojne shkronjat.</summary>
    void Spell(Thing from)
    {
        string words = Greeting(DateTime.Now);
        double tall = Math.Min(170 * large, Home.Width * 1.45 / words.Length);
        var picture = new Sprite(words.Length * tall * 0.8, tall * 1.5, 1, g =>
        {
            using (var font = new Font("Segoe UI Semibold", (float)tall, GraphicsUnit.Pixel))
            {
                g.DrawString(words, font, Brushes.White, 0, 0, StringFormat.GenericTypographic);
            }
        }, true);
        int right = 0, left = picture.Width;
        var spots = new List<Point>();
        double step = Math.Max(2, tall / 26);
        for (double y = 0; y < picture.Height; y += step)
        {
            for (double x = 0; x < picture.Width; x += step)
            {
                if ((picture.Pixels[(int)y * picture.Width + (int)x] >> 24 & 255) > 128)
                {
                    spots.Add(new Point((int)x, (int)y));
                    left = Math.Min(left, (int)x);
                    right = Math.Max(right, (int)x);
                }
            }
        }
        double keep = Math.Min(1, 800.0 / Math.Max(1, spots.Count));
        foreach (Point spot in spots)
        {
            if (random.NextDouble() <= keep)
            {
                Add(new Thing
                {
                    X = from.X, Y = from.Y, GoalX = (float)(spot.X - (left + right) / 2.0), GoalY = (float)(from.Y + spot.Y - picture.Height / 2.0 - from.Y), Written = true,
                    SpeedX = from.X, SpeedY = from.Y, Size = (float)(tall / 26 / large * Between(0.95, 1.3)), Life = Between(5.2, 6.4), Phase = Between(0, 6.28), Color = FireColors[(int)(6.0 * spot.X / picture.Width) % 6]
                });
            }
        }
    }
}
