// Kursori i bute: vizaton kursorin e Windows-it ne nje dritare te tejdukshme qe e ndjek miun me nje suste.
// Miu i vertete nuk preket: klikimet bien gjithmone aty ku eshte ai.
// Pa internet, pa lexim tastiere (vec shkurtores Ctrl+Alt+F12), pa administrator.
// Per xhamin lexohet copa e ekranit rreth kursorit, vetem ne memorie (shih Backdrop te Xhami.cs).
//
//   KursoriBute.exe           nis programin dhe hap cilesimet (nese eshte i hapur, vetem cilesimet)
//   KursoriBute.exe --heshtur nis programin pa hapur dritare (keshtu niset bashke me Windows-in)
//   KursoriBute.exe --instalo si pa asgje, por edhe e nis me Windows-in dhe e mban ikonen prane ores
//   KursoriBute.exe --mbyll   mbyll programin e hapur dhe pret derisa te mbyllet
//   KursoriBute.exe --hiqe    s'e nis me me Windows-in
//   KursoriBute.exe --kthe    kthen kursorin normal te Windows-it (per cdo rast)
//   KursoriBute.exe --roje N  perdorim i brendshem: pret procesin N dhe kthen kursorin kur ai mbyllet

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("Kursori i bute")]
[assembly: AssemblyVersion("5.6.0.0")]

static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
        if (args.Length == 1 && args[0] == "--kthe")
        {
            SystemCursors.Restore();
            return 0;
        }
        if (args.Length == 2 && args[0] == "--roje")
        {
            return Guard(args[1]);
        }

        bool install = Array.IndexOf(args, "--instalo") >= 0, quiet = Array.IndexOf(args, "--heshtur") >= 0;
        if (Array.IndexOf(args, "--hiqe") >= 0)
        {
            Startup.WithWindows = false;
            return 0;
        }
        if (Array.IndexOf(args, "--mbyll") >= 0)
        {
            return CloseOther();
        }
        if (install)
        {
            Startup.WithWindows = true;
        }

        bool first;
        using (var open = new EventWaitHandle(false, EventResetMode.AutoReset, "Local\\KursoriBute.Hap"))
        using (var leave = new EventWaitHandle(false, EventResetMode.AutoReset, Leave))
        using (new Mutex(true, "Local\\KursoriBute", out first))
        {
            if (!first)
            {
                Startup.Pinned |= install;
                if (!quiet)
                {
                    open.Set(); // ai qe eshte i hapur i shfaq cilesimet
                }
                return 0;
            }

            // Pa rojen, nje deshtim mund ta linte ekranin pa kursor. Prandaj pa roje nuk niset.
            Process guard;
            try
            {
                var info = new ProcessStartInfo(Application.ExecutablePath, "--roje " + Process.GetCurrentProcess().Id);
                info.UseShellExecute = false;
                guard = Process.Start(info);
            }
            catch (Exception e)
            {
                MessageBox.Show("Programi nuk u nis dot, kursori nuk u ndryshua.\n\n" + e.Message, "Kursori i butë");
                return 1;
            }

            Application.EnableVisualStyles();
            using (var tray = new Tray(guard, open, leave, !quiet, install))
            {
                Application.Run(tray);
            }
            return 0;
        }
    }

    const string Leave = "Local\\KursoriBute.Mbyll";

    /// <summary>I duhet instaluesit: sa kohe programi eshte i hapur, skedari i tij s'mund te zevendesohet.</summary>
    static int CloseOther()
    {
        EventWaitHandle leave;
        if (!EventWaitHandle.TryOpenExisting(Leave, out leave))
        {
            return 0;
        }
        using (leave)
        {
            leave.Set();
        }
        string name = Process.GetCurrentProcess().ProcessName;
        for (int i = 0; i < 50; i++)
        {
            if (Process.GetProcessesByName(name).Length <= 1)
            {
                return 0; // mbeti vetem ky proces
            }
            Thread.Sleep(100);
        }
        return 1;
    }

    static int Guard(string id)
    {
        try
        {
            using (var main = Process.GetProcessById(int.Parse(id)))
            {
                main.WaitForExit();
            }
        }
        catch (ArgumentException)
        {
            // procesi eshte mbyllur tashme
        }
        SystemCursors.Restore();
        return 0;
    }
}

/// <summary>Merr shkurtoren dhe kerkesen "hap cilesimet" nga nje nisje e dyte e programit.</summary>
sealed class HotkeyWindow : NativeWindow, IDisposable
{
    readonly Action pressed, open, quit;
    readonly RegisteredWaitHandle wait, end;

    public HotkeyWindow(Action pressed, Action open, Action quit, WaitHandle asked, WaitHandle leave)
    {
        this.pressed = pressed;
        this.open = open;
        this.quit = quit;
        CreateHandle(new CreateParams());
        // Ctrl+Alt eshte AltGr ne tastieren shqipe, prandaj F12 dhe jo nje shkronje
        Native.RegisterHotKey(Handle, 1, Native.MOD_ALT | Native.MOD_CONTROL | Native.MOD_NOREPEAT, (uint)Keys.F12);
        IntPtr me = Handle;
        wait = ThreadPool.RegisterWaitForSingleObject(asked, delegate { Native.PostMessage(me, Native.WM_OPEN, IntPtr.Zero, IntPtr.Zero); }, null, -1, false);
        end = ThreadPool.RegisterWaitForSingleObject(leave, delegate { Native.PostMessage(me, Native.WM_LEAVE, IntPtr.Zero, IntPtr.Zero); }, null, -1, true);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == Native.WM_HOTKEY)
        {
            pressed();
            return;
        }
        if (m.Msg == Native.WM_LEAVE)
        {
            quit();
            return;
        }
        if (m.Msg == Native.WM_OPEN)
        {
            open();
            return;
        }
        base.WndProc(ref m);
    }

    public void Dispose()
    {
        wait.Unregister(null);
        end.Unregister(null);
        if (Handle != IntPtr.Zero)
        {
            Native.UnregisterHotKey(Handle, 1);
            DestroyHandle();
        }
    }
}

/// <summary>Fsheh dhe kthen kursoret e sistemit qe i vizatojme vete.</summary>
static class SystemCursors
{
    /// <summary>
    /// Shigjeta, teksti, dora, madhesia (diagonalet, anash, lart-poshte), zhvendosja, kryqi, ndalimi, lart, pritja, puna ne sfond, ndihma.
    /// Pamja "kursori im" perdor vetem tre te parat. Radha eshte ajo e Shape.All.
    /// </summary>
    public static readonly int[] Ids = { 32512, 32513, 32649, 32642, 32643, 32644, 32645, 32646, 32515, 32648, 32516, 32514, 32650, 32651 };
    static readonly string[] Names = { "Arrow", "IBeam", "Hand" };

