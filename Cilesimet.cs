// Cilesimet, ikona prane ores, nisja me Windows-in dhe dritarja ku ndryshohet gjithçka.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Runtime;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

/// <summary>Zgjedhjet e perdoruesit; ruhen si "emri=numri" ne KursoriBute.txt prane programit.</summary>
public sealed class Settings
{
    public Look Look = Look.Glass;
    public int Color = 0x3B82F6, Feel = 0, Size = 100, ResizeSize = 115, Density = 45, Shadow = 60, Wobble = 60;
    /// <summary>Kur rrotullohet rrota e miut: 0 = figura e rrotes, 1 = kursori hidhet lehte, 2 = asgje.</summary>
    public int Wheel;
    /// <summary>Animacioni rreth kursorit, sa i forte eshte dhe kur del.</summary>
    public Effect Effect = Effect.Auto;
    public int Power = 60;
    public bool OnClick = true, OnMove = true, OnWheel = true;

    /// <summary>Animacioni ne desktop, prapa ikonave.</summary>
    public bool Desktop, SaveBattery = true;
    /// <summary>Miu luan me skenen: hap boren, mbledh topa, shtyn gjethet.</summary>
    public bool Touch = true;
    public Scene Scene = Scene.Season;
    /// <summary>Skena e secilës stine: dimer, pranvere, vere, vjeshte.</summary>
    public readonly Scene[] Seasons = { Scene.Snow, Scene.Petals, Scene.Fireflies, Scene.Leaves };
    /// <summary>Sasia, madhesia dhe dukshmeria ne perqind, shpejtesia (50 = e zakonshme), era (-100 majtas deri 100 djathtas) dhe sa shpesh vijne ngjarjet.</summary>
    public int Amount = 50, SceneSize = 100, SceneSpeed = 50, Wind = 10, Opacity = 90, Often = 50;
    /// <summary>Ngjarjet e ndezura, nje bit per secilen, sipas radhes: dordoleci, makina e bores, lulet, feneri, gjethet, varka, urimi.</summary>
    public int Stories = 255;
    /// <summary>Loja me shok: 0 = anije me top, 1 = topa bore, 2 = hark e shigjeta; dhe emri qe sheh ai (bosh = ai i Windows-it).</summary>
    public int Weapon;
    public string Nick = "";

    public string Name { get { return Link.Clean(Nick.Length > 0 ? Nick : Environment.UserName); } }

    public bool Has(int story) { return (Stories >> story & 1) != 0; }

    public bool Plow { get { return Has(1); } }

    /// <summary>A ka kjo skene ngjarje te ndezur.</summary>
    public bool Tells(Scene scene)
    {
        switch (scene)
        {
            case Scene.Snow: return Has(0);
            case Scene.Petals: return Has(2);
            case Scene.Fireflies: return Has(3);
            case Scene.Leaves: return Has(4);
            case Scene.Rain: return Has(5);
            case Scene.Fireworks: return Has(6);
            default: return false;
        }
    }
    /// <summary>Kursori duket edhe ne foto te ekranit; xhami atehere s'mund ta lexoje sfondin.</summary>
    public bool Shared;
    /// <summary>Kthe kursorin e zakonshem kur dikush lidhet nga larg.</summary>
    public bool Yield = true;

    static string File { get { return Path.ChangeExtension(Application.ExecutablePath, ".txt"); } }

    /// <summary>Pika ekrani per nje njesi te figurave.</summary>
    public static double Scale(int size, uint dpi) { return 1.2 * size / 100 * dpi / 96; }

