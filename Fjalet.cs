// Kush goditet ne desktop: rrezimi, prishja e dordolecit dhe fjalet qe thone.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

public sealed partial class Scenery
{
    enum Who { Nobody, Child, Snowman, Traveller, Butterfly, Stack, Ship }

    static readonly string[] ChildWords =
    {
        "Qysh, bre?!", "Ku po m'gjuan, o burrë?", "Auuu, koka ime!", "Prit se ta kthej unë!", "Nanëëë, po m'gjuajnë!", "A je në vete, bre?", "Kadalë, o shoki!", "S'dhemb hiç... pak, po.",
        "Ik, se i tregoj babit!", "Hajde n'shesh, po deshe!", "Pse mu, bre, pse mu?", "Ouu, sa gjuan ky!"
    };
    static readonly string[] SnowWords = { "Ma mbushe jakën me borë!", "Ngriva, bre!", "Tash e ke luftën!" };
    static readonly string[] LeafWords = { "Sapo i mblodha, bre!", "M'u bë koka dru!", "Merre grabujën ti!" };
    static readonly string[] RainWords = { "U bëra qull!", "Për çka e kam çadrën?!", "Peshk jam unë, a?" };
    static readonly string[] PetalWords = { "S'jam lule, bre!", "Mos m'ujit, jam rritur!", "Aman, kapela e re!" };
    static readonly string[] LightWords = { "Kush e ndezi dritën?", "M'i trembe xixëllonjat!", "S'po shoh hiç, bre!" };
    static readonly string[] SnowmanWords = { "Hunda! Ku ma çove hundën?", "Te unë e gjete trimërinë?", "Ftohtë kam edhe vetë, bre!", "Unë s'luaj, unë vetëm rri.", "Kujdes kapelën, o njeri!", "Mos, se po shkrihem!", "Duart i kam shkopinj, s'ta kthej dot!" };
    static readonly string[] LastWords = { "Lamtumirë, o popull!", "Qe, u prisha krejt!", "M'i mblidhni copat!", "Thuajini nanës se isha trim!", "Prapë prej fillimit..." };
    static readonly string[] AngryWords = { "Kush ma prishi dordolecin?!", "Dy orë punë, o njeri!", "Prapë prej fillimit, bre!", "Ti e prish, unë e bëj. Mirë!" };
    static readonly string[] PlowWords = { "O, kujdes xhamin!", "Po punoj, bre!", "Lironi rrugën, o njerëz!", "Këtë borë kush e hodhi?!" };
    static readonly string[] HedgehogWords = { "Mos m'prek, se shpoj!", "Në shpinë jo, bre!", "Kadalë, jam i vogël!", "Po kaloja rrugës, vallahi!" };
    static readonly string[] BoatWords = { "Njeri në ujë!", "Kapiten, po fundosemi!", "Jam prej letre, bre!" };
    static readonly string[] ButterflyWords = { "Krahët, bre, krahët!", "Kadalë, jam e brishtë!", "Lërmë të fluturoj!" };

    const double FallTime = 3.2, StunTime = 2.2;
    double tumble, stun, said, harm, angry, stackX, stackY;
    int tumbleWay = 1;
    string words;
    Sprite bubble;
    Who speaker;
    bool breakable; // dordoleci mund te prishet edhe gjate kesaj ngjarjeje

    void ForgetWords()
    {
        tumble = stun = said = harm = angry = 0;
        bubble = null;
        breakable = false;
    }

    /// <summary>Kohet e rrezimit dhe te flluskes; femija pushon nga puna sa eshte pertoke.</summary>
    void Recover(double dt)
    {
        said -= dt;
        stun = Math.Max(0, stun - dt);
        rock = Math.Max(0, rock - dt / 2);
        harm = Math.Max(0, harm - dt / 40);
        if (angry > 0 && (angry -= dt) <= 0)
        {
            Say(Who.Child, AngryWords);
        }
    }

    void Say(Who who, params string[][] from)
    {
        string before = words;
        string[] list = from[random.Next(from.Length)];
        for (int i = 0; i < 5 && (words == before || i == 0); i++)
        {
            words = list[random.Next(list.Length)];
        }
        speaker = who;
        said = 3;
        bubble = Figure.Bubble(words, large);
    }

