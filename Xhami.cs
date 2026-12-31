// Pamja e xhamit: thyerja e drites se sfondit poshte figurave te kursorit.

using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;

/// <summary>Nje cope e ekranit, me vendin nga eshte marre.</summary>
public sealed class Snapshot
{
    public int X, Y, Width, Height;
    /// <summary>Rritet me cdo lexim te ri.</summary>
    public int Number;
    public int[] Pixels;

    /// <summary>Shenje dalluese e copes, per te pare nese ka ndryshuar dicka.</summary>
    public long Mark()
    {
        long mark = 17;
        for (int i = 0; i < Pixels.Length; i++)
        {
            mark = mark * 1000003 + Pixels[i];
        }
        return mark;
    }
}

/// <summary>Vendi, forma dhe madhesia e kursorit ne nje kuader.</summary>
public struct Pose
{
    public double X, Y;
    /// <summary>Sa pika ekrani mbetet trupi pas majes: prej saj vijne zgjatja dhe animi.</summary>
    public double DragX, DragY;
    /// <summary>Pika ekrani per nje njesi te figures.</summary>
    public double Scale;
}

/// <summary>Stilet, sipas radhes se dritares se cilesimeve. Own = kursori qe ka zgjedhur vete perdoruesi ne Windows.</summary>
public enum Look { Glass, Dark, Tinted, Neon, Metal, White, Black, Own }

public sealed class Glass
{
    /// <summary>Gjysma e dritares, ne njesi te figures: figura e zgjatur, e anuar dhe hija duhet te hyjne.</summary>
    const int Reach = 50;

    /// <summary>Cilesimet, 0 deri 100: sa i mbushur eshte xhami, sa e forte hija, sa lekundet trupi.</summary>
    public volatile int Density = 45, Shadow = 60, Wobble = 60;
    public volatile Look Look;
    /// <summary>Ngjyra (RGB) e stileve Tinted, Neon dhe Metal.</summary>
    public volatile int Color = 0x3B82F6;
    /// <summary>Pershtatet me sfondin menjehere, pa kalim te bute (per figurat e dritares se cilesimeve).</summary>
    public bool Instant;

    /// <summary>Vetem xhamat e lexojne ekranin poshte tyre; te tjeret jane te plote.</summary>
    public static bool Sees(Look look) { return look == Look.Glass || look == Look.Dark || look == Look.Tinted; }

    float light = 0.7f; // ndricimi i sfondit, i zbutur ne kohe qe skaji te mos dridhet

    // figura e ketij kuadri: ajo e reja, e perzier me te meparshmen gjate kalimit
    Shape shape, old;
    float mix, drop, dropX, dropY;

    /// <summary>Skaji i ka arritur ngjyrat e sfondit; perndryshe duhet edhe nje kuader.</summary>
    public bool Settled { get; private set; }

    public static int SideFor(double scale) { return 2 * (int)Math.Ceiling(Reach * scale); }

    /// <summary>Largesia nga buza, ne njesi te figures, per nje pike te matur nga pika e klikimit.</summary>
    float Far(float x, float y)
    {
        float d = shape.At(x + shape.HotX, y + shape.HotY);
        if (old != null)
        {
            d = d * mix + old.At(x + old.HotX, y + old.HotY) * (1 - mix);
            // ne mes te kalimit te dyja shkrihen ne nje pike uji, qe te mos duket nje figure e thyer
            float px = x - dropX, py = y - dropY;
            d += ((float)Math.Sqrt(px * px + py * py) - 7.5f - d) * drop;
        }
        return d;
    }

