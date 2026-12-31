// Rruga e shpejte drejt ekranit. Vendet qe ndryshojne pak (toka, femija, uji) dergohen si pjese te karta grafike;
// grimcat (bora, shiu, gjethet, shkendijat) i vizaton vete karta, me nje urdher te vetem per ekran.
// Pa karten, Windows-i kopjon çdo ekran te plote ne çdo kuader (rreth 2 ms per nje ekran Full HD).

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;

/// <summary>Nje grimce per karten: figura, qendra ne bote, dy boshtet (kthimi dhe madhesia), forca dhe ndriçimi.</summary>
struct Stamped
{
    public Sprite Picture;
    public float X, Y, AcrossX, AcrossY, DownX, DownY, Strong, Light;
}

/// <summary>Vendi ku nje ekran merr figuren e botes. Take mbledh ndryshimet, Show i shfaq.</summary>
interface ICanvas : IDisposable
{
    void Take(int[] world, int worldWidth, Rectangle place, List<Rectangle> parts);

    /// <summary>False kur vendi s'punon me dhe duhet krijuar nga fillimi.</summary>
    bool Show(IntPtr window);
}

/// <summary>Karta grafike, e perbashket per te gjitha ekranet. Perdoret vetem nga filli i desktopit.</summary>
sealed class Gpu : IDisposable
{
    const int Album = 1024, Most = 16384, Numbers = 12; // ana e albumit te figurave, grimcat me se shumti, numrat per grimce

    const string Program = @"
cbuffer Place : register(b0) { float2 place; float2 view; };
struct One { float2 at; float2 size; float2 from; float2 across; float2 down; float strong; float light; };
StructuredBuffer<One> all : register(t0);
Texture2D album : register(t1);
SamplerState soft : register(s0);
struct Dot { float4 at : SV_Position; float2 spot : TEXCOORD0; float2 look : TEXCOORD1; };
Dot Corner(uint corner : SV_VertexID, uint index : SV_InstanceID)
{
    One it = all[index];
    float2 part = float2(corner & 1, corner >> 1), local = (part - 0.5) * it.size;
    float2 at = (it.at + local.x * it.across + local.y * it.down - place) / view;
    Dot o;
    o.at = float4(at.x * 2 - 1, 1 - at.y * 2, 0, 1);
    o.spot = (it.from + part * it.size) / 1024;
    o.look = float2(it.strong, it.light);
    return o;
}
float4 Shade(Dot i) : SV_Target
{
    float4 c = album.Sample(soft, i.spot);
    return float4(min(c.rgb * i.look.y, c.a), c.a) * i.look.x;
}";

    readonly IDevice device;
    readonly IFactory factory;
    readonly IComposer composer;
    readonly IContext context;
    readonly List<object> held = new List<object>();
    readonly List<IntPtr> made = new List<IntPtr>();
    readonly IntPtr album, stamps, corner, shade, blend;
    readonly IntPtr[] forCorner = new IntPtr[1], forShade = new IntPtr[1], sampler = new IntPtr[1];
    readonly float[] numbers = new float[Most * Numbers];
    readonly Dictionary<Sprite, Point> pages = new Dictionary<Sprite, Point>();
    int penX, penY, rowTall, count;

