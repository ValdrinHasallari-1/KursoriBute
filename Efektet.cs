// Animacionet rreth kursorit: uje, vale, shkendija, drite, bore dhe tym, kur klikohet, leviz miu ose rrotullohet rrota.

using System;
using System.Drawing;

/// <summary>Llojet, sipas radhes se dritares se cilesimeve. Auto = ai qe i shkon stilit dhe levizjes se zgjedhur.</summary>
public enum Effect { Auto, Water, Rings, Sparks, Light, Snow, Smoke, None }

/// <summary>Vizatimi i perbashket i grimcave: figura te vogla mbi njera-tjetren ne nje fushe pikash.</summary>
public abstract class Painter
{
    /// <summary>Fusha e vizatimit: rreshta me gjeresi box.Width, ngjyra te parashumezuara me tejdukshmerine.</summary>
    protected int[] target;
    protected Rectangle box;

    protected void Glow(int at, float x, float y, float size, float left, int r, int g, int blue)
    {
        float near = Math.Max(0, 1 - (float)Math.Sqrt(x * x + y * y) / size), core = near * near * near;
        Over(at, r + (255 - r) * core, g + (255 - g) * core, blue + (255 - blue) * core, Math.Min(1, 1.5f * near * near) * left);
    }

    /// <summary>Fjolle me gjashte krahe; konturi i kalter e mban te dukshme mbi te bardhe.</summary>
    protected void Flake(int at, float x, float y, float size, float wide, float fade)
    {
        double angle = Math.Atan2(y, x) / (Math.PI / 3);
        angle = Math.Abs(angle - Math.Round(angle)) * (Math.PI / 3);
        float far = (float)Math.Sqrt(x * x + y * y), u = far * (float)Math.Cos(angle), v = far * (float)Math.Sin(angle);
        float over = Math.Max(0, u - size), arm = (float)Math.Sqrt(over * over + v * v);
        // dega: nis ne mes te krahut dhe hapet me 60 grade
        float bu = u - 0.5f * size, along = Math.Max(0, Math.Min(0.38f * size, bu * 0.5f + v * 0.866f)), du = bu - along * 0.5f, dv = v - along * 0.866f;
        float d = Math.Min(arm, (float)Math.Sqrt(du * du + dv * dv)) - wide;
        Over(at, 84, 132, 200, 0.6f * Cover(d - 1.9f * wide) * fade);
        Over(at, 255, 255, 255, Cover(d) * fade);
    }

    protected static float Cover(float d) { return Math.Max(0, Math.Min(1, 0.5f - d)); }

    /// <summary>Vendos nje ngjyre mbi ate qe eshte vizatuar deri tani.</summary>
    protected void Over(int at, float r, float g, float blue, float alpha)
    {
        if (alpha <= 0.004f)
        {
            return;
        }
        alpha = Math.Min(1, alpha);
        int under = target[at];
        float keep = 1 - alpha;
        int a = (int)(alpha * 255 + (under >> 24 & 255) * keep + 0.5f);
        target[at] = a << 24
            | Math.Min(a, (int)(Math.Min(255, r) * alpha + (under >> 16 & 255) * keep)) << 16
            | Math.Min(a, (int)(Math.Min(255, g) * alpha + (under >> 8 & 255) * keep)) << 8
            | Math.Min(a, (int)(Math.Min(255, blue) * alpha + (under & 255) * keep));
    }
}

/// <summary>Grimcat: lindin, levizin dhe vizatohen ketu. Vetem filli qe i krijon duhet t'i perdore; cilesimet mund te ndryshojne nga jashte.</summary>
public sealed class Effects : Painter
{
    /// <summary>Figura me e madhe qe del nga Render.</summary>
    public const int MaxWidth = 1100, MaxHeight = 800;
    const int Most = 220;

    struct Bit
    {
        public bool Ring;
        /// <summary>Negative = ende s'ka nisur.</summary>
        public float Age;
        public float X, Y, SpeedX, SpeedY, Life, Size, Spin;
    }

