// Animacionet e desktopit: bore, petale, xixellonja, gjethe, shi dhe fishekzjarre, mes sfondit dhe ikonave.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

/// <summary>Skenat, sipas radhes se dritares se cilesimeve. Season = ajo qe eshte zgjedhur per stinen e tanishme.</summary>
public enum Scene { Season, Snow, Petals, Fireflies, Leaves, Rain, Fireworks }

/// <summary>Nje skene ne nje ekran: cdo gje leviz dhe vizatohet ketu, pa ditur gje per dritaret.</summary>
public sealed partial class Scenery : Painter
{
    struct Thing
    {
        public float X, Y, SpeedX, SpeedY, Size, Spin, Turn, Phase, Age, Life;
        /// <summary>0 = larg, 1 = afer: te aferta jane me te medha dhe me te shpejta.</summary>
        public float Depth;
        public int Color;
        /// <summary>Fishekzjarr qe ende po ngjitet.</summary>
        public bool Rising;
        /// <summary>Shkendije e nje shkronje: SpeedX/Y mbajne nisjen dhe GoalX/Y rrugen deri te vendi i saj.</summary>
        public bool Written;
        public float GoalX, GoalY;
    }

    const int Most = 4000;
    static readonly int[] PetalColors = { 0xFFB7CE, 0xFA96B9, 0xFFDCE8, 0xF7A8C4 }, LeafColors = { 0xC8501E, 0xE28C28, 0xAA321E, 0xCDAA3C, 0x96702D },
        FireColors = { 0xFF5A5A, 0xFFC846, 0x5AC8FF, 0xB478FF, 0x64F08C, 0xFF8CD2 };

    readonly int height;
    int width; // ndryshon vetem gjate nje figure te vogel, te Turned
    readonly Random random;
    readonly Thing[] things = new Thing[Most];
    readonly List<Rectangle> marks = new List<Rectangle>();
    Scene scene = Scene.Season;
    int count;
    double time, next, unit, greet = 4;
    bool greeting; // raketa qe po ngjitet sjell urimin
    int topRow; // rreshti i pare i fushes ku vizatohet: 0 per ekranin

    /// <summary>unit = pika ekrani per nje pike ne 100%; floor = ku fillon shiriti i detyrave.</summary>
    public Scenery(int width, int height, int floor, double unit, int seed = 0)
    {
        this.floor = floor;
        this.width = width;
        this.height = height;
        this.unit = unit;
        random = seed == 0 ? new Random() : new Random(seed);
        target = new int[width * height];
        box = new Rectangle(0, 0, width, height);
        places = new[] { box };
        seen = new[] { true };
    }

    // ---- disa ekrane si nje bote e vetme

    Rectangle[] places; // vendi i çdo ekrani ne kete bote; toka e te gjithave eshte ne te njejten lartesi
    bool[] seen;        // cilet ekrane shihen tani
    int home;           // ekrani kryesor: aty rri dordoleci dhe aty shkruhet urimi

    public void Span(Rectangle[] places, int home)
    {
        this.places = places;
        this.home = home;
        seen = new bool[places.Length];
    }

    /// <summary>Vetem ekranet qe shihen vizatohen; te tjeret jetojne me tej pa u pare.</summary>
    public void See(int place, bool now)
    {
        if (now && !seen[place])
        {
            stale.Add(new Rectangle(places[place].X, stripTop, places[place].Width, floor - stripTop));
        }
        seen[place] = now;
    }

    Rectangle Home { get { return places[home]; } }