    public static void Restore()
    {
        Native.SystemParametersInfo(Native.SPI_SETCURSORS, 0, IntPtr.Zero, 0);
    }

    /// <summary>I ben te padukshem dhe kthen dorezat me te cilat njihen me pas.</summary>
    public static IntPtr[] Hide(int count)
    {
        var and = new byte[32 * 4];
        for (int i = 0; i < and.Length; i++)
        {
            and[i] = 0xFF;
        }
        var handles = new IntPtr[count];
        for (int i = 0; i < count; i++)
        {
            // SetSystemCursor e merr ne pronesi kursorin, ndaj duhet nje i ri cdo here
            Native.SetSystemCursor(Native.CreateCursor(IntPtr.Zero, 0, 0, 32, 32, and, new byte[32 * 4]), (uint)Ids[i]);
            handles[i] = Native.LoadCursor(IntPtr.Zero, (IntPtr)Ids[i]);
        }
        return handles;
    }

    /// <summary>Pamja e kursorit qe ka zgjedhur perdoruesi, ne madhesine e ekranit. Thirret kur kursoret jane normale.</summary>
    public static Art Picture(int index, uint dpi)
    {
        int size = Math.Max(16, (int)(BaseSize() * dpi / 96));
        IntPtr cursor = IntPtr.Zero;
        string path = Registry.GetValue("HKEY_CURRENT_USER\\Control Panel\\Cursors", Names[index], "") as string;
        if (!string.IsNullOrEmpty(path))
        {
            cursor = Native.LoadImage(IntPtr.Zero, Environment.ExpandEnvironmentVariables(path), Native.IMAGE_CURSOR, size, size, Native.LR_LOADFROMFILE);
        }
        else if (index == 1)
        {
            // kursori i zakonshem i tekstit permbys ngjyren poshte; i kopjuar del i bardhe dhe s'shihet mbi te bardhe
            return Art.TextBeam(size);
        }
        if (cursor == IntPtr.Zero)
        {
            cursor = Native.CopyImage(Native.LoadCursor(IntPtr.Zero, (IntPtr)Ids[index]), Native.IMAGE_CURSOR, size, size, 0);
        }
        try
        {
            return Art.FromCursor(cursor, size) ?? (index == 1 ? Art.TextBeam(size) : Art.Arrow(size));
        }
        finally
        {
            if (cursor != IntPtr.Zero)
            {
                Native.DestroyCursor(cursor);
            }
        }
    }

    public static uint BaseSize()
    {
        object value = Registry.GetValue("HKEY_CURRENT_USER\\Control Panel\\Cursors", "CursorBaseSize", 32);
        return value is int ? (uint)Math.Min(256, Math.Max(16, (int)value)) : 32;
    }
}

/// <summary>Nje figure kursori me piken e klikimit.</summary>
sealed class Art : IDisposable
{
    public Bitmap Image;
    public Point Hot;

    public void Dispose() { Image.Dispose(); }

    public void CopyTo(int[] pixels)
    {
        BitmapData data = Image.LockBits(new Rectangle(0, 0, Image.Width, Image.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
        Marshal.Copy(data.Scan0, pixels, 0, pixels.Length);
        Image.UnlockBits(data);
    }

    /// <summary>
    /// E vizaton mbi te zeze dhe mbi te bardhe; dallimi jep tejdukshmerine per cdo lloj kursori.
    /// Kthen null per kursoret qe e permbysin ngjyren poshte (teksti i zakonshem) dhe kur s'ka kursor.
    /// </summary>
    public static Art FromCursor(IntPtr cursor, int size)
    {
        Native.ICONINFO info;
        if (cursor == IntPtr.Zero || !Native.GetIconInfo(cursor, out info))
        {
            return null;
        }
        Native.DeleteObject(info.hbmMask);
        if (info.hbmColor != IntPtr.Zero)
        {
            Native.DeleteObject(info.hbmColor);
        }

        int[] black = Draw(cursor, size, Color.Black), white = Draw(cursor, size, Color.White);
        var pixels = new int[size * size];
        bool any = false;
        for (int i = 0; i < pixels.Length; i++)
        {
            int bg = black[i] >> 8 & 255, wg = white[i] >> 8 & 255;
            if (bg - wg > 8)
            {
                return null;
            }
            int alpha = 255 - Math.Max(0, wg - bg);
            any |= alpha > 0;
            int r = Math.Min(alpha, black[i] >> 16 & 255), g = Math.Min(alpha, bg), b = Math.Min(alpha, black[i] & 255);
            pixels[i] = alpha << 24 | r << 16 | g << 8 | b;
        }
        if (!any)
        {
            return null;
        }
        var image = new Bitmap(size, size, PixelFormat.Format32bppPArgb);
        BitmapData data = image.LockBits(new Rectangle(0, 0, size, size), ImageLockMode.WriteOnly, image.PixelFormat);
        Marshal.Copy(pixels, 0, data.Scan0, pixels.Length);
        image.UnlockBits(data);
        return new Art { Image = image, Hot = new Point(info.xHotspot, info.yHotspot) };
    }

    static int[] Draw(IntPtr cursor, int size, Color ground)
    {
        var pixels = new int[size * size];
        using (var bitmap = new Bitmap(size, size, PixelFormat.Format32bppRgb))
        {
            using (var g = Graphics.FromImage(bitmap))
            {
                g.Clear(ground);
                IntPtr dc = g.GetHdc();
                Native.DrawIconEx(dc, 0, 0, cursor, size, size, 0, IntPtr.Zero, Native.DI_NORMAL);
                g.ReleaseHdc(dc);
            }
            BitmapData data = bitmap.LockBits(new Rectangle(0, 0, size, size), ImageLockMode.ReadOnly, bitmap.PixelFormat);
            Marshal.Copy(data.Scan0, pixels, 0, pixels.Length);
            bitmap.UnlockBits(data);
        }
        return pixels;
    }

    /// <summary>Kursori i tekstit: i zi me kufi te bardhe, qe te duket mbi cdo ngjyre.</summary>
    public static Art TextBeam(int size)
    {
        var image = new Bitmap(size, size, PixelFormat.Format32bppPArgb);
        int unit = Math.Max(1, (int)Math.Round(size / 32.0)), mid = size / 2;
        int half = 8 * unit, wide = 3 * unit;
        using (var g = Graphics.FromImage(image))
        {
            for (int pass = 0; pass < 2; pass++)
            {
                int edge = pass == 0 ? unit : 0;
                Brush brush = pass == 0 ? Brushes.White : Brushes.Black;
                Action<int, int, int, int> box = (x, y, w, h) => g.FillRectangle(brush, x - edge, y - edge, w + 2 * edge, h + 2 * edge);
                box(mid, mid - half, unit, 2 * half);
                box(mid - wide, mid - half, 2 * wide + unit, unit);
                box(mid - wide, mid + half - unit, 2 * wide + unit, unit);
            }
        }
        return new Art { Image = image, Hot = new Point(mid, mid) };
    }

    /// <summary>Shigjete rezerve.</summary>
    public static Art Arrow(int size)
    {
        var image = new Bitmap(size, size, PixelFormat.Format32bppPArgb);
        float u = size / 32f;
        var points = new List<PointF>();
        foreach (int[] p in new[] { new[] { 1, 1 }, new[] { 1, 20 }, new[] { 6, 16 }, new[] { 9, 23 }, new[] { 12, 22 }, new[] { 9, 15 }, new[] { 15, 15 } })
        {
            points.Add(new PointF(p[0] * u, p[1] * u));
        }
        using (var g = Graphics.FromImage(image))
        using (var pen = new Pen(Color.Black, u))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.FillPolygon(Brushes.White, points.ToArray());
            g.DrawPolygon(pen, points.ToArray());
        }
        return new Art { Image = image, Hot = new Point((int)u, (int)u) };
    }
}

/// <summary>Leviz dhe vizaton kursorin pas miut, nje here per cdo kuader te ekranit.</summary>
sealed class Glider
{
    /// <summary>Sustat e majes per levizjen "e bute" dhe "e lengshme". "Pa vonese" s'ka suste: maja eshte te miu.</summary>
    static readonly double[] Springs = { 0, 46, 24 };
    static readonly double[] Damping = { 1, 1, 0.8 };
    /// <summary>Gjate klikimit e terheqjes kursori rri afer miut, qe te shihet ku bie.</summary>
    const double Held = 110;
    /// <summary>Trupi ndjek majen me kete suste; ndryshimi mes tyre jep animin dhe lekundjen e lehte.</summary>
    const double BodySpring = 21, BodyDamping = 0.62;
    /// <summary>
    /// Kuadri qe vizatojme shihet pas afro nje kuadri tjeter. Ndaj maja vihet aty ku miu do te jete per kaq sekonda, por jo me larg se MaxLead pika.
    /// </summary>
    const double Lead = 0.012, MaxLead = 14;
    const double MorphTime = 0.14;
    /// <summary>Sa sekonda pas levizjes se fundit te rrotes kthehet figura e zakonshme, dhe sa pika mund te levize miu nderkohe.</summary>
    const double WheelTime = 0.45, WheelRoom = 30;
    const int OwnKinds = 3;

