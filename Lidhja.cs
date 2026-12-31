// Lidhja TCP mes dy lojtareve: ftesa, njohja me kod dhe mesazhet e lojes.
//
// Dera hapet vetem kur perdoruesi krijon nje ftese, vetem ne adresen e zgjedhur, dhe pranon vetem kompjutere te rrjetit
// (shtepia, zyra, VPN). Ftesa mban adresen dhe nje sekret te rastit; pa te s'hyn kush. Çdo mesazh ka vulen e vet (HMAC),
// madhesi te kufizuar dhe vetem numra: asgje qe vjen nga rrjeti s'ekzekutohet dhe s'ruhet.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

/// <summary>Nje mesazh i lojes. Vendet jane ne njesi te fushes: 0..1000 nga ana e derguesit, lartesia nga toka.</summary>
struct Packet
{
    public const byte Where = 1, Shot = 2, Hurt = 3, Ping = 9;
    public const int Size = 24;

    public byte Kind, Hearts, Wins, Flags;
    public int Id;
    public float A, B, C, D;

    public void Write(byte[] to, int at)
    {
        to[at] = Kind;
        to[at + 1] = Hearts;
        to[at + 2] = Wins;
        to[at + 3] = Flags;
        BitConverter.GetBytes(Id).CopyTo(to, at + 4);
        BitConverter.GetBytes(A).CopyTo(to, at + 8);
        BitConverter.GetBytes(B).CopyTo(to, at + 12);
        BitConverter.GetBytes(C).CopyTo(to, at + 16);
        BitConverter.GetBytes(D).CopyTo(to, at + 20);
    }

    /// <summary>false kur mesazhi s'eshte i njohur ose ka numra te pakuptimte.</summary>
    public static bool Read(byte[] from, out Packet p)
    {
        p = new Packet();
        if (from.Length != Size)
        {
            return false;
        }
        p.Kind = from[0];
        p.Hearts = from[1];
        p.Wins = from[2];
        p.Flags = from[3];
        p.Id = BitConverter.ToInt32(from, 4);
        p.A = BitConverter.ToSingle(from, 8);
        p.B = BitConverter.ToSingle(from, 12);
        p.C = BitConverter.ToSingle(from, 16);
        p.D = BitConverter.ToSingle(from, 20);
        return (p.Kind == Where || p.Kind == Shot || p.Kind == Hurt || p.Kind == Ping) && Sane(p.A) && Sane(p.B) && Sane(p.C) && Sane(p.D);
    }

    static bool Sane(float value) { return value > -10000 && value < 10000; } // NaN s'i kalon asnjeres
}

sealed class Link : IDisposable
{
    public const int Port = 47826;
    public enum Stage { Off, Waiting, Joining, Playing, Failed }

    const int SecretLong = 6, NonceLong = 16, SealLong = 16, LongestName = 16, MostWaiting = 200;
    const string Letters = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";
    static readonly byte[] Magic = Encoding.ASCII.GetBytes("KBL1");

    /// <summary>Nje loje nga ftesa deri te mbyllja; ndalja e saj s'e prek ate qe nis pas saj.</summary>
    sealed class Work
    {
        public IPAddress At;
        public byte[] Secret;
        public bool Host;
        public string Name;
        public volatile bool Stopped;
        public TcpListener Door;
        public TcpClient Client;
    }

    /// <summary>Ana tjeter e mbylli deren para se te na njihte.</summary>
    sealed class Refused : Exception { }

    readonly object gate = new object();
    readonly Queue<Packet> arrived = new Queue<Packet>(), leaving = new Queue<Packet>();
    readonly AutoResetEvent ready = new AutoResetEvent(false);
    Work work;
    Stage stage;
    string friend = "", note = "";
    int session;

