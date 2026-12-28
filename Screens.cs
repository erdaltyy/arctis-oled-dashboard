// Kisa sureli ekranlar (uyari, toplanti, oyun karnesi, album kapagi) ve ekran koruyucudaki kedi.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

// Birkac saniyelik uyari. Sure, ekranda ilk gorundugu anda baslar
class Uyari
{
    public string Tur, Ust, Alt; public string[] Simge; public int Saniye = 12;
    public DateTime Dogus = DateTime.UtcNow, Bitis = DateTime.MinValue;

    public static Uyari Pil(int yuva)
    {
        return new Uyari { Tur = "pil", Simge = Simgeler.PIL, Saniye = 15, Ust = Kurulum.Dil("Pil bitiyor", "Battery low"),
            Alt = yuva >= 6 ? Kurulum.Dil("Yedek pil hazır", "Spare is ready") : yuva > 0 ? Kurulum.Dil("Yedek şarj oluyor", "Spare is charging") : Kurulum.Dil("Yedek pil yok", "No spare battery") };
    }
    public static Uyari Mikrofon(bool kapali)
    {
        return new Uyari { Tur = "mikrofon", Simge = kapali ? Simgeler.MIK_KAPALI : Simgeler.MIK, Saniye = 3, Ust = Kurulum.Dil("Mikrofon", "Microphone"), Alt = kapali ? Kurulum.Dil("Kapalı", "Muted") : Kurulum.Dil("Açık", "On") };
    }
    public static Uyari Claude() { return new Uyari { Tur = "claude", Simge = Ikonlar.Cizim["claude"], Ust = "Claude", Alt = Kurulum.Dil("Seni bekliyor", "Waiting for you") }; }
}

class Karne { public int Dakika, Ort, EnAz; public DateTime An = DateTime.UtcNow; }

enum KediHal { Yok, Yuru, Dans, Ter, Uyku }

static class Simgeler
{
    public static readonly string[] PIL = { "...........", "...........", "##########.", "#........#.", "#.##.....##", "#.##.....##", "#.##.....##", "#........#.", "##########.", "...........", "..........." };
    public static readonly string[] MIK = { "....###....", "...#####...", "...#####...", "...#####...", ".#.#####.#.", ".#.#####.#.", ".#..###..#.", "..#.....#..", "...#####...", ".....#.....", "...#####..." };
    public static readonly string[] MIK_KAPALI = { "#...###....", ".#.#####...", "..#.####...", "...#.###...", ".#.##.##.#.", ".#.###.#.#.", ".#..###.#..", "..#....#.#.", "...####.#..", ".....#...#.", "...#####..#" };
    public static readonly string[] MIK_KUCUK = { "#..###...", ".#.###...", "..#.##...", "#..#.#.#.", "#..##.##.", ".#...#...", "..###.#..", "...#...#." };   // baslikta kulaklik simgesinin yerine
}