    public volatile bool Paused;
    /// <summary>Ne nje lidhje nga larg kthehet kursori i zakonshem, sepse vetem ate e dergojne programet si TeamViewer.</summary>
    volatile bool yields = true;

    /// <summary>Tani po shihet kursori i zakonshem per shkak te nje lidhjeje nga larg.</summary>
    public bool Yielding { get { return yields && Remote.Here; } }

    /// <summary>Windows-i mund t'i kete kthyer kursoret e vet ose ekranet kane ndryshuar: pergatit gjithçka nga e para.</summary>
    public volatile bool Reload;

    // cilesimet qe perdor filli i vizatimit; ndryshohen nga Apply
    volatile bool refit, own, shared;
    volatile int feel, size = 100, resizeSize = 100, wheel, wobble = 60;

    readonly Thread thread;
    readonly Shape[] shapes = Shape.All();
    readonly Glass glass = new Glass();
    /// <summary>Animacionet kane dritaren e vet nen kursorin, qe madhesia e tyre te mos e ngadalesoje ate.</summary>
    readonly Effects effects = new Effects();
    IntPtr effectWindow;
    Surface effectSurface;
    int[] effectPixels;
    bool effectShown;
    int shows; // sa here duhet shfaqur efekti si shembull
    /// <summary>Kursoret e programeve qe jane pare deri tani dhe figura e tyre; -1 = i panjohur, mbetet si eshte.</summary>
    readonly Dictionary<IntPtr, int> known = new Dictionary<IntPtr, int>();
    volatile bool running = true;
    IntPtr window, monitor;
    IntPtr[] handles;
    Backdrop backdrop;
    Surface surface;
    Art[] art;
    int[] pixels;
    int side;
    double scale = 1, asked = -1, pace = 0.05;
    int seen, late;
    long mark;
    bool stale;
    Snapshot under; // katrori poshte kursorit, vetem kur ai rri
    volatile bool hidden; // kursoret e sistemit jane te padukshem
    bool cloaked; // edhe kursoret qe i sjellin vete programet
    uint dpi = 96;

    public Glider()
    {
        thread = new Thread(Run) { IsBackground = true, Name = "kursori", Priority = ThreadPriority.AboveNormal };
        thread.SetApartmentState(ApartmentState.STA);
    }

    /// <summary>Kursori i Windows-it eshte i fshehur tani.</summary>
    public bool Hiding { get { return hidden; } }

    public bool Alive { get { return thread.IsAlive; } }

    public void Start() { thread.Start(); }

    public void Apply(Settings s)
    {
        glass.Look = s.Look;
        glass.Color = s.Color;
        glass.Density = s.Density;
        glass.Shadow = s.Shadow;
        glass.Wobble = s.Wobble;
        feel = s.Feel;
        wheel = s.Wheel;
        wobble = s.Wobble;
        size = s.Size;
        resizeSize = s.ResizeSize;
        bool ownNow = s.Look == Look.Own;
        if (own != ownNow)
        {
            own = ownNow;
            Reload = true;
        }
        effects.Apply(s);
        shared = s.Shared;
        yields = s.Yield;
        refit = true;
    }

    /// <summary>Shfaq efektin nje here te kursori, sapo zgjidhet te cilesimet.</summary>
    public void ShowEffect() { Interlocked.Exchange(ref shows, 1); }

    public void Stop()
    {
        running = false;
        thread.Join(2000);
        SystemCursors.Restore();
    }