    public Stage Now { get { lock (gate) { return stage; } } }
    public bool Playing { get { return Now == Stage.Playing; } }
    public bool Host { get { lock (gate) { return work != null && work.Host; } } }
    public string Friend { get { lock (gate) { return friend; } } }
    public string Note { get { lock (gate) { return note; } } }
    /// <summary>Rritet me çdo lidhje te re, qe loja te nise nga fillimi.</summary>
    public int Session { get { lock (gate) { return session; } } }
    public string Invite { get { lock (gate) { return work != null && work.Host ? Pack(work.At, work.Secret) : ""; } } }

    // ---- ftesa

    /// <summary>Adresa (4 bajte) dhe sekreti (6 bajte) ne 16 shkronja.</summary>
    static string Pack(IPAddress at, byte[] secret)
    {
        var all = new byte[4 + SecretLong];
        at.GetAddressBytes().CopyTo(all, 0);
        secret.CopyTo(all, 4);
        var words = new StringBuilder();
        for (int i = 0; i < all.Length * 8 / 5; i++)
        {
            int value = 0;
            for (int bit = i * 5; bit < i * 5 + 5; bit++)
            {
                value = value << 1 | all[bit / 8] >> 7 - bit % 8 & 1;
            }
            if (i > 0 && i % 4 == 0)
            {
                words.Append('-');
            }
            words.Append(Letters[value]);
        }
        return words.ToString();
    }

    public static bool Unpack(string words, out IPAddress at, out byte[] secret)
    {
        at = null;
        secret = null;
        if (words == null || words.Length > 200)
        {
            return false;
        }
        var all = new byte[4 + SecretLong];
        int bit = 0;
        foreach (char one in words.ToUpperInvariant().Replace('O', '0').Replace('I', '1').Replace('L', '1'))
        {
            if (one == '-' || char.IsWhiteSpace(one))
            {
                continue;
            }
            int value = Letters.IndexOf(one);
            if (value < 0 || bit >= all.Length * 8)
            {
                return false;
            }
            for (int i = 4; i >= 0; i--, bit++)
            {
                all[bit / 8] |= (byte)((value >> i & 1) << 7 - bit % 8);
            }
        }
        if (bit != all.Length * 8)
        {
            return false;
        }
        var where = new byte[4];
        Array.Copy(all, where, 4);
        at = new IPAddress(where);
        secret = new byte[SecretLong];
        Array.Copy(all, 4, secret, 0, SecretLong);
        return Near(at);
    }

    /// <summary>Vetem adresat qe s'dalin ne internet: rrjeti i shtepise a i zyres, VPN-te dhe vete ky kompjuter.</summary>
    public static bool Near(IPAddress at)
    {
        if (at.AddressFamily != AddressFamily.InterNetwork)
        {
            return false;
        }
        byte[] b = at.GetAddressBytes();
        return b[0] == 10 || b[0] == 127 || b[0] == 172 && b[1] >= 16 && b[1] < 32 || b[0] == 192 && b[1] == 168 || b[0] == 169 && b[1] == 254 || b[0] == 100 && b[1] >= 64 && b[1] < 128;
    }

    /// <summary>Adresat e ketij kompjuteri me emrin e rrjetit; e para eshte ajo qe del te ruteri.</summary>
    public static List<KeyValuePair<string, IPAddress>> Networks()
    {
        var first = new List<KeyValuePair<string, IPAddress>>();
        var rest = new List<KeyValuePair<string, IPAddress>>();
        try
        {
            foreach (NetworkInterface card in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (card.OperationalStatus != OperationalStatus.Up || card.NetworkInterfaceType == NetworkInterfaceType.Loopback)
                {
                    continue;
                }
                IPInterfaceProperties about = card.GetIPProperties();
                bool way = false;
                foreach (GatewayIPAddressInformation gateway in about.GatewayAddresses)
                {
                    way |= gateway.Address.AddressFamily == AddressFamily.InterNetwork && !gateway.Address.Equals(IPAddress.Any);
                }
                foreach (UnicastIPAddressInformation own in about.UnicastAddresses)
                {
                    if (Near(own.Address))
                    {
                        (way ? first : rest).Add(new KeyValuePair<string, IPAddress>(card.Name, own.Address));
                    }
                }
            }
        }
        catch (NetworkInformationException) { }
        first.AddRange(rest);
        return first;
    }