    string[] SceneWords
    {
        get
        {
            return scene == Scene.Snow ? SnowWords : scene == Scene.Leaves ? LeafWords : scene == Scene.Rain ? RainWords : scene == Scene.Petals ? PetalWords : LightWords;
        }
    }

    double TravellerWidth { get { return (scene == Scene.Snow ? Sprite.PlowWidth : scene == Scene.Rain ? Sprite.BoatWidth : Sprite.HedgehogWidth) * large; } }

    double TravellerHeight { get { return (scene == Scene.Snow ? Sprite.PlowHeight : scene == Scene.Rain ? Sprite.BoatHeight + 22 : Sprite.HedgehogHeight) * large; } }

    /// <summary>Kush eshte ketu; more = sa me gjere te kerkohet.</summary>
    Who At(double x, double y, double more)
    {
        if (!story)
        {
            return Who.Nobody;
        }
        if (kid && Math.Abs(x - kidX) < 17 * large + more && y > Stand - (102 + (tumble > 0 ? -60 : 0)) * large - more)
        {
            return Who.Child;
        }
        if (ship && Math.Abs(x - shipX) < 108 * large + more && y > Keel - 62 * large - more && y < Math.Max(Keel - 20 * large, Bottom(x) + 4 * large))
        {
            return Who.Ship;
        }
        if (travels && x > traveller - more && x < traveller + TravellerWidth + more && y > floor - TravellerHeight - more)
        {
            return Who.Traveller;
        }
        if (scene == Scene.Snow && dress >= 1 && melt <= 0 && Math.Abs(x - Snowman) < 24 * large + more && y > floor - 160 * large - more)
        {
            return Who.Snowman;
        }
        if (scene == Scene.Petals && flowers.Count > 0 && Math.Abs(x - wingX) < 18 * large + more && Math.Abs(y - wingY) < 16 * large + more)
        {
            return Who.Butterfly;
        }
        return Who.Nobody;
    }

    /// <summary>Goditja ose prekja; hard = sa e forte (0 = vetem prekje, 1 = top i zakonshem), way = nga vjen.</summary>
    void Strike(Who who, double hard, double way, double high)
    {
        switch (who)
        {
            case Who.Child:
                if (tumble > 0)
                {
                    return;
                }
                if (random.NextDouble() < 0.35 + 0.5 * hard)
                {
                    tumble = FallTime;
                    tumbleWay = way < 0 ? -1 : 1;
                }
                else
                {
                    laugh = 1.8;
                }
                Say(who, ChildWords, SceneWords);
                break;
            case Who.Snowman:
                ShakeOff(Math.Max(0.4, cover));
                wave = 2;
                harm += hard > 0 ? 0.6 + 0.6 * hard : 0;
                if (harm >= 1.9 && (act == null || breakable))
                {
                    Collapse(way < 0 ? -1 : 1);
                    return;
                }
                Say(who, SnowmanWords);
                if (hard > 0 && high > 104 * large && dress >= 4 && kids && act == null && !travels)
                {
                    Start(LoseHat(false), true);
                }
                break;
            case Who.Traveller:
                if (stun <= 0)
                {
                    stun = StunTime;
                    Say(who, scene == Scene.Snow ? PlowWords : scene == Scene.Rain ? BoatWords : HedgehogWords);
                }
                break;
            case Who.Ship:
                rock = 1;
                Say(who, BoatWords);
                break;
            case Who.Butterfly:
                goal = null;
                wait = 0;
                wingY = Math.Max(floor - 300 * large, wingY - 26 * large);
                Say(who, ButterflyWords);
                break;
        }
    }

    /// <summary>Dordoleci shembet: tre topat rrokullisen dhe femija vjen ta ndertoje serish.</summary>
    void Collapse(int way)
    {
        double[] sizes = { 54, 42, 32 }, heights = { 34, 84, 122 };
        Say(Who.Stack, LastWords);
        stackX = Snowman;
        stackY = floor - 96 * large;
        for (int i = 0; i < 3; i++)
        {
            Puff(Snowman, floor - heights[i] * large, 24, 0xFFFFFF, 1.5);
            if (balls.Count < MostBalls)
            {
                balls.Add(new Ball { X = Snowman + way * 6 * i * large, Y = floor - heights[i] * large, Size = sizes[i], Scrap = true, SpeedX = way * Between(60, 150 + 130 * i) * unit, SpeedY = -Between(60, 160) * unit });
            }
        }
        Drop(1100 * large * large, Snowman, 90 * large);
        bool here = kid, hadHat = dress >= 4;
        grown = dress = cover = wave = harm = ballSize = 0;
        snowmanDrawn = -1;
        if (kids && !travels)
        {
            Start(Rebuild(here, hadHat), false);
        }
    }