    public static Settings Load()
    {
        var s = new Settings();
        try
        {
            foreach (string line in System.IO.File.ReadAllLines(File))
            {
                string[] words = line.Split('=');
                int value;
                if (words.Length == 2 && words[0] == "emri" && words[1].Trim().Length > 0)
                {
                    s.Nick = Link.Clean(words[1]);
                }
                if (words.Length != 2 || !int.TryParse(words[1], out value))
                {
                    continue;
                }
                switch (words[0])
                {
                    case "stili": s.Look = (Look)Limit(value, 0, (int)Look.Own); break;
                    case "ngjyra": s.Color = Limit(value, 0, 0xFFFFFF); break;
                    case "levizja": s.Feel = Limit(value, 0, 2); break;
                    case "rrota": s.Wheel = Limit(value, 0, 2); break;
                    case "efekti": s.Effect = (Effect)Limit(value, 0, (int)Effect.None); break;
                    case "fuqia": s.Power = Limit(value, 0, 100); break;
                    case "klikimi": s.OnClick = value != 0; break;
                    case "gjurma": s.OnMove = value != 0; break;
                    case "efektirrotes": s.OnWheel = value != 0; break;
                    case "desktopi": s.Desktop = value == 1; break;
                    case "miu": s.Touch = value != 0; break;
                    case "skena": s.Scene = (Scene)Limit(value, 0, (int)Scene.Fireworks); break;
                    case "dimri": s.Seasons[0] = (Scene)Limit(value, 1, (int)Scene.Fireworks); break;
                    case "pranvera": s.Seasons[1] = (Scene)Limit(value, 1, (int)Scene.Fireworks); break;
                    case "vera": s.Seasons[2] = (Scene)Limit(value, 1, (int)Scene.Fireworks); break;
                    case "vjeshta": s.Seasons[3] = (Scene)Limit(value, 1, (int)Scene.Fireworks); break;
                    case "arma": s.Weapon = Limit(value, 0, 2); break;
                    case "ngjarjet": s.Stories = Limit(value, 0, 255); break;
                    case "sashpesh": s.Often = Limit(value, 5, 100); break;
                    case "sasia": s.Amount = Limit(value, 0, 100); break;
                    case "madhesiaskenes": s.SceneSize = Limit(value, 50, 200); break;
                    case "shpejtesia": s.SceneSpeed = Limit(value, 10, 100); break;
                    case "era": s.Wind = Limit(value, -100, 100); break;
                    case "dukshmeria": s.Opacity = Limit(value, 20, 100); break;
                    case "bateria": s.SaveBattery = value != 0; break;
                    case "madhesia": s.Size = Limit(value, 60, 200); break;
                    case "resize": s.ResizeSize = Limit(value, 60, 160); break;
                    case "mbushja": s.Density = Limit(value, 0, 100); break;
                    case "hija": s.Shadow = Limit(value, 0, 100); break;
                    case "lekundja": s.Wobble = Limit(value, 0, 100); break;
                    case "nefoto": s.Shared = value == 1; break;
                    case "nglarg": s.Yield = value != 0; break;
                }
            }
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        return s;
    }

    public void Save()
    {
        // nese s'ruhet dot, zgjedhja vlen deri ne mbyllje
        try
        {
            System.IO.File.WriteAllLines(File, new[]
            {
                "stili=" + (int)Look, "ngjyra=" + Color, "levizja=" + Feel, "rrota=" + Wheel, "madhesia=" + Size, "resize=" + ResizeSize,
                "mbushja=" + Density, "hija=" + Shadow, "lekundja=" + Wobble, "nefoto=" + (Shared ? 1 : 0), "nglarg=" + (Yield ? 1 : 0),
                "efekti=" + (int)Effect, "fuqia=" + Power, "klikimi=" + (OnClick ? 1 : 0), "gjurma=" + (OnMove ? 1 : 0), "efektirrotes=" + (OnWheel ? 1 : 0),
                "desktopi=" + (Desktop ? 1 : 0), "miu=" + (Touch ? 1 : 0), "skena=" + (int)Scene, "dimri=" + (int)Seasons[0], "pranvera=" + (int)Seasons[1], "vera=" + (int)Seasons[2], "vjeshta=" + (int)Seasons[3],
                "ngjarjet=" + Stories, "sashpesh=" + Often, "sasia=" + Amount, "madhesiaskenes=" + SceneSize, "shpejtesia=" + SceneSpeed, "era=" + Wind, "dukshmeria=" + Opacity, "bateria=" + (SaveBattery ? 1 : 0),
                "arma=" + Weapon, "emri=" + Nick
            });
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    static int Limit(int value, int low, int high) { return Math.Max(low, Math.Min(high, value)); }
}

/// <summary>Dy cilesime qe i mban vete Windows-i.</summary>
static class Startup
{
    const string Run = @"Software\Microsoft\Windows\CurrentVersion\Run", Allowed = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
    const string Name = "KursoriBute";

    public static bool WithWindows
    {
        get
        {
            using (var run = Registry.CurrentUser.OpenSubKey(Run))
            using (var allowed = Registry.CurrentUser.OpenSubKey(Allowed))
            {
                string command = run == null ? null : run.GetValue(Name) as string;
                // Task Manager e fik nisjen ketu, pa e fshire: numer tek = e fikur
                byte[] state = allowed == null ? null : allowed.GetValue(Name) as byte[];
                return command != null && command.IndexOf(Application.ExecutablePath, StringComparison.OrdinalIgnoreCase) >= 0
                    && (state == null || state.Length == 0 || state[0] % 2 == 0);
            }
        }
        set
        {
            using (var run = Registry.CurrentUser.CreateSubKey(Run))
            using (var allowed = Registry.CurrentUser.OpenSubKey(Allowed, true))
            {
                if (value)
                {
                    run.SetValue(Name, "\"" + Application.ExecutablePath + "\" --heshtur");
                }
                else
                {
                    run.DeleteValue(Name, false);
                }
                if (allowed != null)
                {
                    allowed.DeleteValue(Name, false);
                }
            }
        }
    }

    /// <summary>Ikona rri gjithmone prane ores, jo te shigjeta e ikonave te fshehura (Windows 11). E krijon Explorer-i heren e pare qe shfaqet ikona.</summary>
    public static bool Pinned
    {
        get
        {
            bool pinned = false;
            EachIcon(false, key => pinned |= (key.GetValue("IsPromoted") as int?) == 1);
            return pinned;
        }
        set { EachIcon(true, key => key.SetValue("IsPromoted", value ? 1 : 0, RegistryValueKind.DWord)); }
    }

    static void EachIcon(bool write, Action<RegistryKey> found)
    {
        using (var icons = Registry.CurrentUser.OpenSubKey(@"Control Panel\NotifyIconSettings"))
        {
            if (icons == null)
            {
                return;
            }
            foreach (string name in icons.GetSubKeyNames())
            {
                using (var key = icons.OpenSubKey(name, write))
                {
                    if (key != null && string.Equals(key.GetValue("ExecutablePath") as string, Application.ExecutablePath, StringComparison.OrdinalIgnoreCase))
                    {
                        found(key);
                    }
                }
            }
        }
    }
}

/// <summary>Ikona prane ores, menyja, shkurtorja dhe dritarja e cilesimeve.</summary>
sealed class Tray : ApplicationContext
{
    readonly NotifyIcon icon = new NotifyIcon();
    readonly Glider glider = new Glider();
    readonly DesktopShow desktop = new DesktopShow();
    public readonly Link Link = new Link();
    readonly HotkeyWindow hotkey;
    readonly System.Windows.Forms.Timer watch = new System.Windows.Forms.Timer();
    readonly MenuItem pause, scene;
    SettingsWindow window;
    bool pin, wasPaused, tidy;

    public Settings Settings { get; private set; }

    public static readonly Icon ProgramIcon = new Icon(new MemoryStream(Preview.IconFile()));

    public Tray(Process guard, WaitHandle asked, WaitHandle leave, bool open, bool pin)
    {
        this.pin = pin;
        desktop.Rival = Link;
        Settings = Settings.Load();
        scene = new MenuItem("Animacioni në desktop", delegate
        {
            Settings.Desktop = !Settings.Desktop;
            Settings.Save();
            Apply();
            if (window != null)
            {
                window.Invalidate();
            }
        });
        pause = new MenuItem("Pauzë\tCtrl+Alt+F12", delegate { Paused = !Paused; });
        icon.ContextMenu = new ContextMenu(new[]
        {
            new MenuItem("Cilësimet…", delegate { Open(); }) { DefaultItem = true },
            pause,
            scene,
            new MenuItem("-"),
            new MenuItem("Dil krejt nga programi", delegate { ExitThread(); })
        });
        icon.Text = "Kursori i butë";
        icon.MouseClick += (sender, e) =>
        {
            if (e.Button == MouseButtons.Left)
            {
                Open();
            }
        };
        Apply();
        icon.Icon = new Icon(ProgramIcon, SystemInformation.SmallIconSize);
        icon.Visible = true;

        hotkey = new HotkeyWindow(() => Paused = !Paused, Open, ExitThread, asked, leave);
        SystemEvents.UserPreferenceChanged += PreferenceChanged;
        SystemEvents.DisplaySettingsChanged += DisplayChanged;

        // nese vdes roja ose vizatimi, mbyllemi: me mire kursori normal sesa asnje
        watch.Interval = 1000;
        watch.Tick += delegate
        {
            // edhe pauza duhet ta kete kthyer kursorin normal brenda nje sekonde
            bool stuck = Paused && wasPaused && glider.Hiding;
            wasPaused = Paused;
            if (guard.HasExited || !glider.Alive || stuck)
            {
                ExitThread();
            }
            else if (tidy)
            {
                // figurat e dritares se mbyllur i kthehen Windows-it menjehere, jo kur te mbushet memoria
                tidy = false;
                GCSettings.LargeObjectHeapCompactionMode = GCLargeObjectHeapCompactionMode.CompactOnce;
                GC.Collect();
            }
            else if (this.pin)
            {
                Startup.Pinned = true;
                this.pin = !Startup.Pinned; // Explorer-i e krijon vendin e ikones pak pasi ajo shfaqet
            }
        };
        glider.Start();
        watch.Start();
        if (open)
        {
            Open();
        }
    }

    public bool Paused
    {
        get { return glider.Paused; }
        set
        {
            glider.Paused = pause.Checked = value;
            if (window != null)
            {
                window.Invalidate();
            }
        }
    }

    public bool Yielding { get { return glider.Yielding; } }

    /// <summary>Çfare po ben animacioni i desktopit tani, me fjale.</summary>
    public string DesktopState { get { return desktop.State; } }

    public void Reset() { Settings = new Settings(); }

    /// <summary>Cilesimet kane ndryshuar: i merr kursori i gjalle.</summary>
    public void Apply()
    {
        glider.Apply(Settings);
        desktop.Apply(Settings);
        scene.Checked = Settings.Desktop;
    }

    public void ShowEffect() { glider.ShowEffect(); }

    void Open()
    {
        if (window == null)
        {
            window = new SettingsWindow(this);
            window.FormClosed += delegate { window = null; tidy = true; };
            window.Show();
        }
        if (window.WindowState == FormWindowState.Minimized)
        {
            window.WindowState = FormWindowState.Normal;
        }
        window.Activate();
    }

    void PreferenceChanged(object sender, UserPreferenceChangedEventArgs e) { glider.Reload = true; }
    void DisplayChanged(object sender, EventArgs e)
    {
        glider.Reload = true;
        desktop.Rebuild();
    }

    protected override void ExitThreadCore()
    {
        watch.Stop();
        Link.Stop();
        SystemEvents.UserPreferenceChanged -= PreferenceChanged;
        SystemEvents.DisplaySettingsChanged -= DisplayChanged;
        glider.Stop();
        desktop.Stop();
        hotkey.Dispose();
        icon.Visible = false;
        icon.Dispose();
        base.ExitThreadCore();
    }
}

/// <summary>Vizaton kursoret ne nje figure te zakonshme, me te njejtin kod si kursori i gjalle.</summary>
static class Preview
{
    static readonly Shape[] shapes = Shape.All();

    public static bool IsResize(int kind) { return shapes[kind].Resize; }

    /// <summary>Vendos figuren me qender te (x, y) mbi ate qe eshte tashme ne figure.</summary>
    public static void Draw(Bitmap image, int kind, Settings s, double scale, int x, int y)
    {
        if (s.Look == Look.Own)
        {
            DrawOwn(image, kind, scale, x, y);
            return;
        }
        var glass = new Glass { Look = s.Look, Color = s.Color, Density = s.Density, Shadow = s.Shadow, Instant = true };
        Shape shape = shapes[kind];
        int width = image.Width, height = image.Height, side = Glass.SideFor(scale);
        BitmapData data = image.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
        var pixels = new int[width * height];
        Marshal.Copy(data.Scan0, pixels, 0, pixels.Length);
        image.UnlockBits(data);
        var behind = new Snapshot { Width = width, Height = height, Pixels = pixels };
        // shigjeta e ka piken e klikimit ne cep, ndaj qendra e pamjes matet nga mesi i figures (15, 15)
        double middle = kind == 0 ? 11.5 : 15, middleY = middle;
        var pose = new Pose { X = x + (shape.HotX - middle) * scale, Y = y + (shape.HotY - middleY) * scale, Scale = scale };
        var drawn = new int[side * side];
        glass.Render(shape, shape, 1, pose, behind, drawn, side);
        Over(image, drawn, new Rectangle((int)Math.Floor(pose.X) - side / 2, (int)Math.Floor(pose.Y) - side / 2, side, side));
    }

    /// <summary>Vendos nje figure te vizatuar (rreshta me gjeresi sa area.Width) mbi ate qe eshte tashme.</summary>
    public static void Over(Bitmap image, int[] drawn, Rectangle area)
    {
        int width = image.Width, height = image.Height, left = area.X, top = area.Y;
        BitmapData data = image.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.ReadWrite, PixelFormat.Format32bppPArgb);
        var pixels = new int[width * height];
        Marshal.Copy(data.Scan0, pixels, 0, pixels.Length);
        for (int j = Math.Max(0, -top); j < Math.Min(area.Height, height - top); j++)
        {
            for (int i = Math.Max(0, -left); i < Math.Min(area.Width, width - left); i++)
            {
                int over = drawn[j * area.Width + i], at = (top + j) * width + left + i, under = pixels[at], keep = 255 - (int)((uint)over >> 24), sum = 0;
                for (int shift = 0; shift < 32; shift += 8)
                {
                    sum |= Math.Min(255, (over >> shift & 255) + (under >> shift & 255) * keep / 255) << shift;
                }
                pixels[at] = sum;
            }
        }
        Marshal.Copy(pixels, 0, data.Scan0, pixels.Length);
        image.UnlockBits(data);
    }

    static void DrawOwn(Bitmap image, int kind, double scale, int x, int y)
    {
        if (kind > 2)
        {
            return; // ky stil prek vetem shigjeten, tekstin dhe doren
        }
        using (Art art = SystemCursors.Picture(kind, (uint)Math.Round(96 * scale / 1.2)))
        using (var g = Graphics.FromImage(image))
        {
            g.DrawImage(art.Image, x - art.Image.Width * (kind == 0 ? 3 : 5) / 10, y - art.Image.Height * 4 / 10);
        }
    }

    /// <summary>Ikona e programit ne çdo madhesi, si skedar .ico: e njejta prane ores, ne shirit dhe te skedari.</summary>
    public static byte[] IconFile()
    {
        int[] sizes = { 16, 20, 24, 32, 40, 48, 64, 256 };
        var pictures = new List<byte[]>();
        foreach (int size in sizes)
        {
            using (Bitmap picture = Badge(size))
            using (var memory = new MemoryStream())
            {
                picture.Save(memory, ImageFormat.Png);
                pictures.Add(memory.ToArray());
            }
        }
        var file = new MemoryStream();
        var w = new BinaryWriter(file);
        w.Write((short)0);
        w.Write((short)1);
        w.Write((short)sizes.Length);
        int at = 6 + 16 * sizes.Length;
        for (int i = 0; i < sizes.Length; i++)
        {
            w.Write((byte)sizes[i]); // 256 shkruhet si 0
            w.Write((byte)sizes[i]);
            w.Write((short)0);
            w.Write((short)1);
            w.Write((short)32);
            w.Write(pictures[i].Length);
            w.Write(at);
            at += pictures[i].Length;
        }
        foreach (byte[] picture in pictures)
        {
            w.Write(picture);
        }
        return file.ToArray();
    }

    /// <summary>Shigjete e bardhe mbi nje katror blu-vjollce; ne madhesi te vogla shigjeta ze me shume vend, qe te lexohet.</summary>
    static Bitmap Badge(int size)
    {
        const int Fine = 8; // vizatohet me e madhe dhe zvogelohet, per buze te lemuara
        int large = size >= 256 ? size * 2 : size * Fine;
        var badge = new Bitmap(size, size, PixelFormat.Format32bppPArgb);
        using (var image = new Bitmap(large, large, PixelFormat.Format32bppPArgb))
        {
            using (var g = Graphics.FromImage(image))
            using (var shape = new GraphicsPath())
            using (var ground = new LinearGradientBrush(new Rectangle(0, 0, large, large), Color.FromArgb(56, 152, 255), Color.FromArgb(124, 58, 237), 55f))
            using (var light = new LinearGradientBrush(new Rectangle(0, 0, large, large), Color.FromArgb(size < 32 ? 0 : 70, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 90f))
            {
                float d = large * 0.46f, end = large - d - 1;
                shape.AddArc(0, 0, d, d, 180, 90);
                shape.AddArc(end, 0, d, d, 270, 90);
                shape.AddArc(end, end, d, d, 0, 90);
                shape.AddArc(0, end, d, d, 90, 90);
                shape.CloseFigure();
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.FillPath(ground, shape);
                g.FillPath(light, shape);
            }
            Arrow(image, large * (size < 32 ? 0.70 : 0.60), size >= 32);
            using (var g = Graphics.FromImage(badge))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.DrawImage(image, new Rectangle(0, 0, size, size));
            }
        }
        return badge;
    }

    /// <summary>Shigjeta e kursorit, e bardhe, ne mes te figures; height = lartesia e saj ne pika.</summary>
    static void Arrow(Bitmap image, double height, bool shadow)
    {
        Shape arrow = shapes[0];
        // kufijte e vertete te figures, qe te dale saktesisht ne mes
        double left = 99, top = 99, right = -99, bottom = -99;
        for (double v = -4; v < 34; v += 0.25)
        {
            for (double u = -4; u < 34; u += 0.25)
            {
                if (arrow.At((float)u, (float)v) < 0)
                {
                    left = Math.Min(left, u);
                    right = Math.Max(right, u);
                    top = Math.Min(top, v);
                    bottom = Math.Max(bottom, v);
                }
            }
        }
        double unit = (bottom - top) / height;
        int side = image.Width;
        for (int y = 0; y < side; y++)
        {
            for (int x = 0; x < side; x++)
            {
                double u = (x + 0.5 - side / 2.0) * unit + (left + right) / 2, v = (y + 0.5 - side / 2.0) * unit + (top + bottom) / 2;
                double cover = Math.Max(0, Math.Min(1, 0.5 - arrow.At((float)u, (float)v) / unit));
                double dim = shadow ? 0.32 * Math.Max(0, 1 - Math.Max(0, arrow.At((float)u, (float)(v - 1.6)) + 1) / 4) : 0;
                Color under = image.GetPixel(x, y);
                if (under.A == 0 || cover == 0 && dim == 0)
                {
                    continue;
                }
                Func<int, int> mix = c => (int)(c * (1 - dim) * (1 - cover) + 255 * cover);
                image.SetPixel(x, y, Color.FromArgb(under.A, mix(under.R), mix(under.G), mix(under.B)));
            }
        }
    }
}

/// <summary>Dritarja e cilesimeve. Vizatohet vete, qe te jete e mprehte ne cdo madhesi ekrani.</summary>
sealed class SettingsWindow : Form
{
    /// <summary>Permasat e hartes se dritares; ne ekran shumezohen me shkallen e monitorit.</summary>
    const int MapWidth = 880, MapHeight = 712;
    static readonly string[] Looks = { "Xham", "Xham i errët", "Me ngjyrë", "Neon", "Metal", "I bardhë", "I zi", "Kursori im" };
    static readonly int[] Colors = { 0x3B82F6, 0x8B5CF6, 0xEC4899, 0xEF4444, 0xF59E0B, 0x22C55E, 0x14B8A6, 0xC8CDD6 };
    static readonly string[] Feels = { "Pa vonesë", "E butë", "E lëngshme" }, Wheels = { "Ikonë", "Lëvizje", "Fikur" };
    static readonly string[] EffectNames = { "Sipas modit", "Ujë", "Valë", "Shkëndija", "Dritë", "Borë", "Tym", "Fikur" };
    static readonly string[] Pages = { "Kursori", "Animacionet", "Desktopi", "Stinët dhe ngjarjet", "Me shokë", "Të përgjithshme" }, SceneNames = { "Sipas stinës", "Borë", "Petale", "Xixëllonja", "Gjethe", "Shi", "Fishekzjarre" };
    static readonly string[] Weapons = { "Anije me top", "Topa bore", "Hark e shigjeta" };
    static readonly string[] SeasonNames = { "Dimër", "Pranverë", "Verë", "Vjeshtë" };
    static readonly string[] StoryNames = { "Dordoleci i borës", "Makina e borës", "Lulet dhe flutura", "Iriqi me fener", "Gjethet dhe iriqi", "Uji dhe varka", "Urimi i Vitit të Ri", "Fëmija në veprim" };
    static readonly string[] StoryNotes =
    {
        "Borë: mblidhet poshtë dhe e mbulon dordolecin", "Borë: kur mbushet, vjen e largon borën", "Petale: lulet hapen kur i viziton flutura",
        "Xixëllonja: kalon nëpër bar natën", "Gjethe: grumbullohen dhe iriqi i shpërndan", "Shi: uji ngrihet, kalon varka, pastaj zbrazet", "Fishekzjarre: e shkruajnë shkëndijat", "Ndërton dordolecin, vadit, mbledh gjethe, kërcen në ujë"
    };

    /// <summary>Nje gje qe klikohet: ku eshte, si vizatohet dhe çfare ben.</summary>
    sealed class Item
    {
        public Rectangle Box;
        public Action<Graphics, bool> Paint;
        /// <summary>Klikim, ose terheqje kur Drags; x eshte ne hartën e dritares.</summary>
        public Action<int> Press;
        /// <summary>Shigjetat e tastieres: -1 ose +1.</summary>
        public Action<int> Nudge;
        public bool Drags;
        public Func<bool> Enabled = () => true;
        /// <summary>Skeda ku shihet; -1 = ne te gjitha.</summary>
        public int Page = -1;
    }

    readonly Tray tray;
    readonly List<Item> items = new List<Item>();
    readonly Dictionary<int, Bitmap> tiles = new Dictionary<int, Bitmap>(); // stilet, pastaj animacionet nga EffectTile
    const int EffectTile = 100, SceneTile = 200, Friends = 4;
    readonly TextBox nick = new TextBox { MaxLength = 16, BorderStyle = BorderStyle.FixedSingle, Visible = false };
    readonly TextBox code = new TextBox { BorderStyle = BorderStyle.None, Visible = false }; // ftesa qe dergoi shoku
    static readonly Rectangle CodeBox = new Rectangle(460, 286, 282, 34);
    readonly System.Windows.Forms.Timer look = new System.Windows.Forms.Timer { Interval = 300 };
    List<KeyValuePair<string, System.Net.IPAddress>> networks = Link.Networks();
    int network;
    string told = "", seenState = ""; // çka i thuhet perdoruesit pas nje klikimi
    int page;
    static int lastPage; // dritarja hapet te skeda ku u mbyll
    readonly bool lightTheme;
    readonly Color back, card, text, faint, edge, accent;
    Bitmap stage;
    float unit = 1;
    int hot = -1, focus = -1, held = -1;
    bool keys;
    Font big, bold, plain, small;

    Settings S { get { return tray.Settings; } }

    public SettingsWindow(Tray tray)
    {
        this.tray = tray;
        lightTheme = !(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1) as int? == 0);
        back = lightTheme ? Color.FromArgb(245, 246, 249) : Color.FromArgb(28, 29, 34);
        card = lightTheme ? Color.White : Color.FromArgb(42, 44, 51);
        text = lightTheme ? Color.FromArgb(24, 26, 32) : Color.FromArgb(240, 241, 245);
        faint = lightTheme ? Color.FromArgb(95, 100, 112) : Color.FromArgb(165, 170, 182);
        edge = lightTheme ? Color.FromArgb(218, 221, 228) : Color.FromArgb(64, 67, 77);
        accent = Color.FromArgb(59, 130, 246);

        Text = "Kursori i butë";
        BackColor = back;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        AutoScaleMode = AutoScaleMode.None;
        KeyPreview = true;
        StartPosition = FormStartPosition.Manual; // vendoset ne mes pasi dihet madhesia (OnHandleCreated)
        Location = Screen.PrimaryScreen.WorkingArea.Location;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
        Build();
        nick.BackColor = card;
        nick.ForeColor = text;
        nick.Text = S.Name;
        nick.Visible = page == Friends;
        nick.Leave += delegate { KeepNick(); };
        Controls.Add(nick);
        code.BackColor = card;
        code.ForeColor = text;
        code.Visible = page == Friends;
        code.TextChanged += delegate
        {
            // nga nje mesazh i tere mbetet vetem ftesa
            string found = Link.Find(code.Text);
            if (found != code.Text && found.Length == 19)
            {
                code.Text = found;
                code.SelectionStart = found.Length;
            }
            told = "";
            Invalidate();
        };
        code.GotFocus += delegate { Invalidate(); };
        code.LostFocus += delegate { Invalidate(); };
        code.HandleCreated += delegate { Native.SendMessage(code.Handle, 0x1501, (IntPtr)1, "Ngjiteni kodin këtu"); }; // EM_SETCUEBANNER
        Controls.Add(code);
        Shown += delegate { ActiveControl = page == Friends && Idle ? code : null; };
        look.Tick += delegate
        {
            // lidhja dhe desktopi jetojne ne fijet e veta; dritarja vetem i shikon
            string now = tray.Link.Now + tray.Link.Note + tray.Link.Friend + tray.Yielding + (page == 2 ? tray.DesktopState : "");
            if (now != seenState)
            {
                seenState = now;
                told = tray.Link.Now == Link.Stage.Off ? told : "";
                Invalidate();
            }
        };
        look.Start();
    }

    void KeepNick()
    {
        string name = nick.Text.Trim().Length == 0 ? "" : Link.Clean(nick.Text);
        if (name != S.Name)
        {
            S.Nick = name;
            S.Save();
        }
        nick.Text = S.Name;
    }

    // ---- loja me shok

    bool Idle { get { return tray.Link.Now == Link.Stage.Off || tray.Link.Now == Link.Stage.Failed; } }

    /// <summary>Hyn me kodin e fushes; kur ajo eshte bosh, me ate qe eshte kopjuar.</summary>
    void EnterGame()
    {
        if (!Idle)
        {
            return;
        }
        KeepNick();
        if (code.Text.Trim().Length == 0)
        {
            Paste();
        }
        if (tray.Link.Join(code.Text, S.Name))
        {
            told = "";
            code.Text = "";
            ActiveControl = null;
            Arm();
        }
        else
        {
            told = code.Text.Trim().Length == 0 ? "Ngjiteni te fusha kodin që ju dërgoi shoku." : "Ky kod s'është i saktë. Ka 16 shenja, p.sh. K7QF-2M9X-ABCD-E1T4.";
        }
        Invalidate();
    }

    void Paste()
    {
        try
        {
            string words = Link.Find(Clipboard.GetText());
            code.Text = words.Length == 19 ? words : "";
        }
        catch (ExternalException) { } // nje program tjeter e mban
    }

    void BuildFriends()
    {
        for (int i = 0; i < Weapons.Length; i++)
        {
            int index = i;
            Segment(new Rectangle(460 + i * 134, 200, 128, 34), Weapons[i], () => S.Weapon == index, () => S.Weapon = index, () => tray.Link.Now == Link.Stage.Off || tray.Link.Now == Link.Stage.Failed || tray.Link.Host);
        }
        Button(new Rectangle(24, 286, 396, 34), () => networks.Count == 0 ? "Nuk ka rrjet" : "Rrjeti: " + networks[network].Key + " · " + networks[network].Value + (networks.Count > 1 ? "  (ndërro)" : ""), () =>
        {
            networks = Link.Networks();
            network = networks.Count == 0 ? 0 : (network + 1) % networks.Count;
            Invalidate();
        }, () => tray.Link.Now == Link.Stage.Off || tray.Link.Now == Link.Stage.Failed);
        Button(new Rectangle(24, 328, 396, 40), () => tray.Link.Host ? "Kopjo ftesën përsëri" : "Krijo ftesën dhe kopjoje", () =>
        {
            KeepNick();
            if (!tray.Link.Host || tray.Link.Now == Link.Stage.Failed)
            {
                if (networks.Count == 0)
                {
                    networks = Link.Networks();
                    told = "Kompjuteri s'është në asnjë rrjet.";
                    Invalidate();
                    return;
                }
                tray.Link.Open(networks[Math.Min(network, networks.Count - 1)].Value, S.Name);
                Arm();
            }
            try
            {
                Clipboard.SetText(tray.Link.Invite);
            }
            catch (ExternalException) { } // nje program tjeter e mban; ftesa shihet edhe ketu
            Invalidate();
        }, () => tray.Link.Now != Link.Stage.Joining && (tray.Link.Now != Link.Stage.Playing || tray.Link.Host));
        Button(new Rectangle(752, 286, 104, 34), () => "Ngjit", () =>
        {
            Paste();
            told = code.Text.Length == 0 ? "Nuk ka kod të kopjuar. Ka 16 shenja, p.sh. K7QF-2M9X-ABCD-E1T4." : "";
            Invalidate();
        }, () => Idle);
        Button(new Rectangle(460, 328, 396, 40), () => "Hyr në lojë", EnterGame, () => Idle);
        Button(new Rectangle(716, 440, 124, 34), () => "Ndale lojën", () => { tray.Link.Stop(); told = ""; Invalidate(); }, () => tray.Link.Now != Link.Stage.Off);
    }

    /// <summary>Loja luhet ne desktop, ndaj ai ndizet.</summary>
    void Arm()
    {
        S.Desktop = true;
        Changed();
        S.Save();
    }

    void PaintFriends(Graphics g, Action<string, int, int> title, Action<string, int, int, int, int> note)
    {
        Link link = tray.Link;
        title("Lufto me shokë", 24, 120);
        note("Luftë nga larg, 2 deri në 4 veta në një dhomë. Të tjerët janë para dhe mbrapa jush, larg. Fiton kush mbetet i fundit në këmbë.", 24, 144, 832, 24);
        Write(g, "Emri që sheh shoku", plain, text, new Rectangle(24, 200, 150, 34), false);
        title("Arma", 460, 172);
        note("E zgjedh ai që fton.", 510, 174, 300, 24);
        title("Unë ftoj", 24, 254);
        title("Më ftuan", 460, 254);
        using (GraphicsPath shape = Round(Real(CodeBox), 8 * unit))
        {
            Fill(g, shape, card);
            Line(g, shape, code.Focused ? accent : faint, 1.2f);
        }
        note("Ngjiteni kodin që ju dërgoi shoku dhe hyni.", 460, 374, 396, 22);
        note(link.Host ? "E njëjta ftesë vlen për të gjithë shokët, derisa ta ndalni lojën." : "Ftesa kopjohet vetë; dërgojani shokut si mesazh.", 24, 402, 396, 22);
        if (link.Host)
        {
            Write(g, link.Invite, bold, accent, new Rectangle(24, 374, 396, 28), true);
        }

        string state, more = link.Note;
        switch (link.Now)
        {
            case Link.Stage.Waiting: state = "Po presim shokët…"; break;
            case Link.Stage.Joining: state = "Po lidhemi…"; break;
            case Link.Stage.Playing: state = "Po luani me " + link.Friend; more = (link.Host ? "Edhe të tjerë mund të hyjnë me të njëjtën ftesë (deri në 4 veta). " : "") + "Dilni te desktopi."; break;
            case Link.Stage.Failed: state = "Nuk u lidhëm"; break;
            default: state = "Nuk jeni në lojë"; break;
        }
        more = Idle && told.Length > 0 ? told : more;
        using (GraphicsPath shape = Round(Real(new Rectangle(24, 430, 832, 54)), 10 * unit))
        {
            Fill(g, shape, card);
            Line(g, shape, link.Now == Link.Stage.Playing ? accent : edge, 1.2f);
        }
        Write(g, state, bold, link.Now == Link.Stage.Playing ? accent : text, new Rectangle(42, 434, 660, more.Length > 0 ? 24 : 46), false);
        note(more, 42, 456, 660, 22);

        title("Si luhet", 24, 500);
        note("Me mi: sa më larg lojtarit ta çoni miun, aq më fort. Numri tregon ku bie topi; klikoni për të gjuajtur. Afër tokës ecni.", 24, 526, 832, 22);
        note("Me taste: klikoni një herë në desktop. ← → lëvizin, ↑ ↓ shenjojnë; mbajeni shtypur Space dhe lëshojeni për të gjuajtur.", 24, 548, 832, 22);
        title("Lidhja", 24, 576);
        note("Duhet të jeni në të njëjtin rrjet: shtëpi, zyrë ose VPN. Nëse Windows-i pyet, lejojeni programin në rrjetet private.", 24, 602, 832, 22);
        note("Të tjerët shohin vetëm emrin dhe lojën. Pa ftesë nuk lidhet askush, dhe kur e ndalni lojën nuk pritet më askush.", 24, 624, 832, 22);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        int dark = lightTheme ? 0 : 1;
        Native.DwmSetWindowAttribute(Handle, 20, ref dark, 4);
        Icon = Tray.ProgramIcon;
        Scale(Native.GetDpiForWindow(Handle));
        Rectangle area = Screen.FromHandle(Handle).WorkingArea;
        Location = new Point(area.X + (area.Width - Width) / 2, area.Y + (area.Height - Height) / 2);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == Native.WM_DPICHANGED)
        {
            Scale((uint)(m.WParam.ToInt64() & 0xFFFF));
            return;
        }
        base.WndProc(ref m);
    }

