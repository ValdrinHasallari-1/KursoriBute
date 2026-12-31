// Lufta me nje shok ne rrjet: dy anije me top ne shi, dy femije me topa bore, ose dy harketare me shigjeta me ventuze.
// Luhet me mi (terhiq mbrapa e lesho) ose me taste: shigjetat levizin dhe shenjojne, Space gjuan.
//
// Secili e sheh veten majtas dhe shokun djathtas. Fusha eshte 1000 njesi e gjere te te dy, ndaj e njejta gjuajtje bie njesoj
// ne çdo ekran. Goditjen e vendos ai qe goditet: çka sheh ai te anija e vet, ajo vlen.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

public sealed partial class Scenery
{
    const double Arena = 1000, Gravity = 900, Reload = 0.9, Pause = 4.5, Nearest = 120, Farthest = 400;
    const int FullHearts = 5;

    static readonly string[] SunkWords = { "Kapiten, po fundosemi!", "Ma çpove anijen, bre!", "Kovën, shpejt kovën!", "Prit ti tash!" };
    static readonly string[] ChilledWords = { "Ma mbushe jakën me borë!", "Tash e ke luftën!", "Ngriva, bre!", "Prit ti tash!" };
    static readonly string[] ArrowWords = { "Robin Hud e paske veten!", "M'u ngjit në ballë, bre!", "Au, ventuza!", "Prit ti tash!" };
    static readonly string[] MissWords = { "S'më zë dot!", "Kah po gjuan, bre?!", "Afër, por jo!" };

    sealed class Fighter
    {
        public double X = 220, Step, Aim = 45, Pull, Rock, Thrown, Down, Said;
        public bool Moves;
        public int Hearts = FullHearts, Wins;
        public Sprite Label, Bubble;
        public string Written;
    }

    sealed class Shot
    {
        public int Id;
        public bool Mine;
        /// <summary>Nisja ne fushen siç e shoh une; vendi del nga koha, pa gabime qe mblidhen.</summary>
        public double X, Y, SpeedX, SpeedY, Age, Stuck;
    }

    /// <summary>Shoku ne rrjet; null te ekranet ku s'luhet.</summary>
    internal Link Rival;
    Fighter me = new Fighter(), foe = new Fighter();
    readonly List<Shot> shots = new List<Shot>();
    readonly List<Shot> planted = new List<Shot>(); // shigjetat e ngulura ne toke
    bool fighting, pulls, byKeys, loads;
    int met, shotId, weapon, keys; // weapon = çka zgjodhi ai qe ftoi
    double pullX, pullY, load, over, silent, tell, filled;
    Sprite banner;

    bool Ships { get { return scene == Scene.Rain; } }
    bool Bows { get { return scene == Scene.Leaves; } }

    /// <summary>Tastet e shtypura: 1 majtas, 2 djathtas, 4 lart, 8 poshte, 16 Space.</summary>
    public void Keys(int now)
    {
        keys = now;
        if (now != 0 && !byKeys)
        {
            byKeys = true;
            pullX = mouseX;
            pullY = mouseY;
        }
    }

    /// <summary>Shoku e ka desktopin te mbuluar ose lidhja po vonon.</summary>
    bool Away { get { return silent > 1.6; } }

    double Px(double x) { return Home.Left + x * Home.Width / Arena; }

    double Py(double y) { return floor - y * Home.Width / Arena; }

    /// <summary>Qendra e luftetarit ne pika.</summary>
    double Spot(Fighter f) { return Px(f == me ? f.X : Arena - f.X); }

    void Meet()
    {
        me = new Fighter();
        foe = new Fighter();
        shots.Clear();
        planted.Clear();
        pulls = byKeys = loads = false;
        banner = null;
        load = over = tell = filled = 0;
        silent = 0;
    }

    // ---- ecja e lojes

