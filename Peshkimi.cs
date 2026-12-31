// Shiu: anija me femijen qe peshkon dhe peshqit qe kapen me mi.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

public sealed partial class Scenery
{
    sealed class Fish { public double X, Deep, Speed, Phase, Age; public int Way, Color; }

    static readonly int[] FishColors = { 0xF28C38, 0xE9C46A, 0x8FB8DE, 0xE76F6F, 0xB6D36B };
    static readonly string[] BiteWords = { "Kapi, kapi!", "O, po tërheq!", "Diçka e madhe!" };
    static readonly string[] CatchWords = { "Krap, pesë kile!", "Sonte hamë peshk!", "Qe, sa krahu im!", "Kështu peshkohet, bre!" };
    static readonly string[] BootWords = { "Një çizme e vjetër...", "Kush e hodhi këtë?!", "Po çiftin ku e ka?" };
    static readonly string[] ThankWords = { "Faleminderit, o mjeshtër!", "Ti po peshkon më mirë!", "Hajde në anije edhe ti!" };
    static readonly string[] FishWords = { "Më ra peshk nga qielli!", "Peshku fluturues, bre!" };

    readonly List<Fish> fish = new List<Fish>();
    bool ship, line;
    double shipX, rock, bobX, bobY;
    int hooked; // 0 asgje, 1 peshk, 2 çizme
    int hookedColor;

    void ForgetShip()
    {
        fish.Clear();
        ship = line = false;
        rock = hooked = 0;
    }

    // ---- peshqit

    double Depth(double x) { return Math.Max(0, heap[Math.Max(0, Math.Min(width - 1, (int)x))]); }

    double FishY(Fish f) { return floor - (0.2 + 0.5 * f.Deep) * Depth(f.X); }

    void SwimFish(double dt)
    {
        int many = level < 0.35 ? 0 : (int)Math.Max(3, width / (330 * large));
        if (fish.Count < many && random.NextDouble() < 2 * dt)
        {
            fish.Add(new Fish { X = Between(0, width), Deep = Between(0, 1), Speed = Between(26, 60), Way = random.Next(2) * 2 - 1, Phase = Between(0, 6), Color = FishColors[random.Next(FishColors.Length)] });
        }
        for (int i = fish.Count - 1; i >= 0; i--)
        {
            Fish f = fish[i];
            f.Age += dt;
            double fast = f.Speed;
            if (mouse && held == null && Math.Abs(mouseX - f.X) < 70 * large && mouseY > Bottom(mouseX) - 20 * large)
            {
                // miu e tremb pak, por jo aq sa te mos kapet
                f.Way = f.X < mouseX ? -1 : 1;
                fast *= 1.8;
            }
            f.Phase += fast * dt * 0.25;
            f.X += f.Way * fast * unit * dt;
            f.Way = f.X < 0 ? 1 : f.X > width ? -1 : f.Way;
            if (level < 0.2)
            {
                fish.RemoveAt(i);
            }
        }
    }

    Fish FishAt(double x, double y)
    {
        return scene != Scene.Rain ? null : fish.Find(f => Math.Abs(f.X - x) < 24 * large && Math.Abs(FishY(f) - y) < 16 * large);
    }

    void PaintFish(double x, double y, int color, double phase, bool left, double size, float clear)
    {
        int wag = (int)Math.Floor((phase - Math.Floor(phase)) * 6), kind = Array.IndexOf(FishColors, color);
        Sprite picture = Piece(8000 + (size > 1.2 ? 200 : 0) + kind * 20 + wag * 2 + (left ? 1 : 0), () => Figure.Fish(color, Math.Sin(wag * Math.PI / 3), left, size * large));
        Put(picture, (int)(x - picture.Width / 2.0), (int)(y - picture.Height / 2.0), clear);
    }

    // ---- anija

    /// <summary>Fundi i anijes: noton mbi uje, me nje pjese poshte tij.</summary>
    double Keel { get { return Math.Min(floor, floor - level * WaterDeep * large + 17 * large) + 1.6 * large * Math.Sin(time * 1.7); } }