    void Run()
    {
        NativeWindow host = new NativeWindow(), below = new NativeWindow();
        try
        {
            var look = new CreateParams
            {
                Caption = "Kursori i bute",
                Style = Native.WS_POPUP,
                ExStyle = Native.WS_EX_LAYERED | Native.WS_EX_TRANSPARENT | Native.WS_EX_TOPMOST | Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE
            };
            host.CreateHandle(look);
            window = host.Handle;
            look.Caption = "Animacionet e kursorit";
            below.CreateHandle(look);
            effectWindow = below.Handle;
            Native.MagInitialize();
            using (backdrop = new Backdrop())
            {
                Loop();
            }
        }
        catch (Exception e)
        {
            Trace.WriteLine(e); // rojtari i Tray e sheh qe mbaroi dhe e mbyll programin
        }
        finally
        {
            GiveBack();
            Native.MagUninitialize();
            host.DestroyHandle();
            below.DestroyHandle();
        }
    }

    void Loop()
    {
        // Windows-i na zgjon kur leviz miu; ne qetesi s'ka pse te pyesim vazhdimisht
        var mouse = new Native.RAWINPUTDEVICE { usUsagePage = 1, usUsage = 2, dwFlags = Native.RIDEV_INPUTSINK, hwndTarget = window };
        Native.RegisterRawInputDevices(ref mouse, 1, Marshal.SizeOf(typeof(Native.RAWINPUTDEVICE)));

        var clock = Stopwatch.StartNew();
        double before = 0, press = 0, pressSpeed = 0, morph = 1;
        double x = 0, y = 0, speedX = 0, speedY = 0, bodyX = 0, bodyY = 0, bodySpeedX = 0, bodySpeedY = 0, mouseSpeedX = 0, mouseSpeedY = 0;
        var at = new Point();
        bool visible = false, precise = false;
        int last = -1, from = 0;
        // rrota e miut: koha dhe vendi i levizjes se fundit, figura e saj, hedhja e lehte ne ate drejtim
        double turned = -9, bobX = 0, bobY = 0, bobSpeedX = 0, bobSpeedY = 0, energy = 0, phase = 0;
        int wheelKind = -1;
        var wheelFrom = new Point();
        int clicks = 0, rolledX = 0, rolledY = 0; // per animacionet: klikimet dhe rrota qe nga kuadri i kaluar

        try
        {
            while (running)
            {
                Native.MSG message;
                while (Native.PeekMessage(out message, IntPtr.Zero, 0, 0, 1))
                {
                    int across, notch;
                    bool pressed;
                    bool rolled = Native.ReadMouse(message, out across, out notch, out pressed);
                    clicks += pressed ? 1 : 0;
                    rolledX += across;
                    rolledY -= notch;
                    if (rolled && wheel != 2)
                    {
                        double kick = 260 * scale * wobble / 60, notches = (across != 0 ? across : notch) / 120.0;
                        bobSpeedX = Math.Max(-3 * kick, Math.Min(3 * kick, bobSpeedX + across / 120.0 * kick));
                        bobSpeedY = Math.Max(-3 * kick, Math.Min(3 * kick, bobSpeedY - notch / 120.0 * kick));
                        energy = Math.Min(4, energy + Math.Abs(notches));
                        bool zoom = across == 0 && (Native.GetAsyncKeyState(0x11) & 0x8000) != 0; // Ctrl + rrota = zmadhim
                        wheelKind = zoom ? (notch > 0 ? Shape.ZoomIn : Shape.ZoomOut)
                            : across != 0 ? (across > 0 ? Shape.WheelRight : Shape.WheelLeft) : (notch > 0 ? Shape.WheelUp : Shape.WheelDown);
                        turned = clock.Elapsed.TotalSeconds;
                        wheelFrom = message.pt;
                    }
                    Native.DispatchMessage(ref message);
                }

                var info = new Native.CURSORINFO { cbSize = Marshal.SizeOf(typeof(Native.CURSORINFO)) };
                // deshton ne ekranin e kyçjes dhe te UAC: aty duhet kursori normal
                bool here = Native.GetCursorInfo(ref info);
                if (Paused || Yielding || !here || AboveUs(info.pt))
                {
                    GiveBack();
                    HideEffects();
                    clicks = rolledX = rolledY = 0;
                    visible = false;
                    Thread.Sleep(here ? 15 : 100);
                    continue;
                }

                IntPtr screen = Native.MonitorFromPoint(info.pt, 2);
                if (Reload || screen != monitor)
                {
                    bool again = Reload;
                    Reload = false;
                    if (Prepare(screen, again))
                    {
                        visible = false;
                    }
                    last = -1;
                }
                if (refit)
                {
                    refit = false;
                    Fit();
                    last = -1;
                }
                if (!hidden)
                {
                    handles = SystemCursors.Hide(own ? OwnKinds : SystemCursors.Ids.Length);
                    hidden = true;
                    continue; // lexoje serish: dorezat mund te kene ndryshuar
                }

                int kind = info.flags == 1 ? Kind(info.hCursor) : -1;
                Cloak(kind >= 0);
                double now = clock.Elapsed.TotalSeconds, dt = Math.Max(0.0005, Math.Min(0.05, now - before));
                before = now;
                if (kind < 0)
                {
                    // kursor qe e vizaton programi vete (loje, mjet vizatimi, Remote Desktop…)
                    if (visible)
                    {
                        Native.ShowWindow(window, 0);
                        visible = false;
                    }
                    HideEffects();
                    clicks = rolledX = rolledY = 0;
                    Thread.Sleep(10);
                    continue;
                }
                bool down = (Native.GetAsyncKeyState(1) & 0x8000) != 0 || (Native.GetAsyncKeyState(2) & 0x8000) != 0;
                // klikimi ose levizja e miut e kthejne menjehere shigjeten, qe te shihet ku bie klikimi
                bool rolling = now - turned < WheelTime && !down && Math.Abs(info.pt.X - wheelFrom.X) + Math.Abs(info.pt.Y - wheelFrom.Y) < WheelRoom;
                if (rolling && wheel == 0 && !own)
                {
                    kind = wheelKind;
                }
                if (!visible)
                {
                    x = bodyX = info.pt.X;
                    y = bodyY = info.pt.Y;
                    speedX = speedY = bodySpeedX = bodySpeedY = mouseSpeedX = mouseSpeedY = 0;
                    at = info.pt;
                    morph = 1;
                    under = null;
                    backdrop.Forget(); // copa e vjeter mund te jete nga nje vend tjeter
                }
                else if (kind != last && last >= 0)
                {
                    from = last;
                    morph = 0;
                }

                double goalX = info.pt.X, goalY = info.pt.Y, newX = (info.pt.X - at.X) / dt, newY = (info.pt.Y - at.Y) / dt;
                if (feel == 0)
                {
                    // parashikim vetem kur drejtimi vazhdon, qe ndalesa te mos e kaloje vendin
                    if (newX * mouseSpeedX + newY * mouseSpeedY > 0)
                    {
                        double leadX = Slower(newX, mouseSpeedX) * Lead, leadY = Slower(newY, mouseSpeedY) * Lead;
                        double far = Math.Sqrt(leadX * leadX + leadY * leadY), cut = far > MaxLead ? MaxLead / far : 1;
                        goalX += leadX * cut;
                        goalY += leadY * cut;
                    }
                    x = goalX;
                    y = goalY;
                }
                mouseSpeedX = newX;
                mouseSpeedY = newY;
                at = info.pt;

                double spring = down ? Held : Springs[feel], damping = down ? 1 : Damping[feel];
                for (double left = dt; left > 0; left -= 0.001)
                {
                    double step = Math.Min(left, 0.001);
                    if (feel != 0)
                    {
                        Step(ref x, ref speedX, goalX, spring, damping, step);
                        Step(ref y, ref speedY, goalY, spring, damping, step);
                    }
                    Step(ref bodyX, ref bodySpeedX, x, BodySpring, BodyDamping, step);
                    Step(ref bodyY, ref bodySpeedY, y, BodySpring, BodyDamping, step);
                    Step(ref press, ref pressSpeed, down ? 1 : 0, 40, 0.5, step);
                    Step(ref bobX, ref bobSpeedX, 0, 24, 0.45, step);
                    Step(ref bobY, ref bobSpeedY, 0, 24, 0.45, step);
                }
                energy *= Math.Exp(-5 * dt);
                phase += dt * (1.4 + energy);
                morph = Math.Min(1, morph + dt / MorphTime);

                bool resting = Math.Abs(x - info.pt.X) < 0.3 && Math.Abs(y - info.pt.Y) < 0.3 && Math.Abs(bodyX - x) < 0.5 && Math.Abs(bodyY - y) < 0.5
                    && Math.Abs(speedX) + Math.Abs(speedY) + Math.Abs(bodySpeedX) + Math.Abs(bodySpeedY) < 12
                    && Math.Abs((down ? 1 : 0) - press) < 0.01 && Math.Abs(pressSpeed) < 0.2 && morph >= 1
                    && Math.Abs(bobX) + Math.Abs(bobY) < 0.3 && Math.Abs(bobSpeedX) + Math.Abs(bobSpeedY) < 12;
                if (resting)
                {
                    x = bodyX = info.pt.X;
                    y = bodyY = info.pt.Y;
                    speedX = speedY = bodySpeedX = bodySpeedY = pressSpeed = bobX = bobY = bobSpeedX = bobSpeedY = 0;
                    press = down ? 1 : 0;
                }

                bool spins = !own && shapes[kind].Spins, still = Math.Abs(x - info.pt.X) < 0.3 && Math.Abs(y - info.pt.Y) < 0.3;
                bool moving = !resting || !visible || kind != last || spins || rolling;
                bool changed = !own && !shared && Glass.Sees(glass.Look) && Refresh(x, y, mouseSpeedX, mouseSpeedY, now, !moving || rolling && still);
                if (rolling)
                {
                    pace = 0.04; // faqja poshte kursorit po leviz
                }
                if (moving || changed)
                {
                    double eased = morph * morph * (3 - 2 * morph), large = SizeOf(from) + (SizeOf(kind) - SizeOf(from)) * eased;
                    var pose = new Pose { X = x + bobX, Y = y + bobY, DragX = bodyX - x - 3 * bobX, DragY = bodyY - y - 3 * bobY, Scale = scale * large * (1 - 0.13 * press) };
                    shapes[kind].Flow(phase);
                    Draw(kind, from, eased, pose, now);
                    last = kind;
                }
                // menyte dhe ndihmesat hapen mbi ne, ndaj kthehemi siper sa here qe duhet
                if (!visible || Native.GetWindow(window, 3) != IntPtr.Zero)
                {
                    Native.SetWindowPos(window, (IntPtr)(-1), 0, 0, 0, 0,
                        Native.SWP_NOSIZE | Native.SWP_NOMOVE | Native.SWP_NOACTIVATE | Native.SWP_SHOWWINDOW | Native.SWP_NOOWNERZORDER);
                    visible = true;
                }

                // kursori eshte vizatuar tashme; animacionet vijne pas tij dhe s'e vonojne
                effects.Step(dt, x, y, scale);
                if (clicks > 0 && effects.OnClick || Interlocked.Exchange(ref shows, 0) > 0)
                {
                    effects.Press(x, y);
                }
                if ((rolledX != 0 || rolledY != 0) && effects.OnWheel)
                {
                    bool aside = Math.Abs(rolledX) > Math.Abs(rolledY);
                    effects.Wheel(x, y, aside ? Math.Sign(rolledX) : 0, aside ? 0 : Math.Sign(rolledY), Math.Max(Math.Abs(rolledX), Math.Abs(rolledY)) / 120.0);
                }
                clicks = rolledX = rolledY = 0;
                DrawEffects();
                moving |= effects.Alive;

                if (moving != precise)
                {
                    // ora e sakte harxhon pak me shume, ndaj mbahet vetem gjate levizjes
                    precise = moving;
                    if (precise) { Native.timeBeginPeriod(1); } else { Native.timeEndPeriod(1); }
                }
                if (!moving)
                {
                    // zgjohemi menjehere nga miu; perndryshe shohim here pas here per meny te reja dhe sfond te ndryshuar
                    Native.MsgWaitForMultipleObjectsEx(0, IntPtr.Zero, pace < 0.1 ? 15u : 50u, 0x4FF, 4);
                }
                else if (Native.DwmFlush() != 0)
                {
                    Thread.Sleep(8);
                }
                else
                {
                    // miu lexohet sa me vone brenda kuadrit: cdo milisekonde pritje ketu eshte nje milisekonde me pak vonese
                    Thread.Sleep(late);
                }
            }
        }
        finally
        {
            if (precise)
            {
                Native.timeEndPeriod(1);
            }
        }
    }