    void Battle(double dt)
    {
        Ground(dt);
        bool here = seen[home];
        silent += dt;
        Packet p;
        while (Rival.Next(out p))
        {
            Hear(p, here);
        }
        if (!here)
        {
            // desktopi yne s'shihet: shoku e merr vesh nga heshtja dhe pret
            shots.Clear();
            pulls = byKeys = loads = false;
            return;
        }
        load = Math.Max(0, load - dt);
        foreach (Fighter f in new[] { me, foe })
        {
            f.Rock = Math.Max(0, f.Rock - dt);
            f.Thrown = Math.Max(0, f.Thrown - dt);
            f.Said -= dt;
            f.Down = f.Hearts == 0 ? Math.Min(1, f.Down + dt / 0.9) : Math.Max(0, f.Down - dt / 0.6);
        }
        if (over > 0 && (over -= dt) <= 0)
        {
            me.Hearts = FullHearts;
            banner = null;
            shots.Clear();
        }
        Steer(dt);
        for (int i = shots.Count - 1; i >= 0; i--)
        {
            if (Fly(shots[i], dt))
            {
                shots.RemoveAt(i);
            }
        }
        planted.ForEach(shot => shot.Stuck -= dt);
        planted.RemoveAll(shot => shot.Stuck <= 0);
        if ((tell -= dt) <= 0)
        {
            tell = 1 / 15.0;
            Rival.Send(new Packet { Kind = Packet.Where, A = (float)me.X, B = (float)me.Aim, C = (float)me.Pull, Hearts = (byte)me.Hearts, Wins = (byte)Math.Min(255, me.Wins), Flags = (byte)weapon });
        }
    }

    /// <summary>Uji ose bora ku luhet; ngrihet ne pak sekonda dhe mbetet.</summary>
    void Ground(double dt)
    {
        if (Ships)
        {
            level = Math.Min(0.85, level + dt / 4);
            Sea(dt);
            return;
        }
        if (Bows)
        {
            return; // gjethet bien vete
        }
        bool first = filled < 1;
        filled = Math.Min(1, filled + dt / 2.5);
        fresh += dt;
        for (int x = 0; x < width; x++)
        {
            // bora qe hodhen topat ulet pak nga pak
            double most = SnowDeep * 0.6 * large * shape[x];
            heap[x] = (float)(first ? most * Ease(filled) : heap[x] > most ? Math.Max(most, heap[x] - 2 * large * dt) : heap[x]);
        }
        if (first || fresh > 1)
        {
            fresh = 0;
            stale.Add(new Rectangle(0, stripTop, width, floor - stripTop));
        }
        if (loose > 0)
        {
            loose -= dt;
            Settle();
        }
    }

    /// <summary>Çka tregon shoku. Numrat kufizohen: nga rrjeti mund te vije çdo gje.</summary>
    void Hear(Packet p, bool here)
    {
        switch (p.Kind)
        {
            case Packet.Where:
                double to = Limit(p.A, Nearest, Farthest);
                foe.Moves = Math.Abs(to - foe.X) > 0.5;
                foe.Step += Math.Abs(to - foe.X) * Home.Width / Arena / large * Math.PI / 28;
                foe.X = Away ? to : foe.X + (to - foe.X) * 0.6;
                foe.Aim = Limit(p.B, -10, 88);
                foe.Pull = Limit(p.C, 0, 1);
                foe.Wins = p.Wins;
                weapon = Rival.Host ? weapon : Math.Min(2, (int)p.Flags);
                Ends(Math.Min(FullHearts, (int)p.Hearts));
                silent = 0;
                break;
            case Packet.Shot:
                foe.Thrown = 0.35;
                if (here && over <= 0 && shots.Count < 24)
                {
                    shots.Add(new Shot { Id = p.Id, X = Arena - Limit(p.A, 0, Arena), Y = Limit(p.B, 0, 400), SpeedX = -Limit(p.C, -1300, 1300), SpeedY = Limit(p.D, -1300, 1300) });
                }
                break;
            case Packet.Hurt:
                Shot mine = shots.Find(shot => shot.Mine && shot.Id == p.Id);
                if (mine != null)
                {
                    shots.Remove(mine);
                }
                Struck(foe, Spot(foe), Py(Limit(p.B, 0, 200)));
                Ends(Math.Min(FullHearts, (int)p.Hearts));
                break;
        }
    }

    /// <summary>Zemrat e shokut; kur mbarojne, raundi eshte yni.</summary>
    void Ends(int hearts)
    {
        bool falls = hearts == 0 && foe.Hearts > 0;
        foe.Hearts = hearts;
        if (!falls || over > 0)
        {
            return;
        }
        over = Pause;
        pulls = false;
        if (me.Hearts > 0)
        {
            me.Wins++;
            banner = Figure.Banner("Fitove!", 0xFFD257, large);
            for (int i = 0; i < 5; i++)
            {
                Sparkle(Spot(me) + Between(-90, 90) * large, floor - Between(60, 160) * large, 5, 90);
            }
        }
    }

