// A po e sheh dikush kete ekran nga larg (TeamViewer, Remote Desktop, AnyDesk…)?
// Atje dergohet pamja e kursorit te Windows-it, qe ne e kemi fshehur, ndaj miu s'do te dukej fare.
// Sa zgjat lidhja, kthehet kursori i zakonshem.

using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;

static class Remote
{
    /// <summary>Sa kohe pas levizjes se fundit te derguar nga nje program besohet se lidhja vazhdon.</summary>
    const int Rest = 30000;
    /// <summary>Kaq levizje brenda nje sekonde: nje klikim i vetem nga nje program ndihmes s'eshte lidhje.</summary>
    const int Enough = 5;

    static readonly Timer timer = new Timer(delegate { Look(); }, null, 0, 1500);
    static volatile bool session, touchpad = true;
    static int streak, streakAt, sentAt;
    static volatile bool sent;

    /// <summary>Dikush po e sheh ose e drejton kete kompjuter nga larg.</summary>
    public static bool Here
    {
        get
        {
            GC.KeepAlive(timer);
            if (sent && unchecked(Environment.TickCount - sentAt) > Rest)
            {
                sent = false;
            }
            return session || sent;
        }
    }

    /// <summary>Erdhi nje levizje ose klikim pa asnje pajisje: e dergoi nje program. Touchpad-et dalin njesoj, ndaj atje s'vlen.</summary>
    public static void Sent()
    {
        if (touchpad)
        {
            return;
        }
        int now = Environment.TickCount;
        if (unchecked(now - streakAt) > 1000)
        {
            streakAt = now;
            streak = 0;
        }
        if (++streak >= Enough || sent)
        {
            sentAt = now;
            sent = true;
        }
    }

    static void Look()
    {
        try
        {
            touchpad = HasDigitizer();
            // TeamViewer e nis kete proces kur hyn dikush dhe e mbyll kur del
            Process[] found = Process.GetProcessesByName("TeamViewer_Desktop");
            foreach (Process one in found)
            {
                one.Dispose();
            }
            session = found.Length > 0 || GetSystemMetrics(0x1000) != 0; // SM_REMOTESESSION: Remote Desktop
        }
        catch (Exception e)
        {
            Trace.WriteLine(e); // mbetet pergjigjja e fundit
        }
    }

    /// <summary>Touchpad, ekran me prekje ose laps (faqja HID 0x0D).</summary>
    static bool HasDigitizer()
    {
        uint count = 0, one = (uint)Marshal.SizeOf(typeof(DEVICE));
        GetRawInputDeviceList(null, ref count, one);
        var list = new DEVICE[count + 8];
        count = (uint)list.Length;
        int got = GetRawInputDeviceList(list, ref count, one);
        if (got < 0)
        {
            return true; // s'dihet: me mire te mos ngaterrohemi
        }
        var info = new byte[32];
        for (int i = 0; i < got; i++)
        {
            uint size = (uint)info.Length;
            BitConverter.GetBytes(info.Length).CopyTo(info, 0);
            // RID_DEVICE_INFO: madhesia, lloji (2 = HID), tre numra te prodhuesit, pastaj faqja
            if (list[i].type == 2 && GetRawInputDeviceInfo(list[i].device, 0x2000000B, info, ref size) > 0 && BitConverter.ToUInt16(info, 20) == 0x0D)
            {
                return true;
            }
        }
        return false;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct DEVICE { public IntPtr device; public uint type; }

    [DllImport("user32.dll")] static extern int GetSystemMetrics(int index);
    [DllImport("user32.dll")] static extern int GetRawInputDeviceList([In, Out] DEVICE[] list, ref uint count, uint size);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetRawInputDeviceInfo(IntPtr device, uint what, [In, Out] byte[] data, ref uint size);
}