    bool Sail(double to, double speed)
    {
        double step = speed * large * tick * Haste(shipX);
        bool there = shipX + step >= to;
        shipX = there ? to : shipX + step;
        kidX = shipX + 52 * large;
        if (!there && random.NextDouble() < 5 * tick)
        {
            Throw(shipX + 112 * large, Bottom(shipX + 112 * large), Between(10, 70), -Between(30, 90), Between(1.2, 2.6), 0xE6F4FF, 0.8);
        }
        return there;
    }

    /// <summary>Maja e kallamit ne ekran.</summary>
    PointF RodTip()
    {
        PointF hand = Figure.Hand(pose);
        double a = pose.Tilt * Math.PI / 180;
        return new PointF((float)(kidX + (hand.X + Figure.RodLong * Math.Cos(a)) * large), (float)(Stand - (hand.Y + Figure.RodLong * Math.Sin(a)) * large - lift * large));
    }

    /// <summary>Anija hyn nga e majta, ndalet dy here per te peshkuar dhe del nga e djathta.</summary>
    IEnumerable<int> Fishing()
    {
        double part;
        ship = true;
        shipX = -140 * large;
        Enter(shipX, 3, Figure.Rod);
        pose.Near = 66;
        pose.Tilt = 58;
        foreach (double stop in new[] { Home.Left + Home.Width * 0.32, Home.Left + Home.Width * 0.62 })
        {
            while (!Sail(stop, 85))
            {
                yield return 0;
            }
            while (!Passes(0.6, out part))
            {
                pose.Near = Blend(66, 140, part); // kallami mbrapa
                pose.Tilt = Blend(58, 118, part);
                yield return 0;
            }
            line = true;
            double toX = shipX + 176 * large;
            while (!Passes(0.6, out part))
            {
                pose.Near = Blend(140, 66, part * 2);
                pose.Tilt = Blend(118, 34, part * 2);
                PointF from = RodTip();
                bobX = from.X + (toX - from.X) * part;
                bobY = from.Y + (Bottom(toX) - from.Y) * part - 50 * large * Math.Sin(Math.PI * part);
                yield return 0;
            }
            Puff(bobX, bobY, 8, 0xBFE0FF, 0.6);
            double patience = Between(3.5, 6.5);
            while (!Passes(patience, out part))
            {
                bobY = Bottom(bobX) + 1.5 * large * Math.Sin(time * 3);
                pose.Tilt = 34 + 2 * Math.Sin(time * 1.3);
                yield return 0;
            }
            Say(Who.Child, BiteWords);
            while (!Passes(1.5, out part))
            {
                bobX = toX + 9 * large * Math.Sin(part * 34);
                bobY = Bottom(bobX) + (5 + 5 * Math.Sin(part * 26)) * large;
                pose.Lean = -12;
                pose.Tilt = 48 + 9 * Math.Sin(part * 30);
                if (random.NextDouble() < 14 * tick)
                {
                    Puff(bobX, Bottom(bobX), 3, 0xBFE0FF, 0.7);
                }
                yield return 0;
            }
            hooked = random.Next(4) == 0 ? 2 : 1;
            hookedColor = FishColors[random.Next(FishColors.Length)];
            Puff(bobX, Bottom(bobX), 18, 0xBFE0FF, 1.2);
            double fromX = bobX, fromY = Bottom(bobX);
            while (!Passes(0.9, out part))
            {
                pose.Tilt = Blend(48, 82, part * 1.6);
                pose.Near = Blend(66, 105, part * 1.6);
                double toY = Stand - 34 * large;
                bobX = fromX + (kidX + 34 * large - fromX) * Ease(part);
                bobY = fromY + (toY - fromY) * Ease(part) - 90 * large * Math.Sin(Math.PI * part);
                yield return 0;
            }
            pose.Lean = 0;
            line = false;
            Say(Who.Child, hooked == 2 ? BootWords : CatchWords);
            if (hooked == 1)
            {
                foreach (int i in Cheer(3))
                {
                    yield return i;
                }
            }
            else
            {
                while (!Passes(1.4, out part))
                {
                    yield return 0;
                }
            }
            hooked = 0;
            pose.Near = 66;
            pose.Tilt = 58;
        }
        while (!Sail(width + 150 * large, 95))
        {
            pose.Far = 150 + 22 * Math.Sin(time * 11);
            yield return 0;
        }
        ship = kid = false;
        since = 0.3;
        round++;
    }