    IEnumerable<int> Rebuild(bool here, bool hadHat)
    {
        double part, restX = Snowman - 104 * large, fromY = floor - 150 * large;
        pose = new Stance { Dress = 0, Bend = 20, Left = kidX > Snowman };
        hat |= hadHat;
        if (hadHat)
        {
            while (!Passes(0.8, out part))
            {
                hatX = Snowman + (restX - Snowman) * part;
                hatY = fromY + (Footing(restX) - 14 * large - fromY) * part * part - 40 * large * Math.Sin(Math.PI * part);
                hatTurn = -360 * part;
                yield return 0;
            }
        }
        while (!Passes(1.6, out part))
        {
            yield return 0;
        }
        angry = here ? 0.1 : 1.6;
        foreach (int i in Build(here))
        {
            // kush i del perpara shkelet; kur nis dordoleci i ri, copat e vjetra s'jane me
            foreach (Ball old in balls.FindAll(o => o.Scrap && (grown > 0 || Math.Abs(o.X - kidX) < 30 * large || ballSize > 1 && Math.Abs(o.X - ballX) < (ballSize + o.Size) / 2 * large)))
            {
                Shatter(old);
            }
            yield return i;
        }
    }

    /// <summary>Topi i hedhur godet nje dordolec te perdoruesit: ai dhe çka ka siper shemben.</summary>
    void Knock(Ball hit, Ball by)
    {
        bool face = false;
        var falling = new List<Ball> { hit };
        for (int i = 0; i < falling.Count; i++)
        {
            falling.AddRange(balls.FindAll(o => o.On == falling[i] && !falling.Contains(o)));
        }
        foreach (Ball o in falling)
        {
            face |= o.Face;
            if (o.Face)
            {
                stackX = o.X;
                stackY = o.Y;
            }
            o.Rest = o.Face = false;
            o.On = null;
            o.SpeedX = by.SpeedX * Between(0.25, 0.6);
            o.SpeedY = -Between(80, 220) * unit;
        }
        if (face)
        {
            Say(Who.Stack, LastWords);
        }
    }

    /// <summary>Ku i ka femija kembet: mbi bore, ne toke ose mbi kuverte.</summary>
    double Stand { get { return ship ? Keel - 46 * large : scene == Scene.Rain ? floor : Footing(kidX); } }

    /// <summary>Sa eshte rrezuar femija: 0 ne kembe, 1 pertoke.</summary>
    double Lying
    {
        get
        {
            double t = FallTime - tumble;
            return tumble <= 0 ? 0 : t < 0.35 ? Ease(t / 0.35) : tumble > 0.7 ? 1 : Ease(tumble / 0.7);
        }
    }

    void PaintStars(double ground_, float clear)
    {
        if (Lying < 1)
        {
            return;
        }
        for (int i = 0; i < 3; i++)
        {
            double a = time * 5 + i * 2.094;
            Shine(kidX + (tumbleWay * 29 + 20 * Math.Cos(a)) * large, ground_ - (40 + 6 * Math.Sin(a)) * large, 7 * large, 0xFFE27A, clear);
        }
    }