    /// <summary>
    /// Vizaton kursorin ne nje katror me qender piken e klikimit (ngjyra te parashumezuara me tejdukshmerine).
    /// Gjate kalimit "from" shkrihet te "to" sipas "blend" (0..1). Pa sfond (behind = null) del nje xham i qumeshtit.
    /// </summary>
    public void Render(Shape to, Shape from, double blend, Pose pose, Snapshot behind, int[] target, int side)
    {
        shape = to;
        old = blend < 1 && from != to ? from : null;
        mix = (float)blend;
        drop = 3.2f * mix * (1 - mix);
        dropX = 0.75f * (14 - to.HotX * mix - from.HotX * (1 - mix));
        dropY = 0.75f * (14 - to.HotY * mix - from.HotY * (1 - mix));
        float fine = to.Thin ? 1 : 0; // 1 per figurat e holla
        if (old != null)
        {
            fine = fine * mix + (old.Thin ? 1 - mix : 0);
        }

        int half = side / 2, left = (int)Math.Floor(pose.X) - half, top = (int)Math.Floor(pose.Y) - half;
        double drag = Math.Sqrt(pose.DragX * pose.DragX + pose.DragY * pose.DragY) / pose.Scale;
        double dx = drag > 0.01 ? pose.DragX / drag / pose.Scale : 1, dy = drag > 0.01 ? pose.DragY / drag / pose.Scale : 0;

        // zgjatje ne drejtim te levizjes dhe anim anash; maja mbetet te pika e klikimit
        double sway = Wobble / 60.0;
        double stretch = 1 + 0.2 * sway * (1 - Math.Exp(-drag / 40)), thin = Math.Pow(stretch, -0.8);
        double tilt = to.Steady ? 0 : -0.3 * sway * Math.Tanh(pose.DragX / pose.Scale / 55);
        double a = dx * dx / stretch + dy * dy / thin, b = dx * dy * (1 / stretch - 1 / thin), c = dy * dy / stretch + dx * dx / thin;
        double cos = Math.Cos(tilt), sin = Math.Sin(tilt), s = 1 / pose.Scale;
        float m00 = (float)((cos * a + sin * b) * s), m01 = (float)((cos * b + sin * c) * s);
        float m10 = (float)((-sin * a + cos * b) * s), m11 = (float)((-sin * b + cos * c) * s);

        float scale = (float)pose.Scale, edge = (old == null ? to.Edge : to.Edge * mix + old.Edge * (1 - mix)) * scale, bend = edge * 1.75f;
        float fill = 0.05f + 0.0056f * Density, fog = Math.Max(0.3f, Density / 45f);
        if (behind != null)
        {
            float away = Brightness(behind, left + half, top + half, half / 2) - light;
            light += Instant ? away : away * 0.15f;
            Settled = Instant || Math.Abs(away) < 0.03f;
        }
        Look look = Look;
        bool sees = Sees(look);
        float dark = sees ? Smooth(0.35f, 0.6f, light) : 1; // 1 mbi sfond te celet: skaji erresohet, perndryshe ndricohet
        float shadowTop = Shadow / 60f * (0.32f - 0.14f * fine) * (0.55f + 0.45f * dark), reach = 9 * scale;

        // ngjyrat e stilit: trupi (tone), sa e mbulon sfondin (body), vija e buzes dhe drita perreth
        float cr = Color >> 16 & 255, cg = Color >> 8 & 255, cb = Color & 255;
        float toneR, toneG, toneB, full, fullFine, lineR, lineG, lineB, lineFull = 0.62f - 0.27f * fine, border = 0, shineK = 1, shadeK = 1, hueK = 1;
        toneR = toneG = toneB = 255 - 231 * fine * dark;
        full = fill;
        fullFine = 0.62f;
        lineR = lineG = 250 - 212 * dark;
        lineB = lineR + 14 * dark;
        switch (look)
        {
            case Look.Dark:
                toneR = toneG = 20; toneB = 28;
                full = 0.45f + 0.4f * Density / 100; fullFine = 0.85f;
                lineR = lineG = lineB = 215;
                shadeK = 0; shineK = 0.7f;
                break;
            case Look.Tinted:
                toneR = cr; toneG = cg; toneB = cb;
                full = 0.3f + 0.6f * Density / 100; fullFine = 0.9f;
                lineR = cr * 0.35f + 160 * (1 - dark); lineG = cg * 0.35f + 160 * (1 - dark); lineB = cb * 0.35f + 160 * (1 - dark);
                shadeK = 0.7f; hueK = 0.4f;
                break;
            case Look.Neon:
                toneR = 10 + cr * 0.12f + cr * 0.8f * fine; toneG = 10 + cg * 0.12f + cg * 0.8f * fine; toneB = 14 + cb * 0.12f + cb * 0.8f * fine;
                full = fullFine = 1;
                lineR = cr + (255 - cr) * 0.35f; lineG = cg + (255 - cg) * 0.35f; lineB = cb + (255 - cb) * 0.35f;
                border = 1.3f; lineFull = 1; shineK = 0; shadeK = 0; hueK = 0;
                break;
            case Look.Metal:
                toneR = cr; toneG = cg; toneB = cb;
                full = fullFine = 1;
                lineR = cr * 0.25f; lineG = cg * 0.25f; lineB = cb * 0.25f;
                lineFull = 0.8f; shineK = 0.75f; hueK = 0;
                break;
            case Look.White:
                toneR = toneG = toneB = 255;
                full = fullFine = 1;
                lineR = lineG = 24; lineB = 30;
                border = 1.1f; lineFull = 1; shineK = 0; shadeK = 0; hueK = 0;
                break;
            case Look.Black:
                toneR = toneG = 16; toneB = 20;
                full = fullFine = 1;
                lineR = lineG = lineB = 255;
                border = 1.2f; lineFull = 1; shineK = 0; shadeK = 0; hueK = 0;
                break;
        }
        bool neon = look == Look.Neon, metal = look == Look.Metal;
        if (border > 0 && fine > 0)
        {
            border *= 1 - 0.3f * fine;
        }
        float border1 = border * scale;
        float haloR = neon ? cr : 0, haloG = neon ? cg : 0, haloB = neon ? cb : 0;

        // sa pika mund te kapercehen pa rrezik per nje largesi te dhene: figura shtypet me se shumti me 1/thin
        float leap = (float)thin * 0.95f;
        Array.Clear(target, 0, side * side);
        for (int j = 0; j < side; j++)
        {
            float y = (float)(top + j + 0.5 - pose.Y);
            for (int i = 0; i < side; i++)
            {
                float x = (float)(left + i + 0.5 - pose.X);
                float u = m00 * x + m01 * y, v = m10 * x + m11 * y;
                float d = Far(u, v) * scale;
                if (d > reach)
                {
                    i += (int)((d - reach) * leap);
                    continue;
                }

                float cover = Math.Max(0, Math.Min(1, 0.5f - d));
                float shadow = 0;
                if (cover < 1)
                {
                    if (neon)
                    {
                        // drita qe perhapet perreth
                        float far = Math.Max(0, 1 - Math.Max(0, d) / reach);
                        shadow = Math.Min(0.95f, Shadow / 60f * 0.8f * far * far * far);
                    }
                    else
                    {
                        // hije e gjere e bute dhe nje e ngushte prane buzes
                        float below = Far(u - 0.6f, v - 2.2f) * scale;
                        float soft = 1 - Smooth(-3 * scale, 7 * scale, below), tight = 1 - Smooth(-1 * scale, 2.2f * scale, below);
                        shadow = Math.Min(0.9f, shadowTop * (soft * soft + 0.45f * tight));
                    }
                }
                if (cover <= 0)
                {
                    target[j * side + i] = (int)(shadow * 255) << 24 | (int)(haloR * shadow) << 16 | (int)(haloG * shadow) << 8 | (int)(haloB * shadow);
                    continue;
                }

                // pjerresia e siperfaqes: e sheshte ne mes, e lakuar te buza
                float gu = Far(u + 0.4f, v) - Far(u - 0.4f, v), gv = Far(u, v + 0.4f) - Far(u, v - 0.4f);
                float nx = m00 * gu + m10 * gv, ny = m01 * gu + m11 * gv, n = (float)Math.Sqrt(nx * nx + ny * ny) + 1e-6f;
                nx /= n;
                ny /= n;
                float rim = Math.Max(0, 1 - Math.Max(0, -d) / edge), curve = rim * rim;

                float r, g, blue, solid = 1;
                if (!sees)
                {
                    r = g = blue = 0; // i plote: ngjyra e trupit e mbulon krejt
                }
                else if (behind == null)
                {
                    r = g = blue = 235;
                    solid = Math.Max(0.42f + 0.4f * curve, look == Look.Glass ? 0 : full);
                }
                else
                {
                    // e kuqja dhe bluja thyhen pak ndryshe, si ne xham te vertete
                    float sx = left + i - nx * curve * bend, sy = top + j - ny * curve * bend, split = curve * 1.6f * scale;
                    float haze = 1.7f * fog * scale * (1 - curve);
                    r = Frosted(behind, sx - nx * split, sy - ny * split, haze, 16);
                    g = Frosted(behind, sx, sy, haze, 8);
                    blue = Frosted(behind, sx + nx * split, sy + ny * split, haze, 0);
                }

                // trupi: me i ndritshem lart, si te binte drite nga siper
                float body = full * (sees ? 1 - 0.46f * Math.Max(0, Math.Min(1, (u + v) / 34)) : 1);
                body += (fullFine - body) * fine;
                float shade = 1 - shadeK * (0.32f - 0.22f * fine) * curve * dark, glow = sees ? 64 * curve * (1 - dark) : 0;
                if (metal)
                {
                    // breza te celet e te erret, si pasqyrimi i horizontit ne metal
                    float wave = (float)Math.Sin((v * 0.8f + u * 0.35f) * 0.33f + ny * curve * 2.2f);
                    shade *= 0.82f + 0.3f * wave;
                    glow = 70 * Math.Max(0, wave) * wave;
                }

                // drita kryesore nga lart majtas, reflektimi i dyte poshte djathtas
                float facing = -(nx * 0.6f + ny * 0.8f), depth = -d / scale;
                float band = Math.Max(0, 1 - Math.Abs(depth - 1.5f) / 1.4f), wide = Math.Max(0, 1 - Math.Abs(depth - 3) / 3);
                float shine = shineK * (facing > 0 ? 240 * band * facing * facing * facing + 46 * wide * facing : -120 * band * facing * facing * facing - 30 * wide * facing);
                // ngjyra te lehta ylberi, sipas kendit te buzes
                float hue = hueK * 26 * curve * (1 - fine) * (1 - rim * 0.3f), tr = nx * 0.9f - ny * 0.4f, tb = -nx * 0.7f + ny * 0.7f;
                float line = lineFull * (border1 > 0 ? Math.Max(0, Math.Min(1, 0.5f + d + border1)) : Math.Max(0, 1 - Math.Abs(d + 0.6f) / 1.1f));

                r = Finish(r, body, toneR, shade, glow + shine + hue * tr, line, lineR);
                g = Finish(g, body, toneG, shade, glow + shine - hue * 0.35f * (tr + tb), line, lineG);
                blue = Finish(blue, body, toneB, shade, glow + shine + hue * tb, line, lineB);

                float strong = cover * Math.Max(solid, line), rest = shadow * (1 - strong), alpha = strong + rest;
                target[j * side + i] = (int)(alpha * 255 + 0.5f) << 24 | (int)(r * strong + haloR * rest) << 16 | (int)(g * strong + haloG * rest) << 8 | (int)(blue * strong + haloB * rest);
            }
        }
    }

