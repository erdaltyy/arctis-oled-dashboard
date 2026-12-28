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
    static readonly string AD = Environment.GetEnvironmentVariable("DOCK_BELLEK") ?? "DockEkraniGoruntu"; const int BAGLI = 1024, ALAN = 1032, ZAMAN = 1048, BOY = 1056;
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
    public bool Net;                                              // net video: yerel karsitlik, kendi parlakligini ayarlar, hata yayarak noktalar
    public bool Gri; public bool[][] Faz;                         // gri ton: Net gibi islenir, dort hali sirayla gosterilir; Nokta ilk halidir
    double us = 1; bool netti, griydi;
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
        if (gri == null) { Nokta = null; Faz = null; return false; }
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
        ilk = Nokta == null || Boy != b || yaziydi != yazi || netti != Net || griydi != Gri;
        if (ilk || (an - son).TotalSeconds > 5) { iz = (byte[])g.Clone(); degisti = new DateTime[n]; for (int i = 0; i < n; i++) degisti[i] = an; hareket = an; }
        double hiz = ilk ? 1 : 1 - Math.Pow(.85, Math.Max(0, (an - son).TotalSeconds) / .1);       // isik ayari yavas degisir, goruntu titremez; kare hizindan bagimsiz
        Boy = b; yaziydi = yazi; netti = Net; griydi = Gri; son = an; Faz = null;
        int oynayan = 0; var h = new int[256];
        for (int i = 0; i < n; i++)
        {
            h[g[i]]++;
            if (Math.Abs(g[i] - iz[i]) > 14) { iz[i] = g[i]; degisti[i] = an; oynayan++; }
        }
        if (oynayan * 200 >= n) hareket = an;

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
            for (int i = 0; i < n; i++) v[i] = Math.Pow(Math.Max(0, Math.Min(1, (g[i] - l) / ar)), Net || Gri ? 1 : 1.4);
            if (Net || Gri) Netlestir(v, b, hiz);
        }
        double top = 0; var duran = new bool[n];              // 1 dakikadir ayni kalan yerde noktalar daha cok gezer
        for (int i = 0; i < n; i++)
        {
            double y = (an - degisti[i]).TotalSeconds; duran[i] = y > 60;
            v[i] *= y < 60 ? 1 : y < 70 ? 1 - (y - 60) * .05 : y < 300 ? .5 : y < 310 ? .5 - (y - 300) * .02 : .3;
            top += v[i];
        }
        double oran = top / n, kis = oran > .45 ? .45 / oran : 1;
        int f = (int)(an.Ticks / 200000000 % 16), fx = f % 4, fy = f / 4;             // noktalar 20 saniyede bir yer degistirir
        if (Net && !yazi) { Nokta = Yay(v, b, kis * .96, duran, (int)(an.Ticks / 200000000 % 1000)); return; }
        if (Gri && !yazi)
        {
            var fz = new bool[4][]; for (int k = 0; k < 4; k++) fz[k] = new bool[n];
            for (int y = 0; y < b.Height; y++) for (int x = 0; x < b.Width; x++)
            {
                // Her noktanin dort halden kacinda yanacagi bulunur; komsular ayri anda yanar ki toplam isik oynamasin
                int i = y * b.Width + x, sev = (int)(v[i] * kis * .96 * 4 + (BAYER[(y + fy) % 4 * 4 + (x + fx) % 4] + .5) / 16), o = (x & 1) * 2 + (y & 1) * 3 + (x >> 1) + (y >> 1);
                for (int k = 0; k < 4; k++) { int q = o + k & 3; if ((q == 1 ? 2 : q == 2 ? 1 : q) < sev) fz[k][i] = true; }
            }
            Faz = fz; Nokta = fz[0]; return;
        }
        var s = new bool[n];
        for (int y = 0; y < b.Height; y++) for (int x = 0; x < b.Width; x++)
        {
            int i = y * b.Width + x;
            s[i] = v[i] * kis > (BAYER[(y + fy) % 4 * 4 + (x + fx) % 4] + .5) / 16;
        }
        Nokta = s;
    }

    static double[] Bulanik(double[] v, Size b, int r)
    {
        int w = b.Width, h = b.Height; var t = new double[v.Length]; var o = new double[v.Length];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { double s = 0; int a = Math.Max(0, x - r), c = Math.Min(w - 1, x + r); for (int q = a; q <= c; q++) s += v[y * w + q]; t[y * w + x] = s / (c - a + 1); }
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { double s = 0; int a = Math.Max(0, y - r), c = Math.Min(h - 1, y + r); for (int q = a; q <= c; q++) s += t[q * w + x]; o[y * w + x] = s / (c - a + 1); }
        return o;
    }

    // Kenarlari ve yerel karsitligi guclendirir; karanlik sahne aydinlanir, parlak sahne koyulasir (ortalama %36)
    void Netlestir(double[] v, Size b, double hiz)
    {
        var a = Bulanik(v, b, 1); var c = Bulanik(v, b, 9); var h = new int[64];
        for (int i = 0; i < v.Length; i++) { v[i] = Math.Max(0, Math.Min(1, v[i] + (Gri ? .4 : .5) * (v[i] - c[i]) + (Gri ? .8 : .9) * (v[i] - a[i]))); h[(int)(v[i] * 63)]++; }
        // Gri tonda karanlik sahne karanlik kalir; yoksa arka plan griye cikar, derinlik kaybolur
        double alt1 = Gri ? 1 : .6, ust1 = Gri ? 3.2 : 2.6, hedef = Gri ? .26 : .36;
        for (int k = 0; k < 10; k++) { double m = (alt1 + ust1) / 2, t = 0; for (int i = 0; i < 64; i++) t += h[i] * Math.Pow((i + .5) / 64, m); if (t / v.Length > hedef) alt1 = m; else ust1 = m; }
        us += ((alt1 + ust1) / 2 - us) * hiz;
        var e = new double[257]; for (int i = 0; i < 257; i++) e[i] = Math.Pow(i / 256.0, us);
        for (int i = 0; i < v.Length; i++) v[i] = e[(int)(v[i] * 256)];
    }

    // Atkinson: yuvarlama farki komsu noktalara yayilir. Esikteki kucuk oynama 20 saniyede bir degisir ki hep ayni noktalar yanmasin;
    // arada onceki noktanin durumu korunur, duran goruntu kaynasmaz.
    bool[] Yay(double[] v, Size b, double kis, bool[] duran, int evre)
    {
        int w = b.Width, h = b.Height; var s = new bool[v.Length]; var o = ilk || evre != sonEvre ? null : Nokta; sonEvre = evre;
        for (int i = 0; i < v.Length; i++) v[i] *= kis;
        for (int y = 0; y < h; y++) for (int k = 0; k < w; k++)
        {
            int d = (y + evre) % 2 == 0 ? 1 : -1, x = d > 0 ? k : w - 1 - k, i = y * w + x;
            uint r = (uint)(i * 73856093) ^ (uint)(evre * 19349663); r ^= r >> 13; r *= 1274126177; r ^= r >> 16;
            double e = .5 + ((r & 255) / 255.0 - .5) * (duran[i] ? .7 : .3) + (o == null ? 0 : o[i] ? -.06 : .06);
            s[i] = v[i] > e; double f = (v[i] - (s[i] ? 1 : 0)) / 8;
            if (x + d >= 0 && x + d < w) v[i + d] += f;
            if (x + 2 * d >= 0 && x + 2 * d < w) v[i + 2 * d] += f;
            if (y + 1 < h) { v[i + w] += f; if (x > 0) v[i + w - 1] += f; if (x + 1 < w) v[i + w + 1] += f; }
            if (y + 2 < h) v[i + 2 * w] += f;
        }
        return s;
    }
    int sonEvre = -1;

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
        else if (serit) Baslik(g, an, d, false);
        var px = new int[w * h]; for (int i = 0; i < px.Length; i++) px[i] = a.Nokta[i] ? -1 : unchecked((int)0xFF000000);
        using (var b = new Bitmap(w, h, PixelFormat.Format32bppArgb))
        {
            var k = b.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb); Marshal.Copy(px, 0, k.Scan0, px.Length); b.UnlockBits(k);
            g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half;
            g.DrawImage(b, new Rectangle(x, y, w, h));
        }
    }
}

