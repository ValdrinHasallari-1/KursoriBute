// Loja me miun ne desktop: hapja e bores, topat, gjethet, uji, lulet, xixellonjat dhe fishekzjarret.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

public sealed partial class Scenery
{
    /// <summary>Top bore qe e ka bere perdoruesi; Size ne njesi, vendi ne pika.</summary>
    sealed class Ball
    {
        public double X, Y, SpeedX, SpeedY, Size, Turn, Age;
        public bool Rest, Face, Fish;
        /// <summary>Cope e dordolecit te prishur: femija e largon kur kalon.</summary>
        public bool Scrap;
        public int Color;
        /// <summary>Topi mbi te cilin rri ky.</summary>
        public Ball On;
    }

    sealed class Ripple { public double X, Age, Strong; }

    const int MostBalls = 14;
    const double Biggest = 72;
    readonly List<Ball> balls = new List<Ball>();
    readonly List<Ripple> ripples = new List<Ripple>();
    Ball held;
    double mouseX, mouseY, lastX, lastY, moveX, moveY, swum, laugh, loose, scare, scareX, scareY;
    int looseFrom, looseTo;
    bool mouse, down, pressed, pours;

    /// <summary>Ku eshte miu ne kete ekran; here = false kur s'eshte mbi desktop.</summary>
    public void Mouse(bool here, double x, double y, bool press, bool jumped = false)
    {
        if (here && (!mouse || jumped))
        {
            // te ekrani tjeter toka mund te jete ne lartesi tjeter: kjo s'eshte levizje e dores
            lastX = x;
            lastY = y;
            if (!mouse)
            {
                moveX = moveY = 0;
            }
        }
        mouse = here;
        if (here)
        {
            mouseX = x;
            mouseY = y;
        }
        pressed |= here && press && !down;
        down = here && press;
    }

    /// <summary>Miu mban nje top.</summary>
    public bool Holding { get { return held != null || fighting && (pulls || byKeys || camera != 0); } }

    /// <summary>A ka ketu dicka qe merret me dore, qe shtypja te mos shkoje te desktopi.</summary>
    public bool Grabs(double x, double y)
    {
        if (!story || x < 0 || x >= width || y >= floor)
        {
            return false;
        }
        if (fighting)
        {
            return over <= 0 && Inside(x); // gjate lojes shtypja mbush armen kudo, veç mbi ikona
        }
        if (Handful(x, y) || FishAt(x, y) != null || Under(x, y) != null || At(x, y, 0) != Who.Nobody)
        {
            return true;
        }
        return scene == Scene.Petals && Bud(x, y) != null;
    }

    void ForgetMouse()
    {
        balls.Clear();
        ripples.Clear();
        held = null;
        pours = false;
        laugh = loose = scare = swum = 0;
        ForgetWords();
        ForgetShip();
    }

    /// <summary>A ka bore per nje top; shikohet pak me gjere, sepse vete miu e ka hapur boren nen te.</summary>
    bool Snowy(double x, double y)
    {
        float high = 0;
        for (int i = (int)Math.Max(0, x - 40 * large); i < Math.Min(width, x + 40 * large); i++)
        {
            high = Math.Max(high, heap[i]);
        }
        return high > (scene == Scene.Leaves ? 0.5 : 4) * unit && y > floor - high - 10 * large;
    }

    Ball Under(double x, double y)
    {
        for (int i = balls.Count - 1; i >= 0; i--)
        {
            double dx = balls[i].X - x, dy = balls[i].Y - y, far = (balls[i].Size / 2 + 4) * large;
            if (dx * dx + dy * dy < far * far)
            {
                return balls[i];
            }
        }
        return null;
    }

    Flower Bud(double x, double y)
    {
        return flowers.Find(f => !f.Picked && Math.Abs(f.X - x) < 26 * large && y > floor - (f.Tall + 60) * large);
    }