    double SizeOf(int kind) { return !own && shapes[kind].Resize ? resizeSize / 100.0 : 1; }

    /// <summary>Figura per kursorin qe tregon Windows-i, ose -1 kur s'duhet ta vizatojme ne.</summary>
    int Kind(IntPtr cursor)
    {
        int kind = Array.IndexOf(handles, cursor);
        if (kind < 0 && !own && !known.TryGetValue(cursor, out kind))
        {
            if (known.Count > 500)
            {
                known.Clear(); // programe qe krijojne kursore pa pushim
            }
            known[cursor] = kind = Recognizer.Find(cursor);
        }
        return kind;
    }

    /// <summary>Fsheh çdo kursor te Windows-it, edhe ata qe programet i sjellin vete. Kur vdes procesi, Windows-i e kthen vete.</summary>
    void Cloak(bool on)
    {
        if (cloaked != on && Native.MagShowSystemCursor(!on))
        {
            cloaked = on;
        }
    }

    static double Slower(double a, double b) { return a * b <= 0 ? 0 : Math.Abs(a) < Math.Abs(b) ? a : b; }

    /// <summary>
    /// Mban sfondin te fresket me sa me pak lexime. Kthen true kur kursori ne qetesi duhet rivizatuar, sepse poshte tij ndryshoi dicka.
    /// </summary>
    bool Refresh(double x, double y, double speedX, double speedY, double now, bool resting)
    {
        Snapshot wide = backdrop.Wide;
        double aheadX = x + speedX * 0.05, aheadY = y + speedY * 0.05, age = now - asked;
        bool outside = wide == null || Math.Abs(aheadX - wide.X - wide.Width / 2) > Backdrop.RoomX || Math.Abs(aheadY - wide.Y - wide.Height / 2) > Backdrop.RoomY;
        if (age > 0.03 && (outside || !resting && age > 2))
        {
            backdrop.AskWide(x + speedX * 0.08, y + speedY * 0.08);
            asked = now;
        }
        if (!resting)
        {
            under = null;
            pace = 0.1;
            return false;
        }

        if (age > pace)
        {
            backdrop.AskNear(x, y, side + 2);
            asked = now;
        }
        Snapshot near = backdrop.Near;
        if (near == null || near.Number == seen)
        {
            return !glass.Settled;
        }
        seen = near.Number;
        bool first = under == null;
        under = near;
        long fresh = near.Mark();
        bool changed = fresh != mark;
        mark = fresh;
        if (changed && !first)
        {
            stale = true;
            pace = 0.05; // video ose rreshqitje faqeje: 20 here ne sekonde
        }
        else
        {
            pace = Math.Min(0.2, pace * 1.5);
            if (stale)
            {
                // u qetesua: rifresko edhe copen e madhe, qe levizja e ardhshme te nise pa pritur
                backdrop.AskWide(x, y);
                stale = false;
            }
        }
        return changed || first || !glass.Settled;
    }