    void Scale(uint dpi)
    {
        // ne ekrane te vogla dritarja zvogelohet, qe butonat poshte te mos dalin jashte
        Rectangle area = Screen.FromHandle(Handle).WorkingArea;
        unit = Math.Min(dpi / 96f, Math.Min(area.Width / (float)(MapWidth + 30), area.Height / (float)(MapHeight + 50)));
        ClientSize = new Size((int)(MapWidth * unit), (int)(MapHeight * unit));
        foreach (Font f in new[] { big, bold, plain, small })
        {
            if (f != null)
            {
                f.Dispose();
            }
        }
        big = new Font("Segoe UI Semibold", 21 * unit, GraphicsUnit.Pixel);
        bold = new Font("Segoe UI Semibold", 14 * unit, GraphicsUnit.Pixel);
        plain = new Font("Segoe UI", 13.5f * unit, GraphicsUnit.Pixel);
        small = new Font("Segoe UI", 12 * unit, GraphicsUnit.Pixel);
        nick.Font = plain;
        nick.SetBounds((int)(180 * unit), (int)(204 * unit), (int)(240 * unit), (int)(26 * unit));
        code.Font = plain;
        code.SetBounds((int)((CodeBox.X + 12) * unit), (int)(CodeBox.Y * unit + (CodeBox.Height * unit - code.PreferredHeight) / 2), (int)((CodeBox.Width - 24) * unit), code.PreferredHeight);
        Forget();
    }

