// Figurat e kursoreve si fusha largesie: negative brenda figures, pozitive jashte.

using System;

public sealed class Shape
{
    const int Low = -16, High = 46, PerUnit = 4, Side = (High - Low) * PerUnit + 1;

    public readonly float HotX, HotY;
    /// <summary>Kursoret e holle kane nevoje per me shume ngjyre qe te shihen.</summary>
    public readonly bool Thin;
    /// <summary>Kursoret me drejtim (ndryshim madhesie etj.) nuk anohen, qe drejtimi te mbetet i qarte.</summary>
    public readonly bool Steady;
    /// <summary>Unaza e pritjes: qendra dhe rrezja. Rrezja 0 do te thote pa unaze.</summary>
    readonly float ringX, ringY, ringRadius;
    float turnX = 1, turnY;
    /// <summary>Drejtimi i rrotes se miut (cos, sin; 0 = lart) dhe pika qe leviz brenda saj.</summary>
    readonly float wheelX, wheelY;
    float dotAt, dotSize = 1;
    readonly Func<float, float, float> far;
    float[] distance; // llogaritet heren e pare qe duhet, qe nisja te mbetet e shpejte

    /// <summary>Trashesia e buzes se lakuar: figurat e ngushta duan buze me te ngushte, perndryshe humbin mesin e sheshte.</summary>
    public readonly float Edge;
    /// <summary>Ndryshim madhesie ose zhvendosje; keto kane madhesine e vet te cilesimet.</summary>
    public readonly bool Resize;

    Shape(float hotX, float hotY, float edge, Func<float, float, float> far, bool thin = false, bool steady = true, bool resize = false,
        float ringX = 0, float ringY = 0, float ringRadius = 0, int wheel = -1)
    {
        HotX = hotX;
        HotY = hotY;
        Edge = edge;
        Thin = thin;
        Steady = steady;
        Resize = resize;
        this.ringX = ringX;
        this.ringY = ringY;
        this.ringRadius = ringRadius;
        this.far = far;
        Flows = wheel >= 0;
        wheelX = (float)Math.Cos(wheel * Math.PI / 180);
        wheelY = (float)Math.Sin(wheel * Math.PI / 180);
    }

    void Measure()
    {
        var table = new float[Side * Side];
        for (int j = 0; j < Side; j++)
        {
            for (int i = 0; i < Side; i++)
            {
                table[j * Side + i] = far(Low + i / (float)PerUnit, Low + j / (float)PerUnit);
            }
        }
        distance = table;
    }

    public bool Spins { get { return ringRadius > 0; } }

    /// <summary>Figure e rrotes se miut: brenda saj leviz nje pike.</summary>
    public readonly bool Flows;

    /// <summary>Vendi i pikes brenda rrotes: 0 = fillimi, 1 = fundi; ne skaje zvogelohet, qe perseritja te mos kerceje.</summary>
    public void Flow(double phase)
    {
        double t = phase - Math.Floor(phase);
        dotAt = (float)(4 - 8 * t);
        dotSize = (float)(3.4 * Math.Sqrt(Math.Sin(Math.PI * t)) - 0.4);
    }

    /// <summary>Kendi i unazes se pritjes, ne radiane.</summary>
    public void Turn(double angle)
    {
        turnX = (float)Math.Cos(angle);
        turnY = (float)Math.Sin(angle);
    }

    public float At(float x, float y)
    {
        if (distance == null)
        {
            Measure();
        }
        float u = Math.Max(0, Math.Min(Side - 1.001f, (x - Low) * PerUnit)), v = Math.Max(0, Math.Min(Side - 1.001f, (y - Low) * PerUnit));
        int i = (int)u, j = (int)v, at = j * Side + i;
        u -= i;
        v -= j;
        float top = distance[at] + (distance[at + 1] - distance[at]) * u;
        float low = distance[at + Side] + (distance[at + Side + 1] - distance[at + Side]) * u;
        float d = top + (low - top) * v;
        if (Flows)
        {
            float px = x - HotX, py = y - HotY;
            return Math.Min(d, Length(wheelX * px + wheelY * py, wheelX * py - wheelY * px - dotAt) - dotSize);
        }
        return ringRadius > 0 ? Math.Min(d, Ring(x - ringX, y - ringY)) : d;
    }

    /// <summary>Tre te katertat e nje unaze me skaje te rrumbullakta.</summary>
    float Ring(float x, float y)
    {
        const float half = 0.7071f;
        float px = Math.Abs(x * turnX + y * turnY), py = y * turnX - x * turnY;
        float d = -half * px > half * py ? Length(px - half * ringRadius, py + half * ringRadius) : Math.Abs(Length(px, py) - ringRadius);
        return d - ringRadius * 0.27f;
    }