    /// <summary>Fuqia, 0 deri 100: sa grimca dalin dhe sa te medha jane.</summary>
    public volatile int Power = 60;
    public volatile bool OnClick = true, OnMove = true, OnWheel = true;
    /// <summary>Ngjyra (RGB) e ujit, valeve dhe drites.</summary>
    public volatile int Color = Blue;
    volatile Effect kind = Effect.None;

    const int Blue = 0x3E93F0;

    readonly Bit[] bits = new Bit[Most];
    readonly Random random;
    int count;
    float scale = 1;
    double lastX, lastY, speedX, speedY, owed;
    bool placed;

    public Effects(int seed = 0) { random = seed == 0 ? new Random() : new Random(seed); }

    public bool Alive { get { return count > 0; } }

    public Effect Kind { get { return kind; } }

    /// <summary>Efekti i vertete per nje zgjedhje: levizja e lengshme sperkat uje, kurse stilet e tjera kane secili te vetin.</summary>
    public static Effect For(Settings s)
    {
        if (s.Effect != Effect.Auto)
        {
            return s.Effect;
        }
        if (s.Feel == 2)
        {
            return Effect.Water;
        }
        switch (s.Look)
        {
            case Look.Tinted: return Effect.Water;
            case Look.Neon: return Effect.Light;
            case Look.Metal: return Effect.Sparks;
            case Look.White: return Effect.Snow;
            case Look.Dark:
            case Look.Black: return Effect.Smoke;
            default: return Effect.Rings;
        }
    }

    public void Apply(Settings s)
    {
        kind = For(s);
        Power = s.Power;
        OnClick = s.OnClick;
        OnMove = s.OnMove;
        OnWheel = s.OnWheel;
        Color = s.Look == Look.Tinted || s.Look == Look.Neon || s.Look == Look.Metal ? s.Color : Blue;
    }

    /// <summary>Harron gjithçka, p.sh. kur kursori fshihet ose kalon ne nje ekran tjeter.</summary>
    public void Clear()
    {
        count = 0;
        placed = false;
    }

    // ---- lindja

    float Between(double low, double high) { return (float)(low + (high - low) * random.NextDouble()); }

    int Share(double amount) { return (int)Math.Round(amount * Power / 60.0); }

    void Add(double x, double y, double speedX, double speedY, float size, float life, bool ring = false, float wait = 0)
    {
        if (count < Most)
        {
            float grow = 0.7f + 0.3f * Power / 60f;
            bits[count++] = new Bit
            {
                X = (float)x, Y = (float)y, SpeedX = (float)speedX * scale, SpeedY = (float)speedY * scale,
                Size = size * grow * scale, Life = life, Ring = ring, Age = -wait, Spin = Between(0, 6.28)
            };
        }
    }

    /// <summary>Shperthimi i klikimit.</summary>
    public void Press(double x, double y)
    {
        if (Power == 0)
        {
            return;
        }
        switch (kind)
        {
            case Effect.Water:
                // kurora: pikat ikin lart e anash dhe bien perseri
                for (int i = Share(13); i > 0; i--)
                {
                    float side = Between(-1, 1);
                    Add(x + side * 5 * scale, y, side * 230, -Between(130, 400) * (1.15f - 0.5f * Math.Abs(side)), Between(2, 5.2), Between(0.5, 0.8));
                }
                Add(x, y, 0, 0, 26, 0.5f, true);
                Add(x, y, 0, 0, 15, 0.45f, true, 0.09f);
                break;
            case Effect.Rings:
                Add(x, y, 0, 0, 34, 0.6f, true);
                Add(x, y, 0, 0, 23, 0.55f, true, 0.11f);
                break;
            case Effect.Light:
                Add(x, y, 0, 0, 30, 0.45f, true);
                Around(x, y, 11, 110, 260, 5, 9.5, 0.35, 0.65);
                break;
            case Effect.Sparks:
                Around(x, y, 18, 200, 720, 0.8, 1.5, 0.22, 0.5);
                break;
            case Effect.Snow:
                Around(x, y, 10, 60, 190, 3.2, 6, 0.7, 1.15);
                break;
            case Effect.Smoke:
                Around(x, y, 9, 35, 120, 6, 11, 0.55, 0.95);
                break;
        }
    }