    /// <summary>Emri vjen nga rrjeti dhe vizatohet ne ekran: vetem shkronja, numra dhe pak shenja.</summary>
    public static string Clean(string name)
    {
        var words = new StringBuilder();
        foreach (char one in name ?? "")
        {
            if (words.Length < LongestName && (char.IsLetterOrDigit(one) || one == ' ' || one == '-' || one == '_' || one == '.'))
            {
                words.Append(one);
            }
        }
        string clean = words.ToString().Trim();
        return clean.Length == 0 ? "Shoku" : clean;
    }

    // ---- nisja dhe ndalja

    public void Open(IPAddress at, string name)
    {
        var secret = new byte[SecretLong];
        using (var random = new RNGCryptoServiceProvider())
        {
            random.GetBytes(secret);
        }
        Begin(new Work { At = at, Secret = secret, Host = true, Name = Clean(name) });
    }

    /// <summary>false kur teksti s'eshte ftese.</summary>
    public bool Join(string invite, string name)
    {
        IPAddress at;
        byte[] secret;
        if (!Unpack(invite, out at, out secret))
        {
            return false;
        }
        Begin(new Work { At = at, Secret = secret, Name = Clean(name) });
        return true;
    }

    void Begin(Work next)
    {
        Stop();
        lock (gate)
        {
            work = next;
            stage = next.Host ? Stage.Waiting : Stage.Joining;
            note = "";
        }
        new Thread(() => Serve(next)) { IsBackground = true, Name = "lidhja" }.Start();
    }

    public void Stop()
    {
        Work old;
        lock (gate)
        {
            old = work;
            work = null;
            stage = Stage.Off;
            friend = note = "";
            if (old != null)
            {
                old.Stopped = true;
                Shut(old);
            }
        }
        ready.Set();
    }

    public void Dispose() { Stop(); }

    static void Shut(Work old)
    {
        if (old.Door != null)
        {
            old.Door.Stop();
        }
        if (old.Client != null)
        {
            old.Client.Close();
        }
    }

    void Say(Work of, Stage now, string words)
    {
        lock (gate)
        {
            if (work == of)
            {
                stage = now;
                note = words;
            }
        }
    }

    // ---- mesazhet e lojes

    public void Send(Packet p)
    {
        lock (gate)
        {
            if (stage != Stage.Playing || leaving.Count >= MostWaiting)
            {
                return;
            }
            leaving.Enqueue(p);
        }
        ready.Set();
    }

    public bool Next(out Packet p)
    {
        lock (gate)
        {
            bool any = arrived.Count > 0;
            p = any ? arrived.Dequeue() : new Packet();
            return any;
        }
    }

    // ---- filli i lidhjes

    void Serve(Work me)
    {
        int refused = 0;
        var trying = Stopwatch.StartNew();
        while (!me.Stopped)
        {
            try
            {
                TcpClient client = me.Host ? Welcome(me) : Knock(me);
                using (client)
                {
                    Play(me, client);
                }
                refused = 0;
                trying.Restart();
                Say(me, me.Host ? Stage.Waiting : Stage.Joining, "Lidhja u mbyll.");
            }
            catch (Refused)
            {
                if (!me.Host && ++refused >= 2)
                {
                    Say(me, Stage.Failed, "Ftesa nuk u pranua. Kërkoni një të re.");
                    return;
                }
            }
            catch (Exception e)
            {
                if (me.Stopped)
                {
                    return;
                }
                var socket = e as SocketException;
                if (!(e is IOException || e is ObjectDisposedException || socket != null))
                {
                    Trace.WriteLine(e);
                }
                if (me.Host && me.Door == null)
                {
                    Say(me, Stage.Failed, socket != null && socket.SocketErrorCode == SocketError.AddressAlreadyInUse ? "Porta " + Port + " është e zënë nga një program tjetër." : "Rrjeti i zgjedhur s'u hap dot. Provoni një tjetër.");
                    return;
                }
                if (!me.Host)
                {
                    if (trying.Elapsed.TotalMinutes > 2)
                    {
                        Say(me, Stage.Failed, "Shoku nuk u gjet. Kontrolloni që jeni në të njëjtin rrjet.");
                        return;
                    }
                    Say(me, Stage.Joining, "Ende s'po përgjigjet.");
                }
            }
            // edhe kush provon kode me radhe pret nga nje sekonde
            for (int i = 0; i < 10 && !me.Stopped; i++)
            {
                Thread.Sleep(100);
            }
        }
    }

