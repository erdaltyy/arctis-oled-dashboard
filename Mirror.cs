// Ayna modu: ekranda secilen alan dock'ta canli gorunur. Goruntu yalnizca bellekte islenir, kaydedilmez ve gonderilmez.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO.MemoryMappedFiles;
using System.Runtime.InteropServices;
using System.Windows.Forms;

// Uygulama ile ayar paneli arasindaki ortak bellek: dock'taki goruntu ve alan cizilirken denenen yer
static class Ortak
{
    const string AD = "DockEkraniGoruntu"; const int BAGLI = 1024, ALAN = 1032, ZAMAN = 1048, BOY = 1056;
    static MemoryMappedFile dosya; static MemoryMappedViewAccessor v;
    static bool Ac() { if (v == null) try { dosya = MemoryMappedFile.CreateOrOpen(AD, BOY); v = dosya.CreateViewAccessor(); } catch (Exception) { return false; } return true; }
    public static void Yaz(byte[] kare, bool bagli) { if (Ac()) { v.WriteArray(0, kare, 0, 1024); v.Write(BAGLI, bagli); } }
    public static bool Oku(byte[] kare) { return Ac() && v.ReadArray(0, kare, 0, 1024) == 1024 && v.ReadBoolean(BAGLI); }
    public static void AdayYaz(Rectangle r) { if (Ac()) { v.Write(ALAN, r.X); v.Write(ALAN + 4, r.Y); v.Write(ALAN + 8, r.Width); v.Write(ALAN + 12, r.Height); v.Write(ZAMAN, r.IsEmpty ? 0L : DateTime.UtcNow.Ticks); } }
    public static Rectangle Aday()
    {
        if (!Ac() || DateTime.UtcNow.Ticks - v.ReadInt64(ZAMAN) > 15000000) return Rectangle.Empty;
        return new Rectangle(v.ReadInt32(ALAN), v.ReadInt32(ALAN + 4), v.ReadInt32(ALAN + 8), v.ReadInt32(ALAN + 12));
    }
}

class Ayna
{
    [DllImport("user32.dll")] public static extern IntPtr SetThreadDpiAwarenessContext(IntPtr c);
    [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr dc);
    [DllImport("user32.dll")] static extern int GetSystemMetrics(int i);
    [DllImport("gdi32.dll")] static extern bool StretchBlt(IntPtr d, int x, int y, int w, int h, IntPtr k, int kx, int ky, int kw, int kh, int rop);
    [DllImport("gdi32.dll")] static extern int SetStretchBltMode(IntPtr d, int m);
    [DllImport("gdi32.dll")] static extern bool SetBrushOrgEx(IntPtr d, int x, int y, IntPtr p);
    public static readonly IntPtr PIKSEL = (IntPtr)(-4);          // her monitorun gercek pikselleri
    const int W = Cizer.W, H = Cizer.H, SERIT = 38;

    public static Rectangle Oku(string s)
    {
        var p = (s ?? "").Split(','); var n = new int[4]; if (p.Length != 4) return Rectangle.Empty;
        for (int i = 0; i < 4; i++) if (!int.TryParse(p[i].Trim(), out n[i])) return Rectangle.Empty;
        return n[2] < 8 || n[3] < 8 ? Rectangle.Empty : new Rectangle(n[0], n[1], n[2], n[3]);
    }
    public static string Yaz(Rectangle r) { return r.X + "," + r.Y + "," + r.Width + "," + r.Height; }

    // Secilen alan ezilmeden sigdirilir. Ince seritte ustte baslik, dar alanda yanda saat icin yer kalir.
    public static bool Serit(Size a) { return a.Width * SERIT >= a.Height * W; }
    public static Size Sigdir(Size a)
    {
        double o = Math.Min((double)W / a.Width, (double)(Serit(a) ? SERIT : H) / a.Height);
        return new Size(Math.Max(1, Math.Min(W, (int)Math.Round(a.Width * o))), Math.Max(1, Math.Min(H, (int)Math.Round(a.Height * o))));
    }