    bool Shows(Rectangle part)
    {
        for (int i = 0; i < places.Length; i++)
        {
            if (seen[i] && places[i].IntersectsWith(part))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>Ku s'sheh kush, ngjarja ecen me shpejt.</summary>
    double Haste(double x)
    {
        for (int i = 0; i < places.Length; i++)
        {
            if (seen[i] && x > places[i].Left - 100 * large && x < places[i].Right + 100 * large)
            {
                return 1;
            }
        }
        return places.Length > 1 ? 3 : 1;
    }

    /// <summary>Sa larte shihet qielli mbi kete kolone.</summary>
    double Sky(double x)
    {
        foreach (Rectangle place in places)
        {
            if (x >= place.Left && x < place.Right)
            {
                return height - place.Top;
            }
        }
        return height;
    }

    public int[] Pixels { get { return target; } }

    /// <summary>Vendet e vizatuara ne kuadrin e fundit.</summary>
    public List<Rectangle> Marks { get { return marks; } }

    /// <summary>Skena e vertete: ajo e zgjedhura, ose ajo e stines se kesaj date.</summary>
    public static Scene For(Settings s, DateTime day) { return s.Scene != Scene.Season ? s.Scene : s.Seasons[SeasonOf(day)]; }

    /// <summary>0 = dimer (dhjetor deri shkurt), 1 = pranvere, 2 = vere, 3 = vjeshte.</summary>
    public static int SeasonOf(DateTime day) { return day.Month % 12 / 3; }

    float Between(double low, double high) { return (float)(low + (high - low) * random.NextDouble()); }

    /// <summary>Sa gjera duhen ne kete ekran per nje sasi 0..100.</summary>
    int Wanted(int amount)
    {
        double screens = width * (double)height / (1920 * 1080 * unit * unit), full;
        switch (scene)
        {
            case Scene.Snow: full = 360; break;
            case Scene.Petals: full = 84; break;
            case Scene.Fireflies: full = 80; break;
            case Scene.Leaves: full = 70; break;
            case Scene.Rain: full = 420; break;
            default: return 0;
        }
        return (int)Math.Min(Most, Math.Ceiling(full * amount / 100 * screens));
    }

    /// <summary>Çon skenen perpara me dt sekonda.</summary>
    public void Step(double dt, Scene wanted, Settings s)
    {
        bool tells = s.Tells(wanted), fight = Rival != null && Rival.Playing;
        double size = unit * s.SceneSize / 100.0;
        if (fight)
        {
            // skenen e zgjedh ai qe ftoi; figurat jane njesoj te medha te te dy, qe askush te mos fitoje duke u zvogeluar
            weapon = Rival.Host ? s.Weapon : weapon;
            wanted = weapon == 1 ? Scene.Snow : weapon == 2 ? Scene.Leaves : Scene.Rain;
            tells = true;
            size = unit;
            if (met != Rival.Session)
            {
                met = Rival.Session;
                Meet();
            }
        }
        if (wanted != scene || tells != story || size != large || fight != fighting)
        {
            if (wanted != scene)
            {
                scene = wanted;
                count = 0;
                next = 0;
            }
            story = tells;
            fighting = fight;
            Begin(size);
        }
        time += dt;
        if (story)
        {
            Tell(dt, s);
        }
        Touch(dt);
        double fast = s.SceneSpeed / 50.0;
        if (scene == Scene.Fireworks)
        {
            Fire(dt * fast, s);
            return;
        }

        int many = Wanted(s.Amount);
        while (count < many)
        {
            things[count++] = Born(true);
        }
        count = Math.Min(count, many);
        // era ndryshon pak me kohen, qe levizja te mos duket mekanike
        double wind = (s.Wind * 1.6 + 14 * Math.Sin(time * 0.21) + 9 * Math.Sin(time * 0.53 + 1)) * unit;
        float t = (float)(dt * fast);
        for (int i = 0; i < count; i++)
        {
            Thing it = things[i];
            it.Age += t;
            it.Spin += it.Turn * t;
            float near = 0.45f + 0.55f * it.Depth;
            if (scene == Scene.Fireflies)
            {
                // fluturim i lire: drejtimi kthehet pak nga pak
                it.Phase += (float)(Math.Sin(it.Age * 0.9 + it.Spin) * 1.6 * t);
                it.X += (float)((Math.Cos(it.Phase) * 26 * unit + wind * 0.25) * near * t);
                it.Y += (float)(Math.Sin(it.Phase) * 20 * unit * near * t);
            }
            else
            {
                double sway = scene == Scene.Rain ? 0 : Math.Sin(it.Age * (scene == Scene.Leaves ? 1.5 : 1.1) + it.Phase) * (scene == Scene.Snow ? 14 : 34) * unit;
                it.SpeedX = (float)((sway + wind * (scene == Scene.Rain ? 2.2 : 1)) * near);
                it.X += it.SpeedX * t;
                it.Y += it.SpeedY * t;
            }
            Breeze(ref it, (float)dt);
            if (Hits(ref it))
            {
                it = Born(false);
            }
            float room = (float)(40 * large);
            if (scene != Scene.Fireflies && it.Y > Bottom(it.X))
            {
                if (story)
                {
                    Land(it);
                    if (scene == Scene.Rain && random.Next(3) == 0)
                    {
                        Throw(it.X, Bottom(it.X), Between(-45, 45), -Between(50, 120), Between(0.8, 1.5), 0xCFE4FA, 0.3);
                    }
                }
                it = Born(false);
            }
            // çka del anash hyn nga ana tjeter
            it.X = it.X < -room ? width + room : it.X > width + room ? -room : it.X;
            it.Y = it.Y < -3 * room ? height : it.Y > height + room ? -room : it.Y;
            things[i] = it;
        }
    }

    Thing Born(bool anywhere)
    {
        var it = new Thing
        {
            X = Between(0, width), Y = anywhere ? Between(0, height) : -Between(10, 40) * (float)unit, Depth = Between(0, 1), Phase = Between(0, 6.28), Spin = Between(0, 6.28),
            Age = Between(0, 9), Life = Between(2.5, 5)
        };
        double fall = 0;
        switch (scene)
        {
            case Scene.Snow:
                bool star = random.Next(5) == 0; // disa fjolla te vogla me krahe, te tjerat vetem pika te buta
                it.Life = star ? 1 : 0;
                it.Size = star ? 6 + 7 * it.Depth : 1.9f + 3 * it.Depth;
                it.Turn = Between(-0.8, 0.8);
                fall = 26 + 50 * it.Depth;
                break;
            case Scene.Petals:
                it.Size = 5.5f + 5 * it.Depth;
                it.Turn = Between(-1.4, 1.4);
                it.Color = PetalColors[random.Next(PetalColors.Length)];
                fall = 30 + 40 * it.Depth;
                break;
            case Scene.Leaves:
                it.Size = 9 + 9 * it.Depth;
                it.Turn = Between(-1.6, 1.6);
                it.Color = LeafColors[random.Next(LeafColors.Length)];
                fall = 34 + 50 * it.Depth;
                break;
            case Scene.Rain:
                it.Size = 9 + 11 * it.Depth;
                fall = 620 + 480 * it.Depth;
                break;
            case Scene.Fireflies:
                it.Size = 7 + 8 * it.Depth;
                break;
        }
        it.SpeedY = (float)(fall * unit);
        return it;
    }

    void Fire(double dt, Settings s)
    {
        next -= dt;
        greet -= dt;
        if (greet <= 0 && story && !greeting)
        {
            greet = 26 * 50.0 / Math.Max(5, s.Often);
            greeting = true;
            float middle = Home.Left + Home.Width / 2f;
            Add(new Thing { X = middle, Y = height, SpeedY = -(float)Math.Sqrt(2 * 300 * unit * Sky(middle) * 0.68), Size = 4.4f, Life = 9, Rising = true, Written = true, Color = 0xFFE9A8 });
        }
        if (next <= 0 && s.Amount > 0)
        {
            next = Between(0.5, 1.5) * 50 / s.Amount / places.Length;
            Rectangle over = places[random.Next(places.Length)];
            float x = Between(over.Left + over.Width * 0.12, over.Left + over.Width * 0.88);
            Add(new Thing
            {
                X = x, Y = height, SpeedX = (float)((Between(-35, 35) + s.Wind * 0.4) * unit), SpeedY = -(float)Math.Sqrt(2 * 300 * unit * Sky(x) * Between(0.5, 0.85)),
                Size = 3.2f, Life = 9, Rising = true, Color = FireColors[random.Next(FireColors.Length)]
            });
        }
        float t = (float)dt, slow = (float)Math.Exp(-1.5 * dt);
        for (int i = count - 1; i >= 0; i--)
        {
            Thing it = things[i];
            it.Age += t;
            if (it.Written && !it.Rising)
            {
                if (it.Age > it.Life)
                {
                    things[i] = things[--count];
                    continue;
                }
                double way = 1 - Math.Pow(1 - Math.Min(1, it.Age / 0.9), 3), late = Math.Max(0, it.Age - it.Life + 1);
                it.X = (float)(it.SpeedX + it.GoalX * way);
                it.Y = (float)(it.SpeedY + it.GoalY * way + 60 * unit * late * late);
                things[i] = it;
                continue;
            }
            it.X += it.SpeedX * t;
            it.Y += it.SpeedY * t;
            if (it.Rising)
            {
                it.SpeedY += (float)(300 * unit) * t;
                if (it.SpeedY > -30 * unit)
                {
                    things[i] = things[--count];
                    if (it.Written)
                    {
                        greeting = false;
                        Spell(it);
                    }
                    else
                    {
                        Burst(it);
                    }
                    continue;
                }
            }
            else
            {
                it.SpeedX *= slow;
                it.SpeedY = it.SpeedY * slow + (float)(70 * unit) * t;
                if (it.Age > it.Life)
                {
                    things[i] = things[--count];
                    continue;
                }
            }
            things[i] = it;
        }
    }

    void Burst(Thing from)
    {
        int sparks = random.Next(90, 130), second = FireColors[random.Next(FireColors.Length)];
        double fast = Between(190, 300) * large, turn = Between(0, 6.28);
        for (int i = 0; i < sparks; i++)
        {
            bool inner = i % 3 == 0;
            // si nje sfere e pare nga larg: me dendur te buza, por edhe ne mes
            double angle = turn + i * 2 * Math.PI / sparks * 7, speed = fast * (inner ? 0.55 : 1) * Math.Sqrt(Between(0.35, 1.1));
            Add(new Thing
            {
                X = from.X, Y = from.Y, SpeedX = (float)(Math.Cos(angle) * speed), SpeedY = (float)(Math.Sin(angle) * speed),
                Size = Between(4.5, 8), Life = Between(1.3, 2.3), Color = inner ? second : from.Color
            });
        }
    }

    void Add(Thing it)
    {
        if (count < Most)
        {
            things[count++] = it;
        }
    }

    // ---- vizatimi

    /// <summary>Fshin kuadrin e vjeter dhe vizaton te riun ne Pixels; Marks mban vendet e reja.</summary>
    public void Render(Settings s)
    {
        slid |= Look();
        foreach (Rectangle old in marks)
        {
            Restore(old);
        }
        marks.Clear();
        if (wiped)
        {
            // skena ose madhesia ndryshoi: asgje e vjeter s'duhet te mbetet
            wiped = false;
            Array.Clear(target, 0, target.Length);
            marks.Add(box);
        }
        float large = (float)this.large, clear = s.Opacity / 100f;
        if (story)
        {
            PaintStory(clear);
        }
        if (Stamps != null)
        {
            Stamps.Clear();
        }
        for (int i = 0; i < count; i++)
        {
            Thing it = things[i];
            if (view != 0)
            {
                Drift(ref it);
            }
            if (Stamps != null && (it.X < -60 * large || it.X > width + 60 * large || !Shows(new Rectangle((int)it.X - 60, (int)it.Y - 60, 120, 120))))
            {
                continue;
            }
            if (scene == Scene.Fireworks && !it.Written)
            {
                // bishti i drites pas çdo shkendije
                for (int k = 3; k > 0; k--)
                {
                    Thing tail = it;
                    tail.X -= it.SpeedX * 0.028f * k;
                    tail.Y -= it.SpeedY * 0.028f * k;
                    Stamp(ref tail, it.Size * large * (1 - 0.16f * k), Strength(ref it, clear) * (0.6f - 0.15f * k));
                }
            }
            float size = it.Size * large, reach = scene == Scene.Rain ? size + 2 : size * 1.25f;
            if (scene == Scene.Snow || scene == Scene.Fireflies || scene == Scene.Fireworks)
            {
                Stamp(ref it, size, Strength(ref it, clear));
                continue;
            }
            if (Stamps != null)
            {
                Turned(ref it, size, clear);
                continue;
            }
            int half = (int)Math.Ceiling(reach) + 1, aside = half;
            if (scene == Scene.Rain)
            {
                aside = (int)Math.Ceiling(size * Math.Abs(it.SpeedX) / it.SpeedY) + 3; // vija eshte e holle dhe pothuajse e drejte
            }
            Rectangle one = Rectangle.Intersect(box, new Rectangle((int)it.X - aside, (int)it.Y - half, 2 * aside + 1, 2 * half + 1));
            if (one.Width <= 0 || one.Height <= 0 || !Shows(one))
            {
                continue;
            }
            marks.Add(one);
            Paint(ref it, one, size, large, clear);
        }
    }

    /// <summary>Sa e forte duket nje gje tani.</summary>
    float Strength(ref Thing it, float clear)
    {
        if (scene == Scene.Fireworks)
        {
            float left = it.Rising ? 0.8f : 1 - it.Age / it.Life;
            return clear * Math.Min(1, 1.6f * left) * (it.Written && !it.Rising ? 0.72f + 0.28f * (float)Math.Sin(it.Age * 9 + it.Phase) : 1);
        }
        float strong = clear * (0.65f + 0.35f * it.Depth);
        if (scene == Scene.Fireflies)
        {
            float pulse = 0.5f + 0.5f * (float)Math.Sin(it.Age * 2 * Math.PI / it.Life + it.Phase);
            strong *= pulse * pulse;
        }
        return strong;
    }

    readonly Dictionary<long, Sprite> stamps = new Dictionary<long, Sprite>();

    /// <summary>Fjollat dhe dritat perseriten me qindra: secila madhesi vizatohet nje here dhe pastaj vetem kopjohet.</summary>
    void Stamp(ref Thing it, float size, float strong)
    {
        bool star = scene == Scene.Snow && it.Life > 0;
        // madhesite me hap 0.5 pike, fjollat me krahe ne 10 kthime (perseriten çdo 60 grade)
        int step = Math.Max(2, (int)Math.Round(size * 2)), turn = 0, color = scene == Scene.Fireflies ? 0xE1FF6E : it.Color;
        if (star)
        {
            double part = it.Spin / (Math.PI / 3);
            turn = 1 + (int)((part - Math.Floor(part)) * 10);
        }
        long key = (long)(uint)color << 24 | (long)(uint)step << 8 | (uint)turn;
        Sprite picture;
        if (!stamps.TryGetValue(key, out picture))
        {
            if (stamps.Count > 600)
            {
                stamps.Clear();
            }
            stamps[key] = picture = Draw(step / 2f, star, (turn - 1) * Math.PI / 30, color);
        }
        if (Stamps != null)
        {
            // karta e vendos edhe mes dy pikave, ndaj levizja e ngadalte del e bute
            Stamps.Add(new Stamped { Picture = picture, X = it.X, Y = it.Y, AcrossX = 1, DownY = 1, Strong = strong, Light = 1 });
            return;
        }
        Put(picture, (int)Math.Floor(it.X) - picture.Width / 2, (int)Math.Floor(it.Y) - picture.Height / 2, strong);
    }

    /// <summary>Kur s'eshte null, grimcat mblidhen ketu per karten grafike ne vend qe te vizatohen ne Pixels.</summary>
    internal List<Stamped> Stamps;

    /// <summary>Petalet, gjethet dhe pikat e shiut: figura vizatohet nje here shtrire, karta e kthen dhe e ngushton.</summary>
    void Turned(ref Thing it, float size, float clear)
    {
        int step = (int)Math.Ceiling(size / 3) * 3;
        long key = 1L << 60 | (long)(uint)it.Color << 24 | (uint)step;
        Sprite picture;
        if (!stamps.TryGetValue(key, out picture))
        {
            var flat = new Thing { Color = it.Color, Depth = scene == Scene.Rain ? Math.Max(0, Math.Min(1, (step / (float)large - 9) / 11)) : 1, SpeedX = 1 };
            int half = (int)Math.Ceiling(step * 1.25f) + 2, tall = scene == Scene.Rain ? (int)Math.Ceiling(large) + 2 : half;
            picture = new Sprite(2 * half, 2 * tall);
            flat.X = half;
            flat.Y = tall;
            int[] screen = target;
            int across = width;
            target = picture.Pixels;
            width = picture.Width;
            Paint(ref flat, new Rectangle(0, 0, picture.Width, picture.Height), step, (float)large, 1);
            target = screen;
            width = across;
            stamps[key] = picture;
        }
        float cos, sin, scale = size / step, open = 1, light = 1;
        if (scene == Scene.Rain)
        {
            float fall = (float)Math.Sqrt(it.SpeedX * it.SpeedX + it.SpeedY * it.SpeedY) + 1e-3f;
            cos = it.SpeedX / fall;
            sin = it.SpeedY / fall;
        }
        else
        {
            float flip = (float)Math.Cos(it.Age * 1.7 + it.Phase);
            open = scale * (0.3f + 0.7f * Math.Abs(flip));
            light = flip > 0 ? 1 : 0.84f / 1.06f; // figura eshte bere me anen e ndriçuar
            cos = (float)Math.Cos(it.Spin);
            sin = (float)Math.Sin(it.Spin);
        }
        Stamps.Add(new Stamped { Picture = picture, X = it.X, Y = it.Y, AcrossX = cos * scale, AcrossY = sin * scale, DownX = -sin * open, DownY = cos * open, Strong = scene == Scene.Rain ? clear : clear * (0.65f + 0.35f * it.Depth), Light = light });
    }

    Sprite Draw(float size, bool star, double angle, int color)
    {
        float wide = (float)(0.5 * large), cos = (float)Math.Cos(angle), sin = (float)Math.Sin(angle), around = (float)(2 * large);
        int half = (int)Math.Ceiling(size + (scene == Scene.Snow ? around : 0)) + 1, side = 2 * half + 1;
        var picture = new Sprite(side, side);
        int[] screen = target;
        target = picture.Pixels;
        for (int j = 0; j < side; j++)
        {
            for (int i = 0; i < side; i++)
            {
                float x = i - half, y = j - half, far = (float)Math.Sqrt(x * x + y * y);
                int at = j * side + i;
                if (star)
                {
                    Flake(at, x * cos + y * sin, y * cos - x * sin, size, wide, 1);
                }
                else if (scene == Scene.Snow)
                {
                    // pike e bute me nje hije te lehte, qe te duket edhe mbi sfond te celet
                    Over(at, 70, 100, 150, 0.22f * Math.Max(0, 1 - far / (size + around)));
                    Over(at, 255, 255, 255, Math.Min(1, 1.5f * Math.Max(0, 1 - far / size)));
                }
                else
                {
                    Glow(at, x, y, size, 1, color >> 16 & 255, color >> 8 & 255, color & 255);
                }
            }
        }
        target = screen;
        return picture;
    }

    void Paint(ref Thing it, Rectangle one, float size, float large, float clear)
    {
        float cos = (float)Math.Cos(it.Spin), sin = (float)Math.Sin(it.Spin);
        int r = it.Color >> 16 & 255, g = it.Color >> 8 & 255, b = it.Color & 255;
        // gjethet dhe petalet rrotullohen edhe ne thellesi: here duken te gjera, here te holla
        float flip = (float)Math.Cos(it.Age * 1.7 + it.Phase), open = 0.3f + 0.7f * Math.Abs(flip), light = flip > 0 ? 1.06f : 0.84f;
        float strong = clear * (0.65f + 0.35f * it.Depth);
        double fall = Math.Sqrt(it.SpeedX * it.SpeedX + it.SpeedY * it.SpeedY) + 1e-3;
        float wayX = (float)(it.SpeedX / fall), wayY = (float)(it.SpeedY / fall);

        for (int py = one.Top; py < one.Bottom; py++)
        {
            int at = (py - topRow) * width + one.X;
            float y = py + 0.5f - it.Y;
            for (int px = one.Left; px < one.Right; px++, at++)
            {
                float x = px + 0.5f - it.X, u = x * cos + y * sin, v = y * cos - x * sin;
                switch (scene)
                {
                    case Scene.Petals: Petal(at, u, v / open, size, open, r * light, g * light, b * light, strong); break;
                    case Scene.Leaves: Leaf(at, u, v / open, size, open, r * light, g * light, b * light, strong); break;
                    case Scene.Rain:
                        // nje vije e holle, me e forte ne fund
                        float along = x * wayX + y * wayY, aside = Math.Abs(x * wayY - y * wayX);
                        if (Math.Abs(along) < size)
                        {
                            Over(at, 176, 206, 240, 0.6f * strong * Math.Max(0, Math.Min(1, (0.6f + 0.35f * it.Depth) * large + 0.5f - aside)) * (0.5f + 0.5f * along / size));
                        }
                        break;
                }
            }
        }
    }

    /// <summary>Petal qershie: i gjere lart me nje te prere te vogel, i ngushte te bishti.</summary>
    void Petal(int at, float u, float v, float size, float open, float r, float g, float b, float strong)
    {
        if (Math.Abs(v) > size || Math.Abs(u) > size + 1)
        {
            return;
        }
        float along = u / size, wide = 0.62f * (float)Math.Sqrt(Math.Max(0, 1 - along * along)) * (1 + 0.38f * along);
        float notch = Math.Max(0, 1 - Math.Abs(v / size) / 0.2f) * 0.26f;
        float cover = Math.Min(Cover((Math.Abs(v) - wide * size) * open), Cover(u - size * (1 - notch)));
        if (cover > 0)
        {
            float deep = 1 - 0.2f * Math.Max(0, -along) - 0.1f * Math.Max(0, 1 - Math.Abs(v / size) / 0.08f);
            Over(at, r * deep, g * deep * deep, b * deep, cover * strong);
        }
    }

    /// <summary>Gjethe me maje, me bisht dhe damare.</summary>
    void Leaf(int at, float u, float v, float size, float open, float r, float g, float b, float strong)
    {
        if (Math.Abs(v) > 0.6f * size + 1 / open || Math.Abs(u) > 1.2f * size + 1)
        {
            return;
        }
        float along = u / size, side = Math.Abs(v / size), wide = along < -0.72f ? 0 : 0.5f * (float)Math.Pow(Math.Max(0, (1 - along) / 1.72), 0.75) * (float)Math.Sqrt(Math.Min(1, (along + 0.72f) * 2.6f));
        float cover = wide > 0 ? Cover((side - wide) * size * open) : 0, stem = along > -1.15f && along < 0.8f ? Cover(side * size * open - 0.045f * size) : 0;
        if (cover <= 0 && stem <= 0)
        {
            return;
        }
        float vein = Math.Abs((along - side * 0.9f) * 4.2f), rib = Math.Max(0, 1 - Math.Abs(vein - (float)Math.Round(vein)) * 7) * 0.16f;
        float shade = (1.06f - 0.35f * side) * (1 - rib) * (1 - 0.35f * stem);
        Over(at, r * shade, g * shade, b * shade, Math.Max(cover, stem) * strong);
    }
}

/// <summary>I vendos skenat ne desktop, nje dritare per ekran, dhe i ndal kur desktopi s'shihet.</summary>
sealed class DesktopShow
{
    /// <summary>Nje ekran me dritaren e vet: nje dritare drejt botes se perbashket.</summary>
    sealed class Sheet : IDisposable
    {
        public readonly Rectangle Bounds, Place;
        public readonly NativeWindow Host = new NativeWindow();
        ICanvas canvas;
        public bool Covered, Broken;

        public bool Fast { get { return canvas is Gpu.Canvas; } }

        bool fresh = true;

        /// <summary>place = vendi i ketij ekrani ne bote.</summary>
        public Sheet(Rectangle bounds, Rectangle place, IntPtr parent, IntPtr above)
        {
            Bounds = bounds;
            Place = place;
            Native.RECT whole;
            Native.GetWindowRect(parent, out whole);
            Host.CreateHandle(new CreateParams
            {
                Caption = "Animacioni i desktopit",
                Parent = parent,
                Style = Native.WS_CHILD | Native.WS_DISABLED,
                // pa NOREDIRECTIONBITMAP, Windows 11 s'e shfaq fare nje femije te tejdukshem te desktopit
                ExStyle = Native.WS_EX_LAYERED | Native.WS_EX_TRANSPARENT | Native.WS_EX_NOACTIVATE | Native.WS_EX_NOREDIRECTIONBITMAP,
                X = bounds.X - whole.Left, Y = bounds.Y - whole.Top, Width = bounds.Width, Height = bounds.Height
            });
            if (gpu != null)
            {
                try
                {
                    canvas = new Gpu.Canvas(gpu, Host.Handle, place);
                }
                catch (Exception e)
                {
                    Trace.WriteLine(e);
                }
            }
            canvas = canvas ?? new Surface(bounds.Width, bounds.Height);
            Native.SetWindowPos(Host.Handle, above, 0, 0, 0, 0, Native.SWP_NOSIZE | Native.SWP_NOMOVE | Native.SWP_NOACTIVATE | Native.SWP_SHOWWINDOW);
        }

        /// <summary>Kopjon vendet e ndryshuara te botes; pas nje pushimi, krejt ekranin.</summary>
        public void Show(int[] world, int worldWidth, List<Rectangle> changed)
        {
            if (Covered)
            {
                fresh = true;
                return;
            }
            if (fresh)
            {
                fresh = false;
                canvas.Take(world, worldWidth, Place, new List<Rectangle> { Place });
            }
            else
            {
                canvas.Take(world, worldWidth, Place, changed);
            }
            Broken = !canvas.Show(Host.Handle);
        }

        public void Dispose()
        {
            canvas.Dispose();
            Host.DestroyHandle();
        }
    }

    /// <summary>Ekranet qe rrine krah njeri-tjetrit me te njejten shkalle ndajne nje skene: kush del nga njeri hyn te tjetri.</summary>
    sealed class World
    {
        public readonly List<Sheet> Sheets = new List<Sheet>();
        readonly Scenery scenery;
        readonly bool main; // ketu eshte ekrani kryesor: vetem aty luhet me shok
        readonly int width;
        static readonly List<Stamped> Nothing = new List<Stamped>();
        readonly List<Rectangle> before = new List<Rectangle>(), changed = new List<Rectangle>();
        Sheet under;
        double last;

        public World(List<Screen> screens, double unit, IntPtr parent, IntPtr above)
        {
            int floor = 0, below = 0, home = 0;
            foreach (Screen one in screens)
            {
                floor = Math.Max(floor, one.WorkingArea.Bottom - one.Bounds.Y);
                below = Math.Max(below, one.Bounds.Bottom - one.WorkingArea.Bottom);
            }
            var places = new List<Rectangle>();
            foreach (Screen one in screens)
            {
                // toka e çdo ekrani (mbi shiritin e detyrave) bie ne te njejten lartesi te botes
                var place = new Rectangle(width, floor - (one.WorkingArea.Bottom - one.Bounds.Y), one.Bounds.Width, one.Bounds.Height);
                home = one.Primary ? places.Count : home;
                main |= one.Primary;
                places.Add(place);
                width += place.Width;
                Sheets.Add(new Sheet(one.Bounds, place, parent, above));
            }
            scenery = new Scenery(width, floor + below, floor, unit);
            scenery.Span(places.ToArray(), home);
            // grimcat i vizaton karta vetem kur te gjitha ekranet e botes jane ne te
            scenery.Stamps = Sheets.TrueForAll(sheet => sheet.Fast) ? new List<Stamped>() : null;
        }

        public void Keys(int now) { scenery.Keys(now); }

        public void Meet(Link rival) { scenery.Rival = main ? rival : null; }

        public bool Covered { get { return Sheets.TrueForAll(sheet => sheet.Covered); } }

        public bool Holding { get { return scenery.Holding; } }

        /// <summary>sheet = ekrani ku eshte miu, null kur s'eshte mbi desktop.</summary>
        public void Mouse(Sheet sheet, Point at, bool press)
        {
            Point here = sheet == null ? at : Map(sheet, at);
            scenery.Mouse(sheet != null, here.X, here.Y, press, sheet != under);
            under = sheet;
        }

        public bool Grabs(Sheet sheet, Point at)
        {
            Point here = Map(sheet, at);
            return scenery.Grabs(here.X, here.Y);
        }

        static Point Map(Sheet sheet, Point at) { return new Point(at.X - sheet.Bounds.X + sheet.Place.X, at.Y - sheet.Bounds.Y + sheet.Place.Y); }

        /// <summary>Kuadri i radhes per ora tani.</summary>
        public void At(double now, Scene scene, Settings s)
        {
            Next(Math.Min(0.1, now - last), scene, s);
            last = now;
        }

        public void Next(double dt, Scene scene, Settings s)
        {
            scenery.Step(dt, scene, s);
            for (int i = 0; i < Sheets.Count; i++)
            {
                scenery.See(i, !Sheets[i].Covered);
            }
            scenery.Render(s);
            Merge(scenery.Marks);
            if (gpu != null)
            {
                gpu.Load(scenery.Stamps ?? Nothing);
            }
            foreach (Sheet sheet in Sheets)
            {
                sheet.Show(scenery.Pixels, width, changed);
            }
        }

        /// <summary>Vendet e kuadrit te kaluar dhe te tanishem: nje fjolle qe leviz pak kopjohet nje here, jo dy.</summary>
        void Merge(List<Rectangle> now)
        {
            changed.Clear();
            int same = now.Count - before.Count;
            for (int i = 0; i < now.Count; i++)
            {
                // grimcat jane gjithmone ne fund te listes dhe me te njejten radhe
                Rectangle one = now[i];
                int k = i - same;
                if (k >= 0)
                {
                    Rectangle both = Rectangle.Union(one, before[k]);
                    if (both.Width * both.Height <= one.Width * one.Height + before[k].Width * before[k].Height)
                    {
                        changed.Add(both);
                        continue;
                    }
                    changed.Add(before[k]);
                }
                changed.Add(one);
            }
            for (int k = 0; k < -same; k++)
            {
                changed.Add(before[k]);
            }
            before.Clear();
            before.AddRange(now);
        }
    }

    /// <summary>Ndan ekranet ne bote: krah per krah dhe me te njejten shkalle rrine bashke, te tjeret veç.</summary>
    static List<World> Worlds(IntPtr parent, IntPtr above)
    {
        var screens = new List<Screen>(Screen.AllScreens);
        screens.Sort((a, b) => a.Bounds.X != b.Bounds.X ? a.Bounds.X.CompareTo(b.Bounds.X) : a.Bounds.Y.CompareTo(b.Bounds.Y));
        var groups = new List<List<Screen>>();
        var units = new List<double>();
        foreach (Screen screen in screens)
        {
            Rectangle at = screen.Bounds;
            uint across, down;
            if (Native.GetDpiForMonitor(Native.MonitorFromPoint(new Point(at.X + at.Width / 2, at.Y + at.Height / 2), 2), 0, out across, out down) != 0)
            {
                across = 96;
            }
            double unit = across / 96.0;
            int group = -1;
            for (int i = 0; i < groups.Count; i++)
            {
                Rectangle end = groups[i][groups[i].Count - 1].Bounds;
                if (units[i] == unit && Math.Abs(at.Left - end.Right) < 40 && at.Top < end.Bottom && at.Bottom > end.Top)
                {
                    group = i;
                }
            }
            if (group < 0)
            {
                group = groups.Count;
                groups.Add(new List<Screen>());
                units.Add(unit);
            }
            groups[group].Add(screen);
        }
        var worlds = new List<World>();
        for (int i = 0; i < groups.Count; i++)
        {
            worlds.Add(new World(groups[i], units[i], parent, above));
        }
        return worlds;
    }

    readonly Thread thread;
    readonly AutoResetEvent wake = new AutoResetEvent(false);
    readonly List<Sheet> sheets = new List<Sheet>();
    readonly List<World> worlds = new List<World>();
    /// <summary>Loja me nje shok ne rrjet.</summary>
    public volatile Link Rival;
    volatile Settings settings = new Settings();
    volatile bool running = true, rebuild;
    static IntPtr icons; // dritarja e Explorer-it me ikonat
    static Gpu gpu;      // null kur karta grafike s'punon: atehere ekranet i kopjon vete Windows-i
    int failed, missed, faulty; // faulty = koha e deshtimit te fundit
    long tidied; // sa memorie mbeti pas pastrimit te fundit
    /// <summary>Gjendja per dritaren e cilesimeve.</summary>
    public volatile string State = "po niset…";
    static string wrong = ""; // arsyeja e fundit pse diçka s'u hap
    Glove glove;
    World owner;         // bota ku nisi shtypja e miut
    bool was;
    Point asked = new Point(int.MinValue, 0);
    bool icon;

    public DesktopShow()
    {
        thread = new Thread(Run) { IsBackground = true, Name = "desktopi", Priority = ThreadPriority.BelowNormal };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
    }

    public void Apply(Settings s)
    {
        settings = s;
        wake.Set();
    }

    /// <summary>Ekranet kane ndryshuar.</summary>
    public void Rebuild()
    {
        rebuild = true;
        wake.Set();
    }

    public void Stop()
    {
        running = false;
        wake.Set();
        thread.Join(2000);
    }

    void Run()
    {
        var clock = Stopwatch.StartNew();
        while (running)
        {
            try
            {
                Play(clock);
            }
            catch (Exception e)
            {
                // kursori vazhdon edhe pa animacionin e desktopit; ky provohet edhe disa here
                Trace.WriteLine(e);
                Fault();
                State = "u ndal nga një gabim: " + e.Message;
            }
            try
            {
                Close();
            }
            catch (Exception e)
            {
                Trace.WriteLine(e);
            }
            if (running)
            {
                wake.WaitOne(failed < 8 ? 1000 : 30000); // pas shume deshtimesh provon me rralle, por kurre s'heq dore
            }
        }
    }

    void Fault()
    {
        failed++;
        faulty = Environment.TickCount;
    }

    void Play(Stopwatch clock)
    {
        double checkedAt = -9, rate = 60; // sa here ne sekonde rifreskohet ekrani, i matur vete
        int frame = 0, flushes = 0, hasty = 0;
        while (running)
        {
            Native.MSG message;
            while (Native.PeekMessage(out message, IntPtr.Zero, 0, 0, 1))
            {
                Native.DispatchMessage(ref message);
            }
            Settings s = settings;
            if (!s.Desktop)
            {
                Close();
                wake.WaitOne();
                flushes = failed = missed = 0; // ndezja nga perdoruesi eshte fillim i ri
                continue;
            }
            double now = clock.Elapsed.TotalSeconds;
            if (now - checkedAt > 0.5 || rebuild)
            {
                // kur desktopi ishte i mbuluar nuk ka çka matet, ndaj mbahet ritmi i fundit
                rate = flushes > 10 ? flushes / (now - checkedAt) : rate;
                flushes = 0;
                checkedAt = now;
                Look(s);
            }
            Scene scene = Scenery.For(s, DateTime.Now);
            // rreth 30 kuadro ne sekonde ne çdo ekran (60 Hz, 144 Hz…), te lidhura me te qe levizja te mos dridhet; topi ne dore ndjek miun me rreth 60
            bool full = ++frame % Every(rate, 30) == 0, quick = frame % Every(rate, 60) == 0;
            if (worlds.Exists(world => world.Holding) ? quick : full)
            {
                Follow(s);
            }
            foreach (World world in worlds)
            {
                if (!world.Covered && (world.Holding ? quick : full))
                {
                    world.At(now, scene, s);
                }
            }
            if (sheets.TrueForAll(sheet => sheet.Covered))
            {
                Native.MsgWaitForMultipleObjectsEx(0, IntPtr.Zero, 400, 0x4FF, 4);
            }
            else
            {
                double from = clock.Elapsed.TotalSeconds;
                bool broken = Native.DwmFlush() != 0;
                // kur ekrani eshte i fikur, DwmFlush mund te kthehet pa pritur: pa kete, filli do te rrotullohej kot
                hasty = clock.Elapsed.TotalSeconds - from < 0.0005 ? Math.Min(hasty + 1, 20) : 0;
                if (broken || hasty == 20)
                {
                    Thread.Sleep(16);
                }
                flushes++;
            }
        }
    }

    /// <summary>Çdo te satin rifreskim te ekranit vizatohet, qe te dalin afersisht wanted kuadro ne sekonde.</summary>
    static int Every(double rate, double wanted) { return Math.Max(1, (int)Math.Round(rate / wanted)); }

    void Close()
    {
        if (glove != null)
        {
            Glove last = glove;
            glove = null;
            last.Dispose();
        }
        owner = null;
        var old = new List<Sheet>(sheets);
        // te zbrazura qe tani: nje gabim gjate mbylljes s'duhet te lere dritare te vdekura ne liste
        sheets.Clear();
        worlds.Clear();
        foreach (Sheet sheet in old)
        {
            try
            {
                sheet.Dispose();
            }
            catch (Exception e)
            {
                Trace.WriteLine(e);
            }
        }
        Accelerate(false);
    }

    static void Accelerate(bool on)
    {
        if (gpu != null)
        {
            gpu.Dispose();
            gpu = null;
        }
        if (on)
        {
            try
            {
                gpu = new Gpu();
            }
            catch (Exception e)
            {
                wrong = e.Message;
                Trace.WriteLine(e);
            }
        }
    }

    /// <summary>I tregon çdo ekrani ku eshte miu, por vetem kur poshte tij eshte desktopi e jo nje dritare.</summary>
    void Follow(Settings s)
    {
        Point at = Cursor.Position;
        bool left = Native.GetAsyncKeyState(SystemInformation.MouseButtonsSwapped ? 2 : 1) < 0, any = left || Native.GetAsyncKeyState(SystemInformation.MouseButtonsSwapped ? 1 : 2) < 0;
        Sheet over = null;
        if (left && owner != null)
        {
            over = owner.Sheets.Find(sheet => sheet.Bounds.Contains(at)); // shtypja vazhdon edhe te ekrani tjeter
        }
        else
        {
            owner = null;
            if ((s.Touch || Rival != null && Rival.Playing) && icons != IntPtr.Zero && Native.GetAncestor(Native.WindowFromPoint(at), 2) == Native.GetAncestor(icons, 2))
            {
                over = sheets.Find(sheet => !sheet.Covered && sheet.Bounds.Contains(at));
            }
        }
        if (left && !was)
        {
            // gjate lojes shtypja mbi nje ikone eshte e ikones, jo e armes
            owner = glove != null && !glove.Shown && Rival != null && Rival.Playing ? null : worlds.Find(world => world.Sheets.Contains(over));
        }
        was = left;
        bool plays = Rival != null && Rival.Playing;
        // tastet shikohen vetem gjate lojes dhe vetem kur vete desktopi eshte dritarja aktive
        int keys = plays && icons != IntPtr.Zero && IsDesktop(Native.GetForegroundWindow()) ? Pressed() : 0;
        worlds.ForEach(world => world.Keys(keys));
        if (glove != null)
        {
            glove.Wakes = plays;
        }
        World here = worlds.Find(world => world.Sheets.Contains(over));
        foreach (World world in worlds)
        {
            world.Mouse(world == here ? over : null, at, left && owner == world);
        }

        if (glove == null || any && glove.Shown && owner != null)
        {
            return;
        }
        if (any || over == null || !here.Grabs(over, at) || Icon(at))
        {
            glove.Hide();
        }
        else
        {
            glove.Place(at);
        }
    }

    /// <summary>Kater shigjetat dhe Space; asnje tast tjeter s'shikohet.</summary>
    static int Pressed()
    {
        int now = 0;
        for (int i = 0; i < 5; i++)
        {
            now |= Native.GetAsyncKeyState(new[] { 0x25, 0x27, 0x26, 0x28, 0x20 }[i]) < 0 ? 1 << i : 0;
        }
        return now;
    }

    /// <summary>Explorer pyetet vetem kur miu ka levizur.</summary>
    bool Icon(Point at)
    {
        if (at != asked)
        {
            asked = at;
            icon = glove.IconAt(at);
        }
        return icon;
    }

    /// <summary>
    /// Figurat e perdorura i lirojme sapo te behen 12 MB (pushimi zgjat pak milisekonda). Vete, .NET pret deri ne rreth 100 MB,
    /// sepse kompjuteri ka memorie boll, dhe programi do te dukej shume me i rende se ç'eshte.
    /// </summary>
    void Tidy()
    {
        long now = GC.GetTotalMemory(false);
        if (now - tidied > 12 << 20)
        {
            GC.Collect();
            now = GC.GetTotalMemory(false);
            tidied = now;
        }
        tidied = Math.Min(tidied, now);
    }

    /// <summary>Dy here ne sekonde: a jane dritaret ne vend (Explorer mund te jete rinisur) dhe a shihet desktopi.</summary>
    void Look(Settings s)
    {
        if (sheets.Exists(sheet => sheet.Broken))
        {
            // karta grafike u rinis (p.sh. u perditesua); pas disa heresh vazhdohet pa te
            Fault();
            rebuild = true;
        }
        else if (failed > 0 && sheets.Count > 0 && Environment.TickCount - faulty > 60000)
        {
            failed = 0; // nje minute pa gabime: te vjetrat s'numerohen me
        }
        Tidy();
        if (rebuild || sheets.Exists(sheet => !Native.IsWindow(sheet.Host.Handle)))
        {
            rebuild = false;
            Close();
        }
        if (sheets.Count == 0)
        {
            IntPtr parent, above;
            if (!Place(out parent, out above, missed >= 2))
            {
                missed++;
                State = "po kërkohet vendi pas ikonave…";
                return;
            }
            missed = 0;
            Accelerate(failed < 4);
            worlds.AddRange(Worlds(parent, above));
            worlds.ForEach(world => sheets.AddRange(world.Sheets));
            worlds.ForEach(world => world.Meet(Rival));
            glove = above == IntPtr.Zero ? null : new Glove(parent, icons);
        }

        // lojen e nisi vete perdoruesi, ndaj ajo vazhdon edhe me bateri
        bool rest = s.SaveBattery && !(Rival != null && Rival.Playing) && SystemInformation.PowerStatus.PowerLineStatus == PowerLineStatus.Offline || !Native.DesktopIsOpen();
        sheets.ForEach(sheet => sheet.Covered = rest);
        if (rest)
        {
            State = Native.DesktopIsOpen() ? "në pushim, sepse laptopi punon me bateri (ndryshohet te Të përgjithshme)." : "në pushim, ekrani është i kyçur.";
            return;
        }
        // dritaret vijne nga lart poshte. "Shfaq desktopin" (Win+D) e ngre desktopin mbi ato qe s'ulen dot, ndaj ato nen te s'mbulojne gje
        IntPtr ground = icons != IntPtr.Zero ? Native.GetAncestor(icons, 2) : Native.GetShellWindow();
        Native.EnumWindows((window, nothing) =>
        {
            if (window == ground)
            {
                return false;
            }
            if (!Native.IsWindowVisible(window) || Native.IsIconic(window))
            {
                return true;
            }
            // shtresat e tejdukshme (si vete kursori) dhe desktopi s'e mbulojne asgje
            int style = Native.GetWindowLong(window, -20), cloaked;
            if ((style & (Native.WS_EX_TRANSPARENT | Native.WS_EX_LAYERED | Native.WS_EX_NOREDIRECTIONBITMAP)) != 0 && !Zoomed(window)
                || Native.DwmGetWindowAttribute(window, 14, out cloaked, 4) == 0 && cloaked != 0 || IsDesktop(window))
            {
                return true;
            }
            Native.RECT at;
            Native.GetWindowRect(window, out at);
            var area = Rectangle.FromLTRB(at.Left, at.Top, at.Right, at.Bottom);
            foreach (Sheet sheet in sheets)
            {
                if (!sheet.Covered)
                {
                    Rectangle seen = Screen.FromRectangle(sheet.Bounds).WorkingArea;
                    seen.Inflate(-8, -8);
                    sheet.Covered = area.Contains(seen) && !Peeks(seen, ground);
                }
            }
            return true;
        }, IntPtr.Zero);
        int open = sheets.FindAll(sheet => !sheet.Covered).Count;
        State = open == 0 ? "në pushim, sepse dritaret e mbulojnë desktopin."
            : "duket në " + open + (open == 1 ? " ekran" : " ekrane") + (sheets.TrueForAll(sheet => sheet.Fast) ? ", me kartën grafike." : ", pa kartën grafike" + (wrong.Length > 0 ? " (" + wrong + ")." : "."));
    }

    /// <summary>A shihet desktopi ne ndonje nga pese pika: disa programe mbajne siper nje dritare te tejdukshme sa krejt ekrani.</summary>
    static bool Peeks(Rectangle area, IntPtr ground)
    {
        for (int i = 0; i < 5; i++)
        {
            var at = new Point(area.X + area.Width * (i == 4 ? 2 : 1 + i % 2 * 2) / 4, area.Y + area.Height * (i == 4 ? 2 : 1 + i / 2 * 2) / 4);
            if (Native.GetAncestor(Native.WindowFromPoint(at), 2) == ground)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Dritaret e vete desktopit s'e mbulojne ate. Para Windows 11 24H2 ikonat dhe sfondi jane dritare "WorkerW" sa krejt ekrani.
    /// </summary>
    static bool IsDesktop(IntPtr window)
    {
        if (window == Native.GetShellWindow() || icons != IntPtr.Zero && window == Native.GetAncestor(icons, 2))
        {
            return true;
        }
        var name = new System.Text.StringBuilder(16);
        Native.GetClassName(window, name, name.Capacity);
        return name.ToString() == "WorkerW" || name.ToString() == "Progman";
    }

    static bool Zoomed(IntPtr window) { return Native.IsZoomed(window); }

    /// <summary>
    /// Gjen vendin mes sfondit dhe ikonave: dritarja prind dhe ajo qe duhet te mbetet mbi ne.
    /// anyway = kur Explorer-i s'e ndan sfondin nga ikonat, vizatohet mbi ikonat; klikimet kalojne pertej.
    /// </summary>
    static bool Place(out IntPtr parent, out IntPtr above, bool anyway)
    {
        IntPtr shell = Native.FindWindowEx(IntPtr.Zero, IntPtr.Zero, "Progman", null);
        icons = Native.FindWindowEx(shell, IntPtr.Zero, "SHELLDLL_DefView", null);
        // Explorer e ndan sfondin nga ikonat vetem kur i kerkohet; kerkesa e perseritur s'ndryshon gje
        IntPtr result;
        Native.SendMessageTimeout(shell, 0x052C, (IntPtr)0xD, (IntPtr)1, 0, 1000, out result);
        if (icons != IntPtr.Zero && (Native.GetWindowLong(icons, -20) & Native.WS_EX_LAYERED) != 0)
        {
            // Windows 11 24H2 e me vone: ikonat jane nje shtrese me vete mbi sfondin
            parent = shell;
            above = icons;
            return true;
        }
        // versionet me te vjetra: sfondi eshte nje dritare me vete pas asaj te ikonave
        IntPtr found = IntPtr.Zero;
        Native.EnumWindows((window, nothing) =>
        {
            IntPtr view = Native.FindWindowEx(window, IntPtr.Zero, "SHELLDLL_DefView", null);
            if (view != IntPtr.Zero)
            {
                icons = view;
                found = Native.FindWindowEx(IntPtr.Zero, window, "WorkerW", null);
                Native.RECT at;
                Rectangle main = Screen.PrimaryScreen.Bounds;
                // ka edhe dritare te tjera "WorkerW", te vogla dhe te fshehura
                if (!Native.IsWindowVisible(found) || !Native.GetWindowRect(found, out at) || at.Right - at.Left < main.Width || at.Bottom - at.Top < main.Height)
                {
                    found = IntPtr.Zero;
                }
            }
            return true;
        }, IntPtr.Zero);
        parent = found != IntPtr.Zero || !anyway || icons == IntPtr.Zero ? found : Native.GetAncestor(icons, 2);
        above = IntPtr.Zero;
        return parent != IntPtr.Zero;
    }
}