    void Draw(int kind, int from, double morph, Pose pose, double now)
    {
        if (own)
        {
            Art picture = art[kind];
            picture.CopyTo(pixels);
            surface.Present(window, (int)Math.Round(pose.X) - picture.Hot.X, (int)Math.Round(pose.Y) - picture.Hot.Y, pixels);
            return;
        }
        Snapshot behind = shared || !Glass.Sees(glass.Look) ? null : under ?? backdrop.Wide;
        shapes[kind].Turn(now * 5.5);
        glass.Render(shapes[kind], shapes[from], morph, pose, behind, pixels, side);
        surface.Present(window, (int)Math.Floor(pose.X) - side / 2, (int)Math.Floor(pose.Y) - side / 2, pixels);
    }

    void DrawEffects()
    {
        if (!effects.Alive)
        {
            HideEffects();
            return;
        }
        if (effectSurface == null)
        {
            effectSurface = new Surface(Effects.MaxWidth, Effects.MaxHeight);
            effectPixels = new int[Effects.MaxWidth * Effects.MaxHeight];
        }
        Rectangle area = effects.Render(effectPixels);
        if (area.IsEmpty)
        {
            return;
        }
        effectSurface.Present(effectWindow, area, effectPixels);
        if (!effectShown || Native.GetWindow(window, 2) != effectWindow)
        {
            Native.SetWindowPos(effectWindow, window, 0, 0, 0, 0,
                Native.SWP_NOSIZE | Native.SWP_NOMOVE | Native.SWP_NOACTIVATE | Native.SWP_SHOWWINDOW | Native.SWP_NOOWNERZORDER);
            effectShown = true;
        }
    }

    void HideEffects()
    {
        if (effectShown)
        {
            Native.ShowWindow(effectWindow, 0);
            effectShown = false;
        }
        if (effects.Alive)
        {
            effects.Clear();
        }
    }

    static void Step(ref double at, ref double speed, double target, double spring, double damping, double dt)
    {
        speed += (spring * spring * (target - at) - 2 * damping * spring * speed) * dt;
        at += speed * dt;
    }

    /// <summary>Menyja Start, Task View etj. rrine mbi cdo dritare te zakonshme; aty kursori yne do te ishte i fshehur.</summary>
    static bool AboveUs(Point at)
    {
        IntPtr top = Native.GetAncestor(Native.WindowFromPoint(at), 2);
        uint band;
        return top != IntPtr.Zero && Native.GetWindowBand(top, out band) && band > 1;
    }

    /// <summary>Kthen kursorin normal te Windows-it.</summary>
    void GiveBack()
    {
        Cloak(false);
        if (hidden)
        {
            SystemCursors.Restore();
            hidden = false;
        }
        if (window != IntPtr.Zero)
        {
            Native.ShowWindow(window, 0);
        }
    }

    /// <summary>Pergatit pamjen per kete ekran. Kthen true kur kursoret e sistemit u kthyen dhe duhen fshehur serish.</summary>
    bool Prepare(IntPtr screen, bool again)
    {
        uint across, down;
        if (Native.GetDpiForMonitor(screen, 0, out across, out down) != 0)
        {
            across = 96;
        }
        bool sameLook = !again && hidden && across == dpi;
        monitor = screen;
        dpi = across;
        if (sameLook)
        {
            return false; // vetem kaloi ne nje ekran tjeter me te njejten madhesi: levizja vazhdon
        }

        // ekranet 60 Hz lene kohe per te pritur; ato te shpejta jo
        var mode = new Native.TIMING { cbSize = Marshal.SizeOf(typeof(Native.TIMING)) };
        double frame = Native.DwmGetCompositionTimingInfo(IntPtr.Zero, ref mode) == 0 && mode.rateNumerator > 0 ? 1000.0 * mode.rateDenominator / mode.rateNumerator : 16;
        late = Math.Max(0, Math.Min(8, (int)(frame - 8)));

        GiveBack();
        known.Clear();
        if (art != null)
        {
            Array.ForEach(art, a => a.Dispose());
            art = null;
        }
        if (own)
        {
            art = new Art[OwnKinds];
            for (int i = 0; i < art.Length; i++)
            {
                art[i] = SystemCursors.Picture(i, dpi);
            }
        }
        Fit();
        return true;
    }