    void PaintShip(float clear)
    {
        if (!ship)
        {
            return;
        }
        int lean = (int)Math.Round(1.4 * Math.Sin(time * 1.3) + 7 * rock * Math.Sin(time * 9));
        Sprite hull = Piece(8600 + lean, () => Figure.Ship(lean, large));
        Put(hull, (int)(shipX - hull.Width / 2.0), (int)(Keel - hull.Height), clear);
        if (line)
        {
            PointF tip = RodTip();
            Cord(tip.X, tip.Y, bobX, bobY, clear);
            if (hooked == 0)
            {
                Sprite bob = Piece(8590, () => new Sprite(12, 14, large, g => { Sprite.Oval(g, 0xFFFFFF, 6, 8, 9, 9); Sprite.Oval(g, 0xE0392F, 6, 6, 9, 7); }));
                Put(bob, (int)(bobX - 6 * large), (int)(bobY - 8 * large), clear);
            }
        }
        if (hooked == 1)
        {
            PaintFish(line ? bobX : kidX + 34 * large, line ? bobY : Stand - (34 + lift) * large, hookedColor, time * 3, true, 1.7, clear);
        }
        else if (hooked == 2)
        {
            Sprite boot = Piece(8591, () => new Sprite(30, 32, large, g =>
            {
                Sprite.Shape(g, 0x4A3628, 6, 2, 17, 2, 18, 17, 28, 22, 28, 28, 6, 28);
                Sprite.Shape(g, 0x2E2119, 5, 27, 29, 27, 29, 31, 5, 31);
                Sprite.Line(g, 0x8A6A4C, 2, 7, 6, 16, 6);
            }));
            Put(boot, (int)((line ? bobX : kidX + 34 * large) - 15 * large), (int)((line ? bobY : Stand - 34 * large) - 10 * large), clear);
        }
    }

    /// <summary>Fija e peshkimit, pak e varur.</summary>
    void Cord(double x0, double y0, double x1, double y1, float clear)
    {
        int steps = (int)Math.Max(Math.Abs(x1 - x0), Math.Abs(y1 - y0)) + 1;
        double sag = 12 * large;
        int left = (int)Math.Min(x0, x1) - 1, top = (int)Math.Min(y0, y1) - 1;
        Rectangle one = Rectangle.Intersect(box, Rectangle.FromLTRB(left, top, (int)Math.Max(x0, x1) + 2, (int)(Math.Max(y0, y1) + sag) + 2));
        if (one.Width <= 0 || one.Height <= 0 || !Shows(one))
        {
            return;
        }
        marks.Add(one);
        for (int i = 0; i <= steps; i++)
        {
            double t = i / (double)steps;
            int x = (int)(x0 + (x1 - x0) * t), y = (int)(y0 + (y1 - y0) * t + sag * 4 * t * (1 - t));
            if (one.Contains(x, y))
            {
                Over(y * width + x, 240, 245, 250, 0.8f * clear);
            }
        }
    }
}

static partial class Figure
{
    public const int Rod = 7;
    public const double RodLong = 48;