    Rectangle Real(Rectangle map)
    {
        return Rectangle.FromLTRB((int)(map.Left * unit), (int)(map.Top * unit), (int)(map.Right * unit), (int)(map.Bottom * unit));
    }

    void Forget()
    {
        foreach (Bitmap tile in tiles.Values)
        {
            tile.Dispose();
        }
        tiles.Clear();
        if (stage != null)
        {
            stage.Dispose();
            stage = null;
        }
        Invalidate();
    }

    /// <summary>Kursori i gjalle ndryshon menjehere; ne skedar shkruhet kur leshohet miu.</summary>
    void Changed()
    {
        tray.Apply();
        Forget();
    }

    // ---- permbajtja

    void Build()
    {
        page = lastPage;
        Toggle(new Rectangle(690, 24, 166, 36), "Aktiv", () => !tray.Paused, on => tray.Paused = !on);
        for (int i = 0; i < Pages.Length; i++)
        {
            int index = i;
            Choice(new Rectangle(24 + i * 139, 76, 137, 34), Pages[i], () => page == index, () => { page = lastPage = index; focus = -1; nick.Visible = code.Visible = page == Friends; ActiveControl = page == Friends && Idle ? code : null; Invalidate(); });
        }
        Button(new Rectangle(24, 664, 150, 32), "Kthe fillestaret", () => { tray.Reset(); nick.Text = S.Name; Changed(); S.Save(); });
        Button(new Rectangle(706, 664, 150, 32), "Vazhdo në prapavijë", Close);

        BuildPage(0, BuildCursor);
        BuildPage(1, BuildEffects);
        BuildPage(2, BuildDesktop);
        BuildPage(3, BuildStories);
        BuildPage(Friends, BuildFriends);
        BuildPage(5, BuildGeneral);
    }