    public Size Boy; public bool[] Nokta;                         // cizilecek goruntu
    public bool Donuk { get { return Nokta != null && (son - hareket).TotalMinutes > 10; } }   // 10 dakikadir hic degismeyen goruntu
    byte[] iz; DateTime[] degisti; DateTime son, hareket;
    double alt, ust, esik = 128; bool ters, yaziydi, ilk;

    // Ekrandan alir ve isler. false: alan artik ekranda degil ya da Windows goruntu vermiyor
    public bool Al(Rectangle alan, bool yazi)
    {
        var b = Sigdir(alan.Size); byte[] gri = null;
        IntPtr eski = IntPtr.Zero;
        try { eski = SetThreadDpiAwarenessContext(PIKSEL); } catch (EntryPointNotFoundException) { }
        try
        {
            var tum = new Rectangle(GetSystemMetrics(76), GetSystemMetrics(77), GetSystemMetrics(78), GetSystemMetrics(79));
            if (tum.IntersectsWith(alan)) gri = Cek(alan, b);
        }
        finally { if (eski != IntPtr.Zero) SetThreadDpiAwarenessContext(eski); }
        if (gri == null) { Nokta = null; return false; }
        Isle(gri, b, yazi, DateTime.UtcNow); return true;
    }

    static byte[] Cek(Rectangle a, Size b)
    {
        IntPtr ek = GetDC(IntPtr.Zero); if (ek == IntPtr.Zero) return null;
        try
        {
            using (var r = new Bitmap(b.Width, b.Height, PixelFormat.Format32bppRgb))
            {
                using (var g = Graphics.FromImage(r))
                {
                    IntPtr d = g.GetHdc();
                    try { SetStretchBltMode(d, 4); SetBrushOrgEx(d, 0, 0, IntPtr.Zero); if (!StretchBlt(d, 0, 0, b.Width, b.Height, ek, a.X, a.Y, a.Width, a.Height, 0xCC0020)) return null; }
                    finally { g.ReleaseHdc(d); }
                }
                var k = r.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb);
                var px = new int[b.Width * b.Height]; Marshal.Copy(k.Scan0, px, 0, px.Length); r.UnlockBits(k);
                var s = new byte[px.Length];
                for (int i = 0; i < s.Length; i++) s[i] = (byte)((((px[i] >> 16) & 255) * 3 + ((px[i] >> 8) & 255) * 6 + (px[i] & 255)) / 10);
                return s;
            }
        }
        finally { ReleaseDC(IntPtr.Zero, ek); }
    }

    static readonly int[] BAYER = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

    // Gri goruntuyu yanik/sonuk noktalara cevirir. OLED korumasi burada da calisir ve kapatilamaz:
    // en cok %45 yanar; ayni kalan parlak yer 1 dakika sonra yari, 5 dakika sonra ucte bir isikla gosterilir ve yanan noktalar yer degistirir.
    public void Isle(byte[] g, Size b, bool yazi, DateTime an)
    {
        int n = g.Length;
        ilk = Nokta == null || Boy != b || yaziydi != yazi;
        if (ilk || (an - son).TotalSeconds > 5) { iz = (byte[])g.Clone(); degisti = new DateTime[n]; for (int i = 0; i < n; i++) degisti[i] = an; hareket = an; }
        Boy = b; yaziydi = yazi; son = an;
        int oynayan = 0; var h = new int[256];
        for (int i = 0; i < n; i++)
        {
            h[g[i]]++;
            if (Math.Abs(g[i] - iz[i]) > 14) { iz[i] = g[i]; degisti[i] = an; oynayan++; }
        }
        if (oynayan * 200 >= n) hareket = an;

        double hiz = ilk ? 1 : .15;                                // isik ayari yavas degisir, goruntu titremez
        double a0 = Dilim(h, n / 50), u0 = Dilim(h, n - 1 - n / 50);
        alt += (a0 - alt) * hiz; ust += (u0 - ust) * hiz;
        var v = new double[n];
        if (yazi)
        {
            esik += (Otsu(h, n) - esik) * hiz;
            bool duz = ust - alt < 24; int parlak = 0;
            for (int i = 0; i < n; i++) if (g[i] > esik) parlak++;
            if (parlak > n * (ters ? .45 : .55)) ters = true; else ters = false;      // beyaz sayfadaki koyu yazi, siyah ustune beyaz olur
            for (int i = 0; i < n; i++) v[i] = !duz && g[i] > esik != ters ? 1 : 0;
        }
        else
        {
            double l = Math.Min(alt, Math.Max(0, ust - 60)), ar = Math.Max(60, ust - l);
            for (int i = 0; i < n; i++) v[i] = Math.Pow(Math.Max(0, Math.Min(1, (g[i] - l) / ar)), 1.4);
        }
        double top = 0;
        for (int i = 0; i < n; i++)
        {
            double y = (an - degisti[i]).TotalSeconds;
            v[i] *= y < 60 ? 1 : y < 70 ? 1 - (y - 60) * .05 : y < 300 ? .5 : y < 310 ? .5 - (y - 300) * .02 : .3;
            top += v[i];
        }
        double oran = top / n, kis = oran > .45 ? .45 / oran : 1;
        int f = (int)(an.Ticks / 200000000 % 16), fx = f % 4, fy = f / 4;             // noktalar 20 saniyede bir yer degistirir
        var s = new bool[n];
        for (int y = 0; y < b.Height; y++) for (int x = 0; x < b.Width; x++)
        {
            int i = y * b.Width + x;
            s[i] = v[i] * kis > (BAYER[(y + fy) % 4 * 4 + (x + fx) % 4] + .5) / 16;
        }
        Nokta = s;
    }

    static int Dilim(int[] h, int k) { int t = 0; for (int i = 0; i < 256; i++) { t += h[i]; if (t > k) return i; } return 255; }
    static double Otsu(int[] h, int n)
    {
        double top = 0, sol = 0, en = -1; int w = 0, k = 128; for (int i = 0; i < 256; i++) top += i * h[i];
        for (int i = 0; i < 256; i++)
        {
            w += h[i]; if (w == 0) continue; if (w == n) break;
            sol += i * h[i]; double d = sol / w - (top - sol) / (n - w), c = (double)w * (n - w) * d * d;
            if (c > en) { en = c; k = i; }
        }
        return k + .5;
    }
}