    static double Limit(double value, double low, double high) { return Math.Max(low, Math.Min(high, value)); }

    /// <summary>Luftetari ndjek miun poshte ne anen e vet; i shtypur dhe i terhequr mbrapa merr shenje, si llastiku.</summary>
    void Steer(double dt)
    {
        bool press = pressed;
        pressed = false;
        me.Moves = false;
        if (over > 0 || me.Hearts == 0)
        {
            pulls = loads = false;
            me.Pull = 0;
            return;
        }
        if (byKeys && !pulls)
        {
            double off = Math.Abs(mouseX - pullX) + Math.Abs(mouseY - pullY);
            if (keys == 0 && !loads && mouse && (press || off > 60 * unit))
            {
                byKeys = false; // dora u kthye te miu
            }
            else
            {
                Type(dt);
                return;
            }
        }
        if (!mouse)
        {
            pulls = false;
            me.Pull = 0;
            return;
        }
        if (press && load <= 0 && !Away && Mine(mouseX, mouseY))
        {
            pulls = true;
            pullX = mouseX;
            pullY = mouseY;
        }
        if (pulls)
        {
            double dx = pullX - mouseX, dy = mouseY - pullY, far = Math.Sqrt(dx * dx + dy * dy);
            me.Pull = Limit((far - 14 * unit) / (130 * unit), 0, 1);
            if (far > 6 * unit)
            {
                me.Aim = Limit(Math.Atan2(dy, dx) * 180 / Math.PI, -10, 88);
            }
            if (!down)
            {
                pulls = false;
                if (me.Pull > 0.02)
                {
                    Release();
                }
                me.Pull = 0;
            }
            return;
        }
        double to = (mouseX - Home.Left) * Arena / Home.Width;
        if (to < Arena * 0.48 && to > 0 && mouseY > floor - 260 * large)
        {
            to = Limit(to, Nearest, Farthest);
            if (Math.Abs(to - me.X) > 4)
            {
                Go(to - me.X, dt);
            }
        }
    }

    void Go(double way, double dt)
    {
        double step = Math.Min((Ships ? 130 : 190) * dt, Math.Abs(way)), before = me.X;
        me.X = Limit(me.X + Math.Sign(way) * step, Nearest, Farthest);
        me.Moves = me.X != before;
        me.Step += Math.Abs(me.X - before) * Home.Width / Arena / large * Math.PI / 28;
    }

    /// <summary>Majtas e djathtas leviz, lart e poshte shenjon; sa me gjate mbahet Space, aq me larg shkon.</summary>
    void Type(double dt)
    {
        int side = (keys >> 1 & 1) - (keys & 1), up = (keys >> 2 & 1) - (keys >> 3 & 1);
        if (side != 0)
        {
            Go(side * Arena, dt);
        }
        me.Aim = Limit(me.Aim + up * 55 * dt, -10, 88);
        bool space = (keys & 16) != 0;
        if (space && (loads || load <= 0 && !Away))
        {
            loads = true;
            me.Pull = Math.Min(1, me.Pull + dt / 1.3);
        }
        else if (loads)
        {
            loads = false;
            Release();
            me.Pull = 0;
        }
    }

    /// <summary>A eshte miu mbi luftetarin tim.</summary>
    bool Mine(double x, double y)
    {
        return Math.Abs(x - Spot(me)) < (Ships ? 125 : 50) * large && y > floor - 150 * large && y < floor;
    }

    /// <summary>Gryka e topit ose dora, ne pika.</summary>
    PointF Mouth(Fighter f)
    {
        int side = f == me ? 1 : -1;
        double a = f.Aim * Math.PI / 180;
        if (Bows)
        {
            return new PointF((float)(Spot(f) + side * 34 * Math.Cos(a) * large), (float)(Footing(Spot(f)) - (62 + 34 * Math.Sin(a)) * large));
        }
        return Ships ? new PointF((float)(Spot(f) + side * (88 + 30 * Math.Cos(a)) * large), (float)(Keel - (56 + 30 * Math.Sin(a)) * large)) : new PointF((float)(Spot(f) + side * 12 * large), (float)(Footing(Spot(f)) - 92 * large));
    }

    static double Force(double pull) { return 380 + 800 * pull; }