    /// <summary>Peshk qe shikon djathtas; wag = bishti (-1..1).</summary>
    public static Sprite Fish(int color, double wag, bool left, double scale)
    {
        return new Sprite(34, 20, scale, g =>
        {
            if (left)
            {
                g.TranslateTransform(34, 0);
                g.ScaleTransform(-1, 1);
            }
            int dark = Sprite.Mix(color, 0, 0.25);
            float tail = (float)(3 * wag);
            Sprite.Shape(g, dark, 11, 10, 1, 3 + tail, 4, 10 + tail, 1, 17 + tail);
            Sprite.Shape(g, dark, 14, 5, 22, 1, 23, 6);
            Sprite.Oval(g, color, 20, 10, 23, 12);
            Sprite.Oval(g, Sprite.Mix(color, 0xFFFFFF, 0.5), 20, 13, 16, 5);
            Sprite.Shape(g, dark, 17, 10, 13, 14 + tail / 2, 20, 12);
            Sprite.Oval(g, 0xFFFFFF, 27, 8.5, 5, 5);
            Sprite.Oval(g, 0x1E222C, 27.8, 8.5, 2.6, 2.6);
        });
    }

    /// <summary>Anija e peshkimit, me keshtjelle majtas dhe vend per femijen djathtas.</summary>
    public static Sprite Ship(double lean, double scale, string name = "TEUTA", int color = 0x1F5FA8, bool left = false)
    {
        return new Sprite(260, 170, scale, g =>
        {
            if (left)
            {
                g.TranslateTransform(260, 0);
                g.ScaleTransform(-1, 1);
                lean = -lean;
            }
            g.TranslateTransform(130, 150);
            g.RotateTransform((float)lean);
            g.TranslateTransform(-130, -150);
            Sprite.Line(g, 0x6B4A2E, 4, 92, 112, 92, 22); // direku
            Sprite.Shape(g, 0xE0262B, 92, 22, 92, 42, 56, 38, 64, 32, 56, 26);
            Sprite.Line(g, 0x59616E, 1.2, 92, 26, 16, 116);
            Sprite.Shape(g, 0x33384A, 34, 62, 50, 62, 52, 88, 32, 88); // oxhaku
            Sprite.Shape(g, 0xE0262B, 33.4f, 68, 50.6f, 68, 51.2f, 76, 32.8f, 76);
            Sprite.Shape(g, 0xF7F3EA, 30, 84, 112, 84, 116, 124, 28, 124); // kabina
            Sprite.Shape(g, 0xC8553D, 24, 78, 118, 78, 120, 86, 22, 86);
            foreach (int x in new[] { 46, 70, 94 })
            {
                Sprite.Oval(g, 0x33384A, x, 102, 17, 17);
                Sprite.Oval(g, 0xBFE3FA, x, 102, 12.5, 12.5);
                Sprite.Oval(g, 0xFFFFFF, x - 2, 100, 4, 3);
            }
            Sprite.Shape(g, color, 10, 114, 122, 118, 200, 116, 252, 100, 228, 152, 212, 164, 40, 164, 22, 150); // trupi
            Sprite.Shape(g, 0xF7F3EA, 10, 114, 122, 118, 200, 116, 252, 100, 249, 108, 201, 123, 122, 125, 12, 121);
            Sprite.Shape(g, 0xB23A32, 20, 146, 231, 146, 226, 154, 212, 164, 40, 164, 22, 150);
            using (var font = new Font("Segoe UI Semibold", 15, GraphicsUnit.Pixel))
            {
                GraphicsState before = g.Save();
                if (left)
                {
                    // emri lexohet drejt edhe kur anija shikon majtas
                    g.TranslateTransform(142 + g.MeasureString(name, font, 1000, StringFormat.GenericTypographic).Width, 0);
                    g.ScaleTransform(-1, 1);
                    g.TranslateTransform(-142, 0);
                }
                g.DrawString(name, font, Brushes.White, 142, 124, StringFormat.GenericTypographic);
                g.Restore(before);
            }
            Sprite.Oval(g, 0xF7F3EA, 60, 135, 18, 18); // gomon shpetimi
            Sprite.Oval(g, 0xE0262B, 60, 135, 18, 18, 120);
            Sprite.Oval(g, color, 60, 135, 9, 9);
        });
    }
}