    /// <summary>Çka bejne levizja dhe shtypja e miut ne kete kuader.</summary>
    void Touch(double dt)
    {
        dt = Math.Max(dt, 0.001);
        if (fighting)
        {
            lastX = mouseX;
            lastY = mouseY;
            return; // miun e lexon Steer
        }
        // topi hidhet me shpejtesine para leshimit, jo me levizjen qe vjen pas tij
        if (mouse && (held == null || down))
        {
            double keep = Math.Exp(-dt * 16);
            moveX = moveX * keep + (mouseX - lastX) / dt * (1 - keep);
            moveY = moveY * keep + (mouseY - lastY) / dt * (1 - keep);
        }
        bool press = pressed;
        pressed = false;
        laugh = Math.Max(0, laugh - dt);
        scare = Math.Max(0, scare - dt);
        if (story && scene != Scene.Fireworks)
        {
            Recover(dt);
            PlayBalls(dt, ref press);
        }
        if (scene == Scene.Fireworks)
        {
            if (press)
            {
                Rocket();
            }
        }
        else if (scene == Scene.Fireflies)
        {
            if (pours && !down)
            {
                // xixellonjat e mbledhura ikin ne te gjitha anet
                scare = 0.7;
                scareX = lastX;
                scareY = lastY;
            }
            pours = down;
        }
        else if (story)
        {
            switch (scene)
            {
                case Scene.Snow: PlaySnow(dt); break;
                case Scene.Leaves:
                    if (held == null)
                    {
                        SweepLeaves();
                    }
                    break;
                case Scene.Rain: Splash(press); break;
                case Scene.Petals: Pour(press); break;
            }
        }
        lastX = mouseX;
        lastY = mouseY;
    }

    double Rush { get { return Math.Sqrt(moveX * moveX + moveY * moveY); } }

    /// <summary>Ajri qe e shtyn miu: çka bie i shmanget, xixellonjat i afrohen.</summary>
    void Breeze(ref Thing it, float t)
    {
        if (scare > 0 && scene == Scene.Fireflies)
        {
            double ax = it.X - scareX, ay = it.Y - scareY, away = Math.Sqrt(ax * ax + ay * ay) + 1;
            if (away < 380 * unit)
            {
                it.X += (float)(ax / away * 420 * scare * unit * t);
                it.Y += (float)(ay / away * 420 * scare * unit * t);
            }
            return;
        }
        if (!mouse)
        {
            return;
        }
        double dx = it.X - mouseX, dy = it.Y - mouseY, reach = (scene == Scene.Fireflies ? down ? 460 : 240 : 95) * unit, square = dx * dx + dy * dy;
        if (square > reach * reach)
        {
            return;
        }
        double far = Math.Sqrt(square) + 1e-3, near = 1 - far / reach;
        if (scene == Scene.Fireflies)
        {
            // i sillen rreth, pa u ngjitur te maja
            double pull = far < 30 * unit ? -40 : down ? 230 : 70;
            it.X -= (float)((dx / far * pull + dy / far * 60 * near) * unit * t);
            it.Y -= (float)((dy / far * pull - dx / far * 60 * near) * unit * t);
            return;
        }
        double most = 900 * unit;
        it.X += (float)((dx / far * 70 * unit + Math.Max(-most, Math.Min(most, moveX)) * 0.45) * near * t);
        it.Y += (float)((dy / far * 40 * unit + Math.Max(-most, Math.Min(most, moveY)) * 0.25) * near * t);
    }

    /// <summary>Pika e shiut qe bie mbi mi thyhet aty.</summary>
    bool Hits(ref Thing it)
    {
        if (!mouse || scene != Scene.Rain || Math.Abs(it.X - mouseX) > 15 * unit || Math.Abs(it.Y - mouseY) > 16 * unit)
        {
            return false;
        }
        Throw(it.X, mouseY - 8 * unit, (it.X - mouseX) / unit * 7, -Between(40, 110), Between(0.8, 1.6), 0xCFE4FA, 0.4);
        return true;
    }

    // ---- bora