    void Release()
    {
        PointF from = Mouth(me);
        double a = me.Aim * Math.PI / 180, fast = Force(me.Pull);
        var shot = new Shot { Id = ++shotId, Mine = true, X = (from.X - Home.Left) * Arena / Home.Width, Y = (floor - from.Y) * Arena / Home.Width, SpeedX = fast * Math.Cos(a), SpeedY = fast * Math.Sin(a) };
        shots.Add(shot);
        Rival.Send(new Packet { Kind = Packet.Shot, Id = shot.Id, A = (float)shot.X, B = (float)shot.Y, C = (float)shot.SpeedX, D = (float)shot.SpeedY });
        load = Reload;
        me.Thrown = 0.35;
        me.Rock = Ships ? 0.3 : 0;
        if (Ships)
        {
            Puff(from.X, from.Y, 10, 0xE8EDF4, 0.7);
        }
    }

    PointF At(Shot shot, double age)
    {
        return new PointF((float)Px(shot.X + shot.SpeedX * age), (float)Py(shot.Y + shot.SpeedY * age - Gravity * age * age / 2));
    }

    double Radius { get { return (Ships ? 9 : Bows ? 5 : 12) * large; } }

    /// <summary>true kur topi ka mbaruar.</summary>
    bool Fly(Shot shot, double dt)
    {
        if (shot.Stuck > 0)
        {
            // e preku shokun: fjalen e fundit e ka ai; nese ishte larguar, topi vazhdon
            shot.Stuck -= dt;
            return false;
        }
        Fighter aim = shot.Mine ? foe : me;
        for (int i = 0; i < 6; i++)
        {
            shot.Age += dt / 6;
            PointF at = At(shot, shot.Age);
            if (shot.Stuck == 0 && aim.Hearts > 0 && over <= 0 && Touches(aim, at))
            {
                if (shot.Mine)
                {
                    shot.Stuck = 0.35;
                    return false;
                }
                me.Hearts--;
                Struck(me, at.X, at.Y);
                Rival.Send(new Packet { Kind = Packet.Hurt, Id = shot.Id, Hearts = (byte)me.Hearts, B = (float)((floor - at.Y) * Arena / Home.Width) });
                if (me.Hearts == 0)
                {
                    over = Pause;
                    pulls = false;
                    banner = Figure.Banner("Humbe këtë raund", 0xFFFFFF, large);
                }
                return true;
            }
            if (at.Y > Bottom(at.X))
            {
                Lands(aim, at);
                if (Bows)
                {
                    shot.Stuck = 3;
                    planted.Add(shot);
                }
                return true;
            }
        }
        return shot.Age > 8;
    }

    bool Touches(Fighter f, PointF at)
    {
        double dx = (at.X - Spot(f)) * (f == me ? 1 : -1), r = Radius;
        if (Ships)
        {
            // kabina eshte mbrapa dhe me e larte se kuverta
            return Math.Abs(dx) < 112 * large + r && at.Y > Keel - (dx < -10 * large ? 84 : 50) * large - r;
        }
        return Math.Abs(dx) < 18 * large + r && at.Y > Footing(Spot(f)) - 104 * large - r;
    }

    void Struck(Fighter f, double x, double y)
    {
        f.Rock = 1;
        Puff(x, y, 26, Ships ? 0xFFB347 : Bows ? 0xFFD257 : 0xFFFFFF, 1.5);
        Puff(x, y, 12, Ships ? 0x6B4A2E : Bows ? 0xE0392F : 0xDCE8F6, 1.2);
        Speak(f, Ships ? SunkWords : Bows ? ArrowWords : ChilledWords);
    }

    void Lands(Fighter aim, PointF at)
    {
        Puff(at.X, at.Y, Bows ? 4 : 16, Ships ? 0xBFE0FF : Bows ? 0xC8A26A : 0xFFFFFF, Bows ? 0.6 : 1.3);
        if (Ships)
        {
            if (ripples.Count >= 10)
            {
                ripples.RemoveAt(0);
            }
            ripples.Add(new Ripple { X = at.X, Strong = 8 });
        }
        else if (!Bows && at.X > 0 && at.X < width)
        {
            Drop(220 * large * large, at.X, 22 * large);
        }
        if (Math.Abs(at.X - Spot(aim)) < 260 * large && aim.Hearts > 0 && random.Next(3) == 0)
        {
            Speak(aim, MissWords);
        }
    }

    void Speak(Fighter f, string[] from)
    {
        f.Bubble = Figure.Bubble(from[random.Next(from.Length)], large);
        f.Said = 2.4;
    }

