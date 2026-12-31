// Lufta me shoke ne rrjet (deri ne kater veta), nga larg: anije me top ne shi, femije me topa bore, ose harketare me shigjeta me ventuze.
// Luhet me mi (drejtimi dhe largesia e miut japin shenjen dhe fuqine, klikimi gjuan) ose me taste: shigjetat levizin dhe shenjojne, Space gjuan.
//
// Secili e ka krejt ekranin per vete: te tjeret jane larg, para ose mbrapa tij, pertej buzave, dhe secili shihet vetem kur kamera rreshqet pas topit tone. Topi qe gjuan njeri del nga ekrani i tij
// dhe hyn te tjetri; nje shenje te buza tregon me shigjete ku eshte shoku dhe sa larg. Ekrani eshte 1000 njesi i gjere te te dy,
// ndaj e njejta gjuajtje bie njesoj kudo. Goditjen e vendos ai qe goditet: çka sheh ai te anija e vet, ajo vlen.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Linq;

public sealed partial class Scenery
{
    const double Arena = 1000, Gravity = 900, Reload = 0.9, Pause = 4.5, Nearest = 300, Farthest = 700;
    /// <summary>Vendet jane ne nje rreth me kater ane, nga nje çerek larg njeri-tjetrit: secili ka dike para dhe dike mbrapa, kurre dy bashke, dhe askush
    /// s'bie ne ekranin e tjetrit. 10 njesi = 1 meter.</summary>
    const double Quarter = 1300, Metre = 10;
    /// <summary>Pas kaq sekondash heshtje, kush mungon s'e mban me raundin.</summary>
    const double Gone = 8;
    /// <summary>Sa sekonda mbahet Space deri te fuqia e plote.</summary>
    const double Charge = 3.2;
    const int FullHearts = 5;

    static readonly string[] SunkWords = { "Kapiten, po fundosemi!", "Ma çpove anijen, bre!", "Kovën, shpejt kovën!", "Prit ti tash!" };
    static readonly string[] ChilledWords = { "Ma mbushe jakën me borë!", "Tash e ke luftën!", "Ngriva, bre!", "Prit ti tash!" };
    static readonly string[] ArrowWords = { "Robin Hud e paske veten!", "M'u ngjit në ballë, bre!", "Au, ventuza!", "Prit ti tash!" };
    static readonly string[] MissWords = { "S'më zë dot!", "Kah po gjuan, bre?!", "Afër, por jo!" };

    sealed class Fighter
    {
        public int Seat;
        public string Name = "";
        /// <summary>Sa djathtas ekranit tim eshte i tij (minus = majtas), dhe koha pa lajm prej tij.</summary>
        public double Apart, Silent, Lift;
        /// <summary>Shikon majtas.</summary>
        public bool Left;
        public int Side { get { return Left ? -1 : 1; } }
        public double X = 500, To = 500, Step, Aim = 45, Pull, Rock, Thrown, Down, Said;
        /// <summary>Sa sekonda kane kaluar nga goditja; prej saj del reagimi.</summary>
        public double Hit = 99;
        public bool Moves;
        public int Hearts = FullHearts, Wins;
        public Sprite Label, Bubble;
        public string Written;
    }

    sealed class Shot
    {
        public int Id;
        public bool Mine;
        public Fighter Of; // kush e gjuajti
        /// <summary>Nisja ne fushen siç e shoh une; vendi del nga koha, pa gabime qe mblidhen.</summary>
        public double X, Y, SpeedX, SpeedY, Age, Stuck;
    }