// Butun monitorlerin ustunu hafifce karartir; ortada tasinan ve koselerinden boyutlanan bir cerceve durur, ici acik kalir ve dock'ta canli gorunur.
// Kilitliyken cerceve dock ekraninin oranini (2:1) korur, kilit acilinca serbesttir.
class AlanSec : Form
{
    [DllImport("user32.dll")] static extern int GetSystemMetrics(int i);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr a, int x, int y, int w, int hh, uint f);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
    static readonly Color DELIK = Color.FromArgb(1, 2, 3), TURUNCU = Color.FromArgb(234, 88, 12);
    const int KOSE = 26, TUTAC = 16;
    readonly Rectangle tum; readonly bool gercek; readonly Cubuk cubuk; readonly Cam cam; readonly Timer sayac = new Timer { Interval = 100 };
    Rectangle alan, tutAlan, sonuc; Point tut; int is_ = -1;       // is_: 0-3 kose, 4 tasi, 5 yeniden ciz, -1 bos
    public bool Kilitli;

    // Bos donerse vazgecildi. Koordinatlar gercek ekran pikselidir.
    public static Rectangle Sec(Rectangle simdiki, ref bool kilitli)
    {
        IntPtr eski = IntPtr.Zero;
        try { eski = Ayna.SetThreadDpiAwarenessContext(Ayna.PIKSEL); } catch (EntryPointNotFoundException) { }
        try
        {
            var t = new Rectangle(GetSystemMetrics(76), GetSystemMetrics(77), GetSystemMetrics(78), GetSystemMetrics(79));
            using (var f = new AlanSec(t, true, simdiki, kilitli)) { f.ShowDialog(); if (!f.sonuc.IsEmpty) kilitli = f.Kilitli; return f.sonuc; }
        }
        finally { Ortak.AdayYaz(Rectangle.Empty); if (eski != IntPtr.Zero) Ayna.SetThreadDpiAwarenessContext(eski); }
    }

    public AlanSec(Rectangle t, bool gercek, Rectangle simdiki, bool kilitli)
    {
        tum = t; this.gercek = gercek; Kilitli = kilitli;
        Text = Kurulum.Dil("Alan seç", "Select an area"); AccessibleName = Kurulum.Dil("Ok tuşları çerçeveyi taşır, artı ve eksi boyutlandırır, L oran kilidini açar ya da kapatır, Enter kullanır, Esc vazgeçer.", "Arrow keys move the frame, plus and minus resize it, L turns the ratio lock on or off, Enter uses it, Esc cancels.");
        AutoScaleMode = AutoScaleMode.None; FormBorderStyle = FormBorderStyle.None; StartPosition = FormStartPosition.Manual; ShowInTaskbar = false; TopMost = true;
        BackColor = Color.Black; TransparencyKey = DELIK; Opacity = .5; DoubleBuffered = true; Cursor = Cursors.Cross; KeyPreview = true; Bounds = tum;
        var e = gercek ? Screen.FromPoint(Cursor.Position).Bounds : tum;
        var r = simdiki; if (r.Width < 16 || r.Height < 16 || !tum.Contains(r)) r = new Rectangle(e.X + (e.Width - 640) / 2, e.Y + (e.Height - 320) / 2, 640, 320);
        r.Offset(-tum.X, -tum.Y); alan = Kilitli ? Oranla(r, tum.Size) : r;
        cubuk = new Cubuk(this); cam = new Cam();
        cam.MouseDown += (o, m) => Bas(m.Button, Yer(m.Location)); cam.MouseMove += (o, m) => Oyna(Yer(m.Location)); cam.MouseUp += (o, m) => Birak(); cam.MouseDoubleClick += (o, m) => Kullan();
        cam.MouseWheel += (o, m) => Buyut(m.Delta > 0 ? 1.08 : 1 / 1.08);
        sayac.Tick += delegate { Ortak.AdayYaz(Ekranda(alan)); cubuk.Yenile(); };
    }
    Point Yer(Point p) { p.Offset(cam.Left - tum.X, cam.Top - tum.Y); return p; }
    Rectangle Ekranda(Rectangle r) { r.Offset(tum.Location); return r; }

    // Ortasi ve eni kalir, boyu dock oranina gelir
    public static Rectangle Oranla(Rectangle r, Size s)
    {
        int w = Math.Max(64, Math.Min(r.Width, Math.Min(s.Width, s.Height * 2))) / 2 * 2, h = w / 2;
        return Icerde(new Rectangle(r.X + (r.Width - w) / 2, r.Y + (r.Height - h) / 2, w, h), s);
    }
    static Rectangle Icerde(Rectangle r, Size s) { r.X = Math.Max(0, Math.Min(s.Width - r.Width, r.X)); r.Y = Math.Max(0, Math.Min(s.Height - r.Height, r.Y)); return r; }

    // Karsi kose (sabit) yerinde durur, p tarafina dogru buyur
    public static Rectangle Boyutla(Point sabit, Point p, bool kilitli, Size s)
    {
        int sx = p.X < sabit.X ? -1 : 1, sy = p.Y < sabit.Y ? -1 : 1, enW = sx < 0 ? sabit.X : s.Width - sabit.X, enH = sy < 0 ? sabit.Y : s.Height - sabit.Y;
        int w = Math.Abs(p.X - sabit.X), h = Math.Abs(p.Y - sabit.Y);
        if (kilitli) { w = Math.Max(64, Math.Min(Math.Max(w, h * 2), Math.Min(enW, enH * 2))) / 2 * 2; h = w / 2; }
        else { w = Math.Max(16, Math.Min(w, enW)); h = Math.Max(16, Math.Min(h, enH)); }
        return Icerde(new Rectangle(sx < 0 ? sabit.X - w : sabit.X, sy < 0 ? sabit.Y - h : sabit.Y, w, h), s);
    }

    Point Kose(Rectangle r, int i) { return new Point(i % 2 == 0 ? r.Left : r.Right, i < 2 ? r.Top : r.Bottom); }
    int Neresi(Point p)
    {
        int ic = Math.Min(KOSE, Math.Min(alan.Width, alan.Height) / 3);       // kucuk cercevede ortasi hep tasima icin kalir
        for (int i = 0; i < 4; i++)
        {
            var k = Kose(alan, i); int dx = (p.X - k.X) * (i % 2 == 0 ? 1 : -1), dy = (p.Y - k.Y) * (i < 2 ? 1 : -1);      // artilar icerisi
            if (dx > -KOSE && dy > -KOSE && dx < ic && dy < ic) return i;
        }
        return alan.Contains(p) ? 4 : 5;
    }
    static Cursor Imlec(int n) { return n == 0 || n == 3 ? Cursors.SizeNWSE : n == 1 || n == 2 ? Cursors.SizeNESW : n == 4 ? Cursors.SizeAll : Cursors.Cross; }

    void Bas(MouseButtons b, Point p)
    {
        if (b == MouseButtons.Right) { Close(); return; }
        if (b == MouseButtons.Left) { is_ = Neresi(p); tut = p; tutAlan = alan; }
    }
    void Oyna(Point p)
    {
        if (is_ < 0) { cam.Cursor = Cursor = Imlec(Neresi(p)); return; }
        if (is_ == 4) { var r = tutAlan; r.Offset(p.X - tut.X, p.Y - tut.Y); Yerlestir(Icerde(r, tum.Size)); }
        else if (is_ < 4) { var k = Kose(tutAlan, is_); Yerlestir(Boyutla(Kose(tutAlan, 3 - is_), new Point(k.X + p.X - tut.X, k.Y + p.Y - tut.Y), Kilitli, tum.Size)); }
        else if (Math.Abs(p.X - tut.X) + Math.Abs(p.Y - tut.Y) > 12) Yerlestir(Boyutla(tut, p, Kilitli, tum.Size));     // disaridan cizmek yeni cerceve acar
    }
    void Birak() { is_ = -1; }
    void Buyut(double k)
    {
        int w = (int)Math.Round(alan.Width * k), h = (int)Math.Round(alan.Height * k); if (w == alan.Width) w += k > 1 ? 2 : -2;
        w = Math.Max(Kilitli ? 64 : 16, Math.Min(tum.Width, w)); h = Math.Max(16, Math.Min(tum.Height, h));
        var r = new Rectangle(alan.X + (alan.Width - w) / 2, alan.Y + (alan.Height - h) / 2, w, h); Yerlestir(Kilitli ? Oranla(r, tum.Size) : Icerde(r, tum.Size));
    }
    public void KilitDegis() { Kilitli = !Kilitli; if (Kilitli) Yerlestir(Oranla(alan, tum.Size)); cubuk.Yaz(); }
    public void Kullan() { sonuc = Ekranda(alan); Close(); }

    void Yerlestir(Rectangle r)
    {
        var k = Rectangle.Union(alan, r); k.Inflate(TUTAC + 4, TUTAC + 4); alan = r; Invalidate(k); Diz();
    }
    void Diz()
    {
        var r = Ekranda(alan); SetWindowPos(cam.Handle, IntPtr.Zero, r.X, r.Y, r.Width, r.Height, 0x14); cubuk.Yanina(r);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        cam.Show(this); cubuk.Show(this); cubuk.Yaz();
        if (gercek) { foreach (var f in new Form[] { this, cam, cubuk }) SetWindowPos(f.Handle, (IntPtr)(-1), 0, 0, 0, 0, 0x13); SetWindowPos(Handle, IntPtr.Zero, tum.X, tum.Y, tum.Width, tum.Height, 0x14); SetForegroundWindow(Handle); Activate(); sayac.Start(); }
        Diz();
    }
    protected override void OnMouseDown(MouseEventArgs e) { Bas(e.Button, e.Location); }
    protected override void OnMouseMove(MouseEventArgs e) { Oyna(e.Location); }
    protected override void OnMouseUp(MouseEventArgs e) { Birak(); }
    protected override void OnMouseWheel(MouseEventArgs e) { Buyut(e.Delta > 0 ? 1.08 : 1 / 1.08); }
    protected override bool ProcessCmdKey(ref Message m, Keys k)
    {
        int a = (k & Keys.Control) != 0 ? 20 : 1; var y = Point.Empty;
        switch (k & Keys.KeyCode)
        {
            case Keys.Escape: Close(); return true;
            case Keys.Enter: Kullan(); return true;
            case Keys.L: KilitDegis(); return true;
            case Keys.Add: case Keys.Oemplus: Buyut(1.04); return true;
            case Keys.Subtract: case Keys.OemMinus: Buyut(1 / 1.04); return true;
            case Keys.Left: y.X = -a; break; case Keys.Right: y.X = a; break; case Keys.Up: y.Y = -a; break; case Keys.Down: y.Y = a; break;
            default: return base.ProcessCmdKey(ref m, k);
        }
        var r = alan; r.Offset(y); Yerlestir(Icerde(r, tum.Size)); return true;
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        var c = alan; c.Inflate(3, 3);
        using (var b = new SolidBrush(TURUNCU))
        {
            e.Graphics.FillRectangle(b, c);
            for (int i = 0; i < 4; i++) { var k = Kose(alan, i); e.Graphics.FillRectangle(b, i % 2 == 0 ? k.X - TUTAC : k.X, i < 2 ? k.Y - TUTAC : k.Y, TUTAC, TUTAC); }
        }
        using (var b = new SolidBrush(DELIK)) e.Graphics.FillRectangle(b, alan);
    }
    protected override void Dispose(bool d) { if (d) { sayac.Dispose(); cubuk.Dispose(); cam.Dispose(); } base.Dispose(d); }

    // Acik kalan alanin ustunde duran, gozle secilmeyen pencere: fare tiklamasi alttaki programa gecmesin
    class Cam : Form
    {
        public Cam() { AutoScaleMode = AutoScaleMode.None; FormBorderStyle = FormBorderStyle.None; StartPosition = FormStartPosition.Manual; ShowInTaskbar = false; TopMost = true; BackColor = Color.Black; Opacity = .01; MinimumSize = new Size(1, 1); }
        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams { get { var p = base.CreateParams; p.ExStyle |= 0x08000000 | 0x80; return p; } }
    }

    // Cercevenin yaninda duran kucuk pencere: dock'un o anki goruntusu, oran kilidi ve dugmeler
    class Cubuk : Form
    {
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int boy);
        readonly AlanSec s; readonly byte[] kare = new byte[1024]; string boy = "";
        readonly Font yazi = new Font("Segoe UI", 14, GraphicsUnit.Pixel); readonly Button kilit, kullan, vazgec;
        public Cubuk(AlanSec sahip)
        {
            s = sahip; AutoScaleMode = AutoScaleMode.None; FormBorderStyle = FormBorderStyle.None; StartPosition = FormStartPosition.Manual; ShowInTaskbar = false; TopMost = true;
            Size = new Size(280, 256); BackColor = Color.FromArgb(24, 24, 27); DoubleBuffered = true;
            kilit = D(12, 172, 256, Color.FromArgb(52, 52, 56), s.KilitDegis);
            kullan = D(12, 212, 166, Color.FromArgb(194, 65, 12), s.Kullan); kullan.Text = Kurulum.Dil("Bu alanı kullan", "Use this area");
            vazgec = D(184, 212, 84, Color.FromArgb(52, 52, 56), s.Close); vazgec.Text = Kurulum.Dil("Vazgeç", "Cancel");
        }
        Button D(int x, int y, int w, Color c, Action a)
        {
            var b = new Button { Bounds = new Rectangle(x, y, w, 32), FlatStyle = FlatStyle.Flat, BackColor = c, ForeColor = Color.White, Font = yazi, TabStop = false, UseMnemonic = false };
            b.FlatAppearance.BorderSize = 0; b.FlatAppearance.MouseOverBackColor = ControlPaint.Light(c, .2f); b.Click += delegate { a(); }; Controls.Add(b); return b;
        }
        public void Yaz() { kilit.Text = s.Kilitli ? Kurulum.Dil("Oran kilitli: dock ekranı", "Ratio locked: dock screen") : Kurulum.Dil("Oran serbest", "Ratio free"); kilit.AccessibleDescription = Kurulum.Dil("Oran kilidini açar ya da kapatır", "Turns the ratio lock on or off"); }
        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams { get { var p = base.CreateParams; p.ExStyle |= 0x08000000 | 0x80; return p; } }
        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); int iki = 2; try { DwmSetWindowAttribute(Handle, 33, ref iki, 4); } catch { } }
        public void Yenile() { Ortak.Oku(kare); Invalidate(new Rectangle(12, 12, 256, 128)); }
        // Secilen alanin ustune gelmez ki goruntuye karismasin: once altina, olmazsa ustune, sagina, soluna
        public void Yanina(Rectangle r)
        {
            boy = r.Width + " × " + r.Height; Invalidate(new Rectangle(12, 140, 256, 32));
            var e = Screen.FromRectangle(r).Bounds; const int A = 24;
            int x = Math.Max(e.Left + A, Math.Min(e.Right - Width - A, r.X)), y = Math.Max(e.Top + A, Math.Min(e.Bottom - Height - A, r.Y));
            if (r.Bottom + A + Height <= e.Bottom) y = r.Bottom + A; else if (r.Top - A - Height >= e.Top) y = r.Top - A - Height;
            else if (r.Right + A + Width <= e.Right) x = r.Right + A; else if (r.Left - A - Width >= e.Left) x = r.Left - A - Width;
            else { x = r.Right - Width - A; y = r.Bottom - Height - A; }          // tam ekran cercevede dugmeler ulasilir kalsin
            Location = new Point(x, y);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.FillRectangle(Brushes.Black, 12, 12, 256, 128);
            for (int y = 0; y < 64; y++) for (int x = 0; x < 128; x++) if ((kare[(y * 128 + x) >> 3] & (128 >> (x & 7))) != 0) g.FillRectangle(Brushes.White, 12 + x * 2, 12 + y * 2, 2, 2);
            TextRenderer.DrawText(g, boy, yazi, new Rectangle(12, 142, 256, 28), Color.FromArgb(200, 200, 205), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
        protected override void Dispose(bool d) { if (d) yazi.Dispose(); base.Dispose(d); }
    }
}