    void BuildPage(int number, Action build)
    {
        int first = items.Count;
        build();
        for (int i = first; i < items.Count; i++)
        {
            items[i].Page = number;
        }
    }

    /// <summary>A shihet tani dhe a mund te perdoret.</summary>
    bool Ready(Item item) { return OnPage(item) && item.Enabled(); }

    bool OnPage(Item item) { return item.Page < 0 || item.Page == page; }

    void BuildCursor()
    {
        for (int i = 0; i < Looks.Length; i++)
        {
            var look = (Look)i;
            Tile(new Rectangle(24 + i % 4 * 102, 290 + i / 4 * 100, 94, 92), Looks[i], 62, i, () => S.Look == look, () => S.Look = look, (w, h) => DrawTile(look, w, h));
        }
        for (int i = 0; i < Colors.Length; i++)
        {
            Swatch(new Rectangle(24 + i * 51, 520, 34, 34), Colors[i]);
        }
        for (int i = 0; i < Feels.Length; i++)
        {
            int index = i;
            Segment(new Rectangle(24 + i * 134, 596, 130, 36), Feels[i], () => S.Feel == index, () => S.Feel = index);
        }

        Func<bool> drawn = () => S.Look != Look.Own, glass = () => Glass.Sees(S.Look);
        Slider(460, 266, 396, "Madhësia e kursorit", "%", 60, 200, () => S.Size, v => S.Size = v, drawn);
        Slider(460, 316, 396, "Madhësia e shenjave resize", "%", 60, 160, () => S.ResizeSize, v => S.ResizeSize = v, drawn);
        Slider(460, 366, 396, "Mbushja e xhamit", "", 0, 100, () => S.Density, v => S.Density = v, glass);
        Slider(460, 416, 396, "Hija dhe drita përreth", "", 0, 100, () => S.Shadow, v => S.Shadow = v, drawn);
        Slider(460, 466, 396, "Lëkundja në lëvizje", "", 0, 100, () => S.Wobble, v => S.Wobble = v, drawn);
    }