    TcpClient Welcome(Work me)
    {
        if (me.Door == null)
        {
            var door = new TcpListener(me.At, Port) { ExclusiveAddressUse = true };
            door.Start(2);
            lock (gate)
            {
                me.Door = door;
                if (me.Stopped)
                {
                    door.Stop();
                }
            }
        }
        TcpClient client = me.Door.AcceptTcpClient();
        if (!Near(((IPEndPoint)client.Client.RemoteEndPoint).Address))
        {
            client.Close();
            throw new Refused();
        }
        return Keep(me, client);
    }

    TcpClient Knock(Work me)
    {
        TcpClient client = Keep(me, new TcpClient(AddressFamily.InterNetwork));
        try
        {
            IAsyncResult wait = client.BeginConnect(me.At, Port, null, null);
            if (!wait.AsyncWaitHandle.WaitOne(4000))
            {
                throw new SocketException((int)SocketError.TimedOut);
            }
            client.EndConnect(wait);
            return client;
        }
        catch
        {
            client.Close();
            throw;
        }
    }

    TcpClient Keep(Work me, TcpClient client)
    {
        lock (gate)
        {
            me.Client = client;
            if (me.Stopped)
            {
                client.Close();
            }
        }
        return client;
    }

    /// <summary>Njohja, pastaj leximi derisa dikush te dale.</summary>
    void Play(Work me, TcpClient client)
    {
        client.NoDelay = true;
        NetworkStream stream = client.GetStream();
        stream.WriteTimeout = 4000;
        var limit = Stopwatch.StartNew();

        var greeting = new byte[Magic.Length + NonceLong];
        var nonce = new byte[NonceLong];
        using (var random = new RNGCryptoServiceProvider())
        {
            random.GetBytes(nonce);
        }
        Magic.CopyTo(greeting, 0);
        nonce.CopyTo(greeting, Magic.Length);
        stream.Write(greeting, 0, greeting.Length);
        byte[] theirs = Take(stream, greeting.Length, limit);
        for (int i = 0; i < Magic.Length; i++)
        {
            if (theirs[i] != Magic[i])
            {
                throw new Refused();
            }
        }
        // çelesat dalin nga sekreti i fteses dhe nga dy numra te rastit, ndaj asnje mesazh i vjeter s'vlen me
        var salt = new byte[2 * NonceLong];
        Array.Copy(me.Host ? nonce : theirs, me.Host ? 0 : Magic.Length, salt, 0, NonceLong);
        Array.Copy(me.Host ? theirs : nonce, me.Host ? Magic.Length : 0, salt, NonceLong, NonceLong);
        byte[] ofHost, ofGuest;
        using (var derive = new Rfc2898DeriveBytes(me.Secret, salt, 20000))
        {
            ofHost = derive.GetBytes(32);
            ofGuest = derive.GetBytes(32);
        }
        using (var writes = new HMACSHA256(me.Host ? ofHost : ofGuest))
        using (var reads = new HMACSHA256(me.Host ? ofGuest : ofHost))
        {
            ulong sent = 0, got = 0;
            byte[] name = Encoding.UTF8.GetBytes(me.Name);
            // mysafiri tregohet i pari: pa ftese s'mesohet as emri i mikpritesit
            if (!me.Host)
            {
                Put(stream, writes, ref sent, name);
            }
            string other = Clean(Encoding.UTF8.GetString(Get(stream, reads, ref got, limit)));
            if (me.Host)
            {
                Put(stream, writes, ref sent, name);
            }
            lock (gate)
            {
                if (work != me)
                {
                    return;
                }
                arrived.Clear();
                leaving.Clear();
                friend = other;
                stage = Stage.Playing;
                note = "";
                session++;
            }

            bool over = false;
            var writer = new Thread(() =>
            {
                try
                {
                    var line = new byte[Packet.Size];
                    while (!over && !me.Stopped)
                    {
                        Packet next = new Packet { Kind = Packet.Ping };
                        bool any;
                        lock (gate)
                        {
                            any = leaving.Count > 0;
                            next = any ? leaving.Dequeue() : next;
                        }
                        if (!any && ready.WaitOne(1500))
                        {
                            continue;
                        }
                        next.Write(line, 0);
                        Put(stream, writes, ref sent, line);
                    }
                }
                catch (Exception e)
                {
                    if (!(e is IOException || e is ObjectDisposedException))
                    {
                        Trace.WriteLine(e);
                    }
                    client.Close(); // lexuesi zgjohet dhe e mbyll lojen
                }
            }) { IsBackground = true, Name = "lidhja-dergon" };
            writer.Start();
            try
            {
                while (true)
                {
                    Packet p;
                    if (!Packet.Read(Get(stream, reads, ref got, null), out p))
                    {
                        return;
                    }
                    lock (gate)
                    {
                        if (p.Kind != Packet.Ping)
                        {
                            arrived.Enqueue(p);
                            if (arrived.Count > MostWaiting)
                            {
                                arrived.Dequeue(); // desktopi eshte i mbuluar dhe s'po luhet
                            }
                        }
                    }
                }
            }
            catch (Refused) { }
            catch (IOException) { }
            catch (ObjectDisposedException) { }
            finally
            {
                over = true;
                ready.Set();
                client.Close();
                writer.Join(3000);
            }
        }
    }