    static float Finish(float value, float body, float tone, float shade, float add, float line, float lineTone)
    {
        value = Math.Max(0, Math.Min(255, (value + (tone - value) * body) * shade + add));
        return value + (lineTone - value) * line;
    }

    static float Smooth(float from, float to, float value)
    {
        float t = Math.Max(0, Math.Min(1, (value - from) / (to - from)));
        return t * t * (3 - 2 * t);
    }

    static float Sample(Snapshot s, float x, float y, int shift)
    {
        x = Math.Max(0, Math.Min(s.Width - 1.001f, x - s.X));
        y = Math.Max(0, Math.Min(s.Height - 1.001f, y - s.Y));
        int i = (int)x, j = (int)y, at = j * s.Width + i;
        x -= i;
        y -= j;
        int[] p = s.Pixels;
        float up = (p[at] >> shift & 255) * (1 - x) + (p[at + 1] >> shift & 255) * x;
        float down = (p[at + s.Width] >> shift & 255) * (1 - x) + (p[at + s.Width + 1] >> shift & 255) * x;
        return up * (1 - y) + down * y;
    }

    /// <summary>Xham paksa i turbullt ne mes, qe shkronjat poshte te mos ngaterrohen me kursorin.</summary>
    static float Frosted(Snapshot s, float x, float y, float soft, int shift)
    {
        if (soft < 0.3f)
        {
            return Sample(s, x, y, shift);
        }
        float far = soft * 0.92f, near = soft * 0.38f; // tete pika ne dy unaza te rrotulluara
        return (Sample(s, x + far, y + near, shift) + Sample(s, x - near, y + far, shift) + Sample(s, x - far, y - near, shift) + Sample(s, x + near, y - far, shift)
            + Sample(s, x + 0.5f * near, y + 0.5f * far, shift) + Sample(s, x - 0.5f * far, y + 0.5f * near, shift)
            + Sample(s, x - 0.5f * near, y - 0.5f * far, shift) + Sample(s, x + 0.5f * far, y - 0.5f * near, shift)) / 8;
    }