partial class Cizer
{
    void AynaCiz(Graphics g, Ayna a, DateTime an, Durum d)
    {
        int w = a.Boy.Width, h = a.Boy.Height; bool serit = h <= 38 && w == W;
        bool sagda = an.Minute >= 30;                             // yarim saatte bir saatle yer degistirir
        int x = (W - w) / 2, y = serit ? 25 + (H - 25 - h) / 2 : (H - h) / 2, sutun = W - w - 4;
        if (sutun >= 34)
        {
            x = sagda ? 0 : W - w;
            string s = an.ToString("HH:mm"); var f = sutun >= 52 ? saatF : kucukK; int yz = sutun >= 52 ? 21 : 14, bos = H - yz - 14;
            float g0 = Gen(g, s, f); int sx = sagda ? w + 4 : 0, sy = an.Minute * 3 % (2 * bos); if (sy > bos) sy = 2 * bos - sy;
            Yaz(g, s, f, sx + (sutun - g0) / 2, sy - (sutun >= 52 ? 1 : 0));
            if (d.Kulak.Okundu)
            {
                g.TranslateTransform(sx + (sutun - 18) / 2 - 87, sy + yz - 8);
                Simge(g, d.Kulak.Bagli && d.Kulak.Mik == 1 && A.Acik("mikrofon", true) ? Simgeler.MIK_KUCUK : KULAK, 87, 12, Brushes.White);
                if (d.Kulak.Bagli) PilCiz(g, 98, d.Kulak.Pil, d.Kulak.Kabloda, an); else Simge(g, CARPI, 98, 13, Brushes.White);
                g.ResetTransform();
            }
        }
        else if (serit) Baslik(g, an, d);
        var px = new int[w * h]; for (int i = 0; i < px.Length; i++) px[i] = a.Nokta[i] ? -1 : unchecked((int)0xFF000000);
        using (var b = new Bitmap(w, h, PixelFormat.Format32bppArgb))
        {
            var k = b.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb); Marshal.Copy(px, 0, k.Scan0, px.Length); b.UnlockBits(k);
            g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half;
            g.DrawImage(b, new Rectangle(x, y, w, h));
        }
    }
}