    /// <summary>Merr, mban dhe hedh; vlen per boren, gjethet, ujin, petalet dhe dritat.</summary>
    void PlayBalls(double dt, ref bool press)
    {
        if (press)
        {
            Ball near = Under(mouseX, mouseY);
            Who who = At(mouseX, mouseY, 0);
            Fish swims = FishAt(mouseX, mouseY);
            if (near != null)
            {
                held = near;
                held.On = null;
                held.Rest = held.Face = held.Scrap = false;
                balls.Remove(near);
            }
            else if (swims != null && who != Who.Child)
            {
                fish.Remove(swims);
                held = new Ball { X = mouseX, Y = mouseY, Size = 30, Fish = true, Color = swims.Color };
                Puff(mouseX, Bottom(mouseX), 12, 0xBFE0FF);
            }
            else if (who != Who.Nobody && !(who == Who.Snowman && mouseY > Bottom(mouseX) - 8 * large))
            {
                Strike(who, 0, mouseX < width / 2 ? 1 : -1, 0);
            }
            else if (Handful(mouseX, mouseY))
            {
                held = new Ball { X = mouseX, Y = mouseY, Size = scene == Scene.Snow ? 14 : 24 };
            }
            press = held == null && who == Who.Nobody;
        }
        if (held != null && !down)
        {
            // leshohet me shpejtesine e dores
            double most = 1700 * unit, rush = Rush, part = rush < 110 * unit ? 0 : Math.Min(1, most / rush);
            held.SpeedX = moveX * part;
            held.SpeedY = moveY * part;
            held.Age = 0;
            balls.Add(held);
            held = null;
            if (balls.Count > MostBalls)
            {
                Shatter(balls[0]);
            }
        }
        else if (held != null)
        {
            if (scene == Scene.Snow)
            {
                Roll();
            }
            else
            {
                Carry();
            }
        }
        for (int i = balls.Count - 1; i >= 0; i--)
        {
            // nje top qe thyhet e ndryshon listen
            if (i < balls.Count)
            {
                Fall(balls[i], dt);
            }
        }
    }

    /// <summary>A ka ketu poshte dicka per te mbushur doren.</summary>
    bool Handful(double x, double y)
    {
        if (y >= floor)
        {
            return false;
        }
        switch (scene)
        {
            case Scene.Snow:
            case Scene.Leaves: return Snowy(x, y);
            case Scene.Rain: return level > 0.12 && y > Bottom(x) - 6 * large;
            case Scene.Petals:
            case Scene.Fireflies: return y > floor - 30 * large;
            default: return false;
        }
    }

    /// <summary>Gjethet, uji, petalet ose dritat ne dore; te toka mblidhen edhe me shume.</summary>
    void Carry()
    {
        double r = held.Size / 2 * large, toX = Math.Max(r, Math.Min(width - r, mouseX)), toY = Math.Min(mouseY, floor - r), far = Math.Abs(toX - held.X);
        held.Turn += (toX - held.X) / r * 0.5;
        held.X = toX;
        held.Y = toY;
        if (held.Fish)
        {
            if (random.Next(5) == 0)
            {
                Throw(toX + Between(-8, 8) * large, toY + 6 * large, Between(-20, 20), 0, Between(1.1, 2.2), 0x9CCBF2, 1.2);
            }
            return;
        }
        if (mouseY < Bottom(toX) - 34 * large)
        {
            return;
        }
        held.Size = Math.Min(50, held.Size + far / large * 0.06);
        if (scene == Scene.Leaves)
        {
            Clear((int)Math.Max(0, toX - r), (int)Math.Min(width, toX + r));
        }
    }

    void PlaySnow(double dt)
    {
        if (held == null && mouse)
        {
            Plough();
        }
        if (loose > 0)
        {
            loose -= dt;
            Settle();
        }
    }

    /// <summary>Topi ne dore merr boren ku kalon dhe rritet.</summary>
    void Roll()
    {
        double r = held.Size / 2 * large, toX = Math.Max(r, Math.Min(width - r, mouseX)), toY = Math.Min(mouseY, floor - r), fromX = held.X, fromY = held.Y, took = 0;
        double far = Math.Sqrt((toX - fromX) * (toX - fromX) + (toY - fromY) * (toY - fromY));
        int steps = Math.Max(1, Math.Min(60, (int)(far / Math.Max(2, r / 2))));
        for (int i = 1; i <= steps; i++)
        {
            took += Dig(fromX + (toX - fromX) * i / steps, fromY + (toY - fromY) * i / steps, r);
        }
        held.X = toX;
        held.Y = toY;
        if (took <= 0)
        {
            return;
        }
        // bora e mbledhur eshte me e ngjeshur se ajo e rene
        held.Size = Math.Min(Biggest, Math.Sqrt(held.Size * held.Size + took * 1.1 / (large * large)));
        held.Turn += (toX - fromX) / r;
        Crumbs(took, toX);
    }