    void Around(double x, double y, double amount, double slow, double fast, double small, double large, double shortest, double longest)
    {
        int n = Share(amount);
        float turn = Between(0, 6.28);
        for (int i = 0; i < n; i++)
        {
            // te shperndara njetrajtesisht, me pak çrregullim
            double angle = turn + (i + Between(-0.35, 0.35)) * 2 * Math.PI / n, speed = Between(slow, fast);
            Add(x, y, Math.Cos(angle) * speed, Math.Sin(angle) * speed, Between(small, large), Between(shortest, longest));
        }
    }

    /// <summary>Rrota: grimcat ikin ne drejtimin e saj. (toX, toY) = drejtimi, notches = sa hapa.</summary>
    public void Wheel(double x, double y, double toX, double toY, double notches)
    {
        if (kind == Effect.Rings)
        {
            if (count < 14)
            {
                Add(x + toX * 6 * scale, y + toY * 6 * scale, toX * 90, toY * 90, 13, 0.4f, true);
            }
            return;
        }
        double fast = kind == Effect.Sparks ? 520 : kind == Effect.Smoke ? 110 : kind == Effect.Snow ? 150 : 300;
        for (int i = Share(Math.Min(3, notches) * (kind == Effect.Smoke ? 2 : 4)); i > 0; i--)
        {
            double ahead = Between(0.45, 1) * fast, aside = Between(-0.3, 0.3) * fast;
            Drop(x, y, toX * ahead - toY * aside, toY * ahead + toX * aside);
        }
    }

    /// <summary>Nje grimce e vetme e llojit te zgjedhur.</summary>
    void Drop(double x, double y, double speedX, double speedY)
    {
        switch (kind)
        {
            case Effect.Water: Add(x, y, speedX, speedY, Between(1.7, 4.2), Between(0.4, 0.65)); break;
            case Effect.Sparks: Add(x, y, speedX, speedY, Between(0.7, 1.3), Between(0.18, 0.4)); break;
            case Effect.Light: Add(x, y, speedX, speedY, Between(4, 7.5), Between(0.3, 0.5)); break;
            case Effect.Snow: Add(x, y, speedX, speedY, Between(2.6, 4.8), Between(0.6, 1)); break;
            case Effect.Smoke: Add(x, y, speedX, speedY, Between(4, 7), Between(0.4, 0.7)); break;
        }
    }

    /// <summary>Çon grimcat perpara me dt sekonda; (x, y) = maja e kursorit, unit = pika ekrani per nje njesi te figures.</summary>
    public void Step(double dt, double x, double y, double unit)
    {
        scale = (float)unit;
        double movedX = x - lastX, movedY = y - lastY, far = Math.Sqrt(movedX * movedX + movedY * movedY) / unit;
        if (placed && far < 500 && OnMove && Power > 0)
        {
            Trail(dt, x, y, movedX / dt / unit, movedY / dt / unit, far);
        }
        else
        {
            speedX = speedY = owed = 0;
        }
        lastX = x;
        lastY = y;
        placed = true;

        float gravity, drag;
        switch (kind)
        {
            case Effect.Water: gravity = 1150; drag = 0.6f; break;
            case Effect.Sparks: gravity = 520; drag = 4; break;
            case Effect.Light: gravity = 0; drag = 5; break;
            case Effect.Snow: gravity = 110; drag = 2.6f; break;
            case Effect.Smoke: gravity = -90; drag = 2.6f; break;
            default: gravity = 0; drag = 2; break;
        }
        float t = (float)dt, slow = (float)Math.Exp(-drag * dt);
        for (int i = count - 1; i >= 0; i--)
        {
            Bit b = bits[i];
            b.Age += t;
            if (b.Age >= b.Life)
            {
                bits[i] = bits[--count];
                continue;
            }
            if (b.Age > 0)
            {
                b.SpeedY += b.Ring ? 0 : gravity * scale * t;
                b.SpeedX *= slow;
                b.SpeedY *= slow;
                float sway = kind == Effect.Snow ? 16 * scale * (float)Math.Sin(b.Spin * 3 + b.Age * 6) : 0;
                b.X += (b.SpeedX + sway) * t;
                b.Y += b.SpeedY * t;
            }
            bits[i] = b;
        }
    }