    // ---- vizatimi

    void PaintFighters(float clear)
    {
        PaintFighter(foe, clear * (Away ? 0.45f : 1));
        PaintFighter(me, clear);
    }

    void PaintFighter(Fighter f, float clear)
    {
        bool left = f != me;
        int side = left ? -1 : 1;
        double x = Spot(f), feet;
        if (Ships)
        {
            double sink = 120 * large * Ease(f.Down);
            int lean = (int)Limit(Math.Round(1.4 * Math.Sin(time * 1.3 + side) + 6 * f.Rock * Math.Sin(time * 9) + 16 * f.Down), -20, 24);
            Sprite hull = Piece((left ? 8750 : 8650) + lean, () => left ? Figure.Ship(-lean, large, "ILIRIA", 0x9A3B2E, true) : Figure.Ship(lean, large));
            Put(hull, (int)(x - hull.Width / 2.0), (int)(Keel - hull.Height + sink), clear * (float)(1 - f.Down));
            if (f.Down >= 0.5)
            {
                return;
            }
            int angle = (int)Math.Round(f.Aim / 6);
            Sprite gun = Piece((left ? 8900 : 8850) + angle, () => Figure.Cannon(angle * 6, left, large));
            Put(gun, (int)(x + side * 88 * large - gun.Width / 2.0), (int)(Keel - 56 * large - gun.Height / 2.0 + sink), clear);
            x += side * 40 * large;
            feet = Keel - 46 * large + sink;
        }
        else
        {
            feet = Footing(x);
        }
        double down_ = Ships ? 0 : Ease(f.Down);
        var pose = new Stance { Dress = Ships ? 3 : left ? 2 : Bows ? 1 : 0, Left = left, Bend = Bows ? 0 : 20, Step = f.Step, Stride = f.Moves && !Ships ? 1 : 0, Far = 12, Near = Bows ? 90 + f.Aim : f.Pull > 0 ? 150 + 40 * f.Pull : f.Thrown > 0 ? 70 : 10, Lean = -10 * f.Pull, Happy = over > 0 && f.Hearts > 0 };
        if (down_ > 0)
        {
            pose = new Stance { Dress = pose.Dress, Left = left, Bend = 20, Near = 120 * down_, Far = 60 * down_, Dizzy = true, Roll = -side * Math.Round(down_ * 8) / 8 };
        }
        pose = pose.Rounded();
        Sprite child;
        if (!poses.TryGetValue(pose, out child))
        {
            if (poses.Count > 120)
            {
                poses.Clear();
            }
            poses[pose] = child = Figure.Child(pose, large);
        }
        Put(child, (int)(x - Figure.Middle * large), (int)(feet - Figure.Sole * large), clear);
        if (Bows)
        {
            if (f.Down <= 0)
            {
                int angle = (int)Math.Round(f.Aim / 6), drawn = (int)Math.Ceiling(f.Pull * 4);
                bool ready = f != me || load <= 0;
                Sprite bow = Piece(9000 + (left ? 400 : 0) + (ready ? 200 : 0) + (angle + 3) * 5 + drawn, () => Figure.Bow(angle * 6, drawn / 4.0, ready, left, large));
                Put(bow, (int)(x + side * 20 * Math.Cos(angle * Math.PI / 30) * large - bow.Width / 2.0), (int)(feet - (62 + 20 * Math.Sin(angle * Math.PI / 30)) * large - bow.Height / 2.0), clear);
            }
        }
        else if (!Ships && f.Pull > 0)
        {
            PointF hand = Figure.Hand(pose);
            PaintBall(x + hand.X * large, feet - (hand.Y + 6) * large, 20, 0, clear);
        }
    }

    void PaintArrow(Shot shot, float clear)
    {
        PointF at = At(shot, shot.Age);
        int turn = ((int)Math.Round(Math.Atan2(shot.SpeedY - Gravity * shot.Age, shot.SpeedX) * 180 / Math.PI / 5) + 72) % 72;
        Sprite arrow = Piece(9900 + turn, () => Figure.Arrow(turn * 5, large));
        Put(arrow, (int)(at.X - arrow.Width / 2.0), (int)(at.Y - arrow.Height / 2.0), clear);
    }