    /// <summary>Madhesia e dritares se kursorit sipas cilesimeve; kursoret e fshehur s'i prek.</summary>
    void Fit()
    {
        if (own != (art != null))
        {
            return; // stili sapo ndryshoi; Prepare vjen menjehere pas kesaj
        }
        scale = Settings.Scale(size, dpi) * SystemCursors.BaseSize() / 32;
        int wanted = own ? art[0].Image.Width : Glass.SideFor(scale * Math.Max(1, resizeSize / 100.0));
        if (surface == null || wanted != side)
        {
            side = wanted;
            if (surface != null)
            {
                surface.Dispose();
            }
            surface = new Surface(side, side);
            pixels = new int[side * side];
        }
        under = null;
        backdrop.Forget();
        // i perjashtuar nga leximi, perndryshe xhami do te shihte vetveten; stilet e plota s'lexojne asgje dhe mbeten te dukshme
        uint seenBy = own || shared || !Glass.Sees(glass.Look) ? 0 : Native.WDA_EXCLUDEFROMCAPTURE;
        Native.SetWindowDisplayAffinity(window, seenBy);
        Native.SetWindowDisplayAffinity(effectWindow, seenBy);
    }
}

static class Native
{
    public const int WM_HOTKEY = 0x312, WM_OPEN = 0x8001, WM_LEAVE = 0x8002, WM_INPUT = 0xFF, WM_DPICHANGED = 0x2E0, WS_POPUP = unchecked((int)0x80000000);
    public const int WS_EX_TOPMOST = 0x8, WS_EX_TRANSPARENT = 0x20, WS_EX_TOOLWINDOW = 0x80, WS_EX_LAYERED = 0x80000, WS_EX_NOACTIVATE = 0x8000000,
        WS_EX_NOREDIRECTIONBITMAP = 0x200000, WS_CHILD = 0x40000000, WS_DISABLED = 0x8000000;
    public const uint MOD_ALT = 1, MOD_CONTROL = 2, MOD_NOREPEAT = 0x4000;
    public const uint SPI_SETCURSORS = 0x57, IMAGE_CURSOR = 2, LR_LOADFROMFILE = 0x10, DI_NORMAL = 3;
    public const uint SWP_NOSIZE = 1, SWP_NOMOVE = 2, SWP_NOACTIVATE = 0x10, SWP_SHOWWINDOW = 0x40, SWP_NOOWNERZORDER = 0x200, WDA_EXCLUDEFROMCAPTURE = 0x11, RIDEV_INPUTSINK = 0x100;

    [StructLayout(LayoutKind.Sequential)]
    public struct CURSORINFO { public int cbSize; public int flags; public IntPtr hCursor; public Point pt; }
    [StructLayout(LayoutKind.Sequential)]
    public struct ICONINFO { public int fIcon; public int xHotspot; public int yHotspot; public IntPtr hbmMask; public IntPtr hbmColor; }
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct BLENDFUNCTION { public byte BlendOp; public byte BlendFlags; public byte SourceConstantAlpha; public byte AlphaFormat; }
    [StructLayout(LayoutKind.Sequential)]
    public struct MSG { public IntPtr hwnd; public uint message; public IntPtr wParam; public IntPtr lParam; public uint time; public Point pt; public uint extra; }