    /// <summary>Miu pa shtypje e shtyn boren para vetes.</summary>
    void Plough()
    {
        double r = 13 * large, far = Math.Sqrt((mouseX - lastX) * (mouseX - lastX) + (mouseY - lastY) * (mouseY - lastY));
        int steps = Math.Max(1, Math.Min(80, (int)(far / (r / 2))));
        double side = Math.Sign(mouseX - lastX), all = 0;
        for (int i = 1; i <= steps; i++)
        {
            double x = lastX + (mouseX - lastX) * i / steps, took = Dig(x, lastY + (mouseY - lastY) * i / steps, r);
            if (took <= 0)
            {
                continue;
            }
            all += took;
            if (side == 0 || Math.Abs(mouseY - lastY) > 2 * Math.Abs(mouseX - lastX))
            {
                Drop(took * 0.45, x - r - 18 * large, 30 * large);
                Drop(took * 0.45, x + r + 18 * large, 30 * large);
            }
            else
            {
                Drop(took * 0.9, x + side * (r + 22 * large), 34 * large);
            }
        }
        if (all > 0)
        {
            Crumbs(all, mouseX);
        }
    }

    void Crumbs(double took, double x)
    {
        double rush = Math.Min(900, Rush / unit);
        int many = rush < 90 ? 0 : (int)Math.Min(7, took / (60 * large * large) * rush / 300 + random.NextDouble());
        for (int i = 0; i < many; i++)
        {
            Throw(x + Between(-10, 10) * large, Bottom(x) - Between(0, 8) * large, Math.Max(-500, Math.Min(500, moveX / unit)) * Between(0.1, 0.5) + Between(-50, 50), -Between(50, 120 + rush * 0.2), Between(1.4, 3.6), 0xFFFFFF, 1);
        }
    }

    /// <summary>Heq boren qe prek nje rreth; kthen sa siperfaqe hoqi.</summary>
    double Dig(double x, double y, double r)
    {
        int from = Math.Max(0, (int)(x - r)), to = Math.Min(width, (int)(x + r) + 1);
        double took = 0;
        for (int i = from; i < to; i++)
        {
            double u = (i + 0.5 - x) / r;
            if (Math.Abs(u) >= 1)
            {
                continue;
            }
            float limit = (float)Math.Max(2 * unit, floor - y - r * Math.Sqrt(1 - u * u));
            if (heap[i] > limit)
            {
                took += heap[i] - limit;
                heap[i] = limit;
            }
        }
        if (took > 0)
        {
            Disturb(from, to);
        }
        return took;
    }

    /// <summary>Shton bore me aq siperfaqe, si nje grumbull me gjysmegjeresi half.</summary>
    void Drop(double area, double x, double half)
    {
        int from = Math.Max(0, (int)(x - half)), to = Math.Min(width, (int)(x + half) + 1);
        for (int i = from; i < to; i++)
        {
            heap[i] = (float)Math.Min((Strip - 110) * large, heap[i] + area / half * Math.Max(0, 1 - Math.Abs(i - x) / half));
        }
        Disturb(from, to);
    }

    void Disturb(int from, int to)
    {
        int more = (int)(30 * large);
        looseFrom = Math.Max(0, loose > 0 ? Math.Min(looseFrom, from - more) : from - more);
        looseTo = Math.Min(width, loose > 0 ? Math.Max(looseTo, to + more) : to + more);
        loose = 1;
    }

    /// <summary>Bora e pirgut rreshqet derisa pjerresia te jete e natyrshme.</summary>
    void Settle()
    {
        const float steep = 0.85f;
        for (int pass = 0; pass < 24; pass++)
        {
            for (int k = looseFrom; k < looseTo - 1; k++)
            {
                int i = pass % 2 == 0 ? k : looseTo - 2 - (k - looseFrom);
                float slope = heap[i + 1] - heap[i], over = Math.Abs(slope) - steep;
                if (over > 0)
                {
                    float shift = Math.Sign(slope) * over * 0.5f;
                    heap[i] += shift;
                    heap[i + 1] -= shift;
                }
            }
        }
        // majat dhe gropat e mprehta zbuten pak
        for (int pass = 0; pass < 2; pass++)
        {
            float left = heap[looseFrom];
            for (int i = looseFrom + 1; i < looseTo - 1; i++)
            {
                float here = heap[i];
                heap[i] = 0.25f * left + 0.5f * here + 0.25f * heap[i + 1];
                left = here;
            }
        }
        stale.Add(new Rectangle(looseFrom, stripTop, looseTo - looseFrom, floor - stripTop));
    }

    /// <summary>Lartesia ku ndalet qendra e topit: mbi bore ose mbi nje top tjeter.</summary>
    double Bed(Ball b, out Ball on)
    {
        on = null;
        double bed = floor - 0.7 * heap[Math.Max(0, Math.Min(width - 1, (int)b.X))] - b.Size / 2 * large;
        foreach (Ball o in balls)
        {
            double top = o.Y - 0.42 * (o.Size + b.Size) * large;
            if (o != b && o.Rest && o.On != b && Math.Abs(o.X - b.X) < 0.4 * o.Size * large && b.Y < o.Y - 0.3 * o.Size * large && top < bed)
            {
                bed = top;
                on = o;
            }
        }
        return bed;
    }