// Butun monitorlerin ustunu hafifce karartir; surukleyerek cizilen alanin ici acik kalir, dock o alani canli gosterir
class AlanSec : Form
{
    [DllImport("user32.dll")] static extern int GetSystemMetrics(int i);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr a, int x, int y, int w, int hh, uint f);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
    static readonly Color DELIK = Color.FromArgb(1, 2, 3), TURUNCU = Color.FromArgb(234, 88, 12);
    readonly Rectangle tum; readonly Balon balon = new Balon(); readonly Timer sayac = new Timer { Interval = 100 };
    Point bas; bool ciziyor; Rectangle secim; Rectangle sonuc;

    // Bos donerse vazgecildi. Koordinatlar gercek ekran pikselidir.
    public static Rectangle Sec()
    {
        IntPtr eski = IntPtr.Zero;
        try { eski = Ayna.SetThreadDpiAwarenessContext(Ayna.PIKSEL); } catch (EntryPointNotFoundException) { }
        try { using (var f = new AlanSec()) { f.ShowDialog(); return f.sonuc; } }
        finally { Ortak.AdayYaz(Rectangle.Empty); if (eski != IntPtr.Zero) Ayna.SetThreadDpiAwarenessContext(eski); }
    }

    AlanSec()
    {
        tum = new Rectangle(GetSystemMetrics(76), GetSystemMetrics(77), GetSystemMetrics(78), GetSystemMetrics(79));
        Text = Kurulum.Dil("Alan seç", "Select an area"); AccessibleName = Kurulum.Dil("Dock'ta görünecek yeri çiz. Esc vazgeçer.", "Draw the area to show on the dock. Esc cancels.");
        AutoScaleMode = AutoScaleMode.None; FormBorderStyle = FormBorderStyle.None; StartPosition = FormStartPosition.Manual; ShowInTaskbar = false; TopMost = true;
        BackColor = Color.Black; TransparencyKey = DELIK; Opacity = .5; DoubleBuffered = true; Cursor = Cursors.Cross; KeyPreview = true; Bounds = tum;
        sayac.Tick += delegate { if (ciziyor && !secim.IsEmpty) Ortak.AdayYaz(Ekranda(secim)); balon.Yenile(); };
    }
    Rectangle Ekranda(Rectangle r) { r.Offset(tum.Location); return r; }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        SetWindowPos(Handle, (IntPtr)(-1), tum.X, tum.Y, tum.Width, tum.Height, 0); SetForegroundWindow(Handle); Activate();
        balon.Goster(this, new Point((GetSystemMetrics(0) - balon.Width) / 2, 60)); sayac.Start();
    }
    protected override void OnMouseDown(MouseEventArgs e) { if (e.Button != MouseButtons.Left) { Close(); return; } ciziyor = true; bas = e.Location; }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (!ciziyor) return;
        var y = Rectangle.FromLTRB(Math.Min(bas.X, e.X), Math.Min(bas.Y, e.Y), Math.Max(bas.X, e.X), Math.Max(bas.Y, e.Y));
        y.Intersect(new Rectangle(Point.Empty, tum.Size));
        var k = Rectangle.Union(secim.IsEmpty ? y : secim, y); k.Inflate(6, 6); secim = y; Invalidate(k);
        balon.Yanina(Ekranda(y));
    }
    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (!ciziyor || e.Button != MouseButtons.Left) return; ciziyor = false;
        if (secim.Width < 16 || secim.Height < 16) { secim = Rectangle.Empty; Ortak.AdayYaz(secim); Invalidate(); balon.Bilgi = Balon.ILK; return; }   // yanlislikla tiklama
        sonuc = Ekranda(secim); Close();
    }
    protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Escape) Close(); }
    protected override void OnPaint(PaintEventArgs e)
    {
        if (secim.IsEmpty) return;
        var c = secim; c.Inflate(3, 3); using (var b = new SolidBrush(TURUNCU)) e.Graphics.FillRectangle(b, c);
        using (var b = new SolidBrush(DELIK)) e.Graphics.FillRectangle(b, secim);
    }
    protected override void Dispose(bool d) { if (d) { sayac.Dispose(); balon.Dispose(); } base.Dispose(d); }

    // Cizilen alanin yaninda duran kucuk pencere: dock'un o anki goruntusu ve alanin boyu
    class Balon : Form
    {
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int boy);
        public static readonly string ILK = Kurulum.Dil("Dock'ta görünecek yeri çiz\nEsc: vazgeç", "Draw the area to show on the dock\nEsc: cancel");
        public string Bilgi = ILK; readonly byte[] kare = new byte[1024];
        readonly Font yazi = new Font("Segoe UI", 14, GraphicsUnit.Pixel);
        public Balon()
        {
            AutoScaleMode = AutoScaleMode.None; FormBorderStyle = FormBorderStyle.None; StartPosition = FormStartPosition.Manual; ShowInTaskbar = false; TopMost = true;
            Size = new Size(280, 200); BackColor = Color.FromArgb(24, 24, 27); DoubleBuffered = true;
        }
        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams { get { var p = base.CreateParams; p.ExStyle |= 0x08000000 | 0x20 | 0x80; return p; } }      // tiklama almaz
        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); int iki = 2; try { DwmSetWindowAttribute(Handle, 33, ref iki, 4); } catch { } }
        public void Goster(Form sahip, Point p) { Location = p; Show(sahip); SetWindowPos(Handle, (IntPtr)(-1), p.X, p.Y, Width, Height, 0x10); }
        public void Yenile() { Ortak.Oku(kare); Invalidate(); }
        // Secilen alanin ustune gelmez ki goruntuye karismasin: once altina, olmazsa ustune, sagina, soluna
        public void Yanina(Rectangle r)
        {
            Bilgi = r.Width + " × " + r.Height + Kurulum.Dil(" piksel\nBırakınca kaydedilir", " pixels\nRelease to save");
            var e = Screen.FromRectangle(r).Bounds; const int A = 14;
            int x = Math.Max(e.Left + A, Math.Min(e.Right - Width - A, r.X)), y = Math.Max(e.Top + A, Math.Min(e.Bottom - Height - A, r.Y));
            if (r.Bottom + A + Height <= e.Bottom) y = r.Bottom + A; else if (r.Top - A - Height >= e.Top) y = r.Top - A - Height;
            else if (r.Right + A + Width <= e.Right) x = r.Right + A; else if (r.Left - A - Width >= e.Left) x = r.Left - A - Width;
            Location = new Point(x, y);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.FillRectangle(Brushes.Black, 12, 12, 256, 128);
            for (int y = 0; y < 64; y++) for (int x = 0; x < 128; x++) if ((kare[(y * 128 + x) >> 3] & (128 >> (x & 7))) != 0) g.FillRectangle(Brushes.White, 12 + x * 2, 12 + y * 2, 2, 2);
            TextRenderer.DrawText(g, Bilgi, yazi, new Rectangle(12, 144, 256, 50), Color.FromArgb(244, 244, 245), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
        protected override void Dispose(bool d) { if (d) yazi.Dispose(); base.Dispose(d); }
    }
}