static class Kapak
{
    // Renkli kapagi 64x64 siyah beyaza cevirir: ortadan kare kesilir, kontrast acilir, tonlar noktayla verilir (Atkinson)
    public static Bitmap Cevir(Image r)
    {
        const int N = 64;
        var px = new int[N * N];
        using (var b = new Bitmap(N, N, PixelFormat.Format32bppArgb))
        {
            using (var g = Graphics.FromImage(b))
            {
                g.Clear(Color.Black); g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                int k = Math.Min(r.Width, r.Height);
                g.DrawImage(r, new Rectangle(0, 0, N, N), new Rectangle((r.Width - k) / 2, (r.Height - k) / 2, k, k), GraphicsUnit.Pixel);
            }
            var d = b.LockBits(new Rectangle(0, 0, N, N), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            Marshal.Copy(d.Scan0, px, 0, px.Length); b.UnlockBits(d);
        }
        var v = new double[N * N];
        for (int i = 0; i < v.Length; i++) v[i] = ((px[i] >> 16) & 255) * .299 + ((px[i] >> 8) & 255) * .587 + (px[i] & 255) * .114;
        var s = (double[])v.Clone(); Array.Sort(s);
        double alt = s[s.Length * 3 / 100], ust = s[s.Length * 97 / 100];
        if (ust - alt < 12) return null;                                          // duz renk: gosterecek bir sey yok
        for (int i = 0; i < v.Length; i++) v[i] = Math.Pow(Math.Max(0, Math.Min(1, (v[i] - alt) / (ust - alt))), 1.25) * 255;   // OLED parlaktir, orta tonlar biraz koyulur
        // Kucuk kapak (muzik ekrani) noktalama oncesi tonlardan alan ortalamasiyla cikar
        const int K = Cizer.KUCUK_KAPAK; var kucuk = new byte[K * K]; double o = N / (double)K;
        for (int y = 0; y < K; y++) for (int x = 0; x < K; x++)
        {
            double t = 0, ag = 0;
            for (int j = (int)(y * o); j < Math.Min(N, (y + 1) * o); j++) for (int i = (int)(x * o); i < Math.Min(N, (x + 1) * o); i++)
            { double a = (Math.Min(j + 1, (y + 1) * o) - Math.Max(j, y * o)) * (Math.Min(i + 1, (x + 1) * o) - Math.Max(i, x * o)); t += v[j * N + i] * a; ag += a; }
            kucuk[y * K + x] = (byte)(t / ag);
        }
        var c = new Bitmap(N, N, PixelFormat.Format32bppArgb) { Tag = kucuk };
        int[] dx = { 1, 2, -1, 0, 1, 0 }, dy = { 0, 0, 1, 1, 1, 2 };
        for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
        {
            bool a = v[y * N + x] >= 128; double h = (v[y * N + x] - (a ? 255 : 0)) / 8;
            c.SetPixel(x, y, a ? Color.White : Color.Black);
            for (int i = 0; i < 6; i++) { int q = x + dx[i], w = y + dy[i]; if (q >= 0 && q < N && w < N) v[w * N + q] += h; }
        }
        return c;
    }
}

partial class Cizer
{
    static void Buyut(Graphics g, string[] s, int x, int y, int k)
    {
        for (int j = 0; j < s.Length; j++) for (int i = 0; i < s[j].Length; i++) if (s[j][i] == '#') g.FillRectangle(Brushes.White, x + i * k, y + j * k, k, k);
    }

    // Solda buyuk simge, sagda iki satir
    void UyariCiz(Graphics g, Uyari u, double gecen)
    {
        int eski = X0;
        Buyut(g, u.Simge, X0 + 3, 33, 2);
        X0 += 32;
        Kayan(g, u.Ust, baslik, 27, 20, gecen);
        Kayan(g, u.Alt, kucuk, 46, 14, gecen);
        X0 = eski;
    }

    void ToplantiCiz(Graphics g, Etkinlik e, DateTime an, double gecen)
    {
        Kayan(g, e.Ad.Length > 0 ? e.Ad : Kurulum.Dil("Etkinlik", "Event"), kucukK, 26, 14, gecen);
        double k = Math.Ceiling((e.Bas - an.ToUniversalTime()).TotalSeconds);
        string s = k <= 0 ? Kurulum.Dil("Şimdi", "Now") : (int)k / 60 + ":" + ((int)k % 60).ToString("00");
        float w = Gen(g, s, rakam); int x = (int)(ORTA - (w + 17) / 2);
        Simge(g, Ikonlar.Cizim["takvim"], x, 45, Brushes.White);
        Yaz(g, s, rakam, x + 17, 40);
    }

    void KarneCiz(Graphics g, Karne k)
    {
        Sutun(g, 0, Kurulum.Dil("SÜRE", "TIME"), k.Dakika / 60 + ":" + (k.Dakika % 60).ToString("00"));
        Sutun(g, 1, Kurulum.Dil("ORT", "AVG"), k.Ort.ToString());
        Sutun(g, 2, Kurulum.Dil("EN AZ", "MIN"), k.EnAz.ToString());
    }

    // Kapak tam boy solda; saat burada da kalir, altinda sarki
    void KapakCiz(Graphics g, Bitmap kapak, DateTime an, double gecen, Sarki s)
    {
        X0 = 68;
        g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half;
        g.DrawImage(kapak, new Rectangle(0, 0, 64, 64));
        g.PixelOffsetMode = PixelOffsetMode.Default;
        Orta(g, an.ToString("HH:mm"), saatF, -1);
        Kayan(g, s.Ad, baslik, 25, 20, gecen);
        Kayan(g, s.Sanatci, kucuk, 45, 14, gecen);
    }

