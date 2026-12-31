// Lidhja TCP mes lojtareve: ftesa, njohja me kod dhe mesazhet e lojes.
//
// Ai qe fton eshte qendra e dhomes: te tjeret lidhen vetem me te dhe ai ua percjell mesazhet njeri-tjetrit. Kush e dergoi
// nje mesazh e shkruan qendra, jo derguesi, ndaj askush s'gjuan dot ne emer te tjetrit.
// Dera hapet vetem kur perdoruesi krijon nje ftese, vetem ne adresen e zgjedhur, dhe pranon vetem kompjutere te rrjetit
// (shtepia, zyra, VPN). Ftesa mban adresen dhe nje sekret te rastit; pa te s'hyn kush. Çdo mesazh ka vulen e vet (HMAC),
// madhesi te kufizuar dhe vetem numra: asgje qe vjen nga rrjeti s'ekzekutohet dhe s'ruhet.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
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
    public const int Size = 28;

    /// <summary>From = vendi i derguesit; To = te Hurt, vendi i atij qe gjuajti.</summary>
    public byte Kind, Hearts, Wins, Flags, From, To;
    public ushort Round;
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
        to[at + 24] = From;
        to[at + 25] = To;
        BitConverter.GetBytes(Round).CopyTo(to, at + 26);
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
        p.From = from[24];
        p.To = from[25];
        p.Round = BitConverter.ToUInt16(from, 26);
        return p.From < Link.Most && p.To < Link.Most && (p.Kind == Where || p.Kind == Shot || p.Kind == Hurt || p.Kind == Ping) && Sane(p.A) && Sane(p.B) && Sane(p.C) && Sane(p.D);
    }

    static bool Sane(float value) { return value > -10000 && value < 10000; } // NaN s'i kalon asnjeres
}

sealed class Link : IDisposable
{
    public const int Port = 47826;
    /// <summary>Sa lojtare ze nje dhome, bashke me ate qe fton.</summary>
    public const int Most = 4;
    public enum Stage { Off, Waiting, Joining, Playing, Failed }

    const int SecretLong = 6, NonceLong = 16, SealLong = 16, LongestName = 16, MostWaiting = 200;
    const string Letters = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";
    static readonly byte[] Magic = Encoding.ASCII.GetBytes("KBL4"); // 4: disa lojtare ne nje dhome, para dhe mbrapa njeri-tjetrit; versionet e vjetra s'e njohin
    const byte Roster = 20, Full = 21; // mesazhet e qendres: kush eshte ne dhome, dhe "s'ka vend"

    /// <summary>Nje loje nga ftesa deri te mbyllja; ndalja e saj s'e prek ate qe nis pas saj.</summary>
    sealed class Work
    {
        public IPAddress At;
        public byte[] Secret;
        public bool Host;
        public string Name;
        public volatile bool Stopped;
        public TcpListener Door;
        public TcpClient Client; // lidhja qe po njihet; pastaj kalon te Peers
        public readonly List<Peer> Peers = new List<Peer>();
    }

    /// <summary>Nje lidhje e njohur: te qendra nga nje per çdo mysafir, te mysafiri vetem ajo me qendren.</summary>
    sealed class Peer
    {
        public TcpClient Client;
        public NetworkStream Stream;
        public HMAC Writes, Reads;
        public ulong Sent, Got;
        public string Name;
        public int Seat;
        public volatile bool Over;
        public readonly Queue<byte[]> Leaving = new Queue<byte[]>();
        public readonly AutoResetEvent Ready = new AutoResetEvent(false);
    }

    /// <summary>Ana tjeter e mbylli deren para se te na njihte.</summary>
    sealed class Refused : Exception { }

    sealed class Crowded : Exception { }

    readonly object gate = new object();
    readonly Queue<Packet> arrived = new Queue<Packet>();
    Work work;
    Stage stage;
    string note = "";
    int session, seat, changes;
    string[] crew = new string[Most]; // emri per çdo vend; null = bosh