    void Fall(Ball b, double dt)
    {
        double r = b.Size / 2 * large;
        b.Age += dt;
        if (b.Fish && ship && Math.Abs(b.X - shipX) < 112 * large && b.Y > Keel - 70 * large)
        {
            balls.Remove(b); // e hodhi ne anije
            laugh = 2;
            Say(Who.Child, ThankWords);
            return;
        }
        double fast = Math.Sqrt(b.SpeedX * b.SpeedX + b.SpeedY * b.SpeedY);
        if (fast > 260 * unit)
        {
            Who who = At(b.X, b.Y, r * 0.8);
            if (who != Who.Nobody)
            {
                double hard = Math.Min(1.6, b.Size / 60 + fast / (1800 * unit)), way = b.SpeedX, high = floor - b.Y;
                Shatter(b);
                Strike(who, hard, way, high);
                if (b.Fish && who == Who.Child)
                {
                    Say(who, FishWords);
                }
                return;
            }
            Ball hit = balls.Find(o => o != b && o.Rest && (o.X - b.X) * (o.X - b.X) + (o.Y - b.Y) * (o.Y - b.Y) < 0.16 * (o.Size + b.Size) * (o.Size + b.Size) * large * large);
            // topi qe bie drejt poshte vendoset siper, ai qe vjen anash e rrezon
            if (hit != null && Math.Abs(b.SpeedX) > 200 * unit)
            {
                Knock(hit, b);
                Shatter(b);
                return;
            }
        }
        if (scene == Scene.Snow && travels && stun <= 0 && b.X < traveller + 184 * large && b.X > traveller + 120 * large && b.Y > floor - 100 * large)
        {
            Shatter(b); // makina e bores
            return;
        }
        // i shkrin dielli, dhe pas disa minutash zhduken vete
        b.Size -= dt * (sun > 0.5 ? 6 : b.Age > 420 ? 1.5 : 0);
        if (b.Size < 6 || b.X < -r || b.X > width + r)
        {
            balls.Remove(b);
            return;
        }
        Ball on;
        double bed = Bed(b, out on);
        if (b.Rest && b.Y > bed - 3 * unit)
        {
            b.Y = bed;
            b.On = on;
            if (on != null)
            {
                b.X += (on.X - b.X) * Math.Min(1, 8 * dt); // rregullohet ne mes
            }
            return;
        }
        b.Rest = false;
        b.SpeedY += 1500 * unit * dt;
        b.X += b.SpeedX * dt;
        b.Y += b.SpeedY * dt;
        b.Turn += b.SpeedX * dt / r;
        bed = Bed(b, out on);
        if (b.Y < bed)
        {
            return;
        }
        if (scene != Scene.Snow || b.SpeedY > (on != null && Math.Abs(b.SpeedX) < 90 * unit ? 950 : 640) * unit)
        {
            Shatter(b);
            return;
        }
        b.Y = bed;
        b.SpeedY = 0;
        b.SpeedX = on != null ? 0 : b.SpeedX * Math.Exp(-3.5 * dt);
        if (Math.Abs(b.SpeedX) < 14 * unit)
        {
            b.SpeedX = 0;
            b.Rest = true;
            b.On = on;
            if (on != null)
            {
                Puff(b.X, b.Y + r, 7, 0xFFFFFF, 0.6);
                // topi i trete eshte koka e nje dordoleci te ri
                b.Face = on.On != null;
                on.Face = false; // koka eshte gjithmone topi me i larte
                wave = b.Face ? 2 : wave;
            }
        }
    }

    void Shatter(Ball b)
    {
        balls.Remove(b);
        double r = b.Size / 2 * large;
        if (scene != Scene.Snow)
        {
            Scatter(b, r);
            return;
        }
        int many = 10 + (int)(b.Size * 0.7);
        for (int i = 0; i < many; i++)
        {
            Throw(b.X + Between(-1, 1) * r, b.Y + Between(-1, 1) * r, Between(-170, 170) + 0.25 * b.SpeedX / unit, -Between(20, 230), Between(1.6, 4.6), 0xFFFFFF, 1.1);
        }
        if (b.Y > floor - 170 * large)
        {
            Drop(Math.PI * r * r * 0.45, b.X, Math.Max(16 * large, r * 1.5));
        }
    }

