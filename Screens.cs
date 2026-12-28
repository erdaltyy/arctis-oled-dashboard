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
        var c = new Bitmap(N, N, PixelFormat.Format32bppArgb);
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
