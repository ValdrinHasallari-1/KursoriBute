// Cilesimet, ikona prane ores, nisja me Windows-in dhe dritarja ku ndryshohet gjithçka.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

/// <summary>Zgjedhjet e perdoruesit; ruhen si "emri=numri" ne KursoriBute.txt prane programit.</summary>
public sealed class Settings
{
    public Look Look = Look.Glass;
    public int Color = 0x3B82F6, Feel = 0, Size = 100, ResizeSize = 115, Density = 45, Shadow = 60, Wobble = 60;
    /// <summary>Kursori duket edhe ne foto te ekranit; xhami atehere s'mund ta lexoje sfondin.</summary>
    public bool Shared;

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
                if (words.Length != 2 || !int.TryParse(words[1], out value))
                {
                    continue;
                }
                switch (words[0])
                {
                    case "stili": s.Look = (Look)Limit(value, 0, (int)Look.Own); break;
                    case "ngjyra": s.Color = Limit(value, 0, 0xFFFFFF); break;
                    case "levizja": s.Feel = Limit(value, 0, 2); break;
                    case "madhesia": s.Size = Limit(value, 60, 200); break;
                    case "resize": s.ResizeSize = Limit(value, 60, 160); break;
                    case "mbushja": s.Density = Limit(value, 0, 100); break;
                    case "hija": s.Shadow = Limit(value, 0, 100); break;
                    case "lekundja": s.Wobble = Limit(value, 0, 100); break;
                    case "nefoto": s.Shared = value == 1; break;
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
                "stili=" + (int)Look, "ngjyra=" + Color, "levizja=" + Feel, "madhesia=" + Size, "resize=" + ResizeSize,
                "mbushja=" + Density, "hija=" + Shadow, "lekundja=" + Wobble, "nefoto=" + (Shared ? 1 : 0)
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
    readonly HotkeyWindow hotkey;
    readonly System.Windows.Forms.Timer watch = new System.Windows.Forms.Timer();
    readonly MenuItem pause;
    SettingsWindow window;
    bool pin, wasPaused;

    public Settings Settings { get; private set; }

    public static readonly Icon ProgramIcon = new Icon(new MemoryStream(Preview.IconFile()));

    public Tray(Process guard, WaitHandle asked, WaitHandle leave, bool open, bool pin)
    {
        this.pin = pin;
        Settings = Settings.Load();
        pause = new MenuItem("Pauzë\tCtrl+Alt+F12", delegate { Paused = !Paused; });
        icon.ContextMenu = new ContextMenu(new[]
        {
            new MenuItem("Cilësimet…", delegate { Open(); }) { DefaultItem = true },
            pause,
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

    public void Reset() { Settings = new Settings(); }

    /// <summary>Cilesimet kane ndryshuar: i merr kursori i gjalle.</summary>
    public void Apply()
    {
        glider.Apply(Settings);
    }

    void Open()
    {
        if (window == null)
        {
            window = new SettingsWindow(this);
            window.FormClosed += delegate { window = null; };
            window.Show();
        }
        if (window.WindowState == FormWindowState.Minimized)
        {
            window.WindowState = FormWindowState.Normal;
        }
        window.Activate();
    }

    void PreferenceChanged(object sender, UserPreferenceChangedEventArgs e) { glider.Reload = true; }
    void DisplayChanged(object sender, EventArgs e) { glider.Reload = true; }

    protected override void ExitThreadCore()
    {
        watch.Stop();
        SystemEvents.UserPreferenceChanged -= PreferenceChanged;
        SystemEvents.DisplaySettingsChanged -= DisplayChanged;
        glider.Stop();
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
        BitmapData data = image.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.ReadWrite, PixelFormat.Format32bppPArgb);
        var pixels = new int[width * height];
        Marshal.Copy(data.Scan0, pixels, 0, pixels.Length);
        var behind = new Snapshot { Width = width, Height = height, Pixels = (int[])pixels.Clone() };
        // shigjeta e ka piken e klikimit ne cep, ndaj qendra e pamjes matet nga mesi i figures (15, 15)
        double middle = kind == 0 ? 11.5 : 15, middleY = middle;
        var pose = new Pose { X = x + (shape.HotX - middle) * scale, Y = y + (shape.HotY - middleY) * scale, Scale = scale };
        var drawn = new int[side * side];
        glass.Render(shape, shape, 1, pose, behind, drawn, side);
        int left = (int)Math.Floor(pose.X) - side / 2, top = (int)Math.Floor(pose.Y) - side / 2;
        for (int j = Math.Max(0, -top); j < Math.Min(side, height - top); j++)
        {
            for (int i = Math.Max(0, -left); i < Math.Min(side, width - left); i++)
            {
                int over = drawn[j * side + i], at = (top + j) * width + left + i, under = pixels[at], keep = 255 - (int)((uint)over >> 24), sum = 0;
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
    const int MapWidth = 880, MapHeight = 668;
    static readonly string[] Looks = { "Xham", "Xham i errët", "Me ngjyrë", "Neon", "Metal", "I bardhë", "I zi", "Kursori im" };
    static readonly int[] Colors = { 0x3B82F6, 0x8B5CF6, 0xEC4899, 0xEF4444, 0xF59E0B, 0x22C55E, 0x14B8A6, 0xC8CDD6 };
    static readonly string[] Feels = { "Pa vonesë", "E butë", "E lëngshme" };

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
    }

    readonly Tray tray;
    readonly List<Item> items = new List<Item>();
    readonly Dictionary<Look, Bitmap> tiles = new Dictionary<Look, Bitmap>();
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
        Toggle(new Rectangle(690, 24, 166, 36), "Aktiv", () => !tray.Paused, on => tray.Paused = !on);

        for (int i = 0; i < Looks.Length; i++)
        {
            Tile(new Rectangle(24 + i % 4 * 102, 254 + i / 4 * 100, 94, 92), (Look)i);
        }
        for (int i = 0; i < Colors.Length; i++)
        {
            Swatch(new Rectangle(24 + i * 51, 490, 34, 34), Colors[i]);
        }
        for (int i = 0; i < Feels.Length; i++)
        {
            Segment(new Rectangle(24 + i * 134, 570, 132, 36), i);
        }

        Func<bool> drawn = () => S.Look != Look.Own, glass = () => Glass.Sees(S.Look);
        Slider(226, "Madhësia e kursorit", "%", 60, 200, () => S.Size, v => S.Size = v, drawn);
        Slider(276, "Madhësia e shenjave resize", "%", 60, 160, () => S.ResizeSize, v => S.ResizeSize = v, drawn);
        Slider(326, "Mbushja e xhamit", "", 0, 100, () => S.Density, v => S.Density = v, glass);
        Slider(376, "Hija dhe drita përreth", "", 0, 100, () => S.Shadow, v => S.Shadow = v, drawn);
        Slider(426, "Lëkundja në lëvizje", "", 0, 100, () => S.Wobble, v => S.Wobble = v, drawn);

        Toggle(new Rectangle(460, 486, 396, 36), "Nise bashkë me Windows-in", () => Startup.WithWindows, on => Startup.WithWindows = on);
        Toggle(new Rectangle(460, 526, 396, 36), "Mbaje ikonën gjithmonë pranë orës", () => Startup.Pinned, on => Startup.Pinned = on);
        Toggle(new Rectangle(460, 566, 396, 36), "Shfaqe xhamin në foto dhe ndarje ekrani", () => S.Shared, on => { S.Shared = on; Changed(); S.Save(); });
        items[items.Count - 1].Enabled = glass;

        Button(new Rectangle(24, 622, 150, 32), "Kthe fillestaret", () => { tray.Reset(); Changed(); S.Save(); });
        Button(new Rectangle(706, 622, 150, 32), "Vazhdo në prapavijë", Close);
    }

    void Tile(Rectangle box, Look look)
    {
        items.Add(new Item
        {
            Box = box,
            Press = x => { S.Look = look; Changed(); S.Save(); },
            Paint = (g, over) =>
            {
                Rectangle at = Real(box);
                Bitmap picture;
                if (!tiles.TryGetValue(look, out picture))
                {
                    tiles[look] = picture = DrawTile(look, at.Width, (int)(62 * unit));
                }
                bool chosen = S.Look == look;
                using (GraphicsPath shape = Round(at, 10 * unit))
                {
                    Fill(g, shape, card);
                    Region before = g.Clip;
                    g.SetClip(shape, CombineMode.Intersect);
                    g.DrawImageUnscaled(picture, at.X, at.Y);
                    g.Clip = before;
                    Line(g, shape, chosen ? accent : over ? faint : edge, chosen ? 2.4f : 1);
                }
                Write(g, Looks[(int)look], small, chosen ? text : faint, new Rectangle(box.X, box.Y + 63, box.Width, 27), true);
            }
        });
    }

    Bitmap DrawTile(Look look, int width, int height)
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

    void Segment(Rectangle box, int index)
    {
        items.Add(new Item
        {
            Box = box,
            Press = x => { S.Feel = index; Changed(); S.Save(); },
            Paint = (g, over) =>
            {
                bool chosen = S.Feel == index;
                using (GraphicsPath shape = Round(Real(box), 8 * unit))
                {
                    Fill(g, shape, chosen ? accent : card);
                    Line(g, shape, chosen ? accent : over ? faint : edge, 1);
                }
                Write(g, Feels[index], plain, chosen ? Color.White : text, box, true);
            }
        });
    }

    void Slider(int top, string label, string sign, int low, int high, Func<int> get, Action<int> set, Func<bool> enabled)
    {
        var box = new Rectangle(460, top, 396, 46);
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

    void Toggle(Rectangle box, string label, Func<bool> get, Action<bool> set)
    {
        var item = new Item { Box = box };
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

    void Button(Rectangle box, string label, Action press)
    {
        items.Add(new Item
        {
            Box = box,
            Press = x => press(),
            Paint = (g, over) =>
            {
                using (GraphicsPath shape = Round(Real(box), 8 * unit))
                {
                    Fill(g, shape, card);
                    Line(g, shape, over ? faint : edge, 1);
                }
                Write(g, label, plain, text, box, true);
            }
        });
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

        Write(g, "Kursori i butë", big, text, new Rectangle(24, 14, 400, 34), false);
        Write(g, tray.Paused ? "Në pauzë: po shihni kursorin e zakonshëm. Ctrl+Alt+F12 e nis përsëri." : "Ndryshimet shihen menjëherë, edhe te kursori juaj.", small, faint, new Rectangle(24, 46, 500, 22), false);
        PaintStage(g, new Rectangle(24, 80, 832, 128));
        Write(g, "Stili", bold, text, new Rectangle(24, 222, 200, 26), false);
        Write(g, "Ngjyra (për Me ngjyrë, Neon dhe Metal)", bold, text, new Rectangle(24, 458, 400, 26), false);
        Write(g, "Lëvizja", bold, text, new Rectangle(24, 538, 200, 26), false);
        Write(g, "Kursori vazhdon edhe kur e mbyllni dritaren. Ctrl+Alt+F12 e ndal dhe e nis.", small, faint, new Rectangle(190, 622, 500, 32), true);

        for (int i = 0; i < items.Count; i++)
        {
            Item item = items[i];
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
            int[] kinds = S.Look == Look.Own ? new[] { 0, 1, 2 } : new[] { 0, 2, 1, 5, 3, 7, 6, Shape.Columns, Shape.Rows, Shape.Grab, Shape.Copy, Shape.Pan };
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
        return items.FindIndex(i => i.Box.Contains(map) && i.Enabled());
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
                while (!items[focus].Enabled());
                keys = true;
                Invalidate();
                return true;
            case Keys.Space:
            case Keys.Enter:
                if (focus >= 0 && !items[focus].Drags && items[focus].Enabled())
                {
                    items[focus].Press(0);
                }
                return true;
            case Keys.Left:
            case Keys.Right:
                if (focus >= 0 && items[focus].Nudge != null && items[focus].Enabled())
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