    /// <summary>Kursoret qe programet i sjellin vete dhe qe Recognizer i njeh nga pamja; vijojne pas atyre te sistemit.</summary>
    public const int Columns = 14, Rows = 15, Grab = 16, Grabbing = 17, ZoomIn = 18, ZoomOut = 19, Cell = 20,
        Move = 21, Copy = 22, Link = 23, Pan = 24,
        WheelUp = 35, WheelRight = 36, WheelDown = 37, WheelLeft = 38;

    /// <summary>Se pari sipas radhes se SystemCursors.Ids, pastaj Columns deri Link, dhe ne fund levizja e faqes (Pan: te gjitha anet, lart-poshte, anash, tete drejtimet) dhe rrota e miut (Wheel…).</summary>
    public static Shape[] All()
    {
        const float c = 15;
        return new[]
        {
            new Shape(1.4f, 1.4f, 5.6f, Arrow, steady: false),
            new Shape(c, c, 2.2f, Beam, thin: true, steady: false),
            new Shape(9.5f, 0.8f, 5.6f, Hand, steady: false),
            new Shape(c, c, 4, (x, y) => Both(x - c, y - c, 135), resize: true),
            new Shape(c, c, 4, (x, y) => Both(x - c, y - c, 45), resize: true),
            new Shape(c, c, 4, (x, y) => Both(x - c, y - c, 90), resize: true),
            new Shape(c, c, 4, (x, y) => Both(x - c, y - c, 0), resize: true),
            new Shape(c, c, 4, (x, y) => Join(Both(x - c, y - c, 0, 18), Both(x - c, y - c, 90, 18), 2), resize: true),
            new Shape(c, c, 2.2f, (x, y) => Math.Min(Line(x, y, c, 4, c, 26), Line(x, y, 4, c, 26, c)) - 1.6f, thin: true),
            new Shape(c, c, 3, (x, y) => Join(Math.Abs(Length(x - c, y - c) - 9.5f) - 2.4f, Line(x, y, 8.5f, 8.5f, 21.5f, 21.5f) - 2.2f)),
            new Shape(c, 1.5f, 4, (x, y) => Join(Head(x - c, y - 1.5f), Line(x, y, c, 9, c, 25) - 2.7f, 2)),
            new Shape(c, c, 3, (x, y) => 99, ringX: c, ringY: c, ringRadius: 9),
            new Shape(1.4f, 1.4f, 5.6f, Arrow, steady: false, ringX: 29, ringY: 26, ringRadius: 5),
            new Shape(1.4f, 1.4f, 5.6f, (x, y) => Math.Min(Arrow(x, y), Question(x - 30, y - 21)), steady: false),
            new Shape(c, c, 3.4f, (x, y) => Split(x - c, y - c), resize: true),
            new Shape(c, c, 3.4f, (x, y) => Split(y - c, x - c), resize: true),
            new Shape(c, c, 5, OpenHand),
            new Shape(c, c, 5, Fist),
            new Shape(13, 13, 3, (x, y) => Math.Min(Lens(x, y), Math.Min(Line(x, y, 9.4f, 13, 16.6f, 13), Line(x, y, 13, 9.4f, 13, 16.6f)) - 1.2f)),
            new Shape(13, 13, 3, (x, y) => Math.Min(Lens(x, y), Line(x, y, 9.4f, 13, 16.6f, 13) - 1.2f)),
            new Shape(c, c, 4, (x, y) => Join(Line(x, y, c, 7.5f, c, 22.5f), Line(x, y, 7.5f, c, 22.5f, c), 2) - 3.4f),
            // drag and drop: zhvendos, kopjo, krijo lidhje
            new Shape(1.4f, 1.4f, 4.4f, (x, y) => Math.Min(Arrow(x, y), Math.Abs(Badge(x, y) + 1.3f) - 1.3f), steady: false),
            new Shape(1.4f, 1.4f, 4.4f, (x, y) => Math.Min(Arrow(x, y), Math.Max(Badge(x, y), 1.25f - Math.Min(Line(x, y, 23.6f, 25.5f, 30.4f, 25.5f), Line(x, y, 27, 22.1f, 27, 28.9f)))), steady: false),
            new Shape(1.4f, 1.4f, 4.4f, (x, y) => Math.Min(Arrow(x, y), Math.Max(Badge(x, y), 1.15f - Out(x - 27, y - 25.5f))), steady: false),
            new Shape(c, c, 3.4f, (x, y) => Toward(x - c, y - c, 0, 90, 180, 270)),
            new Shape(c, c, 3.4f, (x, y) => Toward(x - c, y - c, 0, 180)),
            new Shape(c, c, 3.4f, (x, y) => Toward(x - c, y - c, 90, 270)),
            new Shape(c, c, 3.4f, (x, y) => Toward(x - c, y - c, 0)),
            new Shape(c, c, 3.4f, (x, y) => Toward(x - c, y - c, 45)),
            new Shape(c, c, 3.4f, (x, y) => Toward(x - c, y - c, 90)),
            new Shape(c, c, 3.4f, (x, y) => Toward(x - c, y - c, 135)),
            new Shape(c, c, 3.4f, (x, y) => Toward(x - c, y - c, 180)),
            new Shape(c, c, 3.4f, (x, y) => Toward(x - c, y - c, 225)),
            new Shape(c, c, 3.4f, (x, y) => Toward(x - c, y - c, 270)),
            new Shape(c, c, 3.4f, (x, y) => Toward(x - c, y - c, 315)),
            new Shape(c, c, 3, (x, y) => Wheel(x - c, y - c, 0), wheel: 0),
            new Shape(c, c, 3, (x, y) => Wheel(x - c, y - c, 90), wheel: 90),
            new Shape(c, c, 3, (x, y) => Wheel(x - c, y - c, 180), wheel: 180),
            new Shape(c, c, 3, (x, y) => Wheel(x - c, y - c, 270), wheel: 270)
        };
    }