    static float Brightness(Snapshot s, int x, int y, int around)
    {
        float sum = 0;
        for (int j = -2; j <= 2; j++)
        {
            for (int i = -2; i <= 2; i++)
            {
                float px = x + i * around / 2f, py = y + j * around / 2f;
                sum += 0.3f * Sample(s, px, py, 16) + 0.59f * Sample(s, px, py, 8) + 0.11f * Sample(s, px, py, 0);
            }
        }
        return sum / (25 * 255);
    }
}

/// <summary>
/// Lexon ekranin rreth kursorit ne nje fill me vete. Cdo lexim i merr Windows-it afro nje kuader dhe ngadaleson levizjen,
/// ndaj per levizjen merret rralle nje cope e madhe, kurse ne qetesi shikohet vetem katrori poshte kursorit.
/// Copat mbeten vetem ne memorie, mbishkruhen njera pas tjetres dhe s'ruhen askund.
/// </summary>
sealed class Backdrop : IDisposable
{
    /// <summary>Sa larg qendres se copes se madhe mund te shkoje kursori para se te duhet nje e re.</summary>
    public const int RoomX = 640, RoomY = 360;

    readonly AutoResetEvent wake = new AutoResetEvent(false);
    readonly Thread thread;
    readonly Reader wide = new Reader(), near = new Reader();
    volatile bool running = true;