    /// <summary>Topi i stineve te tjera hapet ne gjethe, pika, petale ose drita.</summary>
    void Scatter(Ball b, double r)
    {
        if (scene == Scene.Fireflies)
        {
            Sparkle(b.X, b.Y, 6 + (int)(b.Size / 5), 110);
            return;
        }
        if (scene == Scene.Rain)
        {
            ripples.Add(new Ripple { X = b.X, Strong = 8 });
            if (b.Fish)
            {
                fish.Add(new Fish { X = b.X, Deep = Between(0, 1), Speed = 90, Way = b.SpeedX < 0 ? -1 : 1, Color = b.Color });
            }
        }
        int many = scene == Scene.Leaves ? 8 + (int)(b.Size * 0.5) : 16 + (int)(b.Size * 0.6);
        for (int i = 0; i < many; i++)
        {
            int before = extra.Count, color = scene == Scene.Leaves ? LeafColors[random.Next(LeafColors.Length)] : scene == Scene.Petals ? PetalColors[random.Next(PetalColors.Length)] : 0xBFE0FF;
            Throw(b.X + Between(-1, 1) * r, b.Y + Between(-1, 1) * r, Between(-190, 190) + 0.25 * b.SpeedX / unit, -Between(30, 260), scene == Scene.Leaves ? Between(9, 16) : Between(1.8, 4.4), color, scene == Scene.Leaves ? 6 : 1.2);
            if (scene == Scene.Leaves && extra.Count > before)
            {
                Thing leaf = extra[before];
                leaf.Written = true;
                extra[before] = leaf;
            }
        }
    }

    /// <summary>Dordoleci e shkund boren.</summary>
    void ShakeOff(double much)
    {
        for (int i = 0; i < 26 * much; i++)
        {
            Throw(Snowman + Between(-34, 34) * large, floor - Between(60, 150) * large, Between(-120, 120), -Between(20, 140), Between(1.6, 4), 0xFFFFFF);
        }
        cover = 0;
    }

    void PaintBall(double x, double y, double size, double turned, float clear)
    {
        int half = (int)Math.Round(size / 2), turn = (int)Math.Floor((turned / (2 * Math.PI) * 20 % 20 + 20) % 20);
        if (scene == Scene.Fireflies)
        {
            Shine(x, y, size * 1.1 * large, 0xE1FF6E, clear);
            Shine(x, y, size * 0.45 * large, 0xFFFFE0, clear);
            return;
        }
        Sprite ball = Piece(half * 20 + turn, () => scene == Scene.Snow ? Figure.Snowball(half * 2, turn * Math.PI / 10, large)
            : scene == Scene.Rain ? Figure.WaterDrop(half * 2, large) : Figure.Clump(half * 2, turn * Math.PI / 10, scene == Scene.Leaves ? LeafColors : PetalColors, large));
        Put(ball, (int)(x - ball.Width / 2.0), (int)(y - ball.Height / 2.0), clear);
    }

    void PaintBalls(float clear)
    {
        foreach (Ball b in balls)
        {
            if (b.Fish)
            {
                PaintFish(b.X, b.Y, b.Color, time * 4, b.SpeedX < 0, 1.5, clear);
                continue;
            }
            PaintBall(b.X, b.Y, b.Size, b.Turn, clear);
            if (b.Face)
            {
                int size = (int)Math.Round(b.Size);
                Sprite face = Piece(5000 + size, () => Figure.SnowFace(size, large));
                Put(face, (int)(b.X - face.Width / 2.0), (int)(b.Y - face.Height / 2.0), clear);
            }
        }
        if (held != null && held.Fish)
        {
            PaintFish(held.X, held.Y, held.Color, time * 4, moveX < 0, 1.5, clear);
        }
        else if (held != null)
        {
            PaintBall(held.X, held.Y, held.Size, held.Turn, clear);
        }
    }

    // ---- skenat e tjera