    public Gpu()
    {
        try
        {
            object one, other, adapter, parent, composition;
            int level;
            // BGRA, dhe vetem nga nje fill
            Check(D3D11CreateDevice(IntPtr.Zero, 1, IntPtr.Zero, 0x21, IntPtr.Zero, 0, 7, out one, out level, out other));
            device = (IDevice)Hold(one);
            context = (IContext)Hold(other);
            if (level < 0xb000)
            {
                throw new NotSupportedException("Direct3D " + level.ToString("x"));
            }
            Check(((IGraphics)one).GetAdapter(out adapter));
            Guid wanted = typeof(IFactory).GUID;
            Check(((IShared)Hold(adapter)).GetParent(ref wanted, out parent));
            factory = (IFactory)Hold(parent);
            wanted = typeof(IComposer).GUID;
            Check(DCompositionCreateDevice(one, ref wanted, out composition));
            composer = (IComposer)Hold(composition);

            var kind = new TextureKind { Width = Album, Height = Album, Mips = 1, Layers = 1, Format = 87, Samples = 1, Bind = 8 };
            album = Made((out IntPtr p) => device.CreateTexture2D(ref kind, IntPtr.Zero, out p));
            forShade[0] = Made((out IntPtr p) => device.CreateShaderResourceView(album, IntPtr.Zero, out p));
            var list = new BufferKind { Bytes = Most * Numbers * 4, Usage = 2, Bind = 8, Access = 0x10000, Misc = 0x40, Stride = Numbers * 4 };
            stamps = Made((out IntPtr p) => device.CreateBuffer(ref list, IntPtr.Zero, out p));
            forCorner[0] = Made((out IntPtr p) => device.CreateShaderResourceView(stamps, IntPtr.Zero, out p));
            corner = Compile("Corner", "vs_5_0", device.CreateVertexShader);
            shade = Compile("Shade", "ps_5_0", device.CreatePixelShader);
            // ngjyra e re mbi te vjetren, me tejdukshmeri te parashumezuar
            var over = new int[2 + 8 * 8];
            for (int i = 0; i < 8; i++)
            {
                new[] { i == 0 ? 1 : 0, 2, 6, 1, 2, 6, 1, 15 }.CopyTo(over, 2 + 8 * i);
            }
            blend = Made((out IntPtr p) => device.CreateBlendState(over, out p));
            // e bute, pa dale nga buza
            var soft = new SamplerKind { Filter = 0x15, U = 3, V = 3, W = 3, Anisotropy = 1, Compare = 1 };
            sampler[0] = Made((out IntPtr p) => device.CreateSamplerState(ref soft, out p));
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    delegate int Maker(out IntPtr made);
    delegate int ShaderMaker(IntPtr code, IntPtr length, IntPtr linkage, out IntPtr made);

    IntPtr Made(Maker how)
    {
        IntPtr one;
        Check(how(out one));
        made.Add(one);
        return one;
    }

    IntPtr Compile(string entry, string profile, ShaderMaker how)
    {
        byte[] text = Encoding.ASCII.GetBytes(Program);
        IBlob code, errors;
        int result = D3DCompile(text, (IntPtr)text.Length, null, IntPtr.Zero, IntPtr.Zero, entry, profile, 1 << 15, 0, out code, out errors);
        if (result < 0)
        {
            throw new InvalidOperationException(errors == null ? entry : Marshal.PtrToStringAnsi(errors.Start()));
        }
        IntPtr shader = Made((out IntPtr p) => how(code.Start(), code.Length(), IntPtr.Zero, out p));
        Marshal.FinalReleaseComObject(code);
        return shader;
    }

    object Hold(object one)
    {
        held.Add(one);
        return one;
    }

    static void Check(int result)
    {
        if (result < 0)
        {
            Marshal.ThrowExceptionForHR(result);
        }
    }

    public void Dispose()
    {
        made.ForEach(one => Marshal.Release(one));
        made.Clear();
        for (int i = held.Count - 1; i >= 0; i--)
        {
            Marshal.FinalReleaseComObject(held[i]);
        }
        held.Clear();
    }

    /// <summary>Grimcat e nje bote per kuadrin qe vjen; vlejne per te gjitha ekranet e saj.</summary>
    public void Load(List<Stamped> all)
    {
        if (!Fill(all))
        {
            // albumi u mbush: nis nga e para vetem me figurat qe duhen tani
            pages.Clear();
            penX = penY = rowTall = 0;
            Fill(all);
        }
        if (count == 0)
        {
            return;
        }
        Mapped to;
        Check(context.Map(stamps, 0, 4, 0, out to));
        Marshal.Copy(numbers, 0, to.Data, count * Numbers);
        context.Unmap(stamps, 0);
    }

    bool Fill(List<Stamped> all)
    {
        count = 0;
        foreach (Stamped one in all)
        {
            Point page;
            if (count == Most)
            {
                break;
            }
            if (!pages.TryGetValue(one.Picture, out page))
            {
                if (!Paste(one.Picture, out page))
                {
                    return false;
                }
            }
            int at = count++ * Numbers;
            numbers[at] = one.X;
            numbers[at + 1] = one.Y;
            numbers[at + 2] = one.Picture.Width;
            numbers[at + 3] = one.Picture.Height;
            numbers[at + 4] = page.X;
            numbers[at + 5] = page.Y;
            numbers[at + 6] = one.AcrossX;
            numbers[at + 7] = one.AcrossY;
            numbers[at + 8] = one.DownX;
            numbers[at + 9] = one.DownY;
            numbers[at + 10] = one.Strong;
            numbers[at + 11] = one.Light;
        }
        return true;
    }

    /// <summary>Ngjit nje figure te re ne album, rresht pas rreshti, me nje buze bosh rreth saj.</summary>
    bool Paste(Sprite picture, out Point page)
    {
        int wide = picture.Width + 2, tall = picture.Height + 2;
        if (penX + wide > Album)
        {
            penX = 0;
            penY += rowTall;
            rowTall = 0;
        }
        page = new Point(penX + 1, penY + 1);
        if (penY + tall > Album || wide > Album)
        {
            return false;
        }
        var framed = new int[wide * tall];
        for (int y = 0; y < picture.Height; y++)
        {
            Array.Copy(picture.Pixels, y * picture.Width, framed, (y + 1) * wide + 1, picture.Width);
        }
        var box = new Box { Left = penX, Top = penY, Right = penX + wide, Bottom = penY + tall, Back = 1 };
        GCHandle pin = GCHandle.Alloc(framed, GCHandleType.Pinned);
        context.UpdateSubresource(album, 0, ref box, pin.AddrOfPinnedObject(), wide * 4, 0);
        pin.Free();
        penX += wide;
        rowTall = Math.Max(rowTall, tall);
        pages[picture] = page;
        return true;
    }

    /// <summary>Nje ekran ne karten grafike.</summary>
    public sealed class Canvas : ICanvas
    {
        readonly Gpu gpu;
        readonly IntPtr picture, back;
        readonly IntPtr[] view = new IntPtr[1], place = new IntPtr[1];
        readonly float[] port;
        readonly List<IntPtr> made = new List<IntPtr>();
        object chain, target, visual;

        public Canvas(Gpu gpu, IntPtr window, Rectangle at)
        {
            this.gpu = gpu;
            port = new[] { 0f, 0, at.Width, at.Height, 0, 1 };
            try
            {
                var kind = new TextureKind { Width = at.Width, Height = at.Height, Mips = 1, Layers = 1, Format = 87, Samples = 1, Bind = 8 };
                Check(gpu.device.CreateTexture2D(ref kind, IntPtr.Zero, out picture));
                made.Add(picture);
                // dy figura qe nderrohen
                var swap = new ChainKind { Width = at.Width, Height = at.Height, Format = 87, Samples = 1, Usage = 0x20, Buffers = 2, Effect = 3, Alpha = 1 };
                Check(gpu.factory.CreateSwapChainForComposition(gpu.device, ref swap, IntPtr.Zero, out chain));
                Guid texture = new Guid("6f15aaf2-d208-4e89-9ab4-489535d34f9c");
                Check(((IChain)chain).GetBuffer(0, ref texture, out back));
                made.Add(back);
                Check(gpu.device.CreateRenderTargetView(back, IntPtr.Zero, out view[0]));
                made.Add(view[0]);
                GCHandle numbers = GCHandle.Alloc(new float[] { at.X, at.Y, at.Width, at.Height }, GCHandleType.Pinned), first = GCHandle.Alloc(new[] { numbers.AddrOfPinnedObject(), IntPtr.Zero }, GCHandleType.Pinned);
                var few = new BufferKind { Bytes = 16, Usage = 1, Bind = 4 };
                int result = gpu.device.CreateBuffer(ref few, first.AddrOfPinnedObject(), out place[0]);
                first.Free();
                numbers.Free();
                Check(result);
                made.Add(place[0]);
                Check(gpu.composer.CreateTargetForHwnd(window, true, out target));
                Check(gpu.composer.CreateVisual(out visual));
                Check(((IVisual)visual).SetContent(chain));
                Check(((ITarget)target).SetRoot((IVisual)visual));
                Check(gpu.composer.Commit());
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        public void Take(int[] world, int worldWidth, Rectangle place, List<Rectangle> parts)
        {
            GCHandle pin = GCHandle.Alloc(world, GCHandleType.Pinned);
            IntPtr start = pin.AddrOfPinnedObject();
            foreach (Rectangle one in parts)
            {
                Rectangle part = Rectangle.Intersect(one, place);
                if (part.Width > 0 && part.Height > 0)
                {
                    var box = new Box { Left = part.Left - place.X, Top = part.Top - place.Y, Right = part.Right - place.X, Bottom = part.Bottom - place.Y, Back = 1 };
                    gpu.context.UpdateSubresource(picture, 0, ref box, IntPtr.Add(start, (part.Y * worldWidth + part.X) * 4), worldWidth * 4, 0);
                }
            }
            pin.Free();
        }

        public bool Show(IntPtr window)
        {
            IContext to = gpu.context;
            to.CopyResource(back, picture);
            if (gpu.count > 0)
            {
                to.OMSetRenderTargets(1, view, IntPtr.Zero);
                to.RSSetViewports(1, port);
                to.OMSetBlendState(gpu.blend, IntPtr.Zero, -1);
                to.IASetPrimitiveTopology(5);
                to.VSSetShader(gpu.corner, IntPtr.Zero, 0);
                to.VSSetConstantBuffers(0, 1, place);
                to.VSSetShaderResources(0, 1, gpu.forCorner);
                to.PSSetShader(gpu.shade, IntPtr.Zero, 0);
                to.PSSetShaderResources(1, 1, gpu.forShade);
                to.PSSetSamplers(0, 1, gpu.sampler);
                to.DrawInstanced(4, gpu.count, 0, 0);
            }
            return ((IChain)chain).Present(0, 0) >= 0;
        }

        public void Dispose()
        {
            made.ForEach(one => Marshal.Release(one));
            made.Clear();
            foreach (object one in new[] { target, visual, chain })
            {
                if (one != null)
                {
                    Marshal.FinalReleaseComObject(one);
                }
            }
            target = visual = chain = null;
            gpu.composer.Commit();
        }
    }

    // ---- pjeset e Direct3D dhe DirectComposition qe duhen; metodat Skip vetem mbajne vendin ne tabele

    [StructLayout(LayoutKind.Sequential)] struct TextureKind { public int Width, Height, Mips, Layers, Format, Samples, Quality, Usage, Bind, Access, Misc; }
    [StructLayout(LayoutKind.Sequential)] struct ChainKind { public int Width, Height, Format, Stereo, Samples, Quality, Usage, Buffers, Scaling, Effect, Alpha, Flags; }
    [StructLayout(LayoutKind.Sequential)] struct BufferKind { public int Bytes, Usage, Bind, Access, Misc, Stride; }
    [StructLayout(LayoutKind.Sequential)] struct SamplerKind { public int Filter, U, V, W; public float Bias; public int Anisotropy, Compare; public float R, G, B, A, Low, High; }
    [StructLayout(LayoutKind.Sequential)] struct Mapped { public IntPtr Data; public int Row, Depth; }
    [StructLayout(LayoutKind.Sequential)] struct Box { public int Left, Top, Front, Right, Bottom, Back; }

    [DllImport("d3d11.dll")]
    static extern int D3D11CreateDevice(IntPtr adapter, int driver, IntPtr software, int flags, IntPtr levels, int count, int sdk, [MarshalAs(UnmanagedType.IUnknown)] out object device, out int level, [MarshalAs(UnmanagedType.IUnknown)] out object context);

    [DllImport("dcomp.dll")]
    static extern int DCompositionCreateDevice([MarshalAs(UnmanagedType.IUnknown)] object graphics, ref Guid wanted, [MarshalAs(UnmanagedType.IUnknown)] out object made);

    [DllImport("d3dcompiler_47.dll", CharSet = CharSet.Ansi)]
    static extern int D3DCompile(byte[] text, IntPtr length, string name, IntPtr defines, IntPtr include, string entry, string profile, int flags, int more, out IBlob code, out IBlob errors);

    [ComImport, Guid("8BA5FB08-5195-40e2-AC58-0D989C3A0102"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IBlob
    {
        [PreserveSig] IntPtr Start();
        [PreserveSig] IntPtr Length();
    }

    [ComImport, Guid("db6f6ddb-ac77-4e88-8253-819df9bbf140"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IDevice
    {
        [PreserveSig] int CreateBuffer(ref BufferKind kind, IntPtr data, out IntPtr made);
        void Skip4();
        [PreserveSig] int CreateTexture2D(ref TextureKind kind, IntPtr data, out IntPtr made);
        void Skip6();
        [PreserveSig] int CreateShaderResourceView(IntPtr of, IntPtr kind, out IntPtr made);
        void Skip8();
        [PreserveSig] int CreateRenderTargetView(IntPtr of, IntPtr kind, out IntPtr made);
        void Skip10(); void Skip11();
        [PreserveSig] int CreateVertexShader(IntPtr code, IntPtr length, IntPtr linkage, out IntPtr made);
        void Skip13(); void Skip14();
        [PreserveSig] int CreatePixelShader(IntPtr code, IntPtr length, IntPtr linkage, out IntPtr made);
        void Skip16(); void Skip17(); void Skip18(); void Skip19();
        [PreserveSig] int CreateBlendState([In, MarshalAs(UnmanagedType.LPArray)] int[] kind, out IntPtr made);
        void Skip21(); void Skip22();
        [PreserveSig] int CreateSamplerState(ref SamplerKind kind, out IntPtr made);
    }

    [ComImport, Guid("c0bfa96c-e089-44fb-8eaf-26f8796190da"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IContext
    {
        void Skip3(); void Skip4(); void Skip5(); void Skip6();
        [PreserveSig] void VSSetConstantBuffers(int from, int count, [In, MarshalAs(UnmanagedType.LPArray)] IntPtr[] all);
        [PreserveSig] void PSSetShaderResources(int from, int count, [In, MarshalAs(UnmanagedType.LPArray)] IntPtr[] all);
        [PreserveSig] void PSSetShader(IntPtr shader, IntPtr classes, int count);
        [PreserveSig] void PSSetSamplers(int from, int count, [In, MarshalAs(UnmanagedType.LPArray)] IntPtr[] all);
        [PreserveSig] void VSSetShader(IntPtr shader, IntPtr classes, int count);
        void Skip12(); void Skip13();
        [PreserveSig] int Map(IntPtr what, int index, int how, int flags, out Mapped to);
        [PreserveSig] void Unmap(IntPtr what, int index);
        void Skip16(); void Skip17(); void Skip18(); void Skip19(); void Skip20();
        [PreserveSig] void DrawInstanced(int corners, int count, int firstCorner, int first);
        void Skip22(); void Skip23();
        [PreserveSig] void IASetPrimitiveTopology(int kind);
        [PreserveSig] void VSSetShaderResources(int from, int count, [In, MarshalAs(UnmanagedType.LPArray)] IntPtr[] all);
        void Skip26(); void Skip27(); void Skip28(); void Skip29(); void Skip30(); void Skip31(); void Skip32();
        [PreserveSig] void OMSetRenderTargets(int count, [In, MarshalAs(UnmanagedType.LPArray)] IntPtr[] all, IntPtr depth);
        void Skip34();
        [PreserveSig] void OMSetBlendState(IntPtr state, IntPtr factor, int mask);
        void Skip36(); void Skip37(); void Skip38(); void Skip39(); void Skip40(); void Skip41(); void Skip42(); void Skip43();
        [PreserveSig] void RSSetViewports(int count, [In, MarshalAs(UnmanagedType.LPArray)] float[] all);
        void Skip45(); void Skip46();
        [PreserveSig] void CopyResource(IntPtr to, IntPtr from);
        [PreserveSig] void UpdateSubresource(IntPtr to, int index, ref Box box, IntPtr data, int row, int depth);
    }

    /// <summary>IDXGIDevice.</summary>
    [ComImport, Guid("54ec77fa-1377-44e6-8c32-88fd5f44c84c"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IGraphics
    {
        void Skip3(); void Skip4(); void Skip5(); void Skip6();
        [PreserveSig] int GetAdapter([MarshalAs(UnmanagedType.IUnknown)] out object adapter);
    }

    /// <summary>IDXGIObject: prindi i kartes eshte fabrika e zinxhireve.</summary>
    [ComImport, Guid("aec22fb8-76f3-4639-9be0-28eb43a67a2e"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShared
    {
        void Skip3(); void Skip4(); void Skip5();
        [PreserveSig] int GetParent(ref Guid wanted, [MarshalAs(UnmanagedType.IUnknown)] out object parent);
    }

    [ComImport, Guid("50c83a1c-e072-4c48-87b0-3630fa36a6d0"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IFactory
    {
        void Skip3(); void Skip4(); void Skip5(); void Skip6(); void Skip7(); void Skip8(); void Skip9(); void Skip10(); void Skip11(); void Skip12(); void Skip13();
        void Skip14(); void Skip15(); void Skip16(); void Skip17(); void Skip18(); void Skip19(); void Skip20(); void Skip21(); void Skip22(); void Skip23();
        [PreserveSig] int CreateSwapChainForComposition([MarshalAs(UnmanagedType.IUnknown)] object device, ref ChainKind kind, IntPtr output, [MarshalAs(UnmanagedType.IUnknown)] out object made);
    }

    [ComImport, Guid("310d36a0-d2e7-4c0a-aa04-6a9d23b8886a"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IChain
    {
        void Skip3(); void Skip4(); void Skip5(); void Skip6(); void Skip7();
        [PreserveSig] int Present(int wait, int flags);
        [PreserveSig] int GetBuffer(int index, ref Guid wanted, out IntPtr buffer);
    }

    [ComImport, Guid("C37EA93A-E7AA-450D-B16F-9746CB0407F3"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IComposer
    {
        [PreserveSig] int Commit();
        void Skip4(); void Skip5();
        [PreserveSig] int CreateTargetForHwnd(IntPtr window, [MarshalAs(UnmanagedType.Bool)] bool topmost, [MarshalAs(UnmanagedType.IUnknown)] out object target);
        [PreserveSig] int CreateVisual([MarshalAs(UnmanagedType.IUnknown)] out object visual);
    }

    [ComImport, Guid("eacdd04c-117e-4e17-88f4-d1b12b0e3d89"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ITarget
    {
        [PreserveSig] int SetRoot(IVisual visual);
    }

    [ComImport, Guid("4d93059d-097b-4651-9a60-f0f25116e2f3"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IVisual
    {
        void Skip3(); void Skip4(); void Skip5(); void Skip6(); void Skip7(); void Skip8(); void Skip9(); void Skip10(); void Skip11(); void Skip12(); void Skip13(); void Skip14();
        [PreserveSig] int SetContent([MarshalAs(UnmanagedType.IUnknown)] object content);
    }
}