    static float Arrow(float x, float y)
    {
        float[] px = { 3.2f, 27.5f, 15.6f, 11.2f }, py = { 3.2f, 12.2f, 15.8f, 27.8f };
        return Polygon(px, py, x, y) - 2.6f;
    }

    static float Beam(float x, float y)
    {
        float caps = Math.Min(Line(x, y, 11.5f, 4.6f, 18.5f, 4.6f), Line(x, y, 11.5f, 25.4f, 18.5f, 25.4f)) - 1.4f;
        return Math.Min(Line(x, y, 15, 5, 15, 25) - 1.7f, caps);
    }

    static float Hand(float x, float y)
    {
        float d = Line(x, y, 9.5f, 3.6f, 9.5f, 18) - 2.8f;
        d = Join(d, Line(x, y, 14.6f, 12.6f, 14.6f, 20) - 2.7f);
        d = Join(d, Line(x, y, 19.5f, 13.6f, 19.5f, 20) - 2.6f);
        d = Join(d, Line(x, y, 24, 15.4f, 24, 21) - 2.4f);
        d = Join(d, Line(x, y, 4, 18.2f, 9.5f, 25) - 2.5f);
        float qx = Math.Abs(x - 16.3f) - 4.6f, qy = Math.Abs(y - 23.4f) - 2.6f;
        float palm = Length(Math.Max(qx, 0), Math.Max(qy, 0)) + Math.Min(Math.Max(qx, qy), 0) - 5.4f;
        return Join(d, palm);
    }

    /// <summary>Shigjete me dy koka, e rrotulluar rreth qendres.</summary>
    static float Both(float x, float y, double degrees, float length = 16)
    {
        double angle = degrees * Math.PI / 180;
        float cos = (float)Math.Cos(angle), sin = (float)Math.Sin(angle);
        float u = cos * x + sin * y, v = Math.Abs(cos * y - sin * x);
        return Join(Head(u, length - v), Line(u, v, 0, 0, 0, length - 8) - 2.5f, 2.4f);
    }

    /// <summary>Ndares kolonash: nje shirit ne mes dhe nje koke shigjete ne secilen ane.</summary>
    static float Split(float x, float y)
    {
        return Math.Min(Line(x, y, 0, -10.5f, 0, 10.5f) - 2, Head(y, 17 - Math.Abs(x)));
    }

    /// <summary>Koke shigjete e rrumbullakosur me maje te (0, 0), qe hapet poshte.</summary>
    static float Head(float x, float y)
    {
        return Polygon(new[] { 0, 5.2f, -5.2f }, new[] { 3.1f, 8.6f, 8.6f }, x, y) - 2.3f;
    }

    /// <summary>Katrori i vogel prane shigjetes, gjate drag and drop.</summary>
    static float Badge(float x, float y)
    {
        float qx = Math.Abs(x - 27) - 4.2f, qy = Math.Abs(y - 25.5f) - 4.2f;
        return Length(Math.Max(qx, 0), Math.Max(qy, 0)) + Math.Min(Math.Max(qx, qy), 0) - 2.8f;
    }

    /// <summary>Shigjeta e vogel "lidhje", drejt cepit lart djathtas.</summary>
    static float Out(float x, float y)
    {
        return Math.Min(Line(x, y, -3, 3, 2.8f, -2.8f), Math.Min(Line(x, y, -1.4f, -3, 3, -3), Line(x, y, 3, -3, 3, 1.4f)));
    }