    public Backdrop()
    {
        thread = new Thread(Run) { IsBackground = true, Name = "sfondi" };
        thread.Start();
    }

    public Snapshot Wide { get { return wide.Latest; } }
    public Snapshot Near { get { return near.Latest; } }

    public void AskWide(double x, double y)
    {
        wide.Ask((int)x, (int)y, 1600, 1000);
        wake.Set();
    }

    public void AskNear(double x, double y, int side)
    {
        near.Ask((int)x, (int)y, side, side);
        wake.Set();
    }

    public void Forget() { wide.Latest = near.Latest = null; }

    void Run()
    {
        while (true)
        {
            wake.WaitOne();
            if (!running)
            {
                wide.Dispose();
                near.Dispose();
                return;
            }
            wide.Read();
            near.Read();
        }
    }

    public void Dispose()
    {
        running = false;
        wake.Set();
        thread.Join(1000);
    }

    /// <summary>Nje madhesi cope, me dy vende me radhe: shkruhet gjithmone mbi ate te vjetren.</summary>
    sealed class Reader : IDisposable
    {
        public volatile Snapshot Latest;
        readonly object gate = new object();
        readonly Snapshot[] ring = new Snapshot[2];
        Surface surface;
        Rectangle wanted;
        bool asked;
        int number;

        public void Ask(int x, int y, int width, int height)
        {
            lock (gate)
            {
                wanted = new Rectangle(x - width / 2, y - height / 2, width, height);
                asked = true;
            }
        }

        public void Read()
        {
            Rectangle area;
            lock (gate)
            {
                if (!asked)
                {
                    return;
                }
                asked = false;
                area = wanted;
            }
            int next = (number + 1) % ring.Length;
            if (surface == null || surface.Width != area.Width || surface.Height != area.Height)
            {
                Dispose();
                surface = new Surface(area.Width, area.Height);
            }
            Snapshot s = ring[next];
            if (s == null || s.Width != area.Width || s.Height != area.Height)
            {
                s = ring[next] = new Snapshot { Width = area.Width, Height = area.Height, Pixels = new int[area.Width * area.Height] };
            }
            s.X = area.X;
            s.Y = area.Y;
            if (surface.Grab(s.X, s.Y, s.Pixels))
            {
                s.Number = ++number;
                Latest = s;
            }
        }

        public void Dispose()
        {
            if (surface != null)
            {
                surface.Dispose();
                surface = null;
            }
        }
    }
}

/// <summary>Nje figure ne memorie qe Windows-i mund ta lexoje dhe ta shfaqe.</summary>
sealed class Surface : ICanvas
{
    public readonly int Width, Height;
    readonly IntPtr dc, bitmap, old, bits;