    /// <summary>Topat, shenja, emrat me zemra dhe fjalet: mbi ujin dhe boren.</summary>
    void PaintBattle(float clear)
    {
        foreach (Shot shot in planted)
        {
            PaintArrow(shot, (float)(clear * Math.Min(1, shot.Stuck)));
        }
        foreach (Shot shot in shots)
        {
            PointF at = At(shot, shot.Age);
            if (Bows)
            {
                PaintArrow(shot, clear);
            }
            else if (Ships)
            {
                Sprite iron = Piece(8990, () => new Sprite(22, 22, large, g => { Sprite.Oval(g, 0x14161C, 11, 11, 19, 19); Sprite.Oval(g, 0x3A3F4A, 10, 10, 13, 13); Sprite.Oval(g, 0x9AA3B2, 8, 8, 5, 4); }));
                Put(iron, (int)(at.X - iron.Width / 2.0), (int)(at.Y - iron.Height / 2.0), clear);
            }
            else
            {
                PaintBall(at.X, at.Y, 24, shot.Age * 9, clear);
            }
        }
        if (pulls && me.Pull > 0.02 || byKeys && load <= 0 && over <= 0 && me.Hearts > 0)
        {
            // fillimi i rruges; fundin duhet ta gjeje dora
            PointF from = Mouth(me);
            double a = me.Aim * Math.PI / 180, fast = Force(me.Pull), scale = Home.Width / Arena;
            for (int i = 1; i <= 9; i++)
            {
                double t = i * 0.055;
                Shine(from.X + fast * Math.Cos(a) * t * scale, from.Y - (fast * Math.Sin(a) * t - Gravity * t * t / 2) * scale, (6.5 - 0.35 * i) * large, 0xFFFFFF, (float)(clear * (0.95 - 0.07 * i)));
            }
        }
        foreach (Fighter f in new[] { foe, me })
        {
            string name = f == me ? "Ti" : Rival.Friend + (Away ? " (larg)" : "");
            string words = name + "|" + f.Hearts + "|" + f.Wins;
            if (f.Written != words)
            {
                f.Written = words;
                f.Label = Figure.Hearts(name, f.Hearts, FullHearts, f.Wins, large);
            }
            double x = Spot(f), top = floor - (Ships ? 196 : 158) * large;
            Put(f.Label, (int)Limit(x - f.Label.Width / 2.0, Home.Left, Home.Right - f.Label.Width), (int)(top - f.Label.Height), clear);
            if (f.Said > 0 && f.Bubble != null)
            {
                Put(f.Bubble, (int)Limit(x - f.Bubble.Width / 2.0, Home.Left + 4, Home.Right - f.Bubble.Width - 4), (int)(top - f.Label.Height - f.Bubble.Height - 4 * large), (float)(clear * Math.Min(1, f.Said * 3)));
            }
        }
        if (over > 0 && banner != null)
        {
            Put(banner, Home.Left + (Home.Width - banner.Width) / 2, (int)(floor - 420 * large), (float)(clear * Math.Min(1, Math.Min(over * 2, (Pause - over) * 4))));
        }
    }
}

static partial class Figure
{
    /// <summary>Topi i anijes, rreth mesit te figures.</summary>
    public static Sprite Cannon(double angle, bool left, double scale)
    {
        return new Sprite(80, 80, scale, g =>
        {
            g.TranslateTransform(40, 40);
            g.ScaleTransform(left ? -1 : 1, 1);
            GraphicsState flat = g.Save();
            g.RotateTransform((float)-angle);
            Sprite.Line(g, 0x1C1F27, 15, -8, 0, 22, 0);
            Sprite.Line(g, 0x3A3F4A, 10, -8, -1, 22, -1);
            Sprite.Line(g, 0x1C1F27, 17, 25, 0, 27, 0);
            g.Restore(flat);
            Sprite.Shape(g, 0x6B4A2E, -14, 3, 10, 3, 14, 12, -18, 12);
            Sprite.Oval(g, 0x2E2119, -10, 11, 9, 9);
            Sprite.Oval(g, 0x2E2119, 7, 11, 9, 9);
        });
    }

    static void Shaft(Graphics g, float tip)
    {
        Sprite.Line(g, 0xC89B5A, 2.6, tip - 44, 0, tip - 4, 0);
        Sprite.Shape(g, 0xE0392F, tip - 48, -5, tip - 36, 0, tip - 48, 5, tip - 44, 0);
        Sprite.Shape(g, 0xE0392F, tip - 6, -2, tip, -6, tip + 1, 0, tip, 6, tip - 6, 2); // ventuza
    }