    /// <summary>Levizja e faqes me rroten e miut: nje pike ne mes dhe koka shigjetash ne drejtimet e dhena (0 = lart, 90 = djathtas).</summary>
    static float Toward(float x, float y, params int[] degrees)
    {
        float d = Length(x, y) - 2.6f;
        foreach (int degree in degrees)
        {
            double angle = degree * Math.PI / 180;
            float cos = (float)Math.Cos(angle), sin = (float)Math.Sin(angle);
            d = Math.Min(d, Head(cos * x + sin * y, cos * y - sin * x + (degrees.Length == 4 ? 19 : 16)));
        }
        return d;
    }

    /// <summary>Rrota e miut: nje kapsule e zbrazet dhe nje koke shigjete ne drejtimin e levizjes.</summary>
    static float Wheel(float x, float y, int degree)
    {
        double angle = degree * Math.PI / 180;
        float cos = (float)Math.Cos(angle), sin = (float)Math.Sin(angle), u = cos * x + sin * y, v = cos * y - sin * x;
        return Math.Min(Math.Abs(Line(u, v, 0, -4.2f, 0, 4.2f) - 6.4f) - 1.6f, Head(u, v + 24.5f));
    }

    static float OpenHand(float x, float y)
    {
        float d = Line(x, y, 7.6f, 8.6f, 8.8f, 18) - 2.4f;
        d = Join(d, Line(x, y, 12.5f, 5, 12.9f, 17) - 2.4f);
        d = Join(d, Line(x, y, 17.5f, 5, 17.3f, 17) - 2.4f);
        d = Join(d, Line(x, y, 22.3f, 7.8f, 21.6f, 18) - 2.3f);
        d = Join(d, Line(x, y, 3.4f, 16.8f, 8.6f, 23) - 2.4f);
        return Join(d, Palm(x, y));
    }

    static float Fist(float x, float y)
    {
        float d = Line(x, y, 8.6f, 12.8f, 8.8f, 18) - 2.5f;
        d = Join(d, Line(x, y, 13, 11.4f, 13, 17) - 2.5f);
        d = Join(d, Line(x, y, 17.4f, 11.4f, 17.4f, 17) - 2.5f);
        d = Join(d, Line(x, y, 21.6f, 12.8f, 21.4f, 18) - 2.4f);
        d = Join(d, Line(x, y, 5.6f, 17.6f, 9, 22.5f) - 2.4f);
        return Join(d, Palm(x, y));
    }

    static float Palm(float x, float y)
    {
        float qx = Math.Abs(x - 15.2f) - 3.2f, qy = Math.Abs(y - 21.4f) - 2.2f;
        return Length(Math.Max(qx, 0), Math.Max(qy, 0)) + Math.Min(Math.Max(qx, qy), 0) - 5.6f;
    }

    static float Lens(float x, float y)
    {
        return Join(Math.Abs(Length(x - 13, y - 13) - 9) - 2.1f, Line(x, y, 20.6f, 20.6f, 26, 26) - 2.9f, 1.5f);
    }

    static float Question(float x, float y)
    {
        float[] px = { -4, -2.8f, 0, 2.8f, 4, 2.8f, 0.6f, 0 }, py = { -3, -5.8f, -7, -5.8f, -3, -0.4f, 1.6f, 4 };
        float d = Length(x, y - 9) - 2;
        for (int i = 1; i < px.Length; i++)
        {
            d = Math.Min(d, Line(x, y, px[i - 1], py[i - 1], px[i], py[i]) - 1.7f);
        }
        return d;
    }

    /// <summary>Bashkon dy figura me nje kthese te bute.</summary>
    static float Join(float a, float b, float soft = 0.9f)
    {
        float h = Math.Max(soft - Math.Abs(a - b), 0) / soft;
        return Math.Min(a, b) - h * h * soft / 4;
    }

    static float Length(float x, float y) { return (float)Math.Sqrt(x * x + y * y); }

    static float Line(float x, float y, float ax, float ay, float bx, float by)
    {
        float dx = bx - ax, dy = by - ay;
        float t = Math.Max(0, Math.Min(1, ((x - ax) * dx + (y - ay) * dy) / (dx * dx + dy * dy)));
        return Length(x - ax - t * dx, y - ay - t * dy);
    }

    static float Polygon(float[] px, float[] py, float x, float y)
    {
        float best = float.MaxValue;
        bool inside = false;
        for (int i = 0, j = px.Length - 1; i < px.Length; j = i++)
        {
            best = Math.Min(best, Line(x, y, px[i], py[i], px[j], py[j]));
            if (py[i] > y != py[j] > y && x < (px[j] - px[i]) * (y - py[i]) / (py[j] - py[i]) + px[i])
            {
                inside = !inside;
            }
        }
        return inside ? -best : best;
    }
}