    // ---- Secmeli CPU tasarimlari. OLED: dolu yerlerin bosluklari zamanla kayar, hicbir nokta surekli yanmaz
    static void P(Graphics g, int x, int y, int w, int h) { if (w > 0 && h > 0) g.FillRectangle(Brushes.White, x, y, w, h); }
    static int Evre(DateTime an) { return (int)(an.Ticks / TimeSpan.TicksPerMinute / 9); }        // 9 dakikada bir; dakikalik kaymayla birlikte calisir

    void CubukCiz(Graphics g, Deger[] d, DateTime an)
    {
        for (int i = 0; i < 3; i++)
        {
            int y = 25 + i * 13, bx = X0 + 28, w = X1 - bx - 24, dolu = (int)Math.Round(w * d[i].Oran), e = Evre(an) % 4;
            Yaz(g, d[i].Ad, kucuk, X0, y); Sag(g, d[i].Yazi, kucuk, X1 + 1, y);
            for (int x = 0; x < w; x++) if (x < dolu) { if ((x + e) % 4 != 3) P(g, bx + x, y + 4, 1, 6); } else if ((x + e) % 4 == 1) P(g, bx + x, y + 7, 1, 1);
        }
    }

    void GostergeCiz(Graphics g, Deger[] d, DateTime an)
    {
        int R = (int)Math.Min(17, IW / 6f - 2), e = Evre(an) % 4; const int N = 24;
        for (int i = 0; i < 3; i++)
        {
            int cx = (int)(X0 + IW * (2 * i + 1) / 6f), cy = 46;
            for (int y = 0; y <= R; y++) for (int x = -R; x <= R; x++)
            {
                double r = Math.Sqrt(x * x + y * y); if (r > R + .4 || r < R - 3.4) continue;
                double a = 1 - Math.Atan2(y, x) / Math.PI; int k = Math.Min(N - 1, (int)(a * N));
                if (a <= d[i].Oran && d[i].Oran > 0 ? (k + e) % 4 != 3 : r > R - .5 && (k + e) % 2 == 0 && (x + y) % 2 == 0) P(g, cx + x, cy - y, 1, 1);
            }
            Yaz(g, d[i].Yazi, kucuk, cx + 1 - Gen(g, d[i].Yazi, kucuk) / 2, 37); Yaz(g, d[i].Ad, kucuk, cx + 1 - Gen(g, d[i].Ad, kucuk) / 2, 50);
        }
    }

    // Ilk alan buyuk rakam ve son bir dakikanin grafigi, digerleri sagda
    void GrafikCiz(Graphics g, Deger[] d, Sistem s, DateTime an)
    {
        int e = Evre(an) % 4;
        Yaz(g, d[0].Ad, kucuk, X0, 26); Yaz(g, d[0].Yazi, rakam, X0 - 1 + e % 2 * 3, 39 + e / 2 * 3);
        int gx = X0 + (int)Math.Max(26, Gen(g, d[0].Yazi, rakam)) + 6, gw = X1 - gx - 48, once = -1; double ust = d[0].Kod == "fps" ? s.FpsEnCok : 100;
        for (int i = 0; i < gw; i++)
        {
            int geri = gw - 1 - i, v = s.Gecmis(d[0].Kod, geri); if (v < 0) continue;
            int y = 61 - (int)Math.Round(33 * Math.Min(1, v / ust)); if (once < 0) once = y;
            P(g, gx + i, Math.Min(once, y), 1, Math.Abs(once - y) + 1); once = y;
            for (int k = y + 2, no = s.GecSayi - geri; k < 62; k++) if (no % 2 == 0 && (k + no / 2) % 3 == 0) P(g, gx + i, k, 1, 1);     // dolgu grafikle birlikte kayar
        }
        for (int i = 1; i < 3; i++) { int y = i == 1 ? 26 : 44; Yaz(g, d[i].Ad, kucuk, X1 - 43, y); Sag(g, d[i].Yazi, kucuk, X1 + 1, y); }
    }