    [DllImport("user32.dll")] public static extern bool GetCursorInfo(ref CURSORINFO info);
    [DllImport("user32.dll")] public static extern bool GetIconInfo(IntPtr icon, out ICONINFO info);
    [DllImport("user32.dll")] public static extern bool DrawIconEx(IntPtr dc, int x, int y, IntPtr icon, int w, int h, uint step, IntPtr brush, uint flags);
    [DllImport("user32.dll")] public static extern IntPtr LoadCursor(IntPtr instance, IntPtr id);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr LoadImage(IntPtr instance, string name, uint type, int w, int h, uint flags);
    [DllImport("user32.dll")] public static extern IntPtr CopyImage(IntPtr image, uint type, int w, int h, uint flags);
    [DllImport("user32.dll")] public static extern IntPtr CreateCursor(IntPtr instance, int hotX, int hotY, int w, int h, byte[] and, byte[] xor);
    [DllImport("user32.dll")] public static extern bool DestroyCursor(IntPtr cursor);
    [DllImport("user32.dll")] public static extern bool SetSystemCursor(IntPtr cursor, uint id);
    [DllImport("user32.dll")] public static extern bool SystemParametersInfo(uint action, uint param, IntPtr data, uint flags);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int w, int h, uint flags);
    [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr window, int how);
    [DllImport("user32.dll")] public static extern IntPtr GetWindow(IntPtr window, uint which);
    [DllImport("user32.dll")] public static extern IntPtr WindowFromPoint(Point at);
    [DllImport("user32.dll")] public static extern IntPtr GetAncestor(IntPtr window, uint which);
    [DllImport("user32.dll")] public static extern bool GetWindowBand(IntPtr window, out uint band);
    [DllImport("user32.dll")] public static extern IntPtr MonitorFromPoint(Point at, uint flags);
    [DllImport("shcore.dll")] public static extern int GetDpiForMonitor(IntPtr monitor, int type, out uint x, out uint y);
    [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] public static extern IntPtr SetCapture(IntPtr window);
    [DllImport("user32.dll")] public static extern bool ReleaseCapture();
    [DllImport("oleacc.dll")] public static extern int AccessibleObjectFromWindow(IntPtr window, uint what, ref Guid kind, [MarshalAs(UnmanagedType.IUnknown)] out object found);
    [DllImport("user32.dll")] public static extern bool UpdateLayeredWindow(IntPtr window, IntPtr screen, IntPtr to, ref Size size, IntPtr dc, ref Point from, int key, ref BLENDFUNCTION blend, int flags);
    [StructLayout(LayoutKind.Sequential)]
    public struct RECT { public int Left, Top, Right, Bottom; }
    public delegate bool WindowCallback(IntPtr window, IntPtr data);
    [DllImport("user32.dll")] public static extern bool EnumWindows(WindowCallback each, IntPtr data);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string kind, string title);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr SendMessage(IntPtr window, int message, IntPtr wParam, string words);
    [DllImport("user32.dll")] public static extern IntPtr SendMessageTimeout(IntPtr window, int message, IntPtr wParam, IntPtr lParam, uint flags, uint wait, out IntPtr result);
    [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr window, int which);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr window, out RECT at);
    [DllImport("user32.dll")] public static extern IntPtr GetShellWindow();
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetClassName(IntPtr window, System.Text.StringBuilder name, int size);
    [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr window);
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr window);
    [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr window);
    [DllImport("user32.dll")] public static extern bool IsZoomed(IntPtr window);
    [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr window, int which, out int value, int size);
    [DllImport("user32.dll")] static extern IntPtr OpenInputDesktop(uint flags, bool inherit, uint access);
    [DllImport("user32.dll")] static extern bool CloseDesktop(IntPtr desktop);

    /// <summary>False kur ekrani eshte i kyçur ose shfaqet nje kerkese UAC.</summary>
    public static bool DesktopIsOpen()
    {
        IntPtr desktop = OpenInputDesktop(0, false, 0x100);
        return desktop != IntPtr.Zero && CloseDesktop(desktop);
    }

    [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr window, int id, uint modifiers, uint key);
    [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr window, int id);
    [DllImport("user32.dll")] public static extern bool PeekMessage(out MSG message, IntPtr window, uint min, uint max, uint remove);
    [DllImport("user32.dll")] public static extern IntPtr DispatchMessage(ref MSG message);
    [StructLayout(LayoutKind.Sequential)]
    public struct RAWINPUTDEVICE { public ushort usUsagePage; public ushort usUsage; public uint dwFlags; public IntPtr hwndTarget; }
    /// <summary>Fillimi i DWM_TIMING_INFO; pjesa tjeter s'na duhet.</summary>
    [StructLayout(LayoutKind.Sequential, Pack = 1, Size = 296)]
    public struct TIMING { public int cbSize; public uint rateNumerator, rateDenominator; }

    [DllImport("Magnification.dll")] public static extern bool MagInitialize();
    [DllImport("Magnification.dll")] public static extern bool MagUninitialize();
    [DllImport("Magnification.dll")] public static extern bool MagShowSystemCursor(bool show);
    [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll")] public static extern uint GetDpiForWindow(IntPtr window);
    [DllImport("dwmapi.dll")] public static extern int DwmSetWindowAttribute(IntPtr window, int which, ref int value, int size);
    [DllImport("user32.dll")] static extern int GetRawInputData(IntPtr input, uint what, byte[] data, ref int size, int header);

    static readonly byte[] raw = new byte[64];

    /// <summary>Lexon butonat dhe rroten nga nje WM_INPUT: 120 = nje hap, djathtas dhe lart jane pozitive. Kthen false kur s'ka levizur rrota.</summary>
    public static bool ReadMouse(MSG message, out int across, out int notch, out bool pressed)
    {
        across = notch = 0;
        pressed = false;
        if (message.message != WM_INPUT)
        {
            return false;
        }
        int size = raw.Length, header = 8 + 2 * IntPtr.Size;
        if (GetRawInputData(message.lParam, 0x10000003, raw, ref size, header) <= 0 || BitConverter.ToInt32(raw, 0) != 0)
        {
            return false;
        }
        int flags = BitConverter.ToUInt16(raw, header + 4), turn = BitConverter.ToInt16(raw, header + 6);
        pressed = (flags & 0x15) != 0; // majtas, djathtas ose ne mes
        if (BitConverter.ToInt64(raw, 8) == 0 && (flags != 0 || BitConverter.ToInt32(raw, header + 12) != 0 || BitConverter.ToInt32(raw, header + 16) != 0))
        {
            Remote.Sent();
        }
        if ((flags & 0x400) != 0)
        {
            notch = turn;
        }
        else if ((flags & 0x800) != 0)
        {
            across = turn;
        }
        return turn != 0 && (flags & 0xC00) != 0;
    }

    [DllImport("user32.dll")] public static extern bool RegisterRawInputDevices(ref RAWINPUTDEVICE device, uint count, int size);
    [DllImport("user32.dll")] public static extern uint MsgWaitForMultipleObjectsEx(uint count, IntPtr handles, uint wait, uint mask, uint flags);
    [DllImport("winmm.dll")] public static extern uint timeBeginPeriod(uint period);
    [DllImport("winmm.dll")] public static extern uint timeEndPeriod(uint period);
    [DllImport("dwmapi.dll")] public static extern int DwmGetCompositionTimingInfo(IntPtr window, ref TIMING info);

    [StructLayout(LayoutKind.Sequential)]
    public struct BITMAPINFOHEADER
    {
        public int biSize, biWidth, biHeight;
        public short biPlanes, biBitCount;
        public int biCompression, biSizeImage, biXPelsPerMeter, biYPelsPerMeter, biClrUsed, biClrImportant;
    }

    [DllImport("gdi32.dll")] public static extern IntPtr CreateDIBSection(IntPtr dc, ref BITMAPINFOHEADER info, uint usage, out IntPtr bits, IntPtr section, uint offset);
    [DllImport("gdi32.dll")] public static extern bool BitBlt(IntPtr to, int x, int y, int w, int h, IntPtr from, int fromX, int fromY, uint how);
    [DllImport("gdi32.dll")] public static extern bool GdiFlush();
    [DllImport("user32.dll")] public static extern bool SetWindowDisplayAffinity(IntPtr window, uint affinity);
    [DllImport("user32.dll")] public static extern bool UpdateLayeredWindow(IntPtr window, IntPtr screen, ref Point to, ref Size size, IntPtr dc, ref Point from, int key, ref BLENDFUNCTION blend, int flags);
    [DllImport("user32.dll")] public static extern IntPtr GetDC(IntPtr window);
    [DllImport("user32.dll")] public static extern int ReleaseDC(IntPtr window, IntPtr dc);
    [DllImport("gdi32.dll")] public static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] public static extern bool DeleteDC(IntPtr dc);
    [DllImport("gdi32.dll")] public static extern IntPtr SelectObject(IntPtr dc, IntPtr thing);
    [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr thing);
    [DllImport("dwmapi.dll")] public static extern int DwmFlush();
}