    public Stage Now { get { lock (gate) { return stage; } } }
    public bool Playing { get { return Now == Stage.Playing; } }
    public bool Host { get { lock (gate) { return work != null && work.Host; } } }
    /// <summary>Emrat e te tjereve, me presje.</summary>
    public string Friend { get { lock (gate) { return stage == Stage.Playing ? string.Join(", ", crew.Where((name, at) => name != null && at != seat)) : ""; } } }
    /// <summary>Vendi im ne dhome; 0 eshte ai qe fton.</summary>
    public int Seat { get { lock (gate) { return seat; } } }
    /// <summary>Rritet sa here hyn a del dikush.</summary>
    public int Changes { get { lock (gate) { return changes; } } }
    public string[] Crew { get { lock (gate) { return (string[])crew.Clone(); } } }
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

    /// <summary>Ftesa brenda nje mesazhi, p.sh. "Hajde: K7QF-2M9X-ABCD-E1T4"; kur s'ka te tille, vete fjalet.</summary>
    public static string Find(string words)
    {
        words = words ?? "";
        var found = System.Text.RegularExpressions.Regex.Match(words.Length > 2000 ? words.Substring(0, 2000) : words, @"(?<![0-9A-Za-z])[0-9A-Za-z]{4}(-?[0-9A-Za-z]{4}){3}(?![0-9A-Za-z])");
        string all = found.Success ? found.Value.Replace("-", "").ToUpperInvariant() : "";
        return all.Length == 16 ? all.Substring(0, 4) + "-" + all.Substring(4, 4) + "-" + all.Substring(8, 4) + "-" + all.Substring(12) : words.Trim();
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
            note = "";
            crew = new string[Most];
            changes++;
            if (old != null)
            {
                old.Stopped = true;
                Shut(old);
            }
        }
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
        foreach (Peer peer in old.Peers)
        {
            peer.Client.Close();
            peer.Ready.Set();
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
            if (stage == Stage.Playing)
            {
                p.From = (byte)seat;
                Pass(work, p, null);
            }
        }
    }

    /// <summary>Ua dergon te gjitheve, veç atij prej te cilit erdhi. Thirret me gate te mbyllur.</summary>
    static void Pass(Work of, Packet p, Peer but)
    {
        var line = new byte[Packet.Size];
        p.Write(line, 0);
        foreach (Peer peer in of.Peers)
        {
            if (peer != but && peer.Leaving.Count < MostWaiting)
            {
                peer.Leaving.Enqueue(line);
                peer.Ready.Set();
            }
        }
    }

    /// <summary>Qendra u tregon te gjitheve kush eshte ne dhome. Thirret me gate te mbyllur.</summary>
    void Announce(Work of)
    {
        crew = new string[Most];
        crew[0] = of.Name;
        of.Peers.ForEach(peer => crew[peer.Seat] = peer.Name);
        changes++;
        foreach (Peer peer in of.Peers)
        {
            var words = new List<byte> { Roster, (byte)peer.Seat };
            for (int i = 0; i < Most; i++)
            {
                byte[] name = Encoding.UTF8.GetBytes(crew[i] ?? "");
                words.Add((byte)name.Length);
                words.AddRange(name);
            }
            peer.Leaving.Enqueue(words.ToArray());
            peer.Ready.Set();
        }
    }

    /// <summary>Mysafiri lexon listen e dhomes; false kur s'eshte e rregullt.</summary>
    bool Seated(Work of, byte[] words)
    {
        var names = new string[Most];
        int at = 2;
        for (int i = 0; i < Most; i++)
        {
            int many = at < words.Length ? words[at++] : 256;
            if (at + many > words.Length)
            {
                return false;
            }
            names[i] = many == 0 ? null : Clean(Encoding.UTF8.GetString(words, at, many));
            at += many;
        }
        if (words[1] == 0 || words[1] >= Most || names[words[1]] == null || names[0] == null)
        {
            return false;
        }
        lock (gate)
        {
            if (work != of)
            {
                return false;
            }
            crew = names;
            seat = words[1];
            changes++;
            Start();
        }
        return true;
    }

    /// <summary>Loja nis kur dhoma ka te pakten dy veta. Thirret me gate te mbyllur.</summary>
    void Start()
    {
        if (stage != Stage.Playing)
        {
            arrived.Clear();
            stage = Stage.Playing;
            note = "";
            session++;
        }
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

    // ---- fijet e lidhjes

    void Serve(Work me)
    {
        if (me.Host)
        {
            Receive(me);
        }
        else
        {
            Visit(me);
        }
    }

    /// <summary>Qendra: hap deren dhe i njeh mysafiret nga nje; secili pastaj ka fillin e vet.</summary>
    void Receive(Work me)
    {
        try
        {
            var door = new TcpListener(me.At, Port) { ExclusiveAddressUse = true };
            door.Start(Most);
            lock (gate)
            {
                me.Door = door;
                if (me.Stopped)
                {
                    door.Stop();
                    return;
                }
            }
        }
        catch (SocketException e)
        {
            Say(me, Stage.Failed, e.SocketErrorCode == SocketError.AddressAlreadyInUse ? "Porta " + Port + " është e zënë nga një program tjetër." : "Rrjeti i zgjedhur s'u hap dot. Provoni një tjetër.");
            return;
        }
        while (!me.Stopped)
        {
            TcpClient client = null;
            try
            {
                client = me.Door.AcceptTcpClient();
                if (!Near(((IPEndPoint)client.Client.RemoteEndPoint).Address))
                {
                    throw new Refused();
                }
                Peer peer = Greet(me, Keep(me, client));
                lock (gate)
                {
                    me.Client = null;
                    if (me.Stopped)
                    {
                        client.Close();
                        return;
                    }
                    int free = Enumerable.Range(1, Most - 1).FirstOrDefault(i => me.Peers.TrueForAll(other => other.Seat != i));
                    if (free > 0)
                    {
                        peer.Seat = free;
                        // dy veta me te njejtin emer duhen dalluar: "Arben" dhe "Arben 3"
                        if (peer.Name == me.Name || me.Peers.Exists(other => other.Name == peer.Name))
                        {
                            peer.Name = peer.Name.Substring(0, Math.Min(peer.Name.Length, LongestName - 2)).TrimEnd() + " " + (free + 1);
                        }
                        me.Peers.Add(peer);
                        seat = 0;
                        Announce(me);
                        Start();
                    }
                }
                if (peer.Seat == 0)
                {
                    Put(peer.Stream, peer.Writes, ref peer.Sent, new[] { Full });
                    client.Close();
                    continue;
                }
                new Thread(() => Attend(me, peer)) { IsBackground = true, Name = "lidhja-lexon" }.Start();
                continue;
            }
            catch (Exception e)
            {
                if (client != null)
                {
                    client.Close();
                }
                if (me.Stopped)
                {
                    return;
                }
                Log(e);
            }
            Rest(me); // edhe kush provon kode me radhe pret nga nje sekonde
        }
    }

    void Visit(Work me)
    {
        int refused = 0;
        var trying = Stopwatch.StartNew();
        while (!me.Stopped)
        {
            try
            {
                using (TcpClient client = Knock(me))
                {
                    Peer peer = Greet(me, client);
                    lock (gate)
                    {
                        me.Peers.Add(peer);
                    }
                    Attend(me, peer);
                }
                refused = 0;
                trying.Restart();
                Say(me, Stage.Joining, "Lidhja u mbyll.");
            }
            catch (Crowded)
            {
                Say(me, Stage.Failed, "Dhoma është plot: luajnë më së shumti " + Most + " veta.");
                return;
            }
            catch (Refused)
            {
                if (++refused >= 2)
                {
                    Say(me, Stage.Failed, "Ftesa nuk u pranua. Kërkoni një të re dhe shikoni që të gjithë keni të njëjtin version.");
                    return;
                }
            }
            catch (Exception e)
            {
                if (me.Stopped)
                {
                    return;
                }
                Log(e);
                if (trying.Elapsed.TotalMinutes > 2)
                {
                    Say(me, Stage.Failed, "Shoku nuk u gjet. Kontrolloni që jeni në të njëjtin rrjet.");
                    return;
                }
                Say(me, Stage.Joining, "Ende s'po përgjigjet.");
            }
            Rest(me);
        }
    }

    static void Rest(Work me)
    {
        for (int i = 0; i < 10 && !me.Stopped; i++)
        {
            Thread.Sleep(100);
        }
    }

    /// <summary>Gabimet e zakonshme te rrjetit s'shkruhen; te tjerat po.</summary>
    static void Log(Exception e)
    {
        if (!(e is IOException || e is ObjectDisposedException || e is SocketException || e is Refused || e is InvalidOperationException))
        {
            Trace.WriteLine(e);
        }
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

    /// <summary>Njohja: te dy tregojne se e kane ftesen, pastaj emrat.</summary>
    Peer Greet(Work me, TcpClient client)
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
        var peer = new Peer { Client = client, Stream = stream, Writes = new HMACSHA256(me.Host ? ofHost : ofGuest), Reads = new HMACSHA256(me.Host ? ofGuest : ofHost) };
        byte[] name = Encoding.UTF8.GetBytes(me.Name);
        // mysafiri tregohet i pari: pa ftese s'mesohet as emri i mikpritesit
        if (!me.Host)
        {
            Put(stream, peer.Writes, ref peer.Sent, name);
        }
        peer.Name = Clean(Encoding.UTF8.GetString(Get(stream, peer.Reads, ref peer.Got, limit)));
        if (me.Host)
        {
            Put(stream, peer.Writes, ref peer.Sent, name);
        }
        return peer;
    }

    /// <summary>Leximi derisa dikush te dale; shkrimi ka fillin e vet.</summary>
    void Attend(Work me, Peer peer)
    {
        var writer = new Thread(() => Deliver(me, peer)) { IsBackground = true, Name = "lidhja-dergon" };
        writer.Start();
        try
        {
            while (true)
            {
                byte[] words = Get(peer.Stream, peer.Reads, ref peer.Got, null);
                if (!me.Host && words.Length == 1 && words[0] == Full)
                {
                    throw new Crowded();
                }
                if (!me.Host && words.Length > 2 && words[0] == Roster)
                {
                    if (!Seated(me, words))
                    {
                        return;
                    }
                    continue;
                }
                Packet p;
                if (!Packet.Read(words, out p))
                {
                    return;
                }
                if (p.Kind == Packet.Ping)
                {
                    continue;
                }
                lock (gate)
                {
                    if (me.Host)
                    {
                        p.From = (byte)peer.Seat;
                        Pass(me, p, peer);
                    }
                    if (work != me || stage != Stage.Playing || p.From == seat)
                    {
                        continue;
                    }
                    arrived.Enqueue(p);
                    if (arrived.Count > MostWaiting)
                    {
                        arrived.Dequeue(); // desktopi eshte i mbuluar dhe s'po luhet
                    }
                }
            }
        }
        catch (Refused) { }
        catch (IOException) { }
        catch (ObjectDisposedException) { }
        finally
        {
            peer.Over = true;
            peer.Ready.Set();
            peer.Client.Close();
            writer.Join(3000);
            lock (gate)
            {
                me.Peers.Remove(peer);
                if (me.Host && work == me)
                {
                    Announce(me);
                    if (me.Peers.Count == 0)
                    {
                        stage = Stage.Waiting;
                        note = "Të gjithë dolën.";
                    }
                }
            }
        }
    }

    void Deliver(Work me, Peer peer)
    {
        try
        {
            var ping = new byte[Packet.Size];
            new Packet { Kind = Packet.Ping }.Write(ping, 0);
            while (!peer.Over && !me.Stopped)
            {
                byte[] next;
                lock (gate)
                {
                    next = peer.Leaving.Count > 0 ? peer.Leaving.Dequeue() : null;
                }
                if (next == null && peer.Ready.WaitOne(1500))
                {
                    continue;
                }
                Put(peer.Stream, peer.Writes, ref peer.Sent, next ?? ping);
            }
        }
        catch (Exception e)
        {
            Log(e);
            peer.Client.Close(); // lexuesi zgjohet dhe e mbyll lidhjen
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