    /// <summary>Gjethet qe prek miu fluturojne dhe bien me tej, ku mblidhen serish.</summary>
    void SweepLeaves()
    {
        double rush = Rush;
        if (!mouse || rush < 40 * unit || mouseY < stripTop && lastY < stripTop)
        {
            return;
        }
        double r = 15 * large, far = Math.Sqrt((mouseX - lastX) * (mouseX - lastX) + (mouseY - lastY) * (mouseY - lastY));
        int steps = Math.Max(1, Math.Min(80, (int)(far / (r / 2))));
        for (int i = 1; i <= steps; i++)
        {
            double x = lastX + (mouseX - lastX) * i / steps, y = lastY + (mouseY - lastY) * i / steps;
            int from = Math.Max(0, (int)(x - r)), to = Math.Min(width, (int)(x + r));
            if (to <= from || y < Bottom(x) - r || y > floor)
            {
                continue;
            }
            bool any = false;
            for (int k = from; k < to; k++)
            {
                any |= heap[k] > 0;
                if (random.NextDouble() < heap[k] / (17 * large * large))
                {
                    int before = extra.Count;
                    Throw(k, floor - heap[k], Math.Max(-420, Math.Min(420, moveX / unit * Between(0.15, 0.5))) + Between(-60, 60), -Between(90, 260) - Math.Min(140, rush / unit * 0.12), Between(9, 16), LeafColors[random.Next(LeafColors.Length)], 6);
                    if (extra.Count > before)
                    {
                        Thing leaf = extra[before];
                        leaf.Written = true; // bie perseri ne toke
                        extra[before] = leaf;
                    }
                }
            }
            if (any)
            {
                Clear(from, to);
            }
        }
    }

    void Splash(bool press)
    {
        if (!mouse || level < 0.05 || mouseY < Bottom(mouseX) - 8 * large || mouseY > floor)
        {
            swum = 0;
            return;
        }
        swum += Math.Abs(mouseX - lastX) + Math.Abs(mouseY - lastY);
        if (!press && swum < 24 * large)
        {
            return;
        }
        double strong = press ? 9 : Math.Min(6, 1.5 + Rush / unit / 160);
        swum = 0;
        if (ripples.Count >= 10)
        {
            ripples.RemoveAt(0);
        }
        ripples.Add(new Ripple { X = mouseX, Strong = strong });
        for (int i = 0; i < strong * (press ? 3 : 1); i++)
        {
            double side = Between(-1, 1);
            Throw(mouseX + side * 10 * large, Bottom(mouseX), side * 150 + moveX / unit * 0.15, -Between(40, 60 + 24 * strong), Between(1.2, 3), 0xBFE0FF, 0.9);
        }
    }

    /// <summary>Valet qe la miu, mbi siperfaqen e ujit.</summary>
    void Waves(double dt)
    {
        for (int k = ripples.Count - 1; k >= 0; k--)
        {
            Ripple ring = ripples[k];
            ring.Age += dt;
            if (ring.Age > 2.2)
            {
                ripples.RemoveAt(k);
                continue;
            }
            double front = 120 * ring.Age, strong = ring.Strong * large * Math.Exp(-1.7 * ring.Age) * Math.Min(1, level * 4), reach = (front + 70) * large;
            for (int x = Math.Max(0, (int)(ring.X - reach)); x < Math.Min(width, ring.X + reach); x++)
            {
                double far = Math.Abs(x - ring.X) / large, off = (far - front) / 32;
                heap[x] += (float)(strong * Math.Exp(-off * off) * Math.Cos((far - front) / 8));
            }
        }
    }

    /// <summary>Shtypja mbi kopsht i ujit lulet; kalimi mbi nje lule te rritur e hap.</summary>
    void Pour(bool press)
    {
        pours = down && held == null && (pours || press && mouseY > floor - 260 * large && mouseY < floor);
        if (pours)
        {
            for (int i = 0; i < 2; i++)
            {
                Throw(mouseX + Between(-9, 9) * large, mouseY + 12 * large, Between(-14, 14), Between(20, 70), Between(1.1, 2.1), 0x9AD4FF, 1.4);
            }
        }
        if (!mouse)
        {
            return;
        }
        if (pours && kid && tumble <= 0 && said < 0 && Math.Abs(kidX - mouseX) < 24 * large)
        {
            Strike(Who.Child, 0.2, 1, 0);
        }
        foreach (Flower f in flowers)
        {
            if (Math.Abs(f.X - mouseX) < 26 * large)
            {
                f.Wet |= pours;
                f.Visited |= f.Grown > 0.95 && Math.Abs(floor - f.Tall * large - mouseY) < 30 * large;
            }
        }
    }