    /// <summary>Shoku ne rrjet; null te ekranet ku s'luhet.</summary>
    internal Link Rival;
    Fighter me = new Fighter();
    readonly List<Fighter> foes = new List<Fighter>(); // me i aferti i pari
    Fighter focus; // te ky shkon kamera
    Fighter by; // kush na goditi i fundit
    readonly List<Shot> shots = new List<Shot>();
    readonly List<Shot> planted = new List<Shot>(); // shigjetat e ngulura ne toke
    bool fighting, pulls, byKeys, loads, wants; // pulls = shenjon miu, wants = u klikua para se te mbushej arma
    int met, shotId, fired, weapon, keys, crew = -1, bout; // weapon = çka zgjodhi ai qe ftoi
    double pullX, pullY, load, over, tell, filled, shown;
    Sprite banner, range, hint;
    string ranged, hinted;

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
            me.Pull = 0;
        }
    }

    /// <summary>E ka desktopin te mbuluar ose lidhja po vonon.</summary>
    static bool Away(Fighter f) { return f.Silent > 1.6; }

    /// <summary>S'ka kend te gjuhet tani.</summary>
    bool Alone { get { return !foes.Exists(f => f.Hearts > 0 && !Away(f)); } }

    /// <summary>I njejti lojtar ka te njejten ngjyre ne çdo ekran.</summary>
    static readonly int[] Tints = { 0x6DB4FF, 0xFF9250, 0x7ED86E, 0xC3A2FF }, Hulls = { 0x1F5FA8, 0x9A3B2E, 0x2E7D4F, 0x6B3FA0 }, Dresses = { 0, 2, 1, 4 };
    static readonly string[] Boats = { "TEUTA", "ILIRIA", "DARDANA", "ARBËRIA" };

    double Px(double x) { return Home.Left + x * Home.Width / Arena; }

    double Py(double y) { return floor - y * Home.Width / Arena; }

    /// <summary>Qendra e luftetarit ne pika.</summary>
    double Spot(Fighter f) { return Px(f == me ? f.X : f.Apart + f.X); }

    /// <summary>Sa larg jemi; te dy shohin te njejtin numer.</summary>
    int Metres(Fighter f) { return (int)Math.Round(Math.Abs(f.Apart + f.X - me.X) / Metre); }

    /// <summary>A bie ne ekranin ku luhet; pertej tij jane shoku dhe, ndoshta, nje ekran tjeter imi.</summary>
    bool Inside(double x) { return x >= Home.Left && x < Home.Right; }

    void Meet()
    {
        coming = null;
        me = new Fighter();
        foes.Clear();
        focus = by = null;
        news.Clear();
        crew = -1;
        bout = 0;
        shown = 0;
        shots.Clear();
        planted.Clear();
        pulls = byKeys = loads = wants = false;
        fired = 0;
        banner = null;
        load = over = tell = filled = 0;
        Settled();
    }

    // ---- ecja e lojes

    void Battle(double dt)
    {
        Ground(dt);
        bool here = seen[home];
        Gather();
        foes.ForEach(f => f.Silent += dt);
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
            coming = null;
            Settled();
            return;
        }
        load = Math.Max(0, load - dt);
        foreach (Fighter f in foes.Concat(new[] { me }))
        {
            f.Rock = Math.Max(0, f.Rock - dt);
            f.Thrown = Math.Max(0, f.Thrown - dt);
            f.Said -= dt;
            f.Hit += dt;
            f.Down = f.Hearts == 0 ? Math.Min(1, f.Down + dt / 0.9) : Math.Max(0, f.Down - dt / 0.6);
        }
        shown -= dt;
        news.ForEach(line => line.Age += dt);
        news.RemoveAll(line => line.Age > 6);
        if (over > 0 && (over -= dt) <= 0)
        {
            Fresh(bout + 1);
        }
        Judge();
        // vendi i shokut vjen 15 here ne sekonde; mes dy lajmeve ecen pa kercime
        foreach (Fighter f in foes)
        {
            double on = (f.To - f.X) * (1 - Math.Exp(-14 * dt));
            f.Moves = Math.Abs(f.To - f.X) > 1;
            f.X += on;
            f.Step += Math.Abs(on) * Home.Width / Arena / large * Math.PI / 28;
        }
        foes.Sort((a, b) => Math.Abs(a.Apart + a.X - me.X).CompareTo(Math.Abs(b.Apart + b.X - me.X)));
        Steer(dt);
        for (int i = shots.Count - 1; i >= 0; i--)
        {
            if (Fly(shots[i], dt))
            {
                shots.RemoveAt(i);
            }
        }
        React(me, dt);
        foes.ForEach(f => React(f, dt));
        Stack(dt);
        Follow(dt);
        Watch();
        planted.ForEach(shot => shot.Stuck -= dt);
        planted.RemoveAll(shot => shot.Stuck <= 0);
        if ((tell -= dt) <= 0)
        {
            tell = 1 / 15.0;
            Rival.Send(new Packet { Kind = Packet.Where, A = (float)me.X, B = (float)me.Aim, C = (float)me.Pull, Hearts = (byte)me.Hearts, Wins = (byte)Math.Min(255, me.Wins), Flags = (byte)(weapon | (me.Left ? 4 : 0)), Round = (ushort)bout });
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
        Fighter f = foes.Find(other => other.Seat == p.From);
        if (f == null)
        {
            return;
        }
        switch (p.Kind)
        {
            case Packet.Where:
                double to = Limit(p.A, Nearest, Farthest);
                f.To = to;
                f.X = Away(f) ? to : f.X;
                f.Aim = Limit(p.B, -10, 88);
                f.Left = (p.Flags & 4) != 0;
                f.Pull = Limit(p.C, 0, 1);
                f.Wins = p.Wins;
                weapon = p.From == 0 ? Math.Min(2, p.Flags & 3) : weapon;
                if (p.Round > bout)
                {
                    Fresh(p.Round); // tjetri e nisi raundin pak para nesh, ose sapo hyme
                }
                f.Hearts = p.Round == bout ? Math.Min(FullHearts, (int)p.Hearts) : f.Hearts;
                f.Silent = 0;
                break;
            case Packet.Shot:
                if (here && over <= 0 && shots.Count < 40)
                {
                    f.Thrown = 0.35;
                    shots.Add(new Shot { Of = f, Id = p.Id, X = f.Apart + Limit(p.A, 0, Arena), Y = Limit(p.B, 0, 400), SpeedX = Limit(p.C, -1700, 1700), SpeedY = Limit(p.D, -1700, 1700) });
                }
                break;
            case Packet.Hurt:
                Fighter from = p.To == me.Seat ? me : foes.Find(other => other.Seat == p.To);
                if (from == null || from == f)
                {
                    return;
                }
                Shot shot = shots.Find(one => one.Of == from && one.Id == p.Id);
                if (shot != null)
                {
                    PointF at = At(shot, shot.Age);
                    if (view != 0 && shot.Mine)
                    {
                        Blast(at.X, at.Y);
                    }
                    shots.Remove(shot);
                }
                f.Rock = 1;
                f.Hit = 0;
                Speak(f, Ships ? SunkWords : Bows ? ArrowWords : ChilledWords);
                f.Hearts = p.Round == bout ? Math.Min(FullHearts, (int)p.Hearts) : f.Hearts;
                if (shot != null && tail == shot)
                {
                    focus = f;
                    linger = 2.6; // te shihet edhe reagimi
                }
                Report(from, f, p.Hearts == 0);
                break;
        }
    }

    // ---- dhoma dhe raundet

    /// <summary>Kush hyri e kush doli. Largesia del nga vendet e te dyve: kush e ka tjetrin para, ai e ka mbrapa.</summary>
    void Gather()
    {
        int now = Rival.Changes;
        if (now == crew)
        {
            return;
        }
        bool first = crew < 0;
        crew = now;
        string[] names = Rival.Crew;
        me.Seat = Rival.Seat;
        me.Name = names[me.Seat] ?? "";
        foreach (Fighter f in foes.FindAll(f => names[f.Seat] != f.Name))
        {
            foes.Remove(f);
            shots.RemoveAll(shot => shot.Of == f);
            focus = focus == f ? null : focus;
            Tell(new[] { f.Name, " doli" }, f.Seat, -1, false);
        }
        for (int i = 0; i < names.Length; i++)
        {
            if (names[i] != null && i != me.Seat && !foes.Exists(f => f.Seat == i))
            {
                foes.Add(new Fighter { Seat = i, Name = names[i], Apart = Gap(me.Seat, i) });
                if (!first)
                {
                    Tell(new[] { names[i], " hyri në lojë" }, i, -1, false);
                }
            }
        }
    }

    /// <summary>Rruga me e shkurter ne rreth; ata perballe jane njesoj larg nga te dy anet, ndaj ana e tyre eshte e caktuar.</summary>
    static double Gap(int from, int to)
    {
        int way = (to - from + 4) % 4;
        return Quarter * (way == 1 ? 1 : way == 3 ? -1 : from < to ? -2 : 2);
    }

    /// <summary>Raundi mbaron kur mbetet nje i vetem ne kembe.</summary>
    void Judge()
    {
        if (over > 0 || foes.Count == 0 || me.Hearts > 0 && !foes.Exists(f => f.Hearts == 0))
        {
            return;
        }
        List<Fighter> up = foes.FindAll(f => f.Hearts > 0 && f.Silent < Gone);
        if (me.Hearts > 0)
        {
            up.Add(me);
        }
        if (up.Count > 1)
        {
            return;
        }
        over = Pause;
        pulls = false;
        if (up.Contains(me))
        {
            me.Wins++;
            linger = 2.6; // te shihet si bie
            Shout("Fitove!", 0xFFD257);
            for (int i = 0; i < 5; i++)
            {
                Sparkle(Spot(me) + Between(-90, 90) * large, floor - Between(60, 160) * large, 5, 90);
            }
        }
        else if (up.Count == 1)
        {
            Tell(new[] { up[0].Name, " fitoi raundin" }, up[0].Seat, -1, false);
            if (me.Hit > 0.5)
            {
                Shout("Fitoi " + up[0].Name, Tints[up[0].Seat]); // kur sapo na rrezuan, mbetet emri i atij qe na rrezoi
            }
        }
    }

    void Fresh(int next)
    {
        bout = next;
        over = 0;
        me.Hearts = FullHearts;
        foes.ForEach(f => f.Hearts = FullHearts);
        shots.Clear();
        shown = 0;
        by = null;
    }

    void Shout(string words, int color)
    {
        banner = Figure.Banner(words, color, large * Math.Min(1, 18.0 / words.Length));
        shown = Pause;
    }

    /// <summary>Lajmet lart: kush ke goditi. Ngjyra e emrit eshte ajo e lojtarit.</summary>
    sealed class Line
    {
        public Sprite Picture;
        public double Age;
    }

    readonly List<Line> news = new List<Line>();

    /// <summary>Fjala e pare merr ngjyren e vendit one, e treta te vendit two.</summary>
    void Tell(string[] words, int one, int two, bool grave)
    {
        var colors = new int[words.Length];
        for (int i = 0; i < words.Length; i++)
        {
            colors[i] = i == 0 && one >= 0 ? Tints[one] : i == 2 && two >= 0 ? Tints[two] : 0xFFFFFF;
        }
        news.Add(new Line { Picture = Figure.News(words, colors, grave, large) });
        if (news.Count > 5)
        {
            news.RemoveAt(0);
        }
    }

    void Report(Fighter from, Fighter to, bool down)
    {
        if (to == me)
        {
            Tell(new[] { from.Name, down ? " të rrëzoi" : " të goditi" }, from.Seat, -1, down);
        }
        else if (from == me)
        {
            Tell(new[] { "", down ? "E rrëzove " : "E godite ", to.Name }, -1, to.Seat, down);
        }
        else
        {
            Tell(new[] { from.Name, down ? " e rrëzoi " : " e goditi ", to.Name }, from.Seat, to.Seat, down);
        }
    }

    static double Limit(double value, double low, double high) { return Math.Max(low, Math.Min(high, value)); }

    /// <summary>Shigjeta shkon nga miu; sa me larg luftetarit eshte miu, aq me fort. Klikimi gjuan. Poshte, afer tokes, luftetari ndjek miun.</summary>
    void Steer(double dt)
    {
        bool press = pressed;
        pressed = false;
        me.Moves = false;
        if (over > 0 || me.Hearts == 0)
        {
            pulls = loads = wants = false;
            me.Pull = 0;
            return;
        }
        if (byKeys)
        {
            double off = Math.Abs(mouseX - pullX) + Math.Abs(mouseY - pullY);
            if (keys != 0 || loads || !mouse || !press && off <= 60 * unit)
            {
                pulls = wants = false;
                Type(dt);
                return;
            }
            byKeys = press = false; // dora u kthye te miu
        }
        pulls = mouse;
        if (!mouse)
        {
            wants = false;
            me.Pull = 0;
            return;
        }
        if (Math.Abs(mouseX - Spot(me)) > 14 * large)
        {
            me.Left = mouseX < Spot(me); // kthehet nga miu
        }
        PointF hand = Pivot();
        double aside = (mouseX - hand.X) * me.Side, up = hand.Y - mouseY, far = Math.Sqrt(aside * aside + up * up);
        bool walks = mouseX > Px(Nearest - 60) && mouseX < Px(Farthest + 60) && up < 60 * large; // poshte ku mund te ecet; shenja mbetet si ishte
        if (!walks && far > 30 * large)
        {
            me.Aim = aside < 0 ? (up > 0 ? 88 : -10) : Limit(Math.Atan2(up, aside) * 180 / Math.PI, up < 0 ? -10 : 0, 88);
            me.Pull = Limit((far - 70 * large) / Math.Min(Home.Width * 0.42, Home.Height * 0.75), 0, 1);
        }
        wants = press || wants && down;
        if (wants && Math.Abs(camera) > 40 * large)
        {
            wants = false;
            Back(); // klikimi e kthen kameren te luftetari
        }
        if (wants && load <= 0 && !Alone)
        {
            wants = false;
            Release();
        }
        double to = (mouseX - Home.Left) * Arena / Home.Width;
        if (walks)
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

    /// <summary>Majtas e djathtas leviz dhe kthehet, lart e poshte shenjon; sa me gjate mbahet Space, aq me larg shkon.</summary>
    void Type(double dt)
    {
        int side = (keys >> 1 & 1) - (keys & 1), up = (keys >> 2 & 1) - (keys >> 3 & 1);
        if (side != 0)
        {
            Back();
            me.Left = side < 0;
            Go(side * Arena, dt);
        }
        me.Aim = Limit(me.Aim + up * 55 * dt, -10, 88);
        bool space = (keys & 16) != 0;
        if (space && (loads || load <= 0 && !Alone))
        {
            loads = true;
            me.Pull = Math.Min(1, me.Pull + dt / Charge);
        }
        else if (loads)
        {
            loads = false;
            Release();
            me.Pull = 0;
        }
    }

    /// <summary>Boshti rreth te cilit kthehet arma, ne pika.</summary>
    PointF Pivot()
    {
        double x = Spot(me);
        return Ships ? new PointF((float)(x + me.Side * 88 * large), (float)(Keel - 56 * large)) : new PointF((float)(x + me.Side * (Bows ? 0 : 12) * large), (float)(Stands(x) - (Bows ? 62 : 92) * large));
    }

    /// <summary>Gryka e topit, maja e harkut ose dora, ne pika.</summary>
    PointF Mouth()
    {
        PointF at = Pivot();
        double a = me.Aim * Math.PI / 180, far = (Ships ? 30 : Bows ? 34 : 0) * large;
        return new PointF((float)(at.X + me.Side * far * Math.Cos(a)), (float)(at.Y - far * Math.Sin(a)));
    }

    static double Force(double pull) { return 380 + 1300 * pull; }

    /// <summary>Topi siç do te nisej tani.</summary>
    Shot Aimed()
    {
        PointF from = Mouth();
        double a = me.Aim * Math.PI / 180, fast = Force(me.Pull);
        return new Shot { Mine = true, Of = me, X = (from.X - Home.Left) * Arena / Home.Width, Y = (floor - from.Y) * Arena / Home.Width, SpeedX = me.Side * fast * Math.Cos(a), SpeedY = fast * Math.Sin(a) };
    }

    /// <summary>Sa metra larg meje bie topi. A e gjen shokun, kjo s'tregohet askund: ate e vlereson lojtari.</summary>
    int Reach(Shot shot)
    {
        double age = 0;
        PointF at = At(shot, 0);
        while (age < 8 && at.Y <= Soil(at.X))
        {
            at = At(shot, age += 0.01);
        }
        return (int)Math.Round(Math.Abs(at.X - Spot(me)) * Arena / Home.Width / Metre);
    }

    void Release()
    {
        Shot shot = Aimed();
        shot.Id = ++shotId;
        shots.Add(shot);
        fired++;
        tail = shot;
        focus = null;
        spot = 0;
        hurry = false;
        Rival.Send(new Packet { Kind = Packet.Shot, Id = shot.Id, A = (float)shot.X, B = (float)shot.Y, C = (float)shot.SpeedX, D = (float)shot.SpeedY });
        load = Reload;
        me.Thrown = 0.35;
        me.Rock = Ships ? 0.3 : 0;
        if (Ships)
        {
            PointF from = Mouth();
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
        for (int i = 0; i < 6; i++)
        {
            shot.Age += dt / 6;
            PointF at = At(shot, shot.Age);
            if (shot.Mine && shot.Stuck == 0 && over <= 0 && foes.Exists(f => f.Hearts > 0 && !Away(f) && Touches(f, at)))
            {
                shot.Stuck = 0.35;
                return false;
            }
            if (!shot.Mine && me.Hearts > 0 && over <= 0 && Touches(me, at))
            {
                me.Hearts--;
                Struck(at.X, at.Y);
                Rival.Send(new Packet { Kind = Packet.Hurt, Id = shot.Id, Hearts = (byte)me.Hearts, To = (byte)shot.Of.Seat, Round = (ushort)bout });
                by = shot.Of;
                Report(by, me, me.Hearts == 0);
                if (me.Hearts == 0)
                {
                    pulls = false;
                    Shout("Të rrëzoi " + by.Name, Tints[by.Seat]);
                }
                return true;
            }
            if (at.Y > Soil(at.X))
            {
                Lands(shot, at);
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

    /// <summary>spare = sa me thelle se buza duhet te hyje.</summary>
    bool Touches(Fighter f, PointF at, double spare = 0)
    {
        double dx = (at.X - Spot(f)) * f.Side, r = Radius - spare;
        if (Ships)
        {
            // kabina eshte mbrapa dhe me e larte se kuverta
            return Math.Abs(dx) < 112 * large + r && at.Y > Keel - (dx < -10 * large ? 84 : 50) * large - r;
        }
        return Math.Abs(dx) < 28 * large + r && at.Y > Stands(Spot(f)) - 104 * large - r;
    }

    void Blast(double x, double y)
    {
        Puff(x, y, 26, Ships ? 0xFFB347 : Bows ? 0xFFD257 : 0xFFFFFF, 1.5);
        Puff(x, y, 12, Ships ? 0x6B4A2E : Bows ? 0xE0392F : 0xDCE8F6, 1.2);
    }

    void Struck(double x, double y)
    {
        me.Rock = 1;
        me.Hit = 0;
        Blast(x, y);
        Speak(me, Ships ? SunkWords : Bows ? ArrowWords : ChilledWords);
    }

    void Lands(Shot shot, PointF at)
    {
        Fighter near = shot.Mine ? Nearby(at.X, Math.Sign(shot.SpeedX)) : null;
        if (near != null && near.Hearts > 0 && over <= 0)
        {
            focus = near;
            // edhe pa e pare vendin, shenja e tij tregon sa ka gabuar gjuajtja
            int off = (int)Math.Round((at.X - Spot(near)) * Math.Sign(shot.SpeedX) * Arena / Home.Width / Metre);
            Speak(near, off == 0 ? "Për pak!" : (off < 0 ? "Shkurt " : "Gjatë ") + Math.Abs(off) + " m");
        }
        if (!Inside(at.X) && !(view != 0 && Inside(at.X - view)))
        {
            return;
        }
        Puff(at.X, at.Y, Bows ? 4 : 16, Ships ? 0xBFE0FF : Bows ? 0xC8A26A : 0xFFFFFF, Bows ? 0.6 : 1.3);
        if (Ships)
        {
            if (ripples.Count >= 10)
            {
                ripples.RemoveAt(0);
            }
            ripples.Add(new Ripple { X = Column(at.X), Strong = 8 });
        }
        else if (!Bows && Inside(at.X))
        {
            Drop(220 * large * large, at.X, 22 * large);
        }
        if (!shot.Mine && Math.Abs(at.X - Spot(me)) < 260 * large && me.Hearts > 0 && random.Next(3) == 0)
        {
            Speak(me, MissWords);
        }
    }

    /// <summary>Kundershtari me i afert me kete vend ne anen ku u gjuajt; te rrezuarit vetem kur s'ka tjeter.</summary>
    Fighter Nearby(double x, int way)
    {
        return foes.Where(f => f.Apart * way > 0).OrderBy(f => (f.Hearts > 0 ? 0 : 1e6) + Math.Abs(Spot(f) - x)).FirstOrDefault();
    }

    void Speak(Fighter f, params string[] from)
    {
        f.Bubble = Figure.Bubble(from[random.Next(from.Length)], large);
        f.Said = 2.4;
    }

    // ---- reagimi pas goditjes

    /// <summary>Bora: rrezohet deri te Lies, ngrihet deri te Rises. Harku: shigjeta rri ne balle deri te Plucks. Pastaj te gjithe nervozohen deri te Calms.</summary>
    const double Falls = 0.3, Lies = 0.95, Rises = 1.35, Plucks = 1.3, Calms = 3;

    /// <summary>Reagimi eshte vetem pamje: kush leviz ose gjuan, e nderpret, qe goditja te mos ia marre radhen.</summary>
    void React(Fighter f, double dt)
    {
        if (f.Hit > Calms)
        {
            return;
        }
        double before = f.Hit - dt;
        if (!Ships && (f.Moves || f.Thrown > 0.3))
        {
            f.Hit = Math.Max(f.Hit, Bows ? Plucks : Lies);
        }
        if (f != me && view == 0)
        {
            return;
        }
        int side = f.Side;
        if (Bows && before < Plucks && f.Hit >= Plucks && f.Hearts > 0)
        {
            Puff(Spot(f) + side * 14 * large, Stands(Spot(f)) - 80 * large, 6, 0xE0392F, 0.8);
        }
        if (Ships && f.Hit < 2.2 && random.NextDouble() < dt * 22)
        {
            // tym nga vendi i goditur
            extra.Add(new Thing { X = (float)(Spot(f) - side * Between(20, 60) * large), Y = (float)(Keel - 70 * large), SpeedX = (float)(-side * Between(4, 30) * unit), SpeedY = (float)(-Between(45, 90) * unit), Size = Between(12, 24), Life = Between(0.8, 1.5), Rising = true, Color = random.Next(3) == 0 ? 0x3E424C : 0x7A808C, Depth = 1, Phase = Between(0, 6.28) });
        }
    }

    /// <summary>Poza gjate reagimit; busy = duart s'mbajne arme.</summary>
    Stance Moody(Fighter f, Stance pose, out double hop, out bool busy)
    {
        double hit = f.Hit;
        hop = 0;
        busy = false;
        if (Ships ? hit < 0.45 : Bows ? hit < Plucks : hit < Lies)
        {
            pose.Dizzy = true;
            pose.Happy = false;
        }
        if (Ships && hit < 0.45)
        {
            pose.Near = pose.Far = 165;
            hop = 12 * Math.Sin(Math.PI * hit / 0.45);
            return pose;
        }
        if (Bows && hit < Plucks)
        {
            // lekundet me shigjeten ne balle, pastaj e kap dhe e shkul
            busy = true;
            pose.Near = hit < 0.75 ? 40 + 25 * Math.Sin(time * 13) : 150;
            pose.Far = 40 - 25 * Math.Sin(time * 13);
            pose.Bend = 20;
            pose.Lean = hit < 0.75 ? -16 * Math.Cos(hit * 9) : -8;
            return pose;
        }
        if (!Ships && !Bows && hit < Rises)
        {
            double lying = hit < Falls ? Ease(hit / Falls) : hit < Lies ? 1 : 1 - Ease((hit - Lies) / (Rises - Lies));
            busy = true;
            return new Stance { Dress = pose.Dress, Left = pose.Left, Bend = 20, Near = 120 * lying, Far = 60 * lying, Dizzy = hit < Lies, Angry = hit >= Lies, Roll = -lying };
        }
        // tund grushtin dhe kercen ne vend
        pose.Angry = true;
        pose.Happy = false;
        hop = f.Moves ? 0 : 6 * Math.Abs(Math.Sin(time * 11));
        pose.Far = 30 + 20 * Math.Sin(time * 22);
        if (!Bows)
        {
            pose.Near = 150 + 24 * Math.Sin(time * 22);
        }
        return pose;
    }

    /// <summary>Rreth kokes: yje kur eshte i hutuar, avull dhe shenja e kuqe kur eshte nervoz, shigjeta ne balle.</summary>
    void PaintMood(Stance pose, double x, double feet, float clear)
    {
        PointF crown = Figure.Crown(pose);
        double hx = x + crown.X * large, hy = feet - crown.Y * large;
        int side = pose.Left ? -1 : 1;
        if (pose.Dizzy)
        {
            if (Bows)
            {
                int wag = (int)Math.Round(3 * Math.Sin(time * 30)), turn = ((pose.Left ? 0 : 36) + wag + 72) % 72;
                Sprite arrow = Piece(9900 + turn, () => Figure.Arrow(turn * 5, large));
                Put(arrow, (int)(hx + side * 15 * large - arrow.Width / 2.0), (int)(hy - 3 * large - arrow.Height / 2.0), clear);
            }
            for (int i = 0; i < 3; i++)
            {
                double at = time * 5 + i * 2 * Math.PI / 3;
                Shine(hx + 21 * Math.Cos(at) * large, hy - (24 + 6 * Math.Sin(at)) * large, 7 * large, 0xFFD257, clear);
            }
        }
        else if (pose.Angry)
        {
            double rise = time * 1.9 % 1;
            foreach (int way in new[] { -1, 1 })
            {
                Shine(hx + way * (17 + 15 * rise) * large, hy - (8 + 17 * rise) * large, (8 + 6 * rise) * large, 0xF4F7FF, (float)(clear * (1 - rise)));
            }
            int beat = Math.Sin(time * 12) > 0 ? 1 : 0;
            Sprite vein = Piece(30010 + beat, () => Figure.Vein(large * (beat == 1 ? 0.95 : 0.75)));
            Put(vein, (int)(hx - side * 17 * large - vein.Width / 2.0), (int)(hy - 20 * large - vein.Height / 2.0), clear);
        }
    }

    // ---- paralajmerimi

    Shot coming; // topi i shokut qe bie i pari
    double falls; // ku e prek token
    bool strikes; // na ze nese rrime ku jemi
    int dodge; // nga te levizim: -1 majtas, 1 djathtas
    Sprite alert;
    string alerted;

    void Watch()
    {
        coming = null;
        strikes = false;
        dodge = 0;
        double first = 99;
        foreach (Shot shot in shots)
        {
            if (shot.Mine || over > 0 || me.Hearts == 0)
            {
                continue;
            }
            double end, left = Lasts(shot, out end);
            bool zaps = Zaps(shot);
            if (!zaps && !Inside(end))
            {
                continue; // eshte per dike tjeter dhe s'bie as ne ekranin tim
            }
            // ai qe na ze ka perparesi
            if (zaps && !strikes || zaps == strikes && left < first)
            {
                coming = shot;
                first = left;
                falls = end;
                strikes = zaps;
            }
        }
        if (!strikes)
        {
            return;
        }
        double was = me.X;
        for (int step = 15; step <= 285 && dodge == 0; step += 15)
        {
            foreach (int side in new[] { -1, 1 })
            {
                me.X = was + side * step;
                if (dodge == 0 && me.X >= Nearest && me.X <= Farthest && !shots.Exists(shot => !shot.Mine && Zaps(shot)))
                {
                    dodge = side;
                }
            }
        }
        me.X = was;
    }

    /// <summary>Sa sekonda i mbeten topit deri ne toke, dhe ku bie.</summary>
    double Lasts(Shot shot, out double end)
    {
        double age = shot.Age;
        PointF at = At(shot, age);
        while (age < 8 && at.Y <= Soil(at.X))
        {
            at = At(shot, age += 0.02);
        }
        end = at.X;
        return age - shot.Age;
    }

    /// <summary>A na ze topi po te rrime ketu; pak me gjere se vete goditja, qe kush e degjon paralajmerimin te mos preket ne buze.</summary>
    bool Zaps(Shot shot)
    {
        PointF at = At(shot, shot.Age);
        for (double age = shot.Age; age < 8 && at.Y <= Soil(at.X); at = At(shot, age += 0.01))
        {
            if (Touches(me, at, -16 * large))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>Shenja ne toke ku bie topi: e kuqe kur na ze, e verdhe kur jo.</summary>
    void PaintFalls(float clear)
    {
        if (coming == null)
        {
            return;
        }
        double beat = 0.5 + 0.5 * Math.Sin(time * 14), ground = Soil(falls);
        int color = strikes ? 0xFF4B3E : 0xFFC246;
        if (Inside(falls - view))
        {
            Shine(falls, ground, (30 + 10 * beat) * large, color, clear * 0.9f);
            Sprite down = Piece(strikes ? 30001 : 30002, () => Figure.Pointer(-90, 46, color, large));
            Put(down, (int)(falls - down.Width / 2.0), (int)(ground - (84 + 8 * beat) * large - down.Height / 2.0), clear);
        }
    }

    /// <summary>Fjalet e paralajmerimit mbi luftetarin; kur kamera eshte larg, ne mes te ekranit.</summary>
    void PaintAlert(float clear)
    {
        if (coming == null)
        {
            // pas goditjes: kush ishte; i rrezuar: çfare pritet
            bool down = me.Hearts == 0 && over <= 0;
            if (by == null || !down && me.Hit > 2.6 || over > 0)
            {
                return;
            }
            string told = down ? "Të rrëzoi " + by.Name + ". Prit raundin tjetër" : "Të goditi " + by.Name;
            if (alerted != told)
            {
                alerted = told;
                alert = Figure.News(new[] { down ? "Të rrëzoi " : "Të goditi ", by.Name, down ? ". Prit raundin tjetër" : "" }, new[] { 0xFFFFFF, Tints[by.Seat], 0xFFFFFF }, true, large);
            }
            PutAlert(clear);
            return;
        }
        bool away = Math.Abs(view) > 160 * large;
        int way = away ? -Math.Sign(view) : dodge;
        string who = coming.Of.Name, words = !strikes ? who + " gjuajti, s'të zë" : away ? "Kujdes nga " + who + (byKeys ? "! Shtyp ← ose →" : "! Kliko e kthehu") : "Kujdes nga " + who + (dodge < 0 ? "! Lëviz majtas" : dodge > 0 ? "! Lëviz djathtas" : "!");
        if (alerted != words)
        {
            alerted = words;
            alert = Figure.Alert(words, strikes ? way : 0, strikes ? 0xC62F25 : 0x8A5A00, large);
        }
        PutAlert((float)(clear * (strikes ? 0.82 + 0.18 * Math.Sin(time * 14) : 0.9)));
    }

    void PutAlert(float clear)
    {
        // kur kamera eshte larg rri ne mes, qe te mos i mbuloje shenjat te buzat
        double x = Limit((Math.Abs(view) > 160 * large ? Home.Left + Home.Width / 2.0 : Spot(me) - view) - alert.Width / 2.0, Home.Left + 10 * large, Home.Right - alert.Width - 10 * large);
        Put(alert, (int)x, (int)(floor - (Ships ? 330 : 292) * large - alert.Height), clear);
    }

    // ---- kamera

    /// <summary>Sa pika djathtas (minus = majtas) shikon kamera; view = e njejta per kuadrin qe vizatohet, lens = per figuren qe po vendoset.</summary>
    double camera, glide, spot, linger, rest; // rest = sa rri ende te vendi ku ra topi
    int view, lens;
    bool hurry; // e ktheu dora, jo koha
    Shot tail; // topi qe ndiqet
    int[] columns; // per çdo kolone te ekranit, kolona e tokes qe duket aty

    void Settled()
    {
        camera = glide = spot = linger = rest = 0;
        tail = null;
    }

    void Back()
    {
        hurry = true;
        tail = null;
        linger = 0;
    }

    /// <summary>Ndjek topin tone deri ku bie; kur ka gabuar shkon edhe te shoku, qe te shihet sa. Pastaj kthehet.
    /// Topat e shokut s'e levizin: per ta ka paralajmerim, dhe kthehet vetem kur e kerkon dora.</summary>
    void Follow(double dt)
    {
        linger -= dt;
        double middle = Home.Left + Home.Width / 2.0, there = focus == null ? spot : Spot(focus) - middle - 0.12 * Home.Width * Math.Sign(focus.Apart);
        if (tail != null)
        {
            if (!shots.Contains(tail))
            {
                tail = null;
                bool missed = Math.Abs(there - spot) > 0.15 * Home.Width;
                rest = missed ? 0.45 : 9;
                linger = Math.Max(linger, missed ? 2.1 : 1.2);
            }
            else if (tail.Stuck <= 0)
            {
                // vetem perpara, dhe jo shume pertej me te largetit
                int way = tail.SpeedX < 0 ? -1 : 1;
                double far = Math.Abs(spot), most = foes.Count == 0 ? 0 : foes.Max(f => Math.Abs(Spot(f) - middle)) + 0.15 * Home.Width;
                spot = way * Limit((At(tail, tail.Age).X - middle) * way - 0.05 * Home.Width, far, Math.Max(far, most));
            }
        }
        else if ((rest -= dt) <= 0 && linger > 0)
        {
            spot = there;
        }
        if (loads || me.Hearts == 0)
        {
            Back();
        }
        // suste pa lekundje: niset dhe ndalet bute, njesoj ne çdo ritem
        double goal = tail != null || linger > 0 ? spot : 0, quick = goal != 0 ? 7 : hurry ? 10 : 5.5, off = camera - goal, push = (glide + quick * off) * dt, fade = Math.Exp(-quick * dt);
        glide = (glide - quick * push) * fade;
        double was = camera;
        camera = goal + (off + push) * fade;
        if (goal == 0 && (Math.Abs(camera) < 0.5 || camera * was < 0))
        {
            if (was != 0)
            {
                extra.RemoveAll(it => !Inside(it.X)); // çka mbeti te shoku s'duhet te dale te ekrani ngjitur
            }
            camera = glide = 0;
            hurry = false;
        }
    }

    /// <summary>Kolona e tokes per nje vend te fushes; pertej buzave tona toka eshte pasqyrimi i sones, qe te mos kete prerje.</summary>
    int Column(double x)
    {
        int at = ((int)Math.Floor(x) - Home.Left) % (2 * Home.Width);
        at = at < 0 ? at + 2 * Home.Width : at;
        return Home.Left + (at < Home.Width ? at : 2 * Home.Width - 1 - at);
    }

    double Soil(double x) { return floor - heap[Column(x)]; }

    double Stands(double x) { return floor - 0.7 * heap[Column(x)]; }

    /// <summary>Para çdo kuadri: ku shikon kamera. true kur toka duhet vendosur prape.</summary>
    bool Look()
    {
        int now = fighting ? (int)Math.Round(camera) : 0;
        if (now == view)
        {
            return false;
        }
        view = now;
        if (columns == null)
        {
            columns = new int[width];
        }
        for (int x = 0; x < width; x++)
        {
            columns[x] = x >= Home.Left && x < Home.Right ? Column(x + view) : x;
        }
        return true;
    }

    /// <summary>Çka bie nga qielli rreshqet bashke me kameren, e largeta me pak; ç'del majtas hyn djathtas.</summary>
    void Drift(ref Thing it)
    {
        double room = 40 * large, wide = Home.Width + 2 * room, at = it.X - Home.Left + room;
        if (at >= 0 && at < wide)
        {
            at = (at - view * (0.45 + 0.55 * it.Depth)) % wide;
            it.X = (float)(Home.Left - room + (at < 0 ? at + wide : at));
        }
    }

    // ---- vizatimi

    void PaintFighters(float clear)
    {
        if (view != 0)
        {
            // te tjeret shihen vetem kur kamera shkon pas topit; me i largeti vizatohet i pari
            for (int i = foes.Count - 1; i >= 0; i--)
            {
                PaintFighter(foes[i], clear * (Away(foes[i]) ? 0.45f : 1));
            }
        }
        PaintFighter(me, clear);
    }

    void PaintFighter(Fighter f, float clear)
    {
        bool left = f.Left;
        int side = f.Side;
        double pull = f != me || load <= 0 ? f.Pull : 0;
        double x = Spot(f), feet;
        if (Ships)
        {
            double sink = 120 * large * Ease(f.Down);
            int lean = (int)Limit(Math.Round(1.4 * Math.Sin(time * 1.3 + f.Seat) + 6 * f.Rock * Math.Sin(time * 9) + 16 * f.Down), -20, 24);
            Sprite hull = Piece(41000 + f.Seat * 200 + (left ? 100 : 0) + lean + 40, () => Figure.Ship(left ? -lean : lean, large, Boats[f.Seat], Hulls[f.Seat], left));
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
            feet = Stands(x);
        }
        double down_ = Ships ? 0 : Ease(f.Down);
        var pose = new Stance { Dress = Ships ? 3 : Dresses[f.Seat], Left = left, Bend = Bows ? 0 : 20, Step = f.Step, Stride = f.Moves && !Ships ? 1 : 0, Far = 12, Near = Bows ? 90 + f.Aim : f.Thrown > 0 ? 70 : pull > 0 ? 150 + 40 * pull : 10, Lean = -10 * pull, Happy = over > 0 && f.Hearts > 0 };
        double hop = 0;
        bool busy = false, moody = f.Hit < Calms && f.Hearts > 0 && f.Down <= 0;
        if (moody)
        {
            pose = Moody(f, pose, out hop, out busy);
        }
        if (down_ > 0)
        {
            pose = new Stance { Dress = pose.Dress, Left = left, Bend = 20, Near = 120 * down_, Far = 60 * down_, Dizzy = true, Roll = -Math.Round(down_ * 8) / 8 };
        }
        pose = pose.Rounded();
        feet -= hop * large;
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
        if (moody)
        {
            PaintMood(pose, x, feet, clear);
        }
        if (busy)
        {
            return;
        }
        if (Bows)
        {
            if (f.Down <= 0)
            {
                int angle = (int)Math.Round(f.Aim / 6), drawn = (int)Math.Ceiling(pull * 4);
                bool ready = f != me || load <= 0;
                Sprite bow = Piece(9000 + (left ? 400 : 0) + (ready ? 200 : 0) + (angle + 3) * 5 + drawn, () => Figure.Bow(angle * 6, drawn / 4.0, ready, left, large));
                Put(bow, (int)(x + side * 20 * Math.Cos(angle * Math.PI / 30) * large - bow.Width / 2.0), (int)(feet - (62 + 20 * Math.Sin(angle * Math.PI / 30)) * large - bow.Height / 2.0), clear);
            }
        }
        else if (!Ships && pull > 0)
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

    /// <summary>Topat, shenja, emri im me zemra, shenja e shokut dhe fjalet: mbi ujin dhe boren.</summary>
    void PaintBattle(float clear)
    {
        foreach (Shot shot in planted)
        {
            if (Inside(At(shot, shot.Age).X - view))
            {
                PaintArrow(shot, (float)(clear * Math.Min(1, shot.Stuck)));
            }
        }
        foreach (Shot shot in shots)
        {
            PointF at = At(shot, shot.Age);
            if (!Inside(at.X - view))
            {
                continue; // eshte rruges mes dy ekraneve
            }
            if (!shot.Mine)
            {
                Shine(at.X, at.Y, 34 * large, 0xFF4B3E, clear * 0.95f);
            }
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
        PaintFalls(clear);
        if (over <= 0 && me.Hearts > 0 && !Alone)
        {
            PaintAim((float)(clear * (load > 0 ? 0.4 : 1) * Math.Max(0, 1 - Math.Abs(view) / (160 * large))));
        }
        Name(me, foes.Count > 1 ? "Ti · " + me.Name : "Ti", 0);
        Hint();
        Tag(me, Spot(me), floor - (Ships ? 196 : 158) * large, clear);
        // te tjeret jane jashte ekranit: shenjat e tyre rrine te buza nga ana e tyre dhe u shkojne mbi koke kur kamera i gjen
        lens = 0;
        for (int i = foes.Count - 1; i >= 0; i--)
        {
            Fighter f = foes[i];
            double found = Found(f), edge, at = Spot(f) - view;
            int way = Way(f);
            Name(f, f.Name + (Away(f) ? " (mungon)" : ""), found > 0 || f.Hearts == 0 ? 0 : way * Metres(f));
            edge = 8 * large + f.Label.Width / 2.0;
            Tag(f, (way > 0 ? Math.Min(Home.Right - edge, at) : Math.Max(Home.Left + edge, at)) + 5 * large * f.Rock * Math.Sin(time * 40), floor - ((250 + f.Lift) * (1 - found) + (Ships ? 196 : 158) * found) * large, clear * (Away(f) || f.Hearts == 0 ? 0.5f : 1));
        }
        for (int i = 0; i < news.Count; i++)
        {
            Line line = news[news.Count - 1 - i];
            Put(line.Picture, Home.Left + (Home.Width - line.Picture.Width) / 2, (int)(floor - (560 + 40 * i) * large), (float)(clear * Math.Min(1, Math.Min(line.Age * 6, (6 - line.Age) * 2))));
        }
        PaintAlert(clear);
        if (shown > 0 && banner != null)
        {
            Put(banner, Home.Left + (Home.Width - banner.Width) / 2, (int)(floor - 480 * large), (float)(clear * Math.Min(1, Math.Min(shown * 2, (Pause - shown) * 4))));
        }
    }

    /// <summary>Shigjeta e shenjes; gjate shenjimit edhe rruga dhe sa larg bie. Ngjyra s'ndryshon kurre: do te thoshte se kur te gjuhet.</summary>
    void PaintAim(float clear)
    {
        bool charging = pulls || loads;
        PointF from = Mouth();
        if (charging)
        {
            Shot shot = Aimed();
            string words = Reach(shot) + " m";
            for (int i = 1; i < 60; i++)
            {
                PointF at = At(shot, i * 0.055);
                if (at.Y > Soil(at.X) || !Inside(at.X))
                {
                    break;
                }
                Shine(at.X, at.Y, Math.Max(3.5, 6.5 - 0.1 * i) * large, 0xFFFFFF, clear * 0.9f);
            }
            if (ranged != words)
            {
                ranged = words;
                range = Figure.Banner(words, 0xFFFFFF, large * 0.5);
            }
        }
        int angle = (int)Math.Round(me.Aim / 3), strong = (int)Math.Round(me.Pull * 10);
        bool left = me.Left;
        Sprite arrow = Piece(20000 + (left ? 2000 : 0) + (angle + 5) * 20 + strong, () => Figure.Pointer(left ? 180 - angle * 3 : angle * 3, 62 + 7 * strong, 0xFFD257, large));
        Put(arrow, (int)(from.X - arrow.Width / 2.0), (int)(from.Y - arrow.Height / 2.0), clear);
        if (charging)
        {
            double a = me.Aim * Math.PI / 180, far = (62 + 7 * strong + 24) * large;
            Put(range, (int)(from.X + me.Side * (far * Math.Cos(a) + 6 * large) - (left ? range.Width : 0)), (int)(from.Y - far * Math.Sin(a) - range.Height / 2.0), clear);
        }
    }

    /// <summary>Deri te gjuajtja e dyte, fjalet mbi luftetarin tregojne si luhet.</summary>
    void Hint()
    {
        if (fired >= 2 || coming != null || over > 0 || me.Hearts == 0 || Alone || me.Said > 0 && me.Bubble != hint)
        {
            return;
        }
        string words = time % 7 < 2 ? foes[0].Name + " është " + Metres(foes[0]) + (foes[0].Apart < 0 ? " m majtas" : " m djathtas") : loads ? "Lëshoje kur mendon se arrin" : byKeys ? "Shëno me ↑ ↓, pastaj mbaje shtypur Space"
            : time % 7 < 4.5 ? "Miun më larg meje = më fort" : "Numri tregon ku bie topi. Kliko për të gjuajtur";
        if (hinted != words)
        {
            hinted = words;
            hint = Figure.Bubble(words, large);
        }
        me.Bubble = hint;
        me.Said = 0.4;
    }

    /// <summary>0 = shenja te buza, 1 = mbi koken e tij, sepse kamera e sheh.</summary>
    double Found(Fighter f) { return Limit((Home.Width / 2.0 - 98 * large - Math.Abs(Spot(f) - view - Home.Left - Home.Width / 2.0)) / (120 * large), 0, 1); }

    /// <summary>Ne cilen ane te asaj qe sheh kamera eshte: 1 djathtas, -1 majtas.</summary>
    int Way(Fighter f) { return Spot(f) - view < Home.Left + Home.Width / 2.0 ? -1 : 1; }

    /// <summary>Vendet e shenjave te buza: me i aferti poshte; kush flet merr me shume vend.</summary>
    void Stack(double dt)
    {
        foreach (int way in new[] { -1, 1 })
        {
            double at = 0;
            foreach (Fighter f in foes)
            {
                if (Way(f) == way)
                {
                    f.Lift += (at - f.Lift) * (1 - Math.Exp(-10 * dt));
                    at += Found(f) > 0.5 ? 0 : f.Said > 0 && f.Bubble != null ? 106 : 56;
                }
            }
        }
    }

    /// <summary>Emri me zemra; metres = sa larg eshte (minus = majtas), 0 per veten.</summary>
    void Name(Fighter f, string name, int metres)
    {
        string words = name + "|" + f.Hearts + "|" + f.Wins + "|" + metres;
        if (f.Written != words)
        {
            f.Written = words;
            f.Label = Figure.Hearts(name, f.Hearts, FullHearts, f.Wins, metres, Tints[f.Seat], large);
        }
    }

    /// <summary>Emri dhe, mbi te, çka thuhet.</summary>
    void Tag(Fighter f, double x, double top, float clear)
    {
        Put(f.Label, (int)Limit(x - f.Label.Width / 2.0, Home.Left, Home.Right - f.Label.Width), (int)(top - f.Label.Height), clear);
        if (f.Said > 0 && f.Bubble != null)
        {
            Put(f.Bubble, (int)Limit(x - f.Bubble.Width / 2.0, Home.Left + 4, Home.Right - f.Bubble.Width - 4), (int)(top - f.Label.Height - f.Bubble.Height - 4 * large), (float)(clear * Math.Min(1, f.Said * 3)));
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

    /// <summary>Nje rresht lajmi; çdo pjese ka ngjyren e vet, grave = dikush ra.</summary>
    public static Sprite News(string[] words, int[] colors, bool grave, double scale)
    {
        using (var font = new Font("Segoe UI Semibold", 17, GraphicsUnit.Pixel))
        {
            var format = new StringFormat(StringFormat.GenericTypographic) { FormatFlags = StringFormatFlags.MeasureTrailingSpaces };
            var wide = new float[words.Length];
            float all = 32;
            using (var probe = new Bitmap(1, 1))
            using (var g = Graphics.FromImage(probe))
            {
                for (int i = 0; i < words.Length; i++)
                {
                    all += wide[i] = words[i].Length == 0 ? 0 : g.MeasureString(words[i], font, 1000, format).Width;
                }
            }
            return new Sprite(all + 2, 36, scale, g =>
            {
                g.TextRenderingHint = TextRenderingHint.AntiAlias;
                using (var back = new SolidBrush(grave ? Color.FromArgb(225, 120, 24, 22) : Color.FromArgb(175, 16, 20, 32)))
                using (var shape = new GraphicsPath())
                {
                    shape.AddArc(1, 1, 22, 22, 180, 90);
                    shape.AddArc(all - 22, 1, 22, 22, 270, 90);
                    shape.AddArc(all - 22, 11, 22, 22, 0, 90);
                    shape.AddArc(1, 11, 22, 22, 90, 90);
                    shape.CloseFigure();
                    g.FillPath(back, shape);
                }
                float at = 16;
                for (int i = 0; i < words.Length; i++)
                {
                    using (var ink = new SolidBrush(Color.FromArgb(255, Color.FromArgb(colors[i]))))
                    {
                        g.DrawString(words[i], font, ink, at, 5, format);
                    }
                    at += wide[i];
                }
            });
        }
    }

    /// <summary>Paralajmerimi: trekendeshi me pikeçuditje, fjalet dhe shigjeta nga duhet shkuar (-1, 0 ose 1).</summary>
    public static Sprite Alert(string words, int way, int color, double scale)
    {
        using (var font = new Font("Segoe UI Semibold", 17, GraphicsUnit.Pixel))
        {
            float wide;
            using (var probe = new Bitmap(1, 1))
            using (var g = Graphics.FromImage(probe))
            {
                wide = g.MeasureString(words, font, 1000, StringFormat.GenericTypographic).Width;
            }
            float left = way < 0 ? 44 : 14, all = left + 32 + wide + (way > 0 ? 44 : 16);
            return new Sprite(all + 4, 44, scale, g =>
            {
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                using (var shape = new GraphicsPath())
                {
                    shape.AddArc(2, 2, 24, 24, 180, 90);
                    shape.AddArc(all - 24, 2, 24, 24, 270, 90);
                    shape.AddArc(all - 24, 16, 24, 24, 0, 90);
                    shape.AddArc(2, 16, 24, 24, 90, 90);
                    shape.CloseFigure();
                    using (var fill = new SolidBrush(Color.FromArgb(color >> 16 & 255, color >> 8 & 255, color & 255)))
                    using (var rim = new Pen(Color.FromArgb(230, 255, 255, 255), 1.6f))
                    {
                        g.FillPath(fill, shape);
                        g.DrawPath(rim, shape);
                    }
                }
                Sprite.Shape(g, 0xFFD94A, left + 12, 9, left + 24, 31, left, 31);
                Sprite.Line(g, 0x14161C, 2.6, left + 12, 16, left + 12, 23);
                Sprite.Oval(g, 0x14161C, left + 12, 27.4, 2.8, 2.8);
                g.DrawString(words, font, Brushes.White, left + 32, 9, StringFormat.GenericTypographic);
                if (way != 0)
                {
                    float tip = way < 0 ? 12 : all - 10, tail = tip - way * 24;
                    Sprite.Line(g, 0xFFFFFF, 4.5, tail, 21, tip - way * 9, 21);
                    Sprite.Shape(g, 0xFFFFFF, tip, 21, tip - way * 11, 12, tip - way * 11, 30);
                }
            });
        }
    }

    /// <summary>Shigjeta e shenjes; nis nga mesi i figures.</summary>
    public static Sprite Pointer(double angle, float tall, int color, double scale)
    {
        return new Sprite(330, 330, scale, g =>
        {
            g.TranslateTransform(165, 165);
            g.RotateTransform((float)-angle);
            Sprite.Line(g, 0x14161C, 11, 16, 0, tall, 0);
            Sprite.Shape(g, 0x14161C, tall - 5, -18, tall + 27, 0, tall - 5, 18);
            Sprite.Line(g, color, 6, 16, 0, tall, 0);
            Sprite.Shape(g, color, tall, -11, tall + 19, 0, tall, 11);
        });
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

    /// <summary>Emri, zemrat e mbetura dhe raundet e fituara; per shokun edhe shigjeta drejt tij me largesine ne metra.</summary>
    public static Sprite Hearts(string name, int hearts, int full, int wins, int metres, int tint, double scale)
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
            float plain = Math.Max(need.Width + 24, full * 19 + 20), wide = plain + (metres != 0 ? 74 : 0), start = metres < 0 ? 74 : 0;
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
                using (var ink = new SolidBrush(Color.FromArgb(255, Color.FromArgb(tint))))
                {
                    g.DrawString(words, font, ink, start + (plain + 2 - need.Width) / 2, 4, StringFormat.GenericTypographic);
                }
                for (int i = 0; i < full; i++)
                {
                    float x = start + (plain + 2) / 2 + (i - (full - 1) / 2f) * 19, y = 34;
                    using (var color = new SolidBrush(i < hearts ? Color.FromArgb(255, 240, 70, 84) : Color.FromArgb(90, 255, 255, 255)))
                    using (var heart = new GraphicsPath())
                    {
                        heart.AddBezier(x, y + 7, x - 11, y - 1, x - 6, y - 9, x, y - 3.5f);
                        heart.AddBezier(x, y - 3.5f, x + 6, y - 9, x + 11, y - 1, x, y + 7);
                        g.FillPath(color, heart);
                    }
                }
                if (metres != 0)
                {
                    string far = Math.Abs(metres) + " m";
                    int way = Math.Sign(metres);
                    float middle = way < 0 ? 42 : plain + 34;
                    Sprite.Line(g, 0xFFD257, 4, middle - way * 20, 14, middle + way * 12, 14);
                    Sprite.Shape(g, 0xFFD257, middle + way * 9, 5, middle + way * 24, 14, middle + way * 9, 23);
                    g.DrawString(far, font, Brushes.White, middle - g.MeasureString(far, font, 1000, StringFormat.GenericTypographic).Width / 2, 25, StringFormat.GenericTypographic);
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