    public Surface(int width, int height)
    {
        Width = width;
        Height = height;
        var info = new Native.BITMAPINFOHEADER { biSize = 40, biWidth = width, biHeight = -height, biPlanes = 1, biBitCount = 32 };
        dc = Native.CreateCompatibleDC(IntPtr.Zero);
        bitmap = Native.CreateDIBSection(IntPtr.Zero, ref info, 0, out bits, IntPtr.Zero, 0);
        if (bitmap == IntPtr.Zero)
        {
            throw new OutOfMemoryException("CreateDIBSection");
        }
        old = Native.SelectObject(dc, bitmap);
    }

    public bool Grab(int x, int y, int[] pixels)
    {
        IntPtr screen = Native.GetDC(IntPtr.Zero);
        bool done = Native.BitBlt(dc, 0, 0, Width, Height, screen, x, y, 0xCC0020);
        Native.ReleaseDC(IntPtr.Zero, screen);
        Native.GdiFlush();
        if (done)
        {
            Marshal.Copy(bits, pixels, 0, Width * Height);
        }
        return done;
    }

    public void Present(IntPtr window, int x, int y, int[] pixels)
    {
        Native.GdiFlush();
        Marshal.Copy(pixels, 0, bits, Width * Height);
        var to = new Point(x, y);
        var from = new Point(0, 0);
        var size = new Size(Width, Height);
        var blend = new Native.BLENDFUNCTION { SourceConstantAlpha = 255, AlphaFormat = 1 };
        Native.UpdateLayeredWindow(window, IntPtr.Zero, ref to, ref size, dc, ref from, 0, ref blend, 2);
    }

    /// <summary>Shfaq vetem nje pjese: area = vendi ne ekran, pixels = rreshtat e saj njeri pas tjetrit.</summary>
    public void Present(IntPtr window, Rectangle area, int[] pixels)
    {
        Native.GdiFlush();
        for (int row = 0; row < area.Height; row++)
        {
            Marshal.Copy(pixels, row * area.Width, IntPtr.Add(bits, row * Width * 4), area.Width);
        }
        Point to = area.Location, from = new Point(0, 0);
        Size size = area.Size;
        var blend = new Native.BLENDFUNCTION { SourceConstantAlpha = 255, AlphaFormat = 1 };
        Native.UpdateLayeredWindow(window, IntPtr.Zero, ref to, ref size, dc, ref from, 0, ref blend, 2);
    }

    /// <summary>Kopjon vetem keto pjese nga nje figure me te njejtat permasa.</summary>
    public void Write(int[] pixels, System.Collections.Generic.List<Rectangle> parts)
    {
        Native.GdiFlush();
        foreach (Rectangle part in parts)
        {
            for (int y = part.Top; y < part.Bottom; y++)
            {
                Marshal.Copy(pixels, y * Width + part.X, IntPtr.Add(bits, (y * Width + part.X) * 4), part.Width);
            }
        }
    }

    /// <summary>Si Write, por figura eshte pjesa place e nje fotoje me te madhe.</summary>
    public void Take(int[] world, int worldWidth, Rectangle place, System.Collections.Generic.List<Rectangle> parts)
    {
        Native.GdiFlush();
        foreach (Rectangle one in parts)
        {
            Rectangle part = Rectangle.Intersect(one, place);
            for (int y = part.Top; y < part.Bottom && part.Width > 0; y++)
            {
                Marshal.Copy(world, y * worldWidth + part.X, IntPtr.Add(bits, ((y - place.Y) * Width + part.X - place.X) * 4), part.Width);
            }
        }
    }

    /// <summary>Shfaq te gjithe figuren pa e levizur dritaren.</summary>
    public bool Show(IntPtr window)
    {
        var from = new Point(0, 0);
        var size = new Size(Width, Height);
        var blend = new Native.BLENDFUNCTION { SourceConstantAlpha = 255, AlphaFormat = 1 };
        return Native.UpdateLayeredWindow(window, IntPtr.Zero, IntPtr.Zero, ref size, dc, ref from, 0, ref blend, 2);
    }

    public void Dispose()
    {
        Native.SelectObject(dc, old);
        Native.DeleteObject(bitmap);
        Native.DeleteDC(dc);
    }
}
