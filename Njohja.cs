// Njeh kursoret qe programet i sjellin vete (Chrome, Edge, Excel, Explorer, WinForms…) nga pamja e tyre.
// Windows-i s'thote se cfare perfaqesojne, dhe cdo program i numeron ndryshe. Shembujt jane te NjohjaTeDhenat.cs.

using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;

public static partial class Recognizer
{
    const int Grid = 16, Canvas = 128;
    /// <summary>Sa mund te ndryshoje nga shembulli (0 = njesoj, 1 = krejt tjeter). I rrepte, qe te mos ngaterrohet asgje.</summary>
    const float Close = 0.1f;

    /// <summary>Pamja e nje kursori pa madhesine: sa e mbushur dhe sa e erret eshte cdo pjese e tij.</summary>
    sealed class Look
    {
        public int Kind;
        public float Aspect;
        public readonly float[] Parts = new float[2 * Grid * Grid];
    }

    static readonly Look[] examples = Array.ConvertAll(Data(), Parse);

    /// <summary>Indeksi te Shape.All, ose -1 kur kursori s'njihet dhe duhet te mbetet ashtu si eshte.</summary>
    public static int Find(IntPtr cursor)
    {
        Look look = See(cursor);
        if (look == null)
        {
            return -1;
        }
        int found = -1;
        float best = Close;
        foreach (Look e in examples)
        {
            if (Math.Abs(e.Aspect - look.Aspect) > 0.2f * e.Aspect)
            {
                continue;
            }
            float apart = 0, all = 0;
            for (int i = 0; i < e.Parts.Length; i++)
            {
                apart += Math.Abs(e.Parts[i] - look.Parts[i]);
                all += e.Parts[i] + look.Parts[i];
            }
            if (apart < best * all)
            {
                best = apart / all;
                found = e.Kind;
            }
        }
        return found;
    }

    /// <summary>Shkruan nje shembull per NjohjaTeDhenat.cs (shih vegla/gjenero-njohjen.ps1).</summary>
    public static string Describe(IntPtr cursor, int kind)
    {
        Look look = See(cursor);
        if (look == null)
        {
            return null;
        }
        var text = new StringBuilder(kind + ":" + (int)Math.Round(look.Aspect * 100) + ":");
        foreach (float part in look.Parts)
        {
            text.Append(((int)Math.Round(part * 15)).ToString("x"));
        }
        return text.ToString();
    }

    static Look Parse(string line)
    {
        string[] words = line.Split(':');
        var look = new Look { Kind = int.Parse(words[0]), Aspect = int.Parse(words[1]) / 100f };
        for (int i = 0; i < look.Parts.Length; i++)
        {
            look.Parts[i] = int.Parse(words[2].Substring(i, 1), NumberStyles.HexNumber) / 15f;
        }
        return look;
    }

    static Look See(IntPtr cursor)
    {
        int[] black = Draw(cursor, Color.Black), white = Draw(cursor, Color.White);
        var ink = new bool[Canvas * Canvas];
        var dark = new bool[Canvas * Canvas];
        int left = Canvas, top = Canvas, right = -1, bottom = -1;
        for (int i = 0; i < ink.Length; i++)
        {
            int b = black[i] >> 8 & 255, w = white[i] >> 8 & 255;
            ink[i] = w - b < 150; // edhe ata qe permbysin ngjyren poshte (w < b)
            if (ink[i])
            {
                dark[i] = b < 128 || w < b;
                left = Math.Min(left, i % Canvas);
                right = Math.Max(right, i % Canvas);
                top = Math.Min(top, i / Canvas);
                bottom = Math.Max(bottom, i / Canvas);
            }
        }
        int width = right - left + 1, height = bottom - top + 1;
        if (width < 6 || height < 6)
        {
            return null;
        }
        const int Dense = 4;
        var look = new Look { Aspect = width / (float)height };
        for (int j = 0; j < Grid * Dense; j++)
        {
            for (int i = 0; i < Grid * Dense; i++)
            {
                int at = (top + (int)((j + 0.5f) * height / (Grid * Dense))) * Canvas + left + (int)((i + 0.5f) * width / (Grid * Dense));
                int part = j / Dense * Grid + i / Dense;
                look.Parts[part] += ink[at] ? 1f / (Dense * Dense) : 0;
                look.Parts[Grid * Grid + part] += dark[at] ? 1f / (Dense * Dense) : 0;
            }
        }
        return look;
    }

    static int[] Draw(IntPtr cursor, Color ground)
    {
        var pixels = new int[Canvas * Canvas];
        using (var bitmap = new Bitmap(Canvas, Canvas, PixelFormat.Format32bppRgb))
        {
            using (var g = Graphics.FromImage(bitmap))
            {
                g.Clear(ground);
                IntPtr dc = g.GetHdc();
                Native.DrawIconEx(dc, 0, 0, cursor, 0, 0, 0, IntPtr.Zero, Native.DI_NORMAL); // 0 = madhesia e vet
                g.ReleaseHdc(dc);
            }
            BitmapData data = bitmap.LockBits(new Rectangle(0, 0, Canvas, Canvas), ImageLockMode.ReadOnly, bitmap.PixelFormat);
            Marshal.Copy(data.Scan0, pixels, 0, pixels.Length);
            bitmap.UnlockBits(data);
        }
        return pixels;
    }
}