    /// <summary>Gjurma e levizjes. Uji hidhet kur kursori ndalet ose kthehet befas; te tjerat lihen pas sipas rruges.</summary>
    void Trail(double dt, double x, double y, double nowX, double nowY, double far)
    {
        double speed = far / dt, flungX = speedX, flungY = speedY;
        double turnX = speedX - nowX, turnY = speedY - nowY, jerk = Math.Sqrt(turnX * turnX + turnY * turnY);
        double follow = Math.Min(1, dt * 25);
        speedX -= turnX * follow;
        speedY -= turnY * follow;

        double share = Power / 60.0;
        switch (kind)
        {
            case Effect.Water: owed += (Math.Max(0, jerk - 500) * 0.13 + Math.Max(0, speed - 900) * 0.012) * dt * share; break;
            case Effect.Rings: owed += speed > 450 ? far / 75 * share : 0; break;
            case Effect.Sparks: owed += speed > 500 ? far / 15 * share : 0; break;
            case Effect.Light: owed += speed > 60 ? far / 8 * share : 0; break;
            case Effect.Snow: owed += speed > 200 ? far / 24 * share : 0; break;
            case Effect.Smoke: owed += speed > 200 ? far / 13 * share : 0; break;
        }
        int n = (int)Math.Min(12, owed);
        owed = Math.Min(1, owed - n);
        for (int i = 0; i < n; i++)
        {
            // pergjate rruges se ketij kuadri, pak me poshte se maja
            double part = (i + random.NextDouble()) / n;
            double px = x - (x - lastX) * part + Between(1, 8) * scale, py = y - (y - lastY) * part + Between(2, 11) * scale;
            switch (kind)
            {
                case Effect.Water:
                    double angle = Between(-0.5, 0.5), cos = Math.Cos(angle), sin = Math.Sin(angle), push = Between(0.12, 0.34);
                    Drop(px, py, Hold((flungX * cos - flungY * sin) * push, 520), Hold((flungX * sin + flungY * cos) * push, 520) - Between(0, 70));
                    break;
                case Effect.Rings: Add(px, py, 0, 0, 12, 0.45f, true); break;
                case Effect.Sparks: Drop(px, py, Hold(-nowX * 0.12, 260) + Between(-90, 90), Hold(-nowY * 0.12, 260) + Between(-90, 90)); break;
                default: Drop(px, py, nowX * 0.04 + Between(-22, 22), nowY * 0.04 + Between(-22, 22)); break;
            }
        }
    }

    static double Hold(double value, double most) { return Math.Max(-most, Math.Min(most, value)); }

    // ---- vizatimi