    void BuildEffects()
    {
        for (int i = 0; i < EffectNames.Length; i++)
        {
            var effect = (Effect)i;
            Tile(new Rectangle(24 + i % 4 * 211, 150 + i / 4 * 136, 199, 126), EffectNames[i], 98, EffectTile + i, () => S.Effect == effect,
                () => { S.Effect = effect; tray.ShowEffect(); }, (w, h) => DrawEffect(effect, w, h));
        }
        Func<bool> moves = () => S.Effect != Effect.None;
        Choose(new Rectangle(24, 456, 396, 36), "Kur klikoj", () => S.OnClick, on => S.OnClick = on, moves);
        Choose(new Rectangle(24, 494, 396, 36), "Kur lëviz miun shpejt", () => S.OnMove, on => S.OnMove = on, moves);
        Choose(new Rectangle(24, 532, 396, 36), "Kur rrotulloj rrotën", () => S.OnWheel, on => S.OnWheel = on, moves);
        Slider(460, 434, 396, "Fuqia e animacioneve", "", 0, 100, () => S.Power, v => S.Power = v, moves);
        for (int i = 0; i < Wheels.Length; i++)
        {
            int index = i;
            Segment(new Rectangle(460 + i * 134, 528, 128, 36), Wheels[i], () => S.Wheel == index, () => S.Wheel = index);
        }
    }

    void BuildDesktop()
    {
        Func<bool> shown = () => S.Desktop;
        Choose(new Rectangle(24, 122, 396, 36), "Shfaqe në desktop, prapa ikonave", shown, on => S.Desktop = on);
        Choose(new Rectangle(460, 122, 396, 36), "Luaj me miun: mblidh dhe hidh topa", () => S.Touch, on => S.Touch = on, shown);
        for (int i = 0; i < SceneNames.Length; i++)
        {
            var scene = (Scene)i;
            // zgjedhja e nje skene e ndez edhe animacionin
            Tile(new Rectangle(24 + i % 4 * 211, 196 + i / 4 * 136, 199, 126), SceneNames[i], 98, SceneTile + i, () => S.Desktop && S.Scene == scene, () => { S.Scene = scene; S.Desktop = true; }, (w, h) => DrawScene(scene, w, h));
        }
        Slider(24, 512, 260, "Sasia", "", 0, 100, () => S.Amount, v => S.Amount = v, shown);
        Slider(310, 512, 260, "Madhësia", "%", 50, 200, () => S.SceneSize, v => S.SceneSize = v, shown);
        Slider(596, 512, 260, "Shpejtësia", "", 10, 100, () => S.SceneSpeed, v => S.SceneSpeed = v, shown);
        Slider(24, 574, 260, "Era (majtas – djathtas)", "", -100, 100, () => S.Wind, v => S.Wind = v, shown);
        Slider(310, 574, 260, "Dukshmëria", "%", 20, 100, () => S.Opacity, v => S.Opacity = v, shown);
    }

    void BuildStories()
    {
        Func<bool> shown = () => S.Desktop, seasonal = () => S.Desktop && S.Scene == Scene.Season;
        for (int i = 0; i < SeasonNames.Length; i++)
        {
            int season = i;
            for (int k = 1; k < SceneNames.Length; k++)
            {
                var scene = (Scene)k;
                Segment(new Rectangle(108 + (k - 1) * 125, 176 + i * 40, 121, 34), SceneNames[k], () => S.Seasons[season] == scene, () => S.Seasons[season] = scene, seasonal);
            }
        }
        for (int i = 0; i < StoryNames.Length; i++)
        {
            int bit = i;
            Choose(new Rectangle(24 + i % 2 * 436, 396 + i / 2 * 50, 396, 34), StoryNames[i], () => S.Has(bit), on => S.Stories = on ? S.Stories | 1 << bit : S.Stories & ~(1 << bit), bit == 1 ? () => S.Desktop && S.Has(0) : shown);
        }
        Slider(24, 606, 832, "Sa shpesh vijnë", "", 5, 100, () => S.Often, v => S.Often = v, shown);
    }

    void BuildGeneral()
    {
        Toggle(new Rectangle(24, 156, 832, 36), "Nise bashkë me Windows-in", () => Startup.WithWindows, on => Startup.WithWindows = on);
        Toggle(new Rectangle(24, 218, 832, 36), "Mbaje ikonën gjithmonë pranë orës", () => Startup.Pinned, on => Startup.Pinned = on);
        Choose(new Rectangle(24, 280, 832, 36), "Shfaqe xhamin në foto dhe ndarje ekrani", () => S.Shared, on => S.Shared = on, () => Glass.Sees(S.Look));
        Choose(new Rectangle(24, 342, 832, 36), "Ndalo animacionin e desktopit kur laptopi punon me bateri", () => S.SaveBattery, on => S.SaveBattery = on, () => S.Desktop);
        Choose(new Rectangle(24, 404, 832, 36), "Kthe kursorin e zakonshëm kur dikush lidhet nga larg", () => S.Yield, on => S.Yield = on);
    }

    /// <summary>Çeles qe ruhet te cilesimet.</summary>
    void Choose(Rectangle box, string label, Func<bool> get, Action<bool> set, Func<bool> enabled = null)
    {
        Toggle(box, label, get, on => { set(on); Changed(); S.Save(); }, enabled);
    }

    /// <summary>Nje figure me emer poshte; tall = lartesia e figures, key = vendi i saj te tiles.</summary>
    void Tile(Rectangle box, string label, int tall, int key, Func<bool> get, Action set, Func<int, int, Bitmap> draw)
    {
        items.Add(new Item
        {
            Box = box,
            Press = x => { set(); Changed(); S.Save(); },
            Paint = (g, over) =>
            {
                Rectangle at = Real(box);
                Bitmap picture;
                if (!tiles.TryGetValue(key, out picture))
                {
                    tiles[key] = picture = draw(at.Width, (int)(tall * unit));
                }
                bool chosen = get();
                using (GraphicsPath shape = Round(at, 10 * unit))
                {
                    Fill(g, shape, card);
                    Region before = g.Clip;
                    g.SetClip(shape, CombineMode.Intersect);
                    g.DrawImageUnscaled(picture, at.X, at.Y);
                    g.Clip = before;
                    Line(g, shape, chosen ? accent : over ? faint : edge, chosen ? 2.4f : 1);
                }
                Write(g, label, small, chosen ? text : faint, new Rectangle(box.X, box.Y + tall + 1, box.Width, box.Height - tall - 3), true);
            }
        });
    }

    /// <summary>Nje çast i klikimit, me te njejtin kod si animacioni i gjalle.</summary>
    Bitmap DrawEffect(Effect effect, int width, int height)
    {
        Bitmap image = Ground(width, height);
        int x = width * 45 / 100, y = height * (Effects.For(Chosen(effect)) == Effect.Water ? 62 : 45) / 100;
        var effects = new Effects(7);
        effects.Apply(Chosen(effect));
        effects.Step(0.001, x, y, 0.85 * unit);
        effects.Press(x, y);
        for (int i = 0; i < 11; i++)
        {
            effects.Step(0.016, x, y, 0.85 * unit);
        }
        var pixels = new int[Effects.MaxWidth * Effects.MaxHeight];
        Rectangle area = effects.Render(pixels);
        Preview.Over(image, pixels, area);
        Preview.Draw(image, 0, new Settings { Look = S.Look, Color = S.Color, Density = S.Density, Shadow = S.Shadow }, 0.85 * unit, x + (int)(9 * unit), y + (int)(10 * unit));
        return image;
    }

    /// <summary>Skena ne te vogel, ne nje çast kur ngjarja e saj ka nisur.</summary>
    Bitmap DrawScene(Scene scene, int width, int height)
    {
        var image = new Bitmap(width, height, PixelFormat.Format32bppPArgb);
        using (var g = Graphics.FromImage(image))
        using (var sky = new LinearGradientBrush(new Rectangle(0, 0, width, height), Color.FromArgb(38, 52, 92), Color.FromArgb(112, 128, 172), 90f))
        {
            g.FillRectangle(sky, 0, 0, width, height);
        }
        var s = new Settings { Scene = scene, Amount = 100, Opacity = 100 };
        S.Seasons.CopyTo(s.Seasons, 0);
        Scene real = Scenery.For(s, DateTime.Now);
        // figurat jane me te medha se ne ekran, perndryshe ne kaq pak vend s'do te dalloheshin
        var small_ = new Scenery(width, height, height, 0.42 * unit, 11);
        s.Amount = real == Scene.Rain || real == Scene.Snow ? 100 : 60;
        bool fire = real == Scene.Fireworks;
        s.Stories = fire ? 0 : 127;
        for (int i = 0; i < (fire ? 95 : 1400); i++)
        {
            small_.Step(fire ? 0.03 : real == Scene.Petals ? 0.05 : 0.1, real, s);
        }
        small_.Render(s);
        Preview.Over(image, small_.Pixels, new Rectangle(0, 0, width, height));
        return image;
    }