    /// <summary>Raketa qe shperthen aty ku u klikua.</summary>
    void Rocket()
    {
        double high = Math.Max(60 * unit, height - mouseY), g = 300 * unit, end = 30 * unit;
        Add(new Thing { X = (float)mouseX, Y = height, SpeedY = -(float)Math.Sqrt(2 * g * high + end * end), Size = 3.2f, Life = 9, Rising = true, Color = FireColors[random.Next(FireColors.Length)] });
    }
}

/// <summary>Dritare e vogel e padukshme nen mi, vetem mbi bore ose lule: shtypja merr topin dhe s'hap drejtkendeshin e zgjedhjes se ikonave.</summary>
sealed class Glove : NativeWindow, IDisposable
{
    const int Side = 64, WM_SETCURSOR = 0x20, WM_MOUSEACTIVATE = 0x21, WM_CONTEXTMENU = 0x7B, WM_LBUTTONDOWN = 0x201, WM_LBUTTONUP = 0x202, WM_RBUTTONUP = 0x205;
    readonly Surface surface = new Surface(Side, Side);
    readonly IntPtr parent, icons, list;
    readonly Accessibility.IAccessible items;
    bool shown;

    public Glove(IntPtr parent, IntPtr icons)
    {
        this.parent = parent;
        this.icons = icons;
        list = Native.FindWindowEx(icons, IntPtr.Zero, "SysListView32", null);
        object found;
        var kind = new Guid("618736E0-3C3D-11CF-810C-00AA00389B71");
        if (list != IntPtr.Zero && Native.AccessibleObjectFromWindow(list, 0xFFFFFFFC, ref kind, out found) == 0)
        {
            items = found as Accessibility.IAccessible;
        }
        CreateHandle(new CreateParams
        {
            Caption = "Dora mbi desktop", Parent = parent, Style = Native.WS_CHILD, Width = Side, Height = Side,
            ExStyle = Native.WS_EX_LAYERED | Native.WS_EX_NOACTIVATE | Native.WS_EX_NOREDIRECTIONBITMAP
        });
        // 1 nga 255: syri s'e sheh, por klikimi e gjen
        var pixels = new int[Side * Side];
        for (int i = 0; i < pixels.Length; i++)
        {
            pixels[i] = 1 << 24;
        }
        surface.Write(pixels, new List<Rectangle> { new Rectangle(0, 0, Side, Side) });
        surface.Show(Handle);
    }

    public bool Shown { get { return shown; } }
    /// <summary>Gjate lojes me shok shtypja e ben desktopin aktiv, qe te punojne shigjetat.</summary>
    public bool Wakes;

    public void Place(Point at)
    {
        Native.RECT whole;
        Native.GetWindowRect(parent, out whole);
        Native.SetWindowPos(Handle, IntPtr.Zero, at.X - whole.Left - Side / 2, at.Y - whole.Top - Side / 2, 0, 0, Native.SWP_NOSIZE | Native.SWP_NOACTIVATE | Native.SWP_SHOWWINDOW);
        shown = true;
    }

    public void Hide()
    {
        if (shown)
        {
            shown = false;
            Native.ShowWindow(Handle, 0);
        }
    }

    /// <summary>A ka ikone ketu; kur s'dihet, thuhet po, qe asnje ikone te mos mbulohet.</summary>
    public bool IconAt(Point at)
    {
        if (items == null)
        {
            return true;
        }
        try
        {
            object hit = items.accHitTest(at.X, at.Y);
            return !(hit is int) || (int)hit != 0;
        }
        catch (Exception)
        {
            return true; // Explorer eshte i zene ose po riniset
        }
    }

    protected override void WndProc(ref Message m)
    {
        switch (m.Msg)
        {
            case WM_SETCURSOR:
                Cursor.Current = Cursors.Hand;
                m.Result = (IntPtr)1;
                return;
            case WM_MOUSEACTIVATE:
                m.Result = (IntPtr)(Wakes ? 1 : 3); // pa ia marre radhen dritares ku po punohet
                return;
            case WM_LBUTTONDOWN:
                Native.SetCapture(Handle);
                return;
            case WM_LBUTTONUP:
                Native.ReleaseCapture();
                return;
            case WM_RBUTTONUP:
                Point at = Cursor.Position;
                Native.PostMessage(icons, WM_CONTEXTMENU, list, (IntPtr)((at.Y & 0xFFFF) << 16 | at.X & 0xFFFF));
                return;
        }
        base.WndProc(ref m);
    }

    public void Dispose()
    {
        DestroyHandle();
        surface.Dispose();
    }
}