    // ---- Secmeli muzik tasarimlari. Doner: ustteki ses seridi duz kalsin mi (dalga zaten altta)
    public const int KUCUK_KAPAK = 36;
    static readonly int[] BAYER = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
    bool MuzikSec(Graphics g, double gecen, Durum d, DateTime an)
    {
        string t = A.Metin("muzik_tasarim", "sade").ToLowerInvariant(); var kap = d.Kapak == null ? null : d.Kapak.Tag as byte[];
        if (t == "kapak" && kap != null) { KucukKapak(g, kap, an); YanYazi(g, KUCUK_KAPAK + 5, gecen, d.Sarki); return false; }
        if (t == "plak") { PlakCiz(g, an); YanYazi(g, 41, gecen, d.Sarki); return false; }
        if (t == "dalga" && d.Dalga != null) { DalgaCiz(g, d.Dalga, gecen, d.Sarki); return true; }
        MuzikCiz(g, gecen, d.Sarki); return false;                    // varsayilan; kapak ya da ses gelmediyse de bu
    }
    void YanYazi(Graphics g, int kay, double gecen, Sarki s) { int e = X0; X0 += kay; MuzikCiz(g, gecen, s); X0 = e; }

    // OLED: kapak sarki boyunca durur; nokta deseni 20 saniyede bir yer degistirir ve en parlak yer bile zamanin en cok ucte ikisinde yanar
    static void KucukKapak(Graphics g, byte[] k, DateTime an)
    {
        const int B = KUCUK_KAPAK; int f = (int)(an.Ticks / TimeSpan.TicksPerSecond / 20 % 16), fx = f % 4, fy = f / 4;
        for (int y = 0; y < B; y++) for (int x = 0, bas = -1; x <= B; x++)
        {
            bool a = x < B && k[y * B + x] / 255.0 * .66 > (BAYER[(y + fy & 3) * 4 + (x + fx & 3)] + .5) / 16;
            if (a && bas < 0) bas = x; else if (!a && bas >= 0) { P(g, X0 + bas, 26 + y, x - bas, 1); bas = -1; }
        }
    }

    // Donen plak: sarki calarken yavasca doner
    static void PlakCiz(Graphics g, DateTime an)
    {
        double aci = an.Ticks / 1e7 % 60 * Math.PI * 2 / 3; int cx = X0 + 17, cy = 44; bool halka = Ters(an);
        for (int y = -17; y <= 17; y++) for (int x = -17; x <= 17; x++)
        {
            double r = Math.Sqrt(x * x + y * y), c = Math.Cos((Math.Atan2(y, x) - aci) * 2); if (r > 17.4) continue;
            if (r > 16.4 || (halka ? r > 4.4 && r < 5.5 : r > 1.5 && r < 4.6) || r > 6.8 && r < 15.6 && (c > .95 || c > .8 && (int)Math.Round(r) % 2 == 0)) P(g, cx + x, cy + y, 1, 1);
        }
    }

    // Alt yari boydan boya dalga: 10 banttan ara degerlerle 4 piksellik sutunlar
    void DalgaCiz(Graphics g, float[] v, double gecen, Sarki s)
    {
        bool sure = s.Sure.TotalSeconds > 1; int n = (IW + 1) / 5, alt = sure ? 58 : 62;
        Kayan(g, s.Sanatci == "" ? s.Ad : s.Ad + "  -  " + s.Sanatci, kucuk, 25, 13, gecen);
        for (int i = 0; i < n; i++)
        {
            double p = i * (v.Length - 1.0) / (n - 1); int b = Math.Min(v.Length - 2, (int)p); double q = v[b] + (v[b + 1] - v[b]) * (p - b);
            int h = 1 + (int)Math.Round(19 * Math.Max(0, Math.Min(1, q)));
            for (int y = 0; y < h; y++) if (y % 3 != 2) P(g, X0 + i * 5, alt - y, 4, 1);
        }
        if (!sure) return;
        int d = (int)(IW * Math.Max(0, Math.Min(1, s.Simdi.TotalSeconds / s.Sure.TotalSeconds))); P(g, X0, 61, d, 1);
        for (int x = d + 2; x < IW; x += 3) P(g, X0 + x, 61, 1, 1);
    }