    Settings Chosen(Effect effect) { return new Settings { Effect = effect, Look = S.Look, Color = S.Color, Feel = S.Feel }; }

    Bitmap Ground(int width, int height)
    {
        var image = new Bitmap(width, height, PixelFormat.Format32bppPArgb);
        using (var g = Graphics.FromImage(image))
        using (var sky = new LinearGradientBrush(new Rectangle(0, 0, width, height), Color.FromArgb(226, 232, 240), Color.FromArgb(120, 134, 156), 30f))
        using (var stripes = new Pen(Color.FromArgb(150, 255, 255, 255), 1.5f * unit))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.FillRectangle(sky, 0, 0, width, height);
            for (float x = -height; x < width; x += 11 * unit)
            {
                g.DrawLine(stripes, x, height, x + height, 0);
            }
        }
        return image;
    }

    Bitmap DrawTile(Look look, int width, int height)
    {
        Bitmap image = Ground(width, height);
        var s = new Settings { Look = look, Color = S.Color, Density = S.Density, Shadow = S.Shadow };
        Preview.Draw(image, 0, s, 1.45 * unit, width * 31 / 100, height / 2);
        Preview.Draw(image, look == Look.Own ? 2 : 5, s, 1.25 * unit, width * 71 / 100, height / 2);
        return image;
    }

    void Swatch(Rectangle box, int color)
    {
        items.Add(new Item
        {
            Box = box,
            Enabled = () => S.Look == Look.Tinted || S.Look == Look.Neon || S.Look == Look.Metal,
            Press = x => { S.Color = color; Changed(); S.Save(); },
            Paint = (g, over) =>
            {
                Rectangle at = Real(box);
                bool on = S.Look == Look.Tinted || S.Look == Look.Neon || S.Look == Look.Metal;
                Color shown = Color.FromArgb(on ? 255 : 90, color >> 16 & 255, color >> 8 & 255, color & 255);
                int inset = (int)(4 * unit);
                using (var brush = new SolidBrush(shown))
                {
                    g.FillEllipse(brush, Rectangle.Inflate(at, -inset, -inset));
                }
                if (on && (S.Color == color || over))
                {
                    using (var pen = new Pen(S.Color == color ? accent : edge, 2.2f * unit))
                    {
                        g.DrawEllipse(pen, at);
                    }
                }
            }
        });
    }

    void Segment(Rectangle box, string label, Func<bool> get, Action set, Func<bool> enabled = null)
    {
        Choice(box, label, get, () => { set(); Changed(); S.Save(); }, enabled);
    }

    void Choice(Rectangle box, string label, Func<bool> get, Action press, Func<bool> enabled = null)
    {
        Func<bool> able = enabled ?? (() => true);
        items.Add(new Item
        {
            Box = box,
            Enabled = able,
            Press = x => press(),
            Paint = (g, over) =>
            {
                bool chosen = get();
                using (GraphicsPath shape = Round(Real(box), 8 * unit))
                {
                    Fill(g, shape, chosen && able() ? accent : card);
                    Line(g, shape, chosen ? able() ? accent : faint : over ? faint : edge, 1);
                }
                Write(g, label, plain, !able() ? faint : chosen ? Color.White : text, box, true);
            }
        });
    }

    void Slider(int left_, int top, int wide, string label, string sign, int low, int high, Func<int> get, Action<int> set, Func<bool> enabled)
    {
        var box = new Rectangle(left_, top, wide, 46);
        Action<int> change = value =>
        {
            value = Math.Max(low, Math.Min(high, value));
            if (value != get())
            {
                set(value);
                Changed();
            }
        };
        items.Add(new Item
        {
            Box = box,
            Drags = true,
            Enabled = enabled,
            Press = x => change((int)Math.Round((low + (x - box.X - 8) * (high - low) / (box.Width - 16.0)) / 5) * 5),
            Nudge = by => { change(get() + 5 * by); S.Save(); },
            Paint = (g, over) =>
            {
                bool on = enabled();
                Write(g, label, plain, on ? text : faint, new Rectangle(box.X, box.Y, box.Width, 22), false);
                Write(g, get() + sign, plain, faint, new Rectangle(box.X, box.Y, box.Width, 22), false, true);
                float left = (box.X + 8) * unit, right = (box.Right - 8) * unit, y = (box.Y + 33) * unit;
                float at = left + (right - left) * (get() - low) / (high - low), size = (over ? 8.5f : 7.5f) * unit;
                using (var rail = new Pen(edge, 4 * unit) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                using (var done = new Pen(on ? accent : faint, 4 * unit) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                using (var knob = new SolidBrush(on ? accent : faint))
                {
                    g.DrawLine(rail, left, y, right, y);
                    if (at > left)
                    {
                        g.DrawLine(done, left, y, at, y);
                    }
                    g.FillEllipse(Brushes.White, at - size, y - size, 2 * size, 2 * size);
                    size -= 3 * unit;
                    g.FillEllipse(knob, at - size, y - size, 2 * size, 2 * size);
                }
            }
        });
    }

    void Toggle(Rectangle box, string label, Func<bool> get, Action<bool> set, Func<bool> enabled = null)
    {
        var item = new Item { Box = box };
        item.Enabled = enabled ?? item.Enabled;
        item.Press = x => { set(!get()); Invalidate(); };
        item.Paint = (g, over) =>
        {
            bool on = get(), able = item.Enabled();
            Write(g, label, plain, able ? text : faint, new Rectangle(box.X, box.Y, box.Width - 50, box.Height), false);
            var rail = new Rectangle(box.Right - 42, box.Y + box.Height / 2 - 11, 42, 22);
            using (GraphicsPath shape = Round(Real(rail), 11 * unit))
            {
                Fill(g, shape, on ? able ? accent : faint : card);
                Line(g, shape, on ? able ? accent : faint : over ? text : faint, 1.2f);
            }
            float size = 14 * unit, x = (on ? rail.Right - 18 : rail.X + 4) * unit;
            using (var knob = new SolidBrush(on ? Color.White : faint))
            {
                g.FillEllipse(knob, x, (rail.Y + 4) * unit, size, size);
            }
        };
        items.Add(item);
    }

    void Button(Rectangle box, string label, Action press) { Button(box, () => label, press, () => true); }

    void Button(Rectangle box, Func<string> label, Action press, Func<bool> enabled)
    {
        items.Add(new Item
        {
            Box = box,
            Enabled = enabled,
            Press = x => press(),
            Paint = (g, over) =>
            {
                using (GraphicsPath shape = Round(Real(box), 8 * unit))
                {
                    Fill(g, shape, card);
                    Line(g, shape, over ? faint : edge, 1);
                }
                Write(g, label(), plain, enabled() ? text : faint, box, true);
            }
        });
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

        Write(g, "Kursori i butë", big, text, new Rectangle(24, 14, 400, 34), false);
        Write(g, tray.Paused ? "Në pauzë: po shihni kursorin e zakonshëm. Ctrl+Alt+F12 e nis përsëri." : tray.Yielding ? "Dikush është lidhur nga larg: po shihni kursorin e zakonshëm." : "Ndryshimet shihen menjëherë, edhe te kursori juaj.", small, faint, new Rectangle(24, 46, 500, 22), false);
        Action<string, int, int> title = (words, x, y) => Write(g, words, bold, text, new Rectangle(x, y, 500, 26), false);
        Action<string, int, int, int, int> note = (words, x, y, w, h) => Write(g, words, small, faint, new Rectangle(x, y, w, h), false);
        switch (page)
        {
            case 0:
                PaintStage(g, new Rectangle(24, 122, 832, 128));
                title("Stili", 24, 260);
                title("Ngjyra (për Me ngjyrë, Neon dhe Metal)", 24, 490);
                title("Lëvizja", 24, 566);
                break;
            case 1:
                title("Çfarë del rreth kursorit", 24, 120);
                title("Kur del", 24, 426);
                title("Kursori kur rrotulloni rrotën", 460, 496);
                Write(g, "Sipas modit: e lëngshme dhe me ngjyrë = ujë, xham = valë, neon = dritë, metal = shkëndija, i bardhë = borë, i zi = tym.", small, faint, new Rectangle(24, 592, 832, 26), false);
                break;
            case 2:
                title("Skena", 24, 164);
                note("Ndalet vetë kur dritaret e", 596, 578, 260, 22);
                note("mbulojnë desktopin.", 596, 598, 260, 22);
                note(S.Desktop ? "Tani: " + tray.DesktopState : "Tani: i fikur.", 24, 630, 832, 22);
                break;
            case 3:
                title("Çfarë del në secilën stinë", 24, 120);
                note("Vlen kur te Desktopi është zgjedhur skena Sipas stinës.", 24, 144, 832, 24);
                for (int i = 0; i < SeasonNames.Length; i++)
                {
                    bool current = i == Scenery.SeasonOf(DateTime.Now);
                    Write(g, SeasonNames[i], current ? bold : plain, S.Desktop && S.Scene == Scene.Season ? text : faint, new Rectangle(24, 176 + i * 40, 82, 34), false);
                }
                title("Ngjarjet", 24, 346);
                note("Secila del vetëm në skenën e vet.", 24, 370, 832, 22);
                for (int i = 0; i < StoryNotes.Length; i++)
                {
                    note(StoryNotes[i], 24 + i % 2 * 436, 424 + i / 2 * 50, 350, 18);
                }
                break;
            case Friends:
                PaintFriends(g, title, note);
                break;
            case 5:
                title("Programi", 24, 124);
                note("Kursori dhe animacionet nisen vetë kur ndizni kompjuterin.", 24, 188, 780, 20);
                note("Përndryshe Windows-i mund ta fshehë te shigjeta ^.", 24, 250, 780, 20);
                note("Vetëm për stilet e xhamit. Kur është ndezur, xhami nuk e thyen më sfondin.", 24, 312, 780, 20);
                note("Kur e lidhni në rrymë, vazhdon vetë.", 24, 374, 780, 20);
                note("TeamViewer, Remote Desktop, AnyDesk… Përndryshe miu nuk duket te kompjuteri tjetër.", 24, 436, 780, 20);
                title("Mirë të dihet", 24, 476);
                note("Ctrl+Alt+F12 e ndal kursorin dhe e nis përsëri.", 24, 502, 832, 22);
                note("Klik te ikona pranë orës hap këtë dritare; klik i djathtë → Dil krejt nga programi e mbyll.", 24, 526, 832, 22);
                break;
        }
        Write(g, "Kursori vazhdon edhe kur e mbyllni dritaren. Ctrl+Alt+F12 e ndal dhe e nis.", small, faint, new Rectangle(190, 664, 500, 32), true);

        for (int i = 0; i < items.Count; i++)
        {
            Item item = items[i];
            if (!OnPage(item))
            {
                continue;
            }
            item.Paint(g, (i == hot || i == held) && item.Enabled());
            if (keys && i == focus)
            {
                using (GraphicsPath ring = Round(Real(Rectangle.Inflate(item.Box, 4, 3)), 11 * unit))
                {
                    Line(g, ring, text, 1.6f);
                }
            }
        }
    }

    /// <summary>Te gjitha figurat kryesore ne madhesine e vertete, mbi sfond te celet dhe te erret.</summary>
    void PaintStage(Graphics g, Rectangle box)
    {
        Rectangle at = Real(box);
        if (stage == null)
        {
            stage = new Bitmap(at.Width, at.Height, PixelFormat.Format32bppPArgb);
            using (var s = Graphics.FromImage(stage))
            using (var dark = new LinearGradientBrush(new Rectangle(at.Width / 2 - 1, 0, at.Width / 2 + 2, at.Height), Color.FromArgb(24, 26, 40), Color.FromArgb(76, 40, 130), 20f))
            {
                s.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                s.Clear(Color.White);
                s.FillRectangle(dark, at.Width / 2, 0, at.Width / 2 + 1, at.Height);
                for (int i = 0; i < 7; i++)
                {
                    s.SetClip(new Rectangle(0, 0, at.Width / 2, at.Height));
                    s.DrawString("Teksti poshtë kursorit thyhet si në xham të vërtetë, dhe mbetet i lexueshëm.", small, Brushes.DimGray, -i * 23 * unit, i * 19 * unit);
                    s.SetClip(new Rectangle(at.Width / 2, 0, at.Width / 2 + 1, at.Height));
                    s.DrawString("Teksti poshtë kursorit thyhet si në xham të vërtetë, dhe mbetet i lexueshëm.", small, Brushes.LightSteelBlue, at.Width / 2 - i * 23 * unit, i * 19 * unit);
                    s.ResetClip();
                }
            }
            int[] kinds = S.Look == Look.Own ? new[] { 0, 1, 2 } : new[] { 0, 2, 1, 5, 3, 7, 6, Shape.Columns, Shape.Rows, Shape.Grab, Shape.Copy, Shape.WheelDown };
            double real = Settings.Scale(S.Size, Native.GetDpiForWindow(Handle));
            for (int i = 0; i < kinds.Length; i++)
            {
                bool resize = Preview.IsResize(kinds[i]);
                Preview.Draw(stage, kinds[i], S, Math.Min(3.2 * unit, real * (resize ? S.ResizeSize / 100.0 : 1)), (2 * i + 1) * at.Width / (2 * kinds.Length), at.Height / 2);
            }
        }
        using (GraphicsPath shape = Round(at, 12 * unit))
        using (var brush = new TextureBrush(stage, WrapMode.Clamp))
        {
            brush.TranslateTransform(at.X, at.Y);
            g.FillPath(brush, shape);
            Line(g, shape, edge, 1);
        }
    }

    // ---- miu dhe tastiera

    int Under(Point at)
    {
        var map = new Point((int)(at.X / unit), (int)(at.Y / unit));
        return items.FindIndex(i => i.Box.Contains(map) && Ready(i));
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (nick.Focused)
        {
            KeepNick();
        }
        base.OnFormClosing(e);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (held >= 0)
        {
            if (items[held].Drags)
            {
                items[held].Press((int)(e.X / unit));
            }
            return;
        }
        int now = Under(e.Location);
        if (now != hot)
        {
            hot = now;
            Cursor = hot >= 0 ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        hot = -1;
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        keys = false;
        ActiveControl = null; // emri qe po shkruhej ruhet
        held = e.Button == MouseButtons.Left ? Under(e.Location) : -1;
        if (held >= 0)
        {
            focus = held;
            if (items[held].Drags)
            {
                items[held].Press((int)(e.X / unit));
            }
        }
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        int was = held;
        held = -1;
        if (was < 0)
        {
            return;
        }
        if (items[was].Drags)
        {
            S.Save();
        }
        else if (Under(e.Location) == was)
        {
            items[was].Press((int)(e.X / unit));
        }
        Invalidate();
    }

    protected override bool ProcessCmdKey(ref Message m, Keys key)
    {
        if (code.Focused && key == Keys.Enter)
        {
            EnterGame();
            return true;
        }
        if (nick.Focused || code.Focused)
        {
            if (key == Keys.Enter || key == Keys.Tab || key == (Keys.Tab | Keys.Shift))
            {
                ActiveControl = null;
                return true;
            }
            if (key != Keys.Escape)
            {
                return base.ProcessCmdKey(ref m, key);
            }
        }
        switch (key)
        {
            case Keys.Escape:
                Close();
                return true;
            case Keys.Tab:
            case Keys.Tab | Keys.Shift:
                do
                {
                    focus = (focus + (key == Keys.Tab ? 1 : items.Count - 1) + (focus < 0 && key != Keys.Tab ? 1 : 0)) % items.Count;
                }
                while (!Ready(items[focus]));
                keys = true;
                Invalidate();
                return true;
            case Keys.Space:
            case Keys.Enter:
                if (focus >= 0 && !items[focus].Drags && Ready(items[focus]))
                {
                    items[focus].Press(0);
                }
                return true;
            case Keys.Left:
            case Keys.Right:
                if (focus >= 0 && items[focus].Nudge != null && Ready(items[focus]))
                {
                    items[focus].Nudge(key == Keys.Left ? -1 : 1);
                }
                return true;
        }
        return base.ProcessCmdKey(ref m, key);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            look.Dispose();
            Forget();
        }
        base.Dispose(disposing);
    }

    // ---- vizatimi

    void Write(Graphics g, string words, Font font, Color color, Rectangle map, bool center, bool right = false)
    {
        TextRenderer.DrawText(g, words, font, Real(map), color, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine
            | (center ? TextFormatFlags.HorizontalCenter : right ? TextFormatFlags.Right : TextFormatFlags.Left));
    }

    static void Fill(Graphics g, GraphicsPath shape, Color color)
    {
        using (var brush = new SolidBrush(color))
        {
            g.FillPath(brush, shape);
        }
    }

    void Line(Graphics g, GraphicsPath shape, Color color, float width)
    {
        using (var pen = new Pen(color, width * unit))
        {
            g.DrawPath(pen, shape);
        }
    }

    static GraphicsPath Round(Rectangle box, float radius)
    {
        float d = Math.Min(2 * radius, box.Height);
        var path = new GraphicsPath();
        path.AddArc(box.X, box.Y, d, d, 180, 90);
        path.AddArc(box.Right - d, box.Y, d, d, 270, 90);
        path.AddArc(box.Right - d, box.Bottom - d, d, d, 0, 90);
        path.AddArc(box.X, box.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}