    /// <summary>
    /// Vizaton grimcat ne "pixels" (rreshta me gjeresi sa area.Width, ngjyra te parashumezuara) dhe kthen vendin e figures ne ekran.
    /// Grimcat larg kursorit, qe s'hyjne ne figuren me te madhe, s'vizatohen.
    /// </summary>
    public Rectangle Render(int[] pixels)
    {
        int cx = (int)lastX, cy = (int)lastY;
        var most = new Rectangle(cx - MaxWidth / 2, cy - MaxHeight / 2, MaxWidth, MaxHeight);
        Rectangle area = Rectangle.Empty;
        for (int i = 0; i < count; i++)
        {
            Rectangle one = Bounds(ref bits[i]);
            if (one.Width > 0 && most.Contains(one))
            {
                area = area.IsEmpty ? one : Rectangle.Union(area, one);
            }
        }
        if (area.IsEmpty)
        {
            return area;
        }
        target = pixels;
        box = area;
        Array.Clear(pixels, 0, area.Width * area.Height);
        int color = Color;
        for (int i = 0; i < count; i++)
        {
            Rectangle one = Bounds(ref bits[i]);
            if (one.Width > 0 && most.Contains(one))
            {
                Paint(ref bits[i], one, color >> 16 & 255, color >> 8 & 255, color & 255);
            }
        }
        return area;
    }

    /// <summary>Sa larg vendit te vet arrin nje grimce; 0 = ende s'duket.</summary>
    Rectangle Bounds(ref Bit b)
    {
        if (b.Age <= 0)
        {
            return Rectangle.Empty;
        }
        float reach;
        if (b.Ring)
        {
            reach = b.Size + 4 * scale;
        }
        else
        {
            switch (kind)
            {
                case Effect.Water: reach = 3.4f * b.Size; break;
                case Effect.Sparks: reach = 0.03f * (Math.Abs(b.SpeedX) + Math.Abs(b.SpeedY)) + 6 * scale; break;
                case Effect.Smoke: reach = 2.6f * b.Size; break;
                default: reach = b.Size + scale; break;
            }
        }
        int half = (int)Math.Ceiling(reach) + 2;
        return new Rectangle((int)Math.Floor(b.X) - half, (int)Math.Floor(b.Y) - half, 2 * half + 1, 2 * half + 1);
    }

    void Paint(ref Bit b, Rectangle one, int r, int g, int blue)
    {
        float t = b.Age / b.Life, speed = (float)Math.Sqrt(b.SpeedX * b.SpeedX + b.SpeedY * b.SpeedY) + 1e-3f, wayX = b.SpeedX / speed, wayY = b.SpeedY / speed;
        float size = b.Size, turnX = 1, turnY = 0;
        if (kind == Effect.Snow)
        {
            turnX = (float)Math.Cos(b.Spin + b.Age * 1.6f);
            turnY = (float)Math.Sin(b.Spin + b.Age * 1.6f);
        }
        for (int py = one.Top; py < one.Bottom; py++)
        {
            int at = (py - box.Y) * box.Width + one.X - box.X;
            float y = py + 0.5f - b.Y;
            for (int px = one.Left; px < one.Right; px++, at++)
            {
                float x = px + 0.5f - b.X;
                if (b.Ring)
                {
                    Ring(at, x, y, size, t, r, g, blue);
                    continue;
                }
                switch (kind)
                {
                    case Effect.Water: Water(at, x, y, size * (1 - 0.6f * t * t * t), wayX, wayY, Math.Min(1.1f, speed / (420 * scale)), t, r, g, blue); break;
                    case Effect.Sparks: Spark(at, x, y, size, wayX * speed * 0.03f, wayY * speed * 0.03f, t); break;
                    case Effect.Light: Glow(at, x, y, size * (1 - 0.5f * t), 1 - t, r, g, blue); break;
                    case Effect.Snow: Flake(at, x * turnX + y * turnY, y * turnX - x * turnY, size, 0.42f * scale, Math.Min(1, 3 * (1 - t))); break;
                    case Effect.Smoke: Puff(at, x, y, size * (1 + 1.5f * t), t); break;
                }
            }
        }
    }