    /// <summary>limit = ora e njohjes: krejt njohja duhet te mbaroje brenda pak sekondash. Pa te, heshtja 6 sekonda e mbyll lojen.</summary>
    static byte[] Take(NetworkStream stream, int many, Stopwatch limit)
    {
        var all = new byte[many];
        for (int at = 0; at < many;)
        {
            int left = limit == null ? 6000 : 5000 - (int)limit.ElapsedMilliseconds;
            if (left <= 0)
            {
                throw new IOException("Njohja zgjati shume.");
            }
            stream.ReadTimeout = left;
            int got = stream.Read(all, at, many - at);
            if (got == 0)
            {
                throw new Refused();
            }
            at += got;
        }
        return all;
    }

    static byte[] Seal(HMAC key, ulong number, byte[] what)
    {
        var all = new byte[8 + what.Length];
        BitConverter.GetBytes(number).CopyTo(all, 0);
        what.CopyTo(all, 8);
        return key.ComputeHash(all);
    }

    static void Put(NetworkStream stream, HMAC key, ref ulong number, byte[] what)
    {
        var line = new byte[1 + what.Length + SealLong];
        line[0] = (byte)what.Length;
        what.CopyTo(line, 1);
        Array.Copy(Seal(key, number++, what), 0, line, 1 + what.Length, SealLong);
        stream.Write(line, 0, line.Length);
    }

    static byte[] Get(NetworkStream stream, HMAC key, ref ulong number, Stopwatch limit)
    {
        int many = Take(stream, 1, limit)[0];
        byte[] what = Take(stream, many, limit), seal = Take(stream, SealLong, limit), right = Seal(key, number++, what);
        int wrong = 0;
        for (int i = 0; i < SealLong; i++)
        {
            wrong |= seal[i] ^ right[i];
        }
        if (wrong != 0)
        {
            throw new Refused();
        }
        return what;
    }
}