    // ---- Kedi. Saatin ustunde yurur; muzikte dans eder, islemci yorulunca terler, gece uyur
    static readonly string[] YURU1 = { "#...........#..#", "#...........####", "#...........#.##", ".#..........####", ".##############.", "..############..", "..############..", "..##.......##...", ".#..#.....#..#..", "#...#.....#...#." };
    static readonly string[] YURU2 = { ".#..........#..#", "#...........####", "#...........#.##", "#...........####", ".##############.", "..############..", "..############..", "...##.....##....", "...##......##...", "..#.#.....#.#..." };
    public static readonly string[] OTUR1 = { "...#...#......", "...##.##......", "...#####......", "...#.#.#......", "...#####......", "....###.......", "...#####....#.", "..#######....#", "..#######....#", "..#########.#.", "..##.#.#####.." };
    static readonly string[] OTUR2 = { "...#...#......", "...##.##......", "...#####......", "...#####......", "...#####......", "....###.......", "...#####...#..", "..#######..#..", "..#######...#.", "..#########.#.", "..##.#.#####.." };
    static readonly string[] DANS1 = { "#..#...#......", "#..##.##......", ".#.#####......", ".#.#.#.#......", "..######......", "....####......", "...#####.#....", "...#####..#...", "...######.#...", "...#######....", "..##...##....." };
    static readonly string[] DANS2 = { "...#...#..#...", "...##.##..#...", "...#####.#....", "...#.#.#.#....", "...######.....", "...####.......", ".#.#####......", "#..#####......", "#.######......", ".#######......", "...##...##...." };
    static readonly string[] UYKU = { "...#..#.........", "..#######.......", ".#########.###..", ".#..#..########.", ".###############", ".########..#####", "..############.." };
    static readonly string[] NOTA = { "..##", "..#.", "..#.", "###.", "###." };
    static readonly string[] ZED = { "###", ".#.", "###" };
    static readonly string[] TER = { ".#.", "###", "###" };

    static void KediSimge(Graphics g, string[] s, int x, int y, bool sola)
    {
        for (int j = 0; j < s.Length; j++) for (int i = 0; i < s[j].Length; i++)
            if (s[j][i] == '#') g.FillRectangle(Brushes.White, x + (sola ? s[j].Length - 1 - i : i), y + j, 1, 1);
    }

    // x, zemin: kedinin gezdigi alanin sol kenari ve ayaklarinin bastigi satir; w: alanin genisligi
    static void KediCiz(Graphics g, KediHal hal, DateTime an, int x, int zemin, int w)
    {
        double t = an.Ticks / 1e7 % 3600;
        if (hal == KediHal.Uyku)
        {
            int k = x + (w - 16) / 2; KediSimge(g, UYKU, k, zemin - 7, false);
            int a = (int)(t / 1.2) % 3; if (a > 0) Simge(g, ZED, k + 18, zemin - 7, Brushes.White); if (a > 1) Simge(g, ZED, k + 23, zemin - 11, Brushes.White);
            return;
        }
        if (hal == KediHal.Dans)
        {
            bool bir = (int)(t * 2.5) % 2 == 0; int k = x + (w - 12) / 2 + (bir ? -1 : 1);
            KediSimge(g, bir ? DANS1 : DANS2, k, zemin - 11, false);
            int o = (int)(t * 2.5) % 4; Simge(g, NOTA, bir ? k + 16 : k - 8, zemin - 7 - o, Brushes.White);
            return;
        }
        // 32 saniyelik tur: saga yuru, otur, sola yuru, otur
        double u = t % 32; int yol = w - 16; bool sola = u >= 16; double v = u % 16; bool otur = v >= 11;
        double p = Math.Min(1, v / 11); int kx = x + (int)((sola ? 1 - p : p) * yol);
        if (otur) KediSimge(g, v % 3 < .25 ? OTUR2 : (int)(v * 1.5) % 2 == 0 ? OTUR1 : KuyrukOynat, kx, zemin - 11, sola);
        else KediSimge(g, (int)(t * (hal == KediHal.Ter ? 5 : 3)) % 2 == 0 ? YURU1 : YURU2, kx, zemin - 10, sola);
        if (hal == KediHal.Ter)
        {
            int d = (int)(t * 5) % 6, bx = otur ? (sola ? kx + 12 : kx - 2) : (sola ? kx + 6 : kx + 7);
            if (d < 5) Simge(g, TER, bx, zemin - 12 + (otur ? d : d / 2), Brushes.White);
        }
    }
    static readonly string[] KuyrukOynat = { "...#...#......", "...##.##......", "...#####......", "...#.#.#......", "...#####......", "....###.......", "...#####......", "..#######...#.", "..#######..#..", "..#########.#.", "..##.#.#####.." };
}