    /// <summary>Unaza qe hapet: e celet nga brenda dhe e erret nga jashte, qe te duket mbi cdo sfond. Te uji eshte e shtypur, si mbi siperfaqe.</summary>
    void Ring(int at, float x, float y, float size, float t, int r, int g, int blue)
    {
        float flat = kind == Effect.Water ? 0.42f : 1, left = 1 - t, radius = size * (1 - left * left * left);
        float v = y / flat, f = (float)Math.Sqrt(x * x + v * v) + 1e-3f, slope = (float)Math.Sqrt(x * x + v * v / (flat * flat)) / f;
        float d = (f - radius) / slope, thick = (kind == Effect.Light ? 1.6f : 1.25f) * scale * (0.45f + 0.55f * left);
        if (kind == Effect.Light)
        {
            float halo = Math.Max(0, 1 - Math.Abs(d) / (4 * scale));
            Over(at, r, g, blue, 0.55f * halo * halo * left);
        }
        float cover = Cover(Math.Abs(d) - thick);
        if (cover > 0)
        {
            float outer = Math.Max(0, Math.Min(1, 0.5f + d / thick));
            Over(at, 255 + (r * 0.75f - 255) * outer, 255 + (g * 0.75f - 255) * outer, 255 + (blue * 0.85f - 255) * outer, 0.85f * cover * Math.Min(1, 1.5f * left));
        }
    }

    /// <summary>Pike uji: e zgjatur nga shpejtesia, me buze te erret, drite te mbledhur poshte dhe shkelqim lart majtas.</summary>
    void Water(int at, float x, float y, float size, float wayX, float wayY, float stretch, float t, int r, int g, int blue)
    {
        float tail = 2.1f * size * stretch, along = Math.Max(0, Math.Min(1, tail < 0.01f ? 0 : -(x * wayX + y * wayY) / tail));
        float nx = x + wayX * tail * along, ny = y + wayY * tail * along, radius = size * (1 - 0.7f * along), far = (float)Math.Sqrt(nx * nx + ny * ny);
        float cover = Cover(far - radius);
        if (cover <= 0)
        {
            return;
        }
        nx /= radius;
        ny /= radius;
        float rim = Math.Min(1, far / radius), dark = 1 - 0.42f * rim * rim * rim, bright = 85 * Math.Max(0, nx * 0.5f + ny * 0.8f) * (1 - rim * rim * 0.6f);
        float spotX = nx + 0.35f, spotY = ny + 0.4f, spot = Math.Max(0, 1 - (spotX * spotX + spotY * spotY) * 7);
        float fade = Math.Min(1, 4 * (1 - t)), alpha = (0.55f + 0.35f * rim + 0.4f * spot) * cover * fade;
        Over(at, r * dark + bright + (255 - r * dark) * spot, g * dark + bright + (255 - g * dark) * spot, blue * dark + bright + (255 - blue * dark) * spot, alpha);
    }

    /// <summary>Shkendije: nje vije e bardhe-portokalli ne drejtimin e fluturimit, qe skuqet duke u ftohur.</summary>
    void Spark(int at, float x, float y, float size, float tailX, float tailY, float t)
    {
        float length = tailX * tailX + tailY * tailY + 1e-3f, along = Math.Max(0, Math.Min(1, -(x * tailX + y * tailY) / length));
        float dx = x + tailX * along, dy = y + tailY * along, d = (float)Math.Sqrt(dx * dx + dy * dy), left = 1 - t * t;
        float halo = Math.Max(0, 1 - d / (4.5f * scale));
        Over(at, 255, 130 - 60 * t, 20, 0.5f * halo * halo * left * (1 - 0.6f * along));
        float cool = Math.Min(1, along + t * 0.7f);
        Over(at, 255, 238 - 130 * cool, 180 - 160 * cool, Cover(d - size * (1 - 0.6f * along)) * left);
    }

    void Puff(int at, float x, float y, float size, float t)
    {
        float near = Math.Max(0, 1 - (x * x + y * y) / (size * size)), fade = Math.Min(1, 6 * t) * (1 - t);
        Over(at, 138, 140, 150, 0.58f * near * near * fade);
    }
}