    /// <summary>Shigjeta me ventuze; maja eshte ne mes te figures.</summary>
    public static Sprite Arrow(double angle, double scale)
    {
        return new Sprite(104, 104, scale, g =>
        {
            g.TranslateTransform(52, 52);
            g.RotateTransform((float)-angle);
            Shaft(g, 0);
        });
    }

    /// <summary>Harku; drawn = sa eshte terhequr korda (0..1), ready = me shigjete.</summary>
    public static Sprite Bow(double angle, double drawn, bool ready, bool left, double scale)
    {
        return new Sprite(120, 120, scale, g =>
        {
            g.TranslateTransform(60, 60);
            g.ScaleTransform(left ? -1 : 1, 1);
            g.RotateTransform((float)-angle);
            float bend = (float)(5 * drawn), cord = (float)(-6 - 20 * drawn);
            using (var wood = new Pen(Color.FromArgb(120, 74, 38), 4.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                g.DrawBezier(wood, -6 - bend, -30 + bend, 12, -18, 12, 18, -6 - bend, 30 - bend);
            }
            Sprite.Line(g, 0xF1EDE2, 1.3, -6 - bend, -30 + bend, cord, 0, -6 - bend, 30 - bend);
            if (ready)
            {
                Shaft(g, cord + 46);
            }
        });
    }

    /// <summary>Emri, zemrat e mbetura dhe raundet e fituara.</summary>
    public static Sprite Hearts(string name, int hearts, int full, int wins, double scale)
    {
        using (var font = new Font("Segoe UI Semibold", 14, GraphicsUnit.Pixel))
        {
            string words = wins == 0 ? name : name + "  ·  " + wins + " fitore";
            SizeF need;
            using (var small = new Bitmap(1, 1))
            using (var g = Graphics.FromImage(small))
            {
                need = g.MeasureString(words, font, 1000, StringFormat.GenericTypographic);
            }
            float wide = Math.Max(need.Width + 24, full * 19 + 20);
            return new Sprite(wide + 2, 48, scale, g =>
            {
                g.TextRenderingHint = TextRenderingHint.AntiAlias;
                using (var back = new SolidBrush(Color.FromArgb(150, 16, 20, 32)))
                using (var shape = new GraphicsPath())
                {
                    shape.AddArc(1, 1, 18, 18, 180, 90);
                    shape.AddArc(wide - 17, 1, 18, 18, 270, 90);
                    shape.AddArc(wide - 17, 29, 18, 18, 0, 90);
                    shape.AddArc(1, 29, 18, 18, 90, 90);
                    shape.CloseFigure();
                    g.FillPath(back, shape);
                }
                g.DrawString(words, font, Brushes.White, (wide + 2 - need.Width) / 2, 4, StringFormat.GenericTypographic);
                for (int i = 0; i < full; i++)
                {
                    float x = (wide + 2) / 2 + (i - (full - 1) / 2f) * 19, y = 34;
                    using (var color = new SolidBrush(i < hearts ? Color.FromArgb(255, 240, 70, 84) : Color.FromArgb(90, 255, 255, 255)))
                    using (var heart = new GraphicsPath())
                    {
                        heart.AddBezier(x, y + 7, x - 11, y - 1, x - 6, y - 9, x, y - 3.5f);
                        heart.AddBezier(x, y - 3.5f, x + 6, y - 9, x + 11, y - 1, x, y + 7);
                        g.FillPath(color, heart);
                    }
                }
            });
        }
    }

    public static Sprite Banner(string words, int color, double scale)
    {
        using (var font = new Font("Segoe UI", 54, FontStyle.Bold, GraphicsUnit.Pixel))
        using (var shape = new GraphicsPath())
        {
            shape.AddString(words, font.FontFamily, (int)FontStyle.Bold, 54, new PointF(0, 0), StringFormat.GenericTypographic);
            RectangleF need = shape.GetBounds();
            return new Sprite(need.Width + 24, need.Height + 24, scale, g =>
            {
                g.TranslateTransform(12 - need.X, 12 - need.Y);
                using (var edge = new Pen(Color.FromArgb(190, 16, 20, 32), 9) { LineJoin = LineJoin.Round })
                using (var ink = new SolidBrush(Color.FromArgb(255, Color.FromArgb(color))))
                {
                    g.DrawPath(edge, shape);
                    g.FillPath(ink, shape);
                }
            });
        }
    }
}