    void PaintWords(float clear)
    {
        if (said <= 0 || bubble == null)
        {
            return;
        }
        double x, y;
        switch (speaker)
        {
            case Who.Child:
                if (!kid)
                {
                    return;
                }
                x = kidX + tumbleWay * 26 * Lying * large;
                y = Stand - (104 - 52 * Lying) * large - lift * large;
                break;
            case Who.Snowman: x = Snowman; y = floor - 168 * large; break;
            case Who.Traveller:
                if (!travels)
                {
                    return;
                }
                x = traveller + TravellerWidth / 2;
                y = floor - TravellerHeight - 26 * large;
                break;
            case Who.Ship:
                if (!ship)
                {
                    return;
                }
                x = shipX - 60 * large;
                y = Keel - 96 * large;
                break;
            case Who.Butterfly: x = wingX; y = wingY - 20 * large; break;
            default: x = stackX; y = stackY; break;
        }
        // hyn duke u ngritur pak dhe zbehet ne fund
        double rise = Math.Max(0, 1 - (3 - said) * 6);
        int left = (int)Math.Max(4, Math.Min(width - bubble.Width - 4, x - bubble.Width / 2.0));
        Put(bubble, left, (int)(y - bubble.Height + 8 * rise * large), (float)(clear * Math.Min(1, said * 3) * (1 - rise)));
    }
}

static partial class Figure
{
    /// <summary>Flluska me fjalet; bishti eshte poshte ne mes.</summary>
    public static Sprite Bubble(string words, double scale)
    {
        using (var font = new Font("Segoe UI Semibold", 15, GraphicsUnit.Pixel))
        {
            SizeF need;
            using (var small = new Bitmap(1, 1))
            using (var g = Graphics.FromImage(small))
            {
                need = g.MeasureString(words, font, 1000, StringFormat.GenericTypographic);
            }
            float wide = need.Width + 26, tall = 32;
            return new Sprite(wide + 4, tall + 14, scale, g =>
            {
                g.TextRenderingHint = TextRenderingHint.AntiAlias;
                using (var shape = new GraphicsPath())
                using (var line = new Pen(Color.FromArgb(150, 90, 110, 140), 1.4f))
                using (var ink = new SolidBrush(Color.FromArgb(28, 32, 44)))
                {
                    float x = 2, y = 2, r = 22, m = x + wide / 2;
                    shape.AddArc(x, y, r, r, 180, 90);
                    shape.AddArc(x + wide - r, y, r, r, 270, 90);
                    shape.AddArc(x + wide - r, y + tall - r, r, r, 0, 90);
                    shape.AddLine(m + 7, y + tall, m, y + tall + 10);
                    shape.AddLine(m, y + tall + 10, m - 7, y + tall);
                    shape.AddArc(x, y + tall - r, r, r, 90, 90);
                    shape.CloseFigure();
                    g.FillPath(Brushes.White, shape);
                    g.DrawPath(line, shape);
                    g.DrawString(words, font, ink, x + 13, y + (tall - need.Height) / 2, StringFormat.GenericTypographic);
                }
            });
        }
    }

    /// <summary>Nje grusht gjethesh ose petalesh, gati per t'u hedhur.</summary>
    public static Sprite Clump(double size, double turn, int[] colors, double scale)
    {
        double side = size + 14, c = side / 2;
        return new Sprite(side, side, scale, g =>
        {
            var random = new Random(9);
            g.TranslateTransform((float)c, (float)c);
            g.RotateTransform((float)(turn * 180 / Math.PI));
            for (int i = 0; i < 16 + size * 1.3; i++)
            {
                double a = random.NextDouble() * 2 * Math.PI, far = Math.Sqrt(random.NextDouble()) * size / 2;
                GraphicsState before = g.Save();
                g.TranslateTransform((float)(far * Math.Cos(a)), (float)(far * Math.Sin(a)));
                g.RotateTransform(random.Next(360));
                Sprite.Shape(g, Sprite.Mix(colors[random.Next(colors.Length)], 0, 0.22 * random.NextDouble()), -7, 0, -2, -4, 4, -3, 8, 0, 4, 3, -2, 4);
                g.Restore(before);
            }
        });
    }

    public static Sprite WaterDrop(double size, double scale)
    {
        double side = size + 4, c = side / 2;
        return new Sprite(side, side, scale, g =>
        {
            Sprite.Oval(g, 0x2F7FC8, c, c, size + 1.5, size + 1.5, 150);
            Sprite.Oval(g, 0x7FC0F4, c, c, size - 1, size - 1, 190);
            Sprite.Oval(g, 0xC9E8FF, c + size * 0.08, c + size * 0.12, size * 0.66, size * 0.62, 120);
            Sprite.Oval(g, 0xFFFFFF, c - size * 0.18, c - size * 0.22, size * 0.24, size * 0.16, 235);
        });
    }
}
