// Arctis Nova Pro dock (Base Station) OLED ekrani icin kucuk tepsi uygulamasi.
// Windows'un kendi C# derleyicisiyle derlenir (build.ps1), ek kutuphane gerekmez.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;
using Windows.Foundation;
using Windows.Media.Control;
using Windows.Storage.Streams;
using Windows.UI.Notifications;
using Windows.UI.Notifications.Management;

[assembly: AssemblyTitle(Yol.AD)]
[assembly: AssemblyProduct(Yol.AD)]
[assembly: AssemblyDescription("https://github.com/erdaltyy/arctis-oled-dashboard")]
[assembly: AssemblyCopyright("MIT License")]
[assembly: AssemblyVersion("1.4.0.0")]
[assembly: AssemblyFileVersion("1.4.0.0")]
[assembly: AssemblyCompany("Kodpen")]

enum Sayfa { Sistem, Logo, Muzik, Hava, Kapak, Uyari, Toplanti, Karne, Ayna }

static class Yol
{
    public const string AYAR = "ArctisOledDashboard.ini";
#if STORE
    public const string AD = "Dock OLED Dashboard";   // Store'da baska bir firmanin urun adi kullanilmaz
    // Store paketinin kendi klasorune yazilamaz; ayarlar ve kayit Windows'un pakete ayirdigi klasorde durur
    public static readonly string Klasor = Paket();
    static string Paket() { try { return Windows.Storage.ApplicationData.Current.LocalFolder.Path + "\\"; } catch { return AppDomain.CurrentDomain.BaseDirectory; } }
#else
    public const string AD = "Arctis OLED Dashboard";
    public static readonly string Klasor = AppDomain.CurrentDomain.BaseDirectory;
#endif
    public static string Dosya(string ad) { return Path.Combine(Klasor, ad); }
    static readonly object kilit = new object();
    public static void Log(string s)
    {
        try
        {
            lock (kilit)
            {
                string f = Dosya("dock.log");
                if (File.Exists(f) && new FileInfo(f).Length > 200000) File.Delete(f);
                File.AppendAllText(f, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss ") + s + "\r\n", Encoding.UTF8);
            }
        }
        catch { }
    }
}

class Ayar
{
    readonly Dictionary<string, string> d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    public static Ayar Bos() { return new Ayar(); }              // ornek goruntuler: her sey varsayilan
    // Kullanicinin secili gorunumu, gerisi varsayilan: paneldeki ornekler icin
    public static Ayar Gorunum(Ayar a) { var y = new Ayar(); foreach (string k in new[] { "alanlar", "cpu_tasarim", "muzik_tasarim" }) y.d[k] = a.Metin(k, ""); return y; }
    public static Ayar Oku() { return Oku(Yol.Dosya(Yol.AYAR)); }
    public static Ayar Oku(string f)
    {
        var a = new Ayar();
        if (File.Exists(f))
            foreach (string ham in File.ReadAllLines(f, Encoding.UTF8))
            {
                string s = ham.Trim();
                int i = s.IndexOf('=');
                if (s.Length == 0 || s[0] == '#' || s[0] == ';' || i < 1) continue;
                a.d[s.Substring(0, i).Trim()] = s.Substring(i + 1).Trim();
            }
        return a;
    }
    // Yalnizca verilen satirlari degistirir; aciklamalar ve diger satirlar kalir. Dosyada olmayan ayar, "# ad =" orneginin altina ya da sona eklenir.
    public static void Yaz(List<KeyValuePair<string, string>> yeni)
    {
        string f = Yol.Dosya(Yol.AYAR);
        var l = new List<string>(File.Exists(f) ? File.ReadAllLines(f, Encoding.UTF8) : new string[0]);
        foreach (var x in yeni)
        {
            int yer = -1, ornek = -1;
            for (int i = 0; i < l.Count; i++)
            {
                string s = l[i].Trim(); int e = s.IndexOf('='); if (e < 1) continue;
                string ad = s.Substring(0, e).Trim();
                if (string.Equals(ad, x.Key, StringComparison.OrdinalIgnoreCase)) yer = i;          // okurken de sonuncusu gecerli
                else if (ad.StartsWith("#") && ad.Substring(1).Trim() == x.Key) ornek = i;
            }
            string satir = (x.Key + " = " + x.Value.Replace("\r", " ").Replace("\n", " ")).TrimEnd();
            if (yer >= 0) l[yer] = satir; else if (x.Value == "") continue; else if (ornek >= 0) l.Insert(ornek + 1, satir); else l.Add(satir);
        }
        string g = f + ".yeni";
        File.WriteAllLines(g, l.ToArray(), Encoding.UTF8);
        if (File.Exists(f)) File.Replace(g, f, null); else File.Move(g, f);      // yarim yazilmis dosya kalmasin
    }
    public string Metin(string k, string v) { string s; return d.TryGetValue(k, out s) && s.Length > 0 ? s : v; }
    public int Sayi(string k, int v) { int n; return int.TryParse(Metin(k, ""), out n) ? n : v; }
    public bool Acik(string k, bool v) { string s = Metin(k, v ? "evet" : "hayir").ToLowerInvariant(); return s == "evet" || s == "1" || s == "true"; }
}

// ---------------------------------------------------------------- Sistem olcumleri
// Islemci sicakligi. Windows bunu surucusuz vermez; uygulama surucu kurmaz, acik olan Core Temp ya da HWiNFO'nun paylastigi degeri okur. 0: okunamiyor
static class Isi
{
    public static int Cpu() { int c = CoreTemp(); return c > 0 ? c : Hwinfo("Global\\HWiNFO_SENS_SM2"); }
    static int Gecerli(double c) { return c > 0 && c < 130 ? (int)Math.Round(c) : 0; }

    static int CoreTemp()
    {
        try
        {
            using (var m = MemoryMappedFile.OpenExisting("CoreTempMappingObjectEx", MemoryMappedFileRights.Read))
            using (var v = m.CreateViewAccessor(0, 2688, MemoryMappedFileAccess.Read))
            {
                int n = (int)Math.Min(256, Math.Max(1, v.ReadUInt32(1536)) * (long)Math.Max(1, v.ReadUInt32(1540)));
                bool f = v.ReadByte(2684) != 0, fark = v.ReadByte(2685) != 0; double en = 0;
                for (int i = 0; i < n; i++)
                {
                    double c = v.ReadSingle(1544 + 4 * i);
                    if (fark) c = v.ReadUInt32(1024) - c;       // bazi islemcilerde deger, sinira kalan derecedir
                    en = Math.Max(en, f && !fark ? (c - 32) / 1.8 : c);
                }
                return Gecerli(en);
            }
        }
        catch (Exception) { return 0; }
    }

    static int Hwinfo(string esleme)
    {
        try
        {
            using (var m = MemoryMappedFile.OpenExisting(esleme, MemoryMappedFileRights.Read))
            using (var v = m.CreateViewAccessor(0, 0, MemoryMappedFileAccess.Read))
            {
                if (v.ReadUInt32(0) != 0x53695748) return 0;
                if (Math.Abs((DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalSeconds - v.ReadInt64(12)) > 60) return 0;   // olcum durmus
                long bas = v.ReadUInt32(32), boy = v.ReadUInt32(36), n = Math.Min(5000, v.ReadUInt32(40)); var ad = new byte[128]; int sira = 9, son = 0;
                for (long i = 0; i < n && boy >= 292; i++)
                {
                    long o = bas + i * boy;
                    if (v.ReadUInt32(o) != 1) continue;
                    v.ReadArray(o + 12, ad, 0, 128);
                    string s = Encoding.ASCII.GetString(ad).Split('\0')[0];
                    int r = s == "CPU Package" ? 0 : s.StartsWith("CPU (Tctl", StringComparison.Ordinal) ? 1 : s.StartsWith("CPU Die", StringComparison.Ordinal) ? 2 : s == "Core Max" ? 3 : s == "CPU" ? 4 : 9;
                    int c = r < sira ? Gecerli(v.ReadDouble(o + 284)) : 0;
                    if (c > 0) { sira = r; son = c; }
                }
                return son;
            }
        }
        catch (Exception) { return 0; }
    }
}

class Sistem
{
    public volatile int CpuIsi, GpuIsi;  // 0: okunamiyor
    public volatile int Cpu, Ram, Gpu;   // Gpu -1: Windows bu kart icin olcum vermiyor
    public string RamMetin = "";

    [StructLayout(LayoutKind.Sequential)] class MEM { public uint len = 64; public uint load; public ulong tot, avail, a, b, c, d, e; }
    [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx([In, Out] MEM m);
    [DllImport("pdh.dll", CharSet = CharSet.Unicode)] static extern uint PdhOpenQueryW(string s, IntPtr u, out IntPtr q);
    [DllImport("pdh.dll", CharSet = CharSet.Unicode)] static extern uint PdhAddEnglishCounterW(IntPtr q, string p, IntPtr u, out IntPtr c);
    [DllImport("pdh.dll")] static extern uint PdhCollectQueryData(IntPtr q);
    [StructLayout(LayoutKind.Explicit, Size = 16)] struct DEGER { [FieldOffset(0)] public uint durum; [FieldOffset(8)] public double d; }
    [DllImport("pdh.dll")] static extern uint PdhGetFormattedCounterValue(IntPtr c, uint f, IntPtr t, out DEGER v);
    [DllImport("pdh.dll", CharSet = CharSet.Unicode)] static extern uint PdhGetFormattedCounterArrayW(IntPtr c, uint f, ref uint boy, out uint n, IntPtr buf);
    const uint DBL = 0x200;

    [StructLayout(LayoutKind.Sequential)] struct ENUM2 { public uint n; public IntPtr p; }
    [StructLayout(LayoutKind.Sequential)] struct ADP { public uint h; public uint lo; public int hi; public uint src; public int b; }
    [StructLayout(LayoutKind.Sequential)] struct QAI { public uint h; public int tip; public IntPtr p; public uint boy; }
    [StructLayout(LayoutKind.Sequential)] struct KAPAT { public uint h; }
    [DllImport("gdi32.dll")] static extern int D3DKMTEnumAdapters2(ref ENUM2 e);
    [DllImport("gdi32.dll")] static extern int D3DKMTQueryAdapterInfo(ref QAI q);
    [DllImport("gdi32.dll")] static extern int D3DKMTCloseAdapter(ref KAPAT c);

    IntPtr sorgu, cCpu, cGpu;
    volatile string istenen;                          // ayar dosyasi, ekran_karti: adin bir parcasi, bos ise otomatik
    readonly Dictionary<string, string> kart = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);   // luid -> ad
    readonly HashSet<string> yok = new HashSet<string>(StringComparer.OrdinalIgnoreCase);                          // yazilimsal ya da secilmeyen
    DateTime tarama = DateTime.MinValue; string kartYazi = "";
    public volatile string[] Kartlar = new string[0]; // takili butun kartlar, ayar penceresi icin
    volatile bool yenidenTara;
    volatile string alanlar = "";
    public void Yukle(Ayar ayar) { alanlar = string.Join(",", AlanSec(ayar)); istenen = ayar.Metin("ekran_karti", ""); yenidenTara = true; }

    Sistem() { }
    // Son bir dakika, canli grafik icin: saniyede bir deger. Sira: Alanlar, sonra FPS
    public const int GEC = 64; readonly int[,] gecmis = new int[6, GEC]; volatile int gecSayi; public volatile int Fps;
    void GecmisYaz() { int y = gecSayi % GEC; gecmis[0, y] = Cpu; gecmis[1, y] = CpuIsi; gecmis[2, y] = Ram; gecmis[3, y] = Gpu; gecmis[4, y] = GpuIsi; gecmis[5, y] = Fps; gecSayi++; }
    public int GecSayi { get { return gecSayi; } }
    // geri: 0 en yeni. Olculmemisse -1
    public int Gecmis(string alan, int geri) { int n = gecSayi - 1 - geri; if (n < 0 || geri >= GEC - 1) return -1; int a = Array.IndexOf(Alanlar, alan); return gecmis[a < 0 ? 5 : a, n % GEC]; }
    public int FpsEnCok { get { int m = 60; for (int i = 0; i < GEC - 1; i++) m = Math.Max(m, Gecmis("fps", i)); return Math.Max(m, Fps); } }
    public static Sistem Ornek()
    {
        var s = new Sistem { Fps = 144, Ram = 58, CpuIsi = 54, GpuIsi = 61 };
        for (int i = 0; i < GEC; i++) { double u = i / 7.0; s.Cpu = i == GEC - 1 ? 42 : (int)(42 + 22 * Math.Sin(u) + 13 * Math.Sin(u * 2.7 + 1) + 7 * Math.Sin(u * 5.1)); s.Gpu = i == GEC - 1 ? 87 : (int)(74 + 14 * Math.Sin(u * 1.3)); s.GecmisYaz(); }
        return s;
    }     // olcum yapmaz, ornek goruntuler icin
    public Sistem(Ayar ayar)
    {
        istenen = ayar.Metin("ekran_karti", ""); alanlar = string.Join(",", AlanSec(ayar));
        PdhOpenQueryW(null, IntPtr.Zero, out sorgu);
        uint a = PdhAddEnglishCounterW(sorgu, @"\Processor Information(_Total)\% Processor Utility", IntPtr.Zero, out cCpu);
        uint b = PdhAddEnglishCounterW(sorgu, @"\GPU Engine(*)\Utilization Percentage", IntPtr.Zero, out cGpu);
        if (a != 0 || b != 0) Yol.Log("PDH sayac durumu cpu=" + a.ToString("X") + " gpu=" + b.ToString("X"));
        PdhCollectQueryData(sorgu);
        KartTara();
    }

    byte[] Sor(uint h, int tip, int boy, int ilk)
    {
        IntPtr p = Marshal.AllocHGlobal(boy);
        try
        {
            byte[] v = new byte[boy];
            Marshal.Copy(v, 0, p, boy);
            var q = new QAI { h = h, tip = tip, p = p, boy = (uint)boy };
            if (D3DKMTQueryAdapterInfo(ref q) != 0) return null;
            Marshal.Copy(p, v, 0, boy);
            return v;
        }
        finally { Marshal.FreeHGlobal(p); }
    }

    // Takili gercek ekran kartlarini bulur (NVIDIA, AMD, Intel, dahili). Kart acik tutulmaz ki dizustunde harici kart uyuyabilsin.
    void KartTara()
    {
        tarama = DateTime.UtcNow;
        IntPtr bel = IntPtr.Zero;
        try
        {
            int boy = Marshal.SizeOf(typeof(ADP));
            var e = new ENUM2();
            if (D3DKMTEnumAdapters2(ref e) != 0 || e.n == 0) return;     // once kac kart oldugunu sor
            e.n += 4; bel = e.p = Marshal.AllocHGlobal(boy * (int)e.n);
            if (D3DKMTEnumAdapters2(ref e) != 0) return;
            var hepsi = new Dictionary<string, string>(); var disi = new List<string>();
            for (int i = 0; i < e.n; i++)
            {
                var a = (ADP)Marshal.PtrToStructure(e.p + i * boy, typeof(ADP));
                string luid = string.Format("luid_0x{0:X8}_0x{1:X8}", a.hi, a.lo);
                byte[] tip = Sor(a.h, 15, 4, 0), ad = Sor(a.h, 8, 2080, 0);
                var k = new KAPAT { h = a.h }; D3DKMTCloseAdapter(ref k);
                int b = tip == null ? 1 : BitConverter.ToInt32(tip, 0);  // 1: cizim yapar, 4: yazilimsal, 64: sanal ekran
                if ((b & 1) == 0 || (b & (4 | 64)) != 0) { disi.Add(luid); continue; }
                hepsi[luid] = ad == null ? "?" : Encoding.Unicode.GetString(ad, 0, 520).Split('\0')[0];
            }
            Kartlar = new List<string>(hepsi.Values).ToArray();
            var uyan = new List<string>();
            foreach (var x in hepsi) if (istenen.Length > 0 && x.Value.IndexOf(istenen, StringComparison.OrdinalIgnoreCase) >= 0) uyan.Add(x.Key);
            kart.Clear(); yok.Clear();
            foreach (string l in disi) yok.Add(l);
            foreach (var x in hepsi) if (uyan.Count == 0 || uyan.Contains(x.Key)) kart[x.Key] = x.Value; else yok.Add(x.Key);
            string yaz = string.Join(", ", new List<string>(kart.Values).ToArray()) + (istenen.Length > 0 && uyan.Count == 0 ? " (\"" + istenen + "\" bulunamadi)" : "");
            if (yaz != kartYazi) { kartYazi = yaz; Yol.Log("Ekran karti: " + yaz); }
        }
        catch (Exception e) { Yol.Log("Ekran karti bulunamadi: " + e.Message); }
        finally { if (bel != IntPtr.Zero) Marshal.FreeHGlobal(bel); }
    }

    public void Olc()
    {
        if (yenidenTara) { yenidenTara = false; KartTara(); }
        var m = new MEM();
        if (GlobalMemoryStatusEx(m))
        {
            Ram = (int)m.load;
            RamMetin = ((m.tot - m.avail) / 1073741824.0).ToString("0.0", CultureInfo.InvariantCulture) + "/" + Math.Round(m.tot / 1073741824.0) + " GB";
        }
        PdhCollectQueryData(sorgu);
        DEGER v;
        if (PdhGetFormattedCounterValue(cCpu, DBL, IntPtr.Zero, out v) == 0) Cpu = Sinirla(v.d);
        Gpu = GpuOku();
        string al = alanlar;
        CpuIsi = al.Contains("cpu_isi") ? Isi.Cpu() : 0;
        if (!al.Contains("gpu_isi")) GpuIsi = 0; else if (gpuSira++ % 3 == 0) GpuIsi = GpuIsiOku();
        GecmisYaz();
    }

    int gpuSira;
    // Secili ekran kartlarindan en sicaginin derecesi; surucu vermiyorsa 0
    public int GpuIsiOku()
    {
        IntPtr bel = IntPtr.Zero; int en = 0;
        try
        {
            int boy = Marshal.SizeOf(typeof(ADP)); var e = new ENUM2();
            if (D3DKMTEnumAdapters2(ref e) != 0 || e.n == 0) return 0;
            e.n += 4; bel = e.p = Marshal.AllocHGlobal(boy * (int)e.n);
            if (D3DKMTEnumAdapters2(ref e) != 0) return 0;
            for (int i = 0; i < e.n; i++)
            {
                var a = (ADP)Marshal.PtrToStructure(e.p + i * boy, typeof(ADP));
                byte[] v = kart.ContainsKey(string.Format("luid_0x{0:X8}_0x{1:X8}", a.hi, a.lo)) ? Sor(a.h, 62, 64, 0) : null;
                var k = new KAPAT { h = a.h }; D3DKMTCloseAdapter(ref k);
                if (v != null) { int c = (int)Math.Round(BitConverter.ToUInt32(v, 56) / 10.0); if (c < 130) en = Math.Max(en, c); }
            }
        }
        catch (Exception e) { Yol.Log("Ekran karti sicakligi: " + e.Message); }
        finally { if (bel != IntPtr.Zero) Marshal.FreeHGlobal(bel); }
        return en;
    }

    // CPU ekraninin uc alani. Ayni deger iki alana yazilabilir; taninmayan ya da eksik alan varsayilan sirayla dolar.
    public static readonly string[] Alanlar = { "cpu", "cpu_isi", "ram", "gpu", "gpu_isi" };
    public static string[] AlanSec(Ayar ayar)
    {
        var l = new List<string>();
        foreach (string x in ayar.Metin("alanlar", "").Split(',')) { string s = x.Trim().ToLowerInvariant(); if (l.Count < 3 && Array.IndexOf(Alanlar, s) >= 0) l.Add(s); }
        foreach (string s in new[] { "cpu", "ram", "gpu" }) if (l.Count < 3 && !l.Contains(s)) l.Add(s);
        return l.ToArray();
    }

    static int Sinirla(double d) { return (int)Math.Max(0, Math.Min(100, Math.Round(d))); }

    // Gorev Yoneticisi gibi: her motorun toplamini al, en yuksegini goster. Birden cok kart varsa o an en cok calisani gosterilir.
    int GpuOku()
    {
        uint boy = 0, n;
        PdhGetFormattedCounterArrayW(cGpu, DBL, ref boy, out n, IntPtr.Zero);
        if (boy == 0) return -1;
        IntPtr buf = Marshal.AllocHGlobal((int)boy);
        try
        {
            if (PdhGetFormattedCounterArrayW(cGpu, DBL, ref boy, out n, buf) != 0) return Gpu;
            var top = new Dictionary<string, double>(); bool yeni = false;
            for (int i = 0; i < n; i++)
            {
                IntPtr o = buf + i * 24;
                if ((uint)Marshal.ReadInt32(o, 8) > 1) continue;
                string ad = Marshal.PtrToStringUni(Marshal.ReadIntPtr(o));
                int k = ad.IndexOf("luid_", StringComparison.Ordinal);
                if (k < 0) continue;
                string mot = ad.Substring(k);
                string luid = mot.Length < 26 ? mot : mot.Substring(0, 26);       // luid_0x00000000_0x0000FFE6
                if (yok.Contains(luid)) continue;
                if (!kart.ContainsKey(luid)) { yeni = true; if (kart.Count > 0) continue; }
                double eski; top.TryGetValue(mot, out eski);
                top[mot] = eski + BitConverter.Int64BitsToDouble(Marshal.ReadInt64(o, 16));
            }
            // Surucu guncellenince ya da kart takilinca kimlik degisir
            if (yeni && (DateTime.UtcNow - tarama).TotalSeconds > 30) KartTara();
            double en = 0;
            foreach (double d in top.Values) en = Math.Max(en, d);
            return Sinirla(en);
        }
        finally { Marshal.FreeHGlobal(buf); }
    }
}

// ---------------------------------------------------------------- Calan sarki
class Sarki
{
    public string Ad = "", Sanatci = "";
    public bool Caliyor, Film;
    public TimeSpan Konum, Sure;
    public DateTime Olcum = DateTime.UtcNow;
    public TimeSpan Simdi
    {
        get
        {
            TimeSpan t = Konum + (Caliyor ? DateTime.UtcNow - Olcum : TimeSpan.Zero);
            return t > Sure ? Sure : (t < TimeSpan.Zero ? TimeSpan.Zero : t);
        }
    }
}

class Muzik
{
    public volatile Sarki Son = new Sarki();
    GlobalSystemMediaTransportControlsSessionManager yonetici;

    public static T Bekle<T>(IAsyncOperation<T> op)
    {
        for (int i = 0; op.Status == AsyncStatus.Started; i++)
        {
            if (i > 300) { op.Cancel(); throw new TimeoutException("medya bilgisi gelmedi"); }
            Thread.Sleep(10);
        }
        return op.GetResults();
    }

    public static DateTime Test = DateTime.MaxValue;   // --test-muzik: 14 saniyede bir degisen sahte sarki
    public void Oku()
    {
        if (Test != DateTime.MaxValue) { Son = new Sarki { Ad = "Deneme " + (int)((DateTime.UtcNow - Test).TotalSeconds / 14), Sanatci = "Test", Caliyor = true, Sure = TimeSpan.FromSeconds(14) }; return; }
        if (yonetici == null) yonetici = Bekle(GlobalSystemMediaTransportControlsSessionManager.RequestAsync());
        GlobalSystemMediaTransportControlsSession sec = null;
        var simdiki = yonetici.GetCurrentSession();
        if (simdiki != null && Caliyor(simdiki)) sec = simdiki;
        else foreach (var s in yonetici.GetSessions()) if (Caliyor(s)) { sec = s; break; }
        if (sec == null)
        {
            var o = Son;
            if (o.Caliyor) Son = new Sarki { Ad = o.Ad, Sanatci = o.Sanatci, Konum = o.Simdi, Sure = o.Sure };
            return;
        }
        var b = Bekle(sec.TryGetMediaPropertiesAsync());
        var t = sec.GetTimelineProperties();
        var y = new Sarki { Ad = (b.Title ?? "").Trim(), Sanatci = (b.Artist ?? "").Trim(), Caliyor = true };
        y.Sure = t.EndTime - t.StartTime;
        y.Konum = t.Position - t.StartTime;
        if (t.LastUpdatedTime.Year > 2000) y.Olcum = t.LastUpdatedTime.UtcDateTime;
        try { y.Film = Film(sec.SourceAppUserModelId ?? "", b.PlaybackType == Windows.Media.MediaPlaybackType.Video, (b.AlbumTitle ?? "").Trim() != "", y.Sure, Fps.TamEkran()); } catch (Exception e) { Yol.Log("Film: " + e.Message); }
        if (y.Ad.Length == 0) y.Ad = Kurulum.Dil("Bilinmeyen parça", "Unknown track");
        Son = y;
        if (KapakIste) KapakOku(y, b);
    }

    // Film ya da dizi mi? Tarayicilar videoya da "muzik" dedigi icin sure ve tam ekran da ipucudur.
    static readonly string[] MUZIKCI = { "spotify", "itunes", "applemusic", "tidal", "deezer", "zunemusic", "foobar", "aimp", "winamp", "musicbee", "amazonmusic", "qobuz" };
    static readonly string[] IZLETEN = { "chrome", "msedge", "firefox", "opera", "brave", "vivaldi", "vlc", "mpv", "mpc-hc64", "mpc-be64", "PotPlayerMini64" };
    public static bool Film(string kaynak, bool video, bool album, TimeSpan sure, string tamEkran)
    {
        string k = kaynak.ToLowerInvariant();
        foreach (string m in MUZIKCI) if (k.Contains(m)) return false;
        if (video) return true;
        if (album) return false;
        return sure.TotalMinutes >= 20 || Array.Exists(IZLETEN, x => x.Equals(tamEkran, StringComparison.OrdinalIgnoreCase));
    }

    // Album kapagi. Bazi oynaticilar yeni sarkinin kapagini birkac saniye gec verir
    public volatile bool KapakIste;
    public volatile Bitmap Kapak; public DateTime KapakAn = DateTime.MinValue; public string KapakSarki = "";
    string kapakAnahtar = ""; int kapakDeneme; DateTime kapakZaman;
    void KapakOku(Sarki y, GlobalSystemMediaTransportControlsSessionMediaProperties b)
    {
        string a = y.Ad + "|" + y.Sanatci; DateTime an = DateTime.UtcNow;
        if (a != kapakAnahtar) { kapakAnahtar = a; kapakDeneme = 5; kapakZaman = an.AddSeconds(1); }
        if (kapakDeneme == 0 || an < kapakZaman) return;
        kapakDeneme--; kapakZaman = an.AddSeconds(1);
        if (b.Thumbnail == null) return;
        Bitmap k = null;
        try { using (var s = Bekle(b.Thumbnail.OpenReadAsync())) using (var d = new DataReader(s))
              {
                  if (s.Size == 0 || s.Size > 20000000) return;
                  var v = new byte[Bekle(d.LoadAsync((uint)s.Size))]; d.ReadBytes(v);
                  using (var o = new MemoryStream(v)) using (var r = Image.FromStream(o)) k = global::Kapak.Cevir(r);
              } }
        catch (Exception e) { if (kapakDeneme == 0) Yol.Log("Kapak: " + e.Message); return; }
        kapakDeneme = 0;
        if (k != null) { KapakSarki = y.Ad; KapakAn = an; Kapak = k; }
    }

    static bool Caliyor(GlobalSystemMediaTransportControlsSession s)
    {
        var i = s.GetPlaybackInfo();
        return i != null && i.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
    }
}

// ---------------------------------------------------------------- Kulaklik ve batarya (dock'tan HID ile, sadece okuma)
class Kulaklik
{
    public volatile bool Okundu, Bagli, Kabloda;
    public volatile int Pil, YuvaPil;             // 0-8 kademe
    public long SonOlay;                          // dock ya da kulakliktan gelen son olay (UTC tick)
    public volatile int Ses = -1;                 // dock ses seviyesi, yuzde
    public long SesOlay;                          // ses tekerleginin son hareketi (UTC tick)
    static int SesYuzde(byte b) { return (int)Math.Round((56 - Math.Min(56, (int)b)) / 56.0 * 100); }   // 0 = en yuksek, 56 = sessiz
    public volatile int Anc = -1;                 // 0 kapali, 1 dis ses (transparency), 2 acik

    public volatile int Mik = -1;                 // 0 acik, 1 kapali, -1 bilinmiyor (kulaklik bagli degil)
    public Action<bool> MikDegisti = delegate { };

    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)] static extern int CM_Get_Device_Interface_List_SizeW(out uint n, ref Guid g, string id, uint f);
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)] static extern int CM_Get_Device_Interface_ListW(ref Guid g, string id, [Out] char[] b, uint n, uint f);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] public static extern SafeFileHandle CreateFileW(string p, uint a, uint s, IntPtr x, uint c, uint f, IntPtr t);
    const int BOY = 64;

    public static string Bul(string kol)
    {
        var g = new Guid("4d1e55b2-f16f-11cf-88cb-001111000030");
        uint n;
        if (CM_Get_Device_Interface_List_SizeW(out n, ref g, null, 0) != 0 || n < 2) return null;
        var b = new char[n];
        if (CM_Get_Device_Interface_ListW(ref g, null, b, n, 0) != 0) return null;
        foreach (string p in new string(b).Split((char)0))
            if (Regex.IsMatch(p, "vid_1038&pid_12e[05]&mi_04&" + kol, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)) return p;
        return null;
    }

    void SesDegisti(int yeni, string kaynak)
    {
        long an = DateTime.UtcNow.Ticks;
        Ses = yeni;
        if (an - Interlocked.Read(ref SesOlay) > 30000000) Yol.Log("Ses tekerlegi (" + kaynak + "): %" + yeni);
        Interlocked.Exchange(ref SesOlay, an);
        Interlocked.Exchange(ref SonOlay, an);
    }

    // Baglanti koptugunda istisna atar; cagiran dongu yeniden dener
    public void Dinle(Func<bool> dur)
    {
        string yol = Bul("col01"), yol2 = Bul("col02");   // col01: sorgu ve yanit, col02: olaylar (tekerlek, dugmeler)
        if (yol == null) { Okundu = false; throw new Exception("dock bulunamadi"); }
        // Okuma beklerken yazma kilitlenmesin diye iki ayri tutamac
        using (var ho = CreateFileW(yol, 0x80000000, 3, IntPtr.Zero, 3, 0, IntPtr.Zero))
        using (var hy = CreateFileW(yol, 0x40000000, 3, IntPtr.Zero, 3, 0, IntPtr.Zero))
        using (var ho2 = CreateFileW(yol2 ?? yol, 0x80000000, 3, IntPtr.Zero, 3, 0, IntPtr.Zero))
        {
            if (ho.IsInvalid || hy.IsInvalid || ho2.IsInvalid) throw new Exception("dock acilamadi");
            var sor = new AutoResetEvent(true);
            Exception hata = null;
            Action<SafeFileHandle> okuyucu = delegate(SafeFileHandle tutamac)
            {
                try
                {
                    var o = new FileStream(tutamac, FileAccess.Read, 1);
                    var v = new byte[BOY];
                    var gorulen = new HashSet<byte>();
                    while (true)
                    {
                        int n = o.Read(v, 0, BOY);
                        if (n < 16) continue;
                        if (v[0] == 6 && v[1] == 0xb0)
                        {
                            Pil = Math.Min(8, (int)v[6]); YuvaPil = Math.Min(8, (int)v[7]);
                            Kabloda = v[15] == 2; Bagli = v[15] != 1;
                            if (v[10] != Anc) Yol.Log("ANC: " + (v[10] == 2 ? "acik" : v[10] == 1 ? "dis ses" : v[10] == 0 ? "kapali" : "bilinmeyen " + v[10]));
                            Anc = v[10];
                            int mik = v[15] == 1 ? -1 : v[9] == 1 ? 1 : 0;
                            if (mik != Mik) { bool haber = mik >= 0 && Mik >= 0; Mik = mik; if (mik >= 0) Yol.Log("Mikrofon: " + (mik == 1 ? "kapali" : "acik")); if (haber) MikDegisti(mik == 1); }
                            if (!Okundu) Yol.Log("Kulaklik durum=" + v[15] + " pil=" + v[6] + "/8 yuva=" + v[7] + "/8");
                            Okundu = true;
                        }
                        else if (v[0] == 6 && v[1] == 0x20)
                        {
                            int yeni = SesYuzde(v[3]);
                            if (Ses < 0) { Ses = yeni; Yol.Log("Ses: %" + yeni); }
                            else if (yeni != Ses) SesDegisti(yeni, "sorgu");
                        }
                        else if (v[0] == 7 && v[1] == 0x25)
                        {
                            SesDegisti(SesYuzde(v[2]), "olay");
                        }
                        else if (v[0] == 7) { if (gorulen.Add(v[1])) Yol.Log("Olay turu " + v[1].ToString("X2") + ": " + BitConverter.ToString(v, 0, 8)); Interlocked.Exchange(ref SonOlay, DateTime.UtcNow.Ticks); sor.Set(); }   // durum degisti, hemen sor
                    }
                }
                catch (Exception e) { hata = e; sor.Set(); }
            };
            foreach (var h in yol2 == null ? new[] { ho } : new[] { ho, ho2 })
            {
                var tut = h;
                new Thread(delegate() { okuyucu(tut); }) { IsBackground = true }.Start();
            }
            var y = new FileStream(hy, FileAccess.Write, 1);
            var s = new byte[BOY]; s[0] = 6; s[1] = 0xb0;
            var ss = new byte[BOY]; ss[0] = 6; ss[1] = 0x20;

            while (!dur())
            {
                sor.WaitOne(2000);
                if (hata != null) { Okundu = false; throw hata; }
                y.Write(s, 0, BOY); y.Flush();
                Thread.Sleep(50);
                y.Write(ss, 0, BOY); y.Flush();
                Thread.Sleep(150);   // olay yagmurunda (ses tekerlegi) dock'u yorma
            }
        }
    }
}

// ---------------------------------------------------------------- Windows bildirimleri (icerik okunmaz: sadece sayi ve uygulama adi)
class Bildirim
{
    public volatile int Toplam;
    public volatile string Ikon = "";             // taninan en yeni uygulamanin ikonu, yoksa bos
    public DateTime SonYeni = DateTime.MinValue;
    HashSet<uint> eski; bool uyarildi;
    public Action ClaudeGeldi = delegate { };       // yalnizca uygulama adina bakilir, metin okunmaz

    public void Oku()
    {
        var l = UserNotificationListener.Current;
        var izin = l.GetAccessStatus();
        if (izin != UserNotificationListenerAccessStatus.Allowed)
        {
            if (!uyarildi) Yol.Log("Bildirim izni yok: " + izin);
            uyarildi = true; Toplam = 0; Ikon = ""; return;
        }
        var liste = new List<UserNotification>(Muzik.Bekle(l.GetNotificationsAsync(NotificationKinds.Toast)));
        liste.Sort((a, b) => b.CreationTime.CompareTo(a.CreationTime));
        var id = new HashSet<uint>();
        string ikon = ""; bool claude = false;
        foreach (var n in liste)
        {
            id.Add(n.Id);
            bool taze = eski != null && !eski.Contains(n.Id);
            if (ikon.Length > 0 && !taze) continue;
            string ad = "";
            try { ad = n.AppInfo.AppUserModelId + " "; } catch { }
            try { ad += n.AppInfo.DisplayInfo.DisplayName; } catch { }
            string bu = Ikonlar.Bul(ad);
            if (ikon.Length == 0) ikon = bu;
            if (taze && bu == "claude") claude = true;
        }
        if (eski != null) foreach (uint i in id) if (!eski.Contains(i)) { SonYeni = DateTime.UtcNow; break; }
        eski = id; Ikon = ikon; Toplam = liste.Count;
        if (claude) ClaudeGeldi();
    }
}

// ---------------------------------------------------------------- OLED korumasi (bilerek kapatilamaz)
static class Koruma
{
    [StructLayout(LayoutKind.Sequential)] struct LII { public uint boy, zaman; }
    [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref LII l);
    public static volatile bool Kilitli, Uyku;
    public static double TestEk;                  // --test-bosta icin

    // 0: normal, 1: gezinen kucuk saat, 2: tamamen siyah
    public static int Kademe(Ayar a, long sonOlay)
    {
        if (Kilitli || Uyku) return 2;
        var l = new LII { boy = 8 };
        double sn = GetLastInputInfo(ref l) ? unchecked((uint)Environment.TickCount - l.zaman) / 1000.0 : 0;
        sn = Math.Min(sn, (DateTime.UtcNow.Ticks - Interlocked.Read(ref sonOlay)) / 1e7) + TestEk;
        int sade = Math.Max(1, Math.Min(10, a.Sayi("sadelesme_dk", 3)));
        int kara = Math.Max(sade, Math.Min(30, a.Sayi("kararma_dk", 30)));
        return sn >= kara * 60 ? 2 : sn >= sade * 60 ? 1 : 0;
    }
}

static class Ikonlar
{
    public static readonly Dictionary<string, string[]> Cizim = new Dictionary<string, string[]>
    {
        { "whatsapp", new[] { "...#####...", "..#.....#..", ".#..#....#.", "#...#.....#", "#...##....#", "#....##...#", "#.....###.#", ".#.....#.#.", ".##.....#..", ".#.#####...", "##........." } },
        { "slack", new[] { "...##.##...", "...##.##...", ".#########.", ".#########.", "...##.##...", "...##.##...", ".#########.", ".#########.", "...##.##...", "...##.##...", "..........." } },
        { "posta", new[] { "...........", "###########", "##.......##", "#.#.....#.#", "#..#...#..#", "#...#.#...#", "#....#....#", "#.........#", "###########", "...........", "..........." } },
        { "claude", new[] { ".....#.....", ".#...#...#.", "..#..#..#..", "...#.#.#...", "....###....", "###########", "....###....", "...#.#.#...", "..#..#..#..", ".#...#...#.", ".....#....." } },
        { "chrome", new[] { "...#####...", ".##.....##.", ".#########.", "#...###...#", "#..#####..#", "#..#####..#", "#..#####..#", "##..###..##", ".#.#....##.", ".##....##..", "...#####..." } },
        { "telefon", new[] { "..#######..", "..#.....#..", "..#.....#..", "..#.....#..", "..#.....#..", "..#.....#..", "..#.....#..", "..#.....#..", "..#######..", "..###.###..", "..#######.." } },
        { "kalkan", new[] { ".....#.....", "..#######..", ".#########.", ".#######.#.", ".######.##.", ".#.###.###.", ".##.#.####.", "..##.####..", "..#######..", "...#####...", ".....#....." } },
        { "discord", new[] { "...........", "..##...##..", ".#########.", ".#########.", "###..#..###", "###..#..###", "###########", "###########", ".##.....##.", "..#.....#..", "..........." } },
        { "telegram", new[] { "..........#", ".......####", "....#####.#", ".#####..#.#", "####...#.##", "..##.##..#.", "...##....#.", "...#.#..##.", "...##.#.#..", "...#...##..", "........#.." } },
        { "spotify", new[] { "...#####...", ".#########.", ".##.....##.", "###.###.###", "######.####", "###...#.###", "#####.#####", "###...#####", ".#########.", ".#########.", "...#####..." } },
        { "takvim", new[] { "..#.....#..", ".#########.", ".#########.", ".#.......#.", ".#.#.#.#.#.", ".#.......#.", ".#.#.#.#.#.", ".#.......#.", ".#########.", "...........", "..........." } },
    };
    // Uygulama kimligi ya da adindaki ipucu -> ikon. Sira onemli (telefondan gelen WhatsApp gibi).
    static readonly string[] Ipucu = { "whatsapp", "whatsapp", "slack", "slack", "outlook", "posta", "thunderbird", "posta", "mail", "posta", "calendar", "takvim", "takvim", "takvim",
        "claude", "claude", "discord", "discord", "telegram", "telegram", "spotify", "spotify", "defender", "kalkan", "kaspersky", "kalkan", "yourphone", "telefon", "crossdevice", "telefon", "chrome", "chrome" };
    public static string Bul(string ad)
    {
        for (int i = 0; i < Ipucu.Length; i += 2) if (ad.IndexOf(Ipucu[i], StringComparison.OrdinalIgnoreCase) >= 0) return Ipucu[i + 1];
        return "";
    }
}

// Open-Meteo'dan hava durumu. Istekte yalnizca ayarlardaki yaklasik konum gider, uyelik ve anahtar yok.
class Hava
{
    public volatile bool Var, Gece;
    public volatile int Derece, EnAz, EnCok, Kod;
    long alindi;
    public void Unut() { Var = false; }                  // konum degisti
    public void Ornek() { Interlocked.Exchange(ref alindi, DateTime.UtcNow.Ticks); Var = true; }   // onizleme icin
    public bool Taze { get { return Var && DateTime.UtcNow.Ticks - Interlocked.Read(ref alindi) < 20 * 600000000L; } }   // 20 dakikadan eskisi gosterilmez

    static double Al(string s, string ad)
    {
        var m = Regex.Match(s, "\"" + ad + "\":\\[?(-?[0-9.]+)");
        if (!m.Success) throw new Exception("yanitta " + ad + " yok");
        return double.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
    }

    public void Oku(Ayar a)
    {
        string en = a.Metin("hava_enlem", ""), boy = a.Metin("hava_boylam", "");
        if (en.Length == 0 || boy.Length == 0) return;
        ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;   // TLS 1.2
        var q = (HttpWebRequest)WebRequest.Create("https://api.open-meteo.com/v1/forecast?latitude=" + en + "&longitude=" + boy +
            "&current=temperature_2m,weather_code,is_day&daily=temperature_2m_max,temperature_2m_min&timezone=auto&forecast_days=1");
        q.Timeout = 10000;
        string s;
        using (var y = q.GetResponse()) using (var o = new StreamReader(y.GetResponseStream())) s = o.ReadToEnd();
        string simdi = Regex.Match(s, "\"current\":\\{[^}]*\\}").Value, gun = Regex.Match(s, "\"daily\":\\{[^}]*\\}").Value;
        Derece = (int)Math.Round(Al(simdi, "temperature_2m")); Kod = (int)Al(simdi, "weather_code"); Gece = Al(simdi, "is_day") == 0;
        EnCok = (int)Math.Round(Al(gun, "temperature_2m_max")); EnAz = (int)Math.Round(Al(gun, "temperature_2m_min"));
        Interlocked.Exchange(ref alindi, DateTime.UtcNow.Ticks);
        Var = true;
        Yol.Log("Hava: " + Derece + " derece, kod " + Kod + (Gece ? ", gece" : ", gunduz") + ", " + EnAz + "/" + EnCok);
    }
}

class Durum { public Hava Hv; public Sistem Sis; public Sarki Sarki; public Kulaklik Kulak; public Bildirim Bil; public float[] Dalga; public int Fps; public Bitmap Kapak; public Uyari Uy; public Etkinlik Top; public Karne Kar; public Ayna Ayna; }

// ---------------------------------------------------------------- Ekolayzir (bilgisayardan cikan ses; yalnizca anlik olculur, kaydedilmez)
[ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class MMDeviceEnumerator { }
[ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMMDeviceEnumerator { void Bos(); void GetDefaultAudioEndpoint(int akis, int rol, out IMMDevice d); }
[ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMMDevice { void Activate(ref Guid iid, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o); void OpenPropertyStore(); void GetId([MarshalAs(UnmanagedType.LPWStr)] out string id); }
[ComImport, Guid("1CB9AD4C-DBFA-4C32-B178-C2F568A703B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IAudioClient
{
    void Initialize(int mod, uint bayrak, long sure, long donem, IntPtr bicim, IntPtr oturum);
    void GetBufferSize(out uint n); void GetStreamLatency(out long l); void GetCurrentPadding(out uint n);
    [PreserveSig] int IsFormatSupported(int mod, IntPtr b, out IntPtr y);
    void GetMixFormat(out IntPtr b); void GetDevicePeriod(out long a, out long c);
    void Start(); void Stop(); void Reset(); void SetEventHandle(IntPtr h);
    void GetService(ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object o);
}
[ComImport, Guid("C8ADBD64-E71E-48A0-A4DE-185C395CD317"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IAudioCaptureClient
{
    [PreserveSig] int GetBuffer(out IntPtr veri, out uint kare, out uint bayrak, out ulong a, out ulong b);
    void ReleaseBuffer(uint kare);
    [PreserveSig] int GetNextPacketSize(out uint n);
}

class Dalga
{
    public const int N = 2048, BANT = 10;
    public volatile float[] Seviye = new float[BANT];   // 0-1
    public volatile bool Acik;
    readonly float[] halka = new float[N];
    readonly double[] tepe = new double[BANT];
    int yer, kez;

    public Dalga() { for (int b = 0; b < BANT; b++) tepe[b] = -100; }
    public void Ekle(float v) { halka[yer] = v; yer = (yer + 1) % N; }

    // Son 2048 ornegi 60 Hz - 12 kHz arasinda 10 banda boler
    public void Hesapla(int hiz)
    {
        var re = new double[N]; var im = new double[N];
        for (int i = 0; i < N; i++) re[i] = halka[(yer + i) % N] * (0.5 - 0.5 * Math.Cos(2 * Math.PI * i / (N - 1)));
        Fft(re, im);
        var db = new double[BANT]; double enUst = -200;
        for (int b = 0; b < BANT; b++)
        {
            double f0 = 60 * Math.Pow(200, b / (double)BANT), f1 = 60 * Math.Pow(200, (b + 1) / (double)BANT), g = 0;
            int k0 = Math.Max(1, (int)Math.Round(f0 * N / hiz)), k1 = Math.Min(N / 2, Math.Max(k0 + 1, (int)Math.Round(f1 * N / hiz)));
            for (int k = k0; k < k1; k++) g += re[k] * re[k] + im[k] * im[k];
            db[b] = 10 * Math.Log10(g / (N * (double)N) * 16 + 1e-12);
            tepe[b] = Math.Max(db[b], tepe[b] - 0.15);     // kendi kendine ayarlanan duyarlilik: kisik muzikte de oynar
            enUst = Math.Max(enUst, tepe[b]);
        }
        var y = new float[BANT];
        for (int b = 0; b < BANT; b++)
        {
            double ust = Math.Max(-75, Math.Max(tepe[b], enUst - 18));
            double s = Math.Max(0, Math.Min(1, (db[b] - ust + 22) / 22));
            y[b] = (float)Math.Max(s, Seviye[b] - 0.16);   // hizli cikar, yumusak iner
        }
        Seviye = y;
    }

    static void Fft(double[] re, double[] im)
    {
        int n = re.Length;
        for (int i = 1, j = 0; i < n; i++)
        {
            int bit = n >> 1;
            for (; (j & bit) != 0; bit >>= 1) j ^= bit;
            j ^= bit;
            if (i < j) { double a = re[i]; re[i] = re[j]; re[j] = a; }
        }
        for (int len = 2; len <= n; len <<= 1)
        {
            double wr = Math.Cos(2 * Math.PI / len), wi = -Math.Sin(2 * Math.PI / len);
            for (int i = 0; i < n; i += len)
            {
                double cr = 1, ci = 0;
                for (int k = 0; k < len / 2; k++)
                {
                    int u = i + k, v = u + len / 2;
                    double xr = re[v] * cr - im[v] * ci, xi = re[v] * ci + im[v] * cr;
                    re[v] = re[u] - xr; im[v] = im[u] - xi; re[u] += xr; im[u] += xi;
                    double c = cr * wr - ci * wi; ci = cr * wi + ci * wr; cr = c;
                }
            }
        }
    }

    static IMMDevice Varsayilan(IMMDeviceEnumerator e, out string id) { IMMDevice d; e.GetDefaultAudioEndpoint(0, 1, out d); d.GetId(out id); return d; }

    // Muzik calarken varsayilan ses cikisini dinler; muzik durunca ya da cikis degisince birakir
    public void Dinle(Func<bool> gerek)
    {
        if (!gerek()) { Acik = false; return; }
        var sayac = (IMMDeviceEnumerator)(object)new MMDeviceEnumerator();
        string id; object o;
        var aygit = Varsayilan(sayac, out id);
        Guid g = typeof(IAudioClient).GUID;
        aygit.Activate(ref g, 23, IntPtr.Zero, out o);
        var ist = (IAudioClient)o;
        IntPtr b; ist.GetMixFormat(out b);
        int kanal, hiz, bit;
        try
        {
            kanal = Marshal.ReadInt16(b, 2); hiz = Marshal.ReadInt32(b, 4); bit = Marshal.ReadInt16(b, 14);
            int tur = (ushort)Marshal.ReadInt16(b, 0);
            if (bit != 32 || !(tur == 3 || tur == 0xFFFE && Marshal.ReadInt32(b, 24) == 3)) throw new NotSupportedException("ses bicimi desteklenmiyor: " + tur + "/" + bit);
            ist.Initialize(0, 0x20000, 2000000, 0, b, IntPtr.Zero);   // paylasimli, cikisi dinle
        }
        finally { Marshal.FreeCoTaskMem(b); }
        g = typeof(IAudioCaptureClient).GUID;
        ist.GetService(ref g, out o);
        var al = (IAudioCaptureClient)o;
        var ham = new float[0];
        ist.Start();
        Yol.Log("Ekolayzir: dinliyor, " + hiz + " Hz, " + kanal + " kanal");
        try
        {
            var bak = Stopwatch.StartNew(); var son = Stopwatch.StartNew();
            while (gerek())
            {
                Thread.Sleep(30);
                uint n;
                for (; ; )
                {
                    Hata(al.GetNextPacketSize(out n));
                    if (n == 0) break;
                    IntPtr v; uint kare, bayrak; ulong x, z;
                    Hata(al.GetBuffer(out v, out kare, out bayrak, out x, out z));
                    int m = (int)kare * kanal;
                    if (ham.Length < m) ham = new float[m];
                    bool sessiz = (bayrak & 2) != 0;
                    if (!sessiz) Marshal.Copy(v, ham, 0, m);
                    al.ReleaseBuffer(kare);
                    for (int i = 0; i < m; i += kanal) Ekle(sessiz ? 0 : kanal > 1 ? (ham[i] + ham[i + 1]) / 2 : ham[i]);
                    son.Restart();
                }
                if (son.ElapsedMilliseconds > 150) for (int i = 0; i < N / 4; i++) Ekle(0);   // ses kesilince cubuklar iner
                Hesapla(hiz);
                Acik = true;
                if (Muzik.Test != DateTime.MaxValue && ++kez % 30 == 0) Yol.Log("Dalga: " + string.Join(" ", Array.ConvertAll(Seviye, q => ((int)(q * 9)).ToString())));
                if (bak.Elapsed.TotalSeconds > 3) { bak.Restart(); string yeni; Marshal.ReleaseComObject(Varsayilan(sayac, out yeni)); if (yeni != id) break; }
            }
        }
        finally
        {
            Acik = false;
            try { ist.Stop(); } catch { }
            Marshal.ReleaseComObject(al); Marshal.ReleaseComObject(ist); Marshal.ReleaseComObject(aygit); Marshal.ReleaseComObject(sayac);
        }
    }
    static void Hata(int hr) { if (hr < 0) Marshal.ThrowExceptionForHR(hr); }
}

// ---------------------------------------------------------------- FPS (Windows olay kaydindan sayilir, oyuna dokunmaz)
class Fps
{
    const string AD = "DockEkraniFps";
    static readonly Guid DXGI = new Guid("CA11C036-0102-4A2D-A6AD-F03CFED5D3C9"), D3D9 = new Guid("783ACA0A-790E-4D7F-8451-AA850511C6B9"), KRNL = new Guid("802EC45A-1E99-4B83-9920-87C98277BA9D");
    [DllImport("advapi32.dll", CharSet = CharSet.Unicode)] static extern int StartTraceW(out ulong h, string ad, IntPtr p);
    [DllImport("advapi32.dll", CharSet = CharSet.Unicode)] static extern int ControlTraceW(ulong h, string ad, IntPtr p, uint kod);
    [DllImport("advapi32.dll")] static extern int EnableTraceEx2(ulong h, ref Guid g, uint kod, byte seviye, ulong herhangi, ulong hepsi, uint sure, IntPtr par);
    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern ulong OpenTraceW(IntPtr l);
    [DllImport("advapi32.dll")] static extern int ProcessTrace(ulong[] h, uint n, IntPtr a, IntPtr b);
    [DllImport("advapi32.dll")] static extern int CloseTrace(ulong h);
    delegate void Olay(IntPtr kayit);

    Olay geri; ulong oturum, okur; Thread is_;

    static IntPtr Ozellik()
    {
        const int BOY = 120 + 256;
        IntPtr p = Marshal.AllocHGlobal(BOY);
        for (int i = 0; i < BOY; i += 4) Marshal.WriteInt32(p, i, 0);
        Marshal.WriteInt32(p, 0, BOY); Marshal.WriteInt32(p, 40, 1); Marshal.WriteInt32(p, 44, 0x20000);
        Marshal.WriteInt32(p, 48, 64); Marshal.WriteInt32(p, 52, 4); Marshal.WriteInt32(p, 56, 32);
        Marshal.WriteInt32(p, 64, 0x100); Marshal.WriteInt32(p, 68, 1); Marshal.WriteInt32(p, 116, 120);
        return p;
    }

    static int Ac(ulong h, Guid g, ulong anahtar, params ushort[] olaylar)
    {
        IntPtr f = Marshal.AllocHGlobal(4 + olaylar.Length * 2), d = Marshal.AllocHGlobal(16), e = Marshal.AllocHGlobal(48);
        try
        {
            Marshal.WriteByte(f, 0, 1); Marshal.WriteByte(f, 1, 0); Marshal.WriteInt16(f, 2, (short)olaylar.Length);
            for (int i = 0; i < olaylar.Length; i++) Marshal.WriteInt16(f, 4 + i * 2, (short)olaylar[i]);
            Marshal.WriteInt64(d, 0, f.ToInt64()); Marshal.WriteInt32(d, 8, 4 + olaylar.Length * 2); Marshal.WriteInt32(d, 12, unchecked((int)0x80000200));
            for (int i = 0; i < 48; i += 4) Marshal.WriteInt32(e, i, 0);
            Marshal.WriteInt32(e, 0, 2); Marshal.WriteInt64(e, 32, d.ToInt64()); Marshal.WriteInt32(e, 40, 1);
            return EnableTraceEx2(h, ref g, 1, 4, anahtar, 0, 0, e);
        }
        finally { Marshal.FreeHGlobal(f); Marshal.FreeHGlobal(d); Marshal.FreeHGlobal(e); }
    }

    public string Baslat()
    {
        Durdur();
        IntPtr p = Ozellik();
        int r = StartTraceW(out oturum, AD, p); Marshal.FreeHGlobal(p);
        if (r != 0) { oturum = 0; return "oturum acilamadi, kod " + r + (r == 5 ? " (izin yok)" : ""); }
        string s = "dxgi " + Ac(oturum, DXGI, 0x8000000000000002, 42, 55) + ", d3d9 " + Ac(oturum, D3D9, 0x8000000000000002, 1) + ", cekirdek " + Ac(oturum, KRNL, 0x8000001, 184);
        geri = Geldi;
        IntPtr l = Marshal.AllocHGlobal(448), ad = Marshal.StringToHGlobalUni(AD);
        for (int i = 0; i < 448; i += 4) Marshal.WriteInt32(l, i, 0);
        Marshal.WriteIntPtr(l, 8, ad); Marshal.WriteInt32(l, 28, 0x10000100); Marshal.WriteIntPtr(l, 424, Marshal.GetFunctionPointerForDelegate(geri));
        okur = OpenTraceW(l); int hata = Marshal.GetLastWin32Error();
        Marshal.FreeHGlobal(l); Marshal.FreeHGlobal(ad);
        if (okur == ulong.MaxValue) { Durdur(); return "okunamadi, kod " + hata; }
        is_ = new Thread(delegate() { ProcessTrace(new[] { okur }, 1, IntPtr.Zero, IntPtr.Zero); }) { IsBackground = true };
        is_.Start();
        return "tamam: " + s;
    }

    void Geldi(IntPtr k)
    {
        if (Marshal.ReadInt32(k, 12) != hedef) return;
        long an = Marshal.ReadInt64(k, 16);            // 100 ns
        lock (kilit)
        {
            var q = Marshal.ReadInt32(k, 24) == unchecked((int)0x802EC45A) ? cekirdek : kare;
            q.Enqueue(an);
            while (q.Count > 2 && an - q.Peek() > 10000000) q.Dequeue();
        }
    }

    static int Hesap(Queue<long> q)
    {
        if (q.Count < 3) return 0;
        long ilk = q.Peek(), son = 0; foreach (long x in q) son = x;
        if (DateTime.UtcNow.ToFileTimeUtc() - son > 30000000 || son <= ilk) return 0;
        return (int)Math.Round((q.Count - 1) * 1e7 / (son - ilk));
    }

    public volatile int Deger;                       // 0: oyun yok ya da olculemedi
    public static string Test;                       // --test-fps <program>: tam ekran sarti aranmaz
    volatile int hedef; string ad = ""; bool acik, yazildi;
    DateTime sonOyun = DateTime.MinValue, tekrar = DateTime.MinValue;
    readonly object kilit = new object();
    readonly Queue<long> kare = new Queue<long>(), cekirdek = new Queue<long>();

    [StructLayout(LayoutKind.Sequential)] struct RECT { public int l, t, r, b; }
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int n);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out int pid);
    // Tam ekran acilabilen ama oyun olmayanlar
    static readonly HashSet<string> DEGIL = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "explorer", "chrome", "msedge", "firefox", "opera", "brave", "vivaldi", "vlc", "mpv", "mpc-hc64", "PotPlayerMini64", "claude", "Code", "Spotify", "Discord", "slack", "WhatsApp", "POWERPNT", "ApplicationFrameHost", "SearchHost", "StartMenuExperienceHost", "ShellExperienceHost", "LockApp", "ScreenClippingHost", "SnippingTool", "TextInputHost", "steamwebhelper", "steam", "EpicGamesLauncher", "mstsc", "Netflix" };

    // Ekrani tamamen kaplayan ondeki pencerenin programi; yoksa bos
    public static string TamEkran() { string s; TamPencere(out s); return s; }

    // Ondeki pencere cercevesiz ve ekrani tamamen kapliyorsa oyundur
    static int Oyun(out string isim)
    {
        isim = "";
        if (Test != null) { foreach (var p in Process.GetProcessesByName(Test)) if (p.MainWindowHandle != IntPtr.Zero) { isim = Test; return p.Id; } return 0; }
        int pid = TamPencere(out isim); return DEGIL.Contains(isim) ? 0 : pid;
    }
    static int TamPencere(out string isim)
    {
        isim = "";
        IntPtr h = GetForegroundWindow(); RECT r; int pid;
        if (h == IntPtr.Zero || !GetWindowRect(h, out r) || (GetWindowLong(h, -16) & 0xC00000) == 0xC00000) return 0;
        var e = Screen.FromHandle(h).Bounds;
        if (r.l > e.Left || r.t > e.Top || r.r < e.Right || r.b < e.Bottom) return 0;
        GetWindowThreadProcessId(h, out pid);
        try { using (var p = Process.GetProcessById(pid)) isim = p.ProcessName; } catch { return 0; }
        return pid;
    }

    // Saniyede bir cagrilir. Olcum yalnizca oyun varken acik
    public void Olc(bool izinli)
    {
        string isim; int pid = izinli ? Oyun(out isim) : Bos(out isim);
        DateTime an = DateTime.UtcNow;
        KarneTut(pid, an);
        if (pid != 0) sonOyun = an;
        if (pid != hedef) { lock (kilit) { hedef = pid; kare.Clear(); cekirdek.Clear(); } ad = isim; yazildi = false; Deger = 0; }
        if (pid == 0) { if (acik && (an - sonOyun).TotalSeconds > 15) { Durdur(); acik = false; } return; }
        if (!acik)
        {
            if (an < tekrar) return;
            string s = Baslat(); acik = s.StartsWith("tamam");
            if (!acik) { tekrar = an.AddMinutes(10); Yol.Log("FPS: " + s); return; }
        }
        lock (kilit) { int d = Hesap(kare); Deger = Math.Min(999, d > 0 ? d : Hesap(cekirdek)); }
        if (Deger > 0 && !yazildi) { yazildi = true; Yol.Log("FPS: " + ad + " " + Deger); }
    }
    static int Bos(out string s) { s = ""; return 0; }

    // Oyun kapaninca sure ve FPS ozeti. Yalnizca oyunun onde oldugu saniyeler sayilir
    public volatile Karne Son;
    int karnePid; double karneSure; DateTime karneAn; readonly List<int> karneFps = new List<int>();
    void KarneTut(int pid, DateTime an)
    {
        if (karnePid != 0 && pid != karnePid)
        {
            bool bitti = pid != 0;
            if (!bitti) try { using (Process.GetProcessById(karnePid)) { } } catch (ArgumentException) { bitti = true; }
            if (bitti) { Son = KarneYap(karneSure, karneFps) ?? Son; if (karneSure >= 120) Yol.Log("Oyun bitti: " + (int)(karneSure / 60) + " dk"); karnePid = 0; }
        }
        if (pid != 0)
        {
            if (karnePid == 0) { karnePid = pid; karneSure = 0; karneFps.Clear(); }
            else { double g = (an - karneAn).TotalSeconds; if (g < 4) karneSure += g; if (Deger > 0) karneFps.Add(Deger); }
        }
        karneAn = an;
    }
    public static Karne KarneYap(double sure, List<int> f)
    {
        if (sure < 120 || f.Count < 60) return null;                                    // kisa acilip kapananlar ve olculemeyenler
        double t = 0; foreach (int x in f) t += x;
        var s = new List<int>(f); s.Sort();
        return new Karne { Dakika = (int)(sure / 60), Ort = (int)Math.Round(t / f.Count), EnAz = s[s.Count / 100 + 1] };   // en yavas %1 (yukleme ekranlari) atilir
    }

    // Oturum programdan bagimsiz yasar; cokmeden kalan varsa ada gore kapatilir
    public void Durdur()
    {
        IntPtr p = Ozellik(); ControlTraceW(0, AD, p, 1); Marshal.FreeHGlobal(p);
        if (okur != 0 && okur != ulong.MaxValue) CloseTrace(okur);
        okur = 0; oturum = 0;
    }
}

// ---------------------------------------------------------------- Cizim
partial class Cizer
{
    public const int W = 128, H = 64;
    static readonly CultureInfo TR = new CultureInfo(Kurulum.Dil("tr-TR", "en-US"));
    static readonly StringFormat F = new StringFormat(StringFormat.GenericTypographic) { FormatFlags = StringFormatFlags.NoWrap | StringFormatFlags.MeasureTrailingSpaces | StringFormatFlags.NoClip };
    readonly Font saatF = new Font("Bahnschrift", 19, FontStyle.Regular, GraphicsUnit.Pixel);
    readonly Font gezenF = new Font("Bahnschrift", 25, FontStyle.Regular, GraphicsUnit.Pixel);   // ekran koruyucu saati
    readonly Font rakam = new Font("Bahnschrift", 22, FontStyle.Bold, GraphicsUnit.Pixel);
    readonly Font buyuk = new Font("Bahnschrift", 32, FontStyle.Bold, GraphicsUnit.Pixel);
    readonly Font baslik = new Font("Tahoma", 16, FontStyle.Bold, GraphicsUnit.Pixel);
    readonly Font kucuk = new Font("Tahoma", 11, FontStyle.Regular, GraphicsUnit.Pixel);
    readonly Font kucukK = new Font("Tahoma", 11, FontStyle.Bold, GraphicsUnit.Pixel);
    public Ayar A;
    Bitmap logo; bool logoArandi;

    public Cizer(Ayar a) { A = a; }

    // Ust serit (y<23): saat, tarih, durum. Sol sutun (x<14): bildirim. Gerisi icerik.
    // Sag 2 ve alt 2 piksel bos: OLED korumasi goruntuyu bu payin icinde gezdirir.
    const int X1 = 125, Y0 = 26, Y1 = 62;
    static int X0 = 17;                              // bildirim yokken 0: icerik tum genislige yayilir
    static int IW { get { return X1 - X0; } }
    static int ORTA { get { return (X0 + X1) / 2; } }

    static readonly string[] KULAK = { "..#####..", ".#.....#.", "#.......#", "#.......#", "###...###", "###...###", "###...###", ".#.....#." };
    static readonly string[] SIMSEK = { "...#.", "..##.", ".##..", "#####", "..##.", ".##..", ".#..." };
    static readonly string[] ZIL = { "....#....", "...###...", "..#####..", "..#####..", "..#####..", ".#######.", "#########", ".........", "...###..." };

    static readonly string[] ANC = { ".##..#..#..###", "#..#.##.#.#...", "#..#.##.#.#...", "####.#.##.#...", "#..#.#.##.#...", "#..#.#..#.#...", "#..#.#..#..###" };
    static readonly string[] CARPI = { "#...#", ".#.#.", "..#..", ".#.#.", "#...#" };
    static readonly string[] DALGA = { "#...#...#...", ".#...#...#..", ".#...#...#..", ".#...#...#..", "#...#...#..." };

    // Acik: dolu hap. Kapali: yazi ve carpi. Dis ses: bos hapta ses dalgalari
    static void AncCiz(Graphics g, int x, int y, int durum, bool ters)
    {
        if (durum == 2) { Hap(g, x, y, 19, 11, !ters); Simge(g, ANC, x + 3, y + 2, ters ? Brushes.White : Brushes.Black); }
        else if (durum == 1) { Hap(g, x, y, 19, 11, false); Simge(g, DALGA, x + 5, y + 3, Brushes.White); }
        else if (durum == 0) { Simge(g, ANC, x - 1, y + 2, Brushes.White); Simge(g, CARPI, x + 15, y + 3, Brushes.White); }
    }

    // Koseleri yuvarlatilmis kutu
    static void Hap(Graphics g, int x, int y, int w, int h, bool dolu)
    {
        if (dolu)
        {
            g.FillRectangle(Brushes.White, x + 1, y, w - 2, h);
            g.FillRectangle(Brushes.White, x, y + 1, w, h - 2);
            return;
        }
        g.FillRectangle(Brushes.White, x + 1, y, w - 2, 1);
        g.FillRectangle(Brushes.White, x + 1, y + h - 1, w - 2, 1);
        g.FillRectangle(Brushes.White, x, y + 1, 1, h - 2);
        g.FillRectangle(Brushes.White, x + w - 1, y + 1, 1, h - 2);
    }

    // Ince cubuk: bos kisim seyrek noktali, dolu kisim 2 piksel: 3 olsa kaymaya ragmen ortasi hic sonmezdi
    static void Cubuk(Graphics g, int x, int y, int w, double oran, bool topuz)
    {
        int d = (int)Math.Round(w * Math.Max(0, Math.Min(1, oran)));
        for (int i = d + (d & 1); i < w; i += 2) g.FillRectangle(Brushes.White, x + i, y + 1, 1, 1);
        if (d > 0) g.FillRectangle(Brushes.White, x, y, d, 2);
        if (topuz) { int k = Math.Min(w - 3, Math.Max(0, d - 1)); g.FillRectangle(Brushes.White, x + k, y - 2, 3, 7); }
    }

    static void Simge(Graphics g, string[] s, int x, int y, Brush f)
    {
        for (int j = 0; j < s.Length; j++) for (int i = 0; i < s[j].Length; i++)
            if (s[j][i] == '#') g.FillRectangle(f, x + i, y + j, 1, 1);
    }

    static float Gen(Graphics g, string s, Font f) { return g.MeasureString(s, f, 4000, F).Width; }
    static void Yaz(Graphics g, string s, Font f, float x, float y) { g.DrawString(s, f, Brushes.White, (float)Math.Round(x), y, F); }
    static void Orta(Graphics g, string s, Font f, float y) { Yaz(g, s, f, ORTA - Gen(g, s, f) / 2, y); }
    static void Sag(Graphics g, string s, Font f, float x, float y) { Yaz(g, s, f, x - Gen(g, s, f), y); }

    public Bitmap Ciz(Sayfa s, DateTime an, double gecen, Durum d)
    {
        var b = new Bitmap(W, H, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(b))
        {
            g.Clear(Color.Black);
            g.TextRenderingHint = TextRenderingHint.SingleBitPerPixelGridFit;
            X0 = BildirimVar(d.Bil) ? 17 : 0;
            if (s == Sayfa.Kapak && d.Kapak != null) { KapakCiz(g, d.Kapak, an, gecen, d.Sarki); return b; }
            if (s == Sayfa.Ayna && d.Ayna != null && d.Ayna.Nokta != null) { AynaCiz(g, d.Ayna, an, d); return b; }
            bool duz = false;
            if (s == Sayfa.Uyari && d.Uy != null) UyariCiz(g, d.Uy, gecen);
            else if (s == Sayfa.Toplanti && d.Top != null) ToplantiCiz(g, d.Top, an, gecen);
            else if (s == Sayfa.Karne && d.Kar != null) KarneCiz(g, d.Kar);
            else if (s != Sayfa.Logo && s != Sayfa.Muzik && s != Sayfa.Hava) SistemCiz(g, d.Sis, d.Fps, an);
            else if (s == Sayfa.Muzik) duz = MuzikSec(g, gecen, d, an);
            else if (s == Sayfa.Hava) HavaCiz(g, d.Hv);
            else LogoCiz(g, an);
            Baslik(g, an, d, duz);
            BildirimCiz(g, d.Bil, an);
        }
        return b;
    }

    // Dolu kutular 5 dakikada bir ters renge doner, asinma esit dagilir
    static bool Ters(DateTime an) { return an.Minute / 5 % 2 == 1; }

    static readonly string[] MINI_GUNES = { ".....#.....", ".#...#...#.", "....###....", "...#####...", "##.#####.##", "...#####...", "....###....", ".#...#...#.", ".....#....." };
    static readonly string[] MINI_AY = { "....###....", "..###......", ".###.......", ".###.......", ".###.......", ".####....#.", "..########.", "...######..", "..........." };
    static readonly string[] MINI_PARCALI = { ".......###.", "......#####", "...#..#####", "..###..####", ".#####..##.", "########...", "#########..", "#########..", ".#######..." };
    static readonly string[] MINI_BULUT = { "...........", "....###....", "...#####...", "..#######..", ".#########.", "###########", "###########", ".#########.", "..........." };
    static readonly string[] MINI_SIS = { "...........", ".#########.", "...........", "#########..", "...........", "..#########", "...........", ".#########.", "..........." };
    static readonly string[] MINI_YAGMUR = { "....###....", "..#######..", ".#########.", "###########", ".#########.", "...........", "..#..#..#..", ".#..#..#...", "..........." };
    static readonly string[] MINI_KAR = { "....###....", "..#######..", ".#########.", "###########", ".#########.", "...........", "..#...#..#.", "...........", "....#...#.." };
    static readonly string[] MINI_FIRTINA = { "....###....", "..#######..", ".#########.", "###########", ".#########.", ".....##....", "....##.....", ".....##....", "....#......" };

    static string[] MiniHava(int kod, bool gece)
    {
        if (kod <= 1) return gece ? MINI_AY : MINI_GUNES;
        if (kod == 2) return gece ? MINI_BULUT : MINI_PARCALI;
        if (kod == 3) return MINI_BULUT;
        if (kod == 45 || kod == 48) return MINI_SIS;
        if (kod >= 95) return MINI_FIRTINA;
        return kod >= 71 && kod <= 77 || kod == 85 || kod == 86 ? MINI_KAR : MINI_YAGMUR;
    }

    // Kenardan kenara sabit hizla gidip gelen konum. Zamandan hesaplanir, sicrama olmaz
    public static int Suzul(DateTime an, double hiz, int aralik)
    {
        double u = an.Ticks / 1e7 * hiz % (2 * aralik);
        return (int)(u < aralik ? u : 2 * aralik - u);
    }

    // Bosta: kucuk saat ve altinda hava durumu, ekranin her yerinde yavasca suzulur
    public Bitmap BostaCiz(DateTime an, bool siyah, Hava h, KediHal kedi)
    {
        const int BW = 60;                           // hava olmasa da ayni alan: gelip gidince konum sicramaz
        int K = kedi == KediHal.Yok ? 0 : 12, BH = 33 + K;
        var b = new Bitmap(W, H, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(b))
        {
            g.Clear(Color.Black);
            if (siyah) return b;
            g.TextRenderingHint = TextRenderingHint.SingleBitPerPixelGridFit;
            int x = Suzul(an, 3, W - BW), y = Suzul(an, 1.7, H - BH);
            if (K > 0) { KediCiz(g, kedi, an, x, y + 11, BW); y += K; }
            string s = an.ToString("HH:mm");
            Yaz(g, s, gezenF, x + (int)((BW - Gen(g, s, gezenF)) / 2), y - 1);
            if (h == null || !h.Taze) return b;
            string d = h.Derece + "°";
            int hx = x + (int)((BW - 14 - Gen(g, d, kucuk)) / 2);
            Simge(g, MiniHava(h.Kod, h.Gece), hx, y + 24, Brushes.White);
            Yaz(g, d, kucuk, hx + 14, y + 22);
        }
        return b;
    }

    // Dikey mini pil, 8 kademe; sarj olurken siradaki kademe yanip soner
    static void PilCiz(Graphics g, int x, int kademe, bool sarj, DateTime an)
    {
        g.FillRectangle(Brushes.White, x + 2, 10, 2, 1);
        g.DrawRectangle(Pens.White, x, 11, 5, 9);
        if (sarj && kademe < 8 && an.Second % 2 == 0) kademe++;
        if (kademe > 0) g.FillRectangle(Brushes.White, x + 1, 20 - kademe, 4, kademe);
    }

    static readonly string[] HOPARLOR = { "...#", "..##", "####", "####", "####", "..##", "...#" };

    static void Hoparlor(Graphics g, int x, int y, int k)
    {
        for (int j = 0; j < 7; j++) for (int i = 0; i < 4; i++)
            if (HOPARLOR[j][i] == '#') g.FillRectangle(Brushes.White, x + i * k, y + j * k, k, k);
    }

    // Her ekranda sabit: solda saat, sagda tarih ve durum simgeleri
    void Baslik(Graphics g, DateTime an, Durum d, bool duz)
    {
        // OLED: buyuk saat hep ayni pikselleri yakmasin, 30 dakikada bir sag/sol yer degisir
        bool sagda = an.Minute >= 30;
        string saat = an.ToString("HH:mm"), gun = an.ToString("d ddd", TR);
        float w = Gen(g, saat, saatF);
        g.TranslateTransform(sagda ? (int)(X1 + 1 - w) : 0, 0);
        Yaz(g, saat, saatF, 0, -1);
        Yaz(g, gun, kucuk, w / 2 - Gen(g, gun, kucuk) / 2, 12);
        g.ResetTransform();
        g.TranslateTransform(sagda ? -59 : 0, -7);   // simgeler saatle ayni hizada
        DurumCiz(g, an, d, duz);
        g.ResetTransform();
    }

    void DurumCiz(Graphics g, DateTime an, Durum d, bool duz)       // duz: ses seridi muzikle oynamaz
    {
        var k = d.Kulak;
        if (d.Dalga != null && k.Ses >= 0 && !duz) Ekolayzir(g, k.Ses, d.Dalga, 60, 22); else SesSeridi(g, k.Ses, 60, 22);
        if (!k.Okundu) return;
        // Yerler sabit: ANC solda, kulaklik ortada, yedek pil sagda. Kulaklik kapaliyken ANC de kapali gorunur
        AncCiz(g, 60, 10, k.Bagli ? k.Anc : 0, Ters(an));
        Simge(g, k.Bagli && k.Mik == 1 && A.Acik("mikrofon", true) ? Simgeler.MIK_KUCUK : KULAK, 87, 12, Brushes.White);
        if (k.Bagli) PilCiz(g, 98, k.Pil, k.Kabloda, an);
        else Simge(g, CARPI, 98, 13, Brushes.White);
        Simge(g, SIMSEK, 112, 12, Brushes.White);
        PilCiz(g, 119, k.YuvaPil, k.YuvaPil > 0, an);
    }

    // Ince ses gostergesi: hoparlor ve 10 parca. Dolu parca 3 piksel, bos parca tek cizgi
    static void SesSeridi(Graphics g, int ses, int x, int y)
    {
        if (ses < 0) return;
        Hoparlor(g, x, y, 1);
        int dolu = (int)Math.Round(ses / 5.0) * 2;   // yarim parca hassasiyet
        for (int i = 0; i < 10; i++)
        {
            int px = x + 7 + i * 6, d = Math.Max(0, Math.Min(4, dolu - i * 4));
            if (d < 4) g.FillRectangle(Brushes.White, px + d, y + 3, 4 - d, 1);
            if (d > 0) g.FillRectangle(Brushes.White, px, y + 2, d, 3);
        }
    }

    // Muzik calarken ses seridi: 10 cubuk sese gore oynar. Ses seviyesi yine okunur: yalniz seviyeye kadar olanlar oynar, sonrakiler sabit cizgi
    static void Ekolayzir(Graphics g, int ses, float[] v, int x, int y)
    {
        Hoparlor(g, x, y, 1);
        int dolu = (int)Math.Round(ses / 10.0);
        for (int i = 0; i < 10; i++)
        {
            int h = i < dolu ? 2 + (int)Math.Round(v[i] * 5) : 1;   // kisik kisim sabit ince cizgi
            g.FillRectangle(Brushes.White, x + 7 + i * 6, y + 7 - h, 4, h);
        }
    }

    // Bildirim yoksa alan tamamen bos kalir
    bool BildirimVar(Bildirim n) { return n.Toplam > 0 && A.Acik("bildirimler", true); }

    void BildirimCiz(Graphics g, Bildirim n, DateTime an)
    {
        if (!BildirimVar(n)) return;
        double y = (DateTime.UtcNow - n.SonYeni).TotalSeconds;
        bool ters = y < 6 && (int)(y * 2) % 2 == 0;   // yeni bildirimde 6 saniye yanip soner
        if (ters) Hap(g, 0, 28, 13, 13, true);
        var firca = ters ? Brushes.Black : Brushes.White;
        string[] ik;
        if (Ikonlar.Cizim.TryGetValue(n.Ikon, out ik)) Simge(g, ik, 1, 29, firca);
        else Simge(g, ZIL, 2, 31, firca);
        string s = Math.Min(99, n.Toplam).ToString();
        Yaz(g, s, kucuk, 6.5f - Gen(g, s, kucuk) / 2, 42);
    }

    // Bir alanin adi, yazisi ve 0-1 arasi dolulugu
    struct Deger { public string Kod, Ad, Yazi; public double Oran; }
    Deger[] Degerler(Sistem s, int fps)
    {
        var l = new List<string>(Sistem.AlanSec(A));
        if (fps > 0) { if (!l.Remove("ram")) l.RemoveAt(2); l.Insert(0, "fps"); }      // oyunda RAM (yoksa son alan) yerine FPS
        var y = new Deger[3];
        for (int i = 0; i < 3; i++)
        {
            string a = l[i];
            // Sicaklik okunamiyorsa (olcum programi kapandi) alan bos kalmaz, kullanim yuzdesi gorunur
            if (a == "cpu_isi" && s.CpuIsi <= 0 || a == "gpu_isi" && s.GpuIsi <= 0) a = a.Substring(0, 3);
            int v = a == "fps" ? fps : a == "ram" ? s.Ram : a == "cpu_isi" ? s.CpuIsi : a == "gpu_isi" ? s.GpuIsi : a == "cpu" ? s.Cpu : s.Gpu;
            y[i] = new Deger { Kod = a, Ad = a.Substring(0, 3).ToUpperInvariant(), Yazi = v < 0 ? "-" : a.EndsWith("_isi") ? v + "°" : v.ToString(), Oran = Math.Max(0, Math.Min(1, v / (a == "fps" ? s.FpsEnCok : 100.0))) };
        }
        return y;
    }

    // Varsayilan: uc sutun, etiket ve rakam, baska hicbir sey yok. Diger tasarimlar Screens.cs icinde
    void SistemCiz(Graphics g, Sistem s, int fps, DateTime an)
    {
        var d = Degerler(s, fps);
        switch (A.Metin("cpu_tasarim", "rakam").ToLowerInvariant())
        {
            case "cubuk": CubukCiz(g, d, an); break;
            case "gosterge": GostergeCiz(g, d, an); break;
            case "grafik": GrafikCiz(g, d, s, an); break;
            default:            // kalin rakamlar 3 nokta genis: dakikalik 2 noktalik kayma yetmez, 9 dakikada bir 3 nokta daha kayar
                int e = Evre(an) % 4; g.TranslateTransform(e % 2 * 3 - 1, -(e / 2) * 3);
                for (int i = 0; i < 3; i++) Sutun(g, i, d[i].Ad, d[i].Yazi);
                g.ResetTransform(); break;
        }
    }

    void Sutun(Graphics g, int n, string etiket, int yuzde) { Sutun(g, n, etiket, yuzde < 0 ? "-" : yuzde.ToString()); }
    void Sutun(Graphics g, int n, string etiket, string s)
    {
        float orta = X0 + IW * (2 * n + 1) / 6f;
        Yaz(g, etiket, kucuk, orta - Gen(g, etiket, kucuk) / 2, 28);
        Yaz(g, s, rakam, orta - Gen(g, s, rakam) / 2, 41);
    }

    // Solda ikon, ortada derece, sagda gunun en yuksek ve en dusugu
    void HavaCiz(Graphics g, Hava h)
    {
        string d = h.Derece.ToString(), u = h.EnCok + "°", a = h.EnAz + "°";
        float gd = Gen(g, d, buyuk), gk = Math.Max(Gen(g, u, kucuk), Gen(g, a, kucuk)) + 9;
        float bos = (IW - 32 - gd - 6 - gk) / 4, x = X0 + bos;
        HavaSimge(g, (int)x, 29, h.Kod, h.Gece);
        x += 32 + bos;
        Yaz(g, d, buyuk, x, 28);
        g.DrawEllipse(Pens.White, x + gd + 1, 33, 4, 4);
        x += gd + 6 + bos;
        Ucgen(g, (int)x, 36, true); Yaz(g, u, kucuk, x + 9, 31);
        Ucgen(g, (int)x, 50, false); Yaz(g, a, kucuk, x + 9, 45);
    }

    static void Ucgen(Graphics g, int x, int y, bool yukari)
    {
        for (int i = 0; i < 3; i++) g.FillRectangle(Brushes.White, x + 2 - i, yukari ? y + i : y + 2 - i, 1 + i * 2, 1);
    }

    static void Bulut(Graphics g, int x, int y, Brush f)
    {
        g.FillEllipse(f, x, y + 6, 11, 11); g.FillEllipse(f, x + 6, y, 14, 14); g.FillEllipse(f, x + 15, y + 5, 12, 12);
        g.FillRectangle(f, x + 5, y + 10, 16, 7);
    }

    static void Gunes(Graphics g, int x, int y, int cap)
    {
        g.FillEllipse(Brushes.White, x - cap / 2, y - cap / 2, cap, cap);
        for (int i = 0; i < 8; i++)
        {
            double c = Math.Cos(i * Math.PI / 4), s = Math.Sin(i * Math.PI / 4), k = cap / 2 + 3;
            g.DrawLine(Pens.White, (float)Math.Round(x + c * k), (float)Math.Round(y + s * k), (float)Math.Round(x + c * (k + 3)), (float)Math.Round(y + s * (k + 3)));
        }
    }

    static void Ay(Graphics g, int x, int y, int cap)
    {
        g.FillEllipse(Brushes.White, x - cap / 2, y - cap / 2, cap, cap);
        g.FillEllipse(Brushes.Black, x - cap / 2 + cap / 3, y - cap / 2 - cap / 6, cap, cap);
    }

    // 30x30 alan, WMO hava kodlarina gore
    static void HavaSimge(Graphics g, int x, int y, int kod, bool gece)
    {
        if (kod <= 1) { if (gece) Ay(g, x + 15, y + 15, 24); else Gunes(g, x + 15, y + 15, 14); return; }
        if (kod == 2)
        {
            if (gece) Ay(g, x + 21, y + 9, 16); else Gunes(g, x + 20, y + 9, 10);
            Bulut(g, x - 2, y + 11, Brushes.Black); Bulut(g, x, y + 13, Brushes.White); return;
        }
        if (kod == 3) { Bulut(g, x + 1, y + 7, Brushes.White); return; }
        if (kod == 45 || kod == 48) { for (int i = 0; i < 5; i++) g.FillRectangle(Brushes.White, x + (i % 2) * 4, y + 5 + i * 5, 24, 2); return; }
        Bulut(g, x + 1, y + 1, Brushes.White);
        bool kar = kod >= 71 && kod <= 77 || kod == 85 || kod == 86;
        if (kod >= 95) { g.DrawLines(Pens.White, new[] { new System.Drawing.Point(x + 16, y + 19), new System.Drawing.Point(x + 11, y + 24), new System.Drawing.Point(x + 17, y + 24), new System.Drawing.Point(x + 12, y + 29) });
                         g.DrawLines(Pens.White, new[] { new System.Drawing.Point(x + 17, y + 19), new System.Drawing.Point(x + 12, y + 24), new System.Drawing.Point(x + 18, y + 24), new System.Drawing.Point(x + 13, y + 29) }); }
        else if (kar) for (int i = 0; i < 6; i++) g.FillRectangle(Brushes.White, x + 5 + i % 3 * 8 + i / 3 * 4, y + 21 + i / 3 * 5, 2, 2);
        else for (int i = 0; i < 4; i++) g.DrawLine(Pens.White, x + 7 + i * 6, y + 21, x + 4 + i * 6, y + (kod < 60 ? 24 : 28));   // cise kisa, yagmur uzun
    }

    static string Sure(TimeSpan t) { return (int)t.TotalMinutes + ":" + t.Seconds.ToString("00"); }

    void Kayan(Graphics g, string s, Font f, int y, int h, double gecen)
    {
        float w = Gen(g, s, f);
        if (w <= IW) { Orta(g, s, f, y); return; }
        float tur = w + 28;
        float k = (float)((Math.Max(0, gecen - 1.5) * 26) % tur);
        g.SetClip(new Rectangle(X0, y, IW, h));
        Yaz(g, s, f, X0 - k, y);
        Yaz(g, s, f, X0 - k + tur, y);
        g.ResetClip();
    }

    void MuzikCiz(Graphics g, double gecen, Sarki s)
    {
        bool sure = s.Sure.TotalSeconds > 1;
        int kay = sure ? 0 : 3;
        Kayan(g, s.Ad, baslik, 26 + kay, 20, gecen);
        Kayan(g, s.Sanatci, kucuk, 43 + kay, 13, gecen);
        if (sure) Cubuk(g, X0, 58, IW, s.Simdi.TotalSeconds / s.Sure.TotalSeconds, false);
    }

    void LogoCiz(Graphics g, DateTime an)
    {
        if (!logoArandi)
        {
            logoArandi = true;
            string f = Yol.Dosya(A.Metin("logo_dosyasi", "logo.png"));
            if (File.Exists(f)) try { using (var h = new Bitmap(f)) logo = new Bitmap(h); } catch (Exception e) { Yol.Log("Logo acilamadi: " + e.Message); }
        }
        if (logo != null)
        {
            int ih = Y1 - Y0;
            double o = Math.Min((double)IW / logo.Width, (double)ih / logo.Height);
            int w = (int)(logo.Width * o), h = (int)(logo.Height * o);
            g.SetClip(new Rectangle(X0, Y0, IW, ih));
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(logo, X0 + (IW - w) / 2, Y0 + (ih - h) / 2, w, h);
            g.ResetClip();
            return;
        }
        string selam = an.Hour >= 5 && an.Hour < 12 ? Kurulum.Dil("Günaydın", "Good morning") : an.Hour >= 12 && an.Hour < 17 ? Kurulum.Dil("İyi günler", "Good afternoon") : Kurulum.Dil("İyi akşamlar", "Good evening");
        Orta(g, selam, baslik, 25);
        Orta(g, A.Metin("isim", Environment.UserName), kucuk, 44);
    }

    // 1 bit paketleme: satir satir, en anlamli bit solda
    public static byte[] Paketle(Bitmap b, int kaydir, int asagi)
    {
        var r = new byte[W * H / 8];
        var d = b.LockBits(new Rectangle(0, 0, W, H), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        var px = new int[W * H];
        Marshal.Copy(d.Scan0, px, 0, px.Length);
        b.UnlockBits(d);
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                int kx = x - kaydir;
                if (kx < 0 || kx >= W) continue;
                int c = y < asagi ? 0 : px[(y - asagi) * W + kx];
                int par = ((c >> 16) & 255) * 3 + ((c >> 8) & 255) * 6 + (c & 255);
                if (par >= 1280) r[(y * W + x) >> 3] |= (byte)(128 >> (x & 7));
            }
        return r;
    }

    // Sayfa gecisi: baslik ve cubuk sabit kalir, yalnizca icerik asagidan yukari kayar
    public static byte[] Gecis(byte[] eski, byte[] yeni, double p)
    {
        const int Y = 25;
        int X = Math.Max(0, X0 - 1);
        int k = (int)Math.Round((H - Y) * (1 - (1 - p) * (1 - p)));
        var r = (byte[])yeni.Clone();
        for (int y = Y; y < H; y++)
            for (int x = X; x < W; x++)
            {
                int ky = y + k;
                byte[] v = eski;
                if (ky >= H) { ky -= H - Y; v = yeni; }
                bool a = (v[(ky * W + x) >> 3] & (128 >> (x & 7))) != 0;
                int n = (y * W + x) >> 3;
                if (a) r[n] |= (byte)(128 >> (x & 7)); else r[n] &= (byte)~(128 >> (x & 7));
            }
        return r;
    }
}

// ---------------------------------------------------------------- Dock ekranina dogrudan USB (HID) ile yazma
class Dock
{
    [DllImport("hid.dll", SetLastError = true)] static extern bool HidD_SetFeature(SafeFileHandle h, byte[] b, int n);
    [DllImport("kernel32.dll", SetLastError = true)] static extern bool WriteFile(SafeFileHandle h, byte[] b, int n, out int y, IntPtr o);
    public bool Bagli { get { return tut != null; } }
    SafeFileHandle tut; byte[] onceki; DateTime tekrar = DateTime.MinValue; bool uyarildi;

    static SafeFileHandle Ac()
    {
        string yol = Kulaklik.Bul("col01");
        return yol == null ? null : Kulaklik.CreateFileW(yol, 0xC0000000, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
    }

    // Kareyi 64 sutunluk iki parcada yollar. Veri sutun sutun, en dusuk bit ustte.
    static byte[] Parca(byte[] v, int x0)
    {
        var p = new byte[1024];
        p[0] = 6; p[1] = 0x93; p[2] = (byte)x0; p[3] = 0; p[4] = 64; p[5] = 64;
        for (int x = 0; x < 64; x++)
            for (int y = 0; y < 64; y++)
                if ((v[(y * 128 + x0 + x) >> 3] & (128 >> (x & 7))) != 0) p[6 + x * 8 + (y >> 3)] |= (byte)(1 << (y & 7));
        return p;
    }

    static bool YarimAyni(byte[] a, byte[] b, int x0)
    {
        for (int y = 0; y < 64; y++) for (int i = 0; i < 8; i++) if (a[y * 16 + x0 / 8 + i] != b[y * 16 + x0 / 8 + i]) return false;
        return true;
    }

    // tam: degismeyen yarilari da yolla (dock kendi panelini cizmis olabilir)
    public void Kare(byte[] v, bool tam)
    {
        if (tut == null)
        {
            if (DateTime.UtcNow < tekrar) return;
            tut = Ac();
            if (tut == null || tut.IsInvalid) { Hata("dock acilamadi"); return; }
            onceki = null;
        }
        for (int x0 = 0; x0 < 128; x0 += 64)
        {
            if (!tam && onceki != null && YarimAyni(v, onceki, x0)) continue;
            byte[] p = Parca(v, x0);
            bool ok = false;
            for (int d = 0; d < 6 && !ok; d++) { if (d > 0) Thread.Sleep(d * d); ok = HidD_SetFeature(tut, p, p.Length); }
            if (!ok) { Hata("ekrana yazilamadi, kod " + Marshal.GetLastWin32Error()); return; }
        }
        if (onceki == null) Yol.Log("Ekran: dogrudan USB yazma basarili");
        onceki = v; uyarildi = false;
    }

    void Hata(string s)
    {
        if (!uyarildi) Yol.Log("Ekran: " + s);
        uyarildi = true;
        if (tut != null) tut.Dispose();
        tut = null; tekrar = DateTime.UtcNow.AddSeconds(3);
    }

    // Ekrani dock'un kendi paneline geri verir
    public static bool Birak()
    {
        using (var h = Ac())
        {
            if (h == null || h.IsInvalid) return false;
            var b = new byte[64]; b[0] = 6; b[1] = 0x95;
            int y;
            return WriteFile(h, b, 64, out y, IntPtr.Zero);
        }
    }
}

// ---------------------------------------------------------------- Uygulama
// Genel klavye kisayolu: hangi pencere onde olursa olsun calisir
class Kisayol : NativeWindow
{
    [DllImport("user32.dll", SetLastError = true)] static extern bool RegisterHotKey(IntPtr h, int id, uint mod, uint vk);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h, int id);
    readonly Action basildi;
    public Kisayol(Action a) { basildi = a; CreateHandle(new CreateParams()); }

    // Virgulle birden cok tus verilebilir. "*" hem ust siradaki hem sayi takimindaki yildizdir. En az biri alinirsa yeterli.
    int adet;
    public bool Ayarla(string s)
    {
        Temizle();
        bool biri = false;
        foreach (string q in s.Replace("*", "Multiply").Split(',')) biri |= Ekle(q.Trim());
        return biri;
    }

    bool Ekle(string s)
    {
        uint mod = 0x4000; Keys tus = Keys.None;   // 0x4000: basili tutunca tekrarlama
        foreach (string p in s.Split('+'))
        {
            string k = p.Trim().ToLowerInvariant();
            if (k == "ctrl") mod |= 2; else if (k == "shift") mod |= 4; else if (k == "alt") mod |= 1; else if (k == "win") mod |= 8;
            else if (!Enum.TryParse(k, true, out tus)) { Yol.Log("Kisayol anlasilmadi: " + s); return false; }
        }
        bool ok = tus != Keys.None && RegisterHotKey(Handle, ++adet, mod, (uint)tus);
        Yol.Log("Kisayol " + s + ": " + (ok ? "hazir" : "ALINAMADI, kod " + Marshal.GetLastWin32Error()));
        if (tus == Keys.Multiply)
        {
            short y = VkKeyScan('*');                 // klavye duzenine gore ust siradaki yildiz; Shift istiyorsa eklenmez
            if (y > 0 && y >> 8 == 0 && (y & 0xFF) != (int)Keys.Multiply)
            {
                bool ok2 = RegisterHotKey(Handle, ++adet, mod, (uint)(y & 0xFF));
                Yol.Log("Kisayol " + s + " (ust sira): " + (ok2 ? "hazir" : "ALINAMADI, kod " + Marshal.GetLastWin32Error()));
                ok |= ok2;
            }
        }
        return ok;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern short VkKeyScan(char c);
    public void Temizle() { while (adet > 0) UnregisterHotKey(Handle, adet--); }
    public void Birak() { Temizle(); DestroyHandle(); }
    public static Action Kapaniyor;                  // Windows uygulamayi kapatiyor (Store guncellemesi, oturum sonu)
    // Takilan tus (klavye ya da baska bir program saniyede onlarca "basildi" yollayabilir) ekranlari ileri geri attirmasin:
    // 60 ms'den sik gelen basis sayilmaz; 2 saniyede 8 basistan sonra tus 1 saniye susana kadar dinlenmez.
    [DllImport("user32.dll")] static extern int GetMessageTime();
    readonly Queue<int> basislar = new Queue<int>();
    int sonBasis; bool basildiMi, takili;
    public bool Gercek(int ms)
    {
        int ara = basildiMi ? unchecked(ms - sonBasis) : int.MaxValue;
        if (ara < 0) ara = int.MaxValue;
        sonBasis = ms; basildiMi = true;
        if (ara >= 1000) { takili = false; basislar.Clear(); }
        while (basislar.Count > 0 && unchecked(ms - basislar.Peek()) > 2000) basislar.Dequeue();
        basislar.Enqueue(ms);
        if (!takili && basislar.Count > 8) { takili = true; Yol.Log("Kisayol tusu takildi, birakilana kadar dinlenmiyor"); }
        return !takili && ara >= 60;
    }
    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x312 && Gercek(GetMessageTime())) basildi();
        if (m.Msg == 0x16 && m.WParam != IntPtr.Zero && Kapaniyor != null) { var k = Kapaniyor; Kapaniyor = null; k(); }
        base.WndProc(ref m);
    }
}

class Uygulama : ApplicationContext
{
    Ayar ayar = Ayar.Oku();
    Cizer cizer;
    readonly Sistem sistem = new Sistem(Ayar.Oku());
    readonly Muzik muzik = new Muzik();
    readonly Kulaklik kulak = new Kulaklik();
    readonly Bildirim bildirim = new Bildirim();
    readonly Fps fps = new Fps();
    readonly Dalga dalga = new Dalga();
    volatile bool muzikte;                           // muzik caliyor ve ekran normal
    readonly Dock dock = new Dock();
    readonly NotifyIcon tepsi = new NotifyIcon();
    volatile bool dur;
    readonly object kilit = new object();
    Sayfa sayfa = Sayfa.Logo;
    Sayfa? zorla = Sayfa.Logo; DateTime zorlaBitis;
    Thread cizim;
    Kisayol kisayol, havaKisayol, korKisayol;

    void KisayolKur()
    {
        TusKur(kisayol, ayar.Metin("gecis_tusu", "Ctrl+Shift+F9"));
        TusKur(havaKisayol, ayar.Metin("hava_tusu", "Ctrl+Shift+F10"));
        string kt = ayar.Metin("koruyucu_tusu", "2x").Trim();
        ciftBasis = kt.ToLowerInvariant() == "2x";
        korKisayol.Temizle();
        if (!ciftBasis) TusKur(korKisayol, kt);
    }

    void TusKur(Kisayol k, string s)
    {
        if (s.Trim().ToLowerInvariant() == "yok") { k.Temizle(); return; }
        if (!k.Ayarla(s)) tepsi.ShowBalloonTip(5000, Kurulum.Dil("Dock Ekranı", Yol.AD), s + Kurulum.Dil(" kısayolu kullanılamıyor. Ayarlardan başka bir tuş seç.", " is not available as a shortcut. Pick another key in the settings."), ToolTipIcon.Warning);
    }

    void KisayolBirak() { kisayol.Temizle(); havaKisayol.Temizle(); korKisayol.Temizle(); }

    void AyarYukle()
    {
        var y = Ayar.Oku();
        bool yer = y.Metin("hava_enlem", "") + "/" + y.Metin("hava_boylam", "") != ayar.Metin("hava_enlem", "") + "/" + ayar.Metin("hava_boylam", "");
        bool tak = y.Metin("takvim", "") != ayar.Metin("takvim", "");
        Func<string, bool> F = k => y.Metin(k, "") != ayar.Metin(k, "");
        bool tus = F("gecis_tusu") || F("hava_tusu") || F("koruyucu_tusu"), kart = F("ekran_karti") || F("alanlar");
        if (F("mod") || F("ayna_alan")) Yol.Log("Mod: " + y.Metin("mod", "dock") + (y.Metin("ayna_alan", "") == "" ? "" : ", alan " + y.Metin("ayna_alan", "")));
        lock (kilit) { ayar = y; cizer = new Cizer(y); }
        if (kart) sistem.Yukle(y);
        muzik.KapakIste = y.Acik("kapak", true) || y.Metin("muzik_tasarim", "") == "kapak";
        if (tak) { takvim.Unut(); takvimIste = true; }
        if (yer) { hava.Unut(); havaIste = true; }
        if (tus || tusBirakildi) KisayolKur();
        Yol.Log("Ayarlar yuklendi");
    }

    // Ayar paneli ayri bir surec olarak acilir: 24 saat acik duran uygulama pencere kutuphanelerini bellekte tutmaz
    [DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(int pid);
    Process panel; bool tusBirakildi;
    void AyarAc()
    {
        try
        {
            if (panel != null && !panel.HasExited) { AllowSetForegroundWindow(panel.Id); Program.PanelIste.Set(); return; }
            Program.PanelIste.Reset(); Program.PanelKapat.Reset();
            panel = Process.Start(new ProcessStartInfo(Application.ExecutablePath, "--ayar " + Process.GetCurrentProcess().Id) { UseShellExecute = false });
            AllowSetForegroundWindow(panel.Id);
        }
        // Panel hic acilmazsa cikis yolu kapanmasin: ayar dosyasi acilir
        catch (Exception e) { Yol.Log("Ayar paneli: " + e.Message); try { Process.Start("notepad.exe", "\"" + Yol.Dosya(Yol.AYAR) + "\""); } catch { } }
    }
    // Panel ayari dosyaya yazar ve haber verir. Panelde tus secilirken genel kisayollar birakilir, yoksa basilan tus panele ulasmaz
    void PanelDinle()
    {
        if (Program.YukleIste.WaitOne(0)) AyarYukle();
        if (Program.TusBirakIste.WaitOne(0)) { KisayolBirak(); tusBirakildi = true; }
        if (tusBirakildi && (Program.TusKurIste.WaitOne(0) || panel == null || panel.HasExited)) { tusBirakildi = false; KisayolKur(); }
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern int RegisterApplicationRestart(string arg, int bayrak);
    public Uygulama()
    {
        cizer = new Cizer(ayar);
        zorlaBitis = DateTime.UtcNow.AddSeconds(ayar.Sayi("logo_suresi", 4));
        // Panel acikken simgeye tiklamak onu kapatir (ilk sayfa odagi kaybedince kendisi kapanir); hemen yeniden acilmasin
        bool panelVardi = false;
        tepsi.MouseDown += delegate { panelVardi = panel != null && (!panel.HasExited || (DateTime.Now - panel.ExitTime).TotalMilliseconds < 400); };
        tepsi.MouseUp += (o, e) => { if (e.Button == MouseButtons.Left || e.Button == MouseButtons.Right) { if (panelVardi) Program.PanelKapat.Set(); else AyarAc(); } };
        tepsi.Text = Kurulum.Dil("Dock Ekranı", Yol.AD);
        tepsi.Icon = Simge();
        tepsi.Visible = true;
        kisayol = new Kisayol(GeriBasildi);
        havaKisayol = new Kisayol(HavaTusu);
        ikinci.Tick += delegate { ikinci.Stop(); Siradaki(); };
        korKisayol = new Kisayol(KoruyucuGoster);
        KisayolKur();
        // Uykuya gecerken kararir; uyku boyunca ekranda goruntu kalmaz
        Microsoft.Win32.SystemEvents.PowerModeChanged += (o, e) =>
        {
            if (e.Mode == Microsoft.Win32.PowerModes.Suspend) { Koruma.Uyku = true; Thread.Sleep(500); }
            else if (e.Mode == Microsoft.Win32.PowerModes.Resume) Koruma.Uyku = false;
        };
        // --kapat ile duzgun kapanma
        var kapatici = new System.Windows.Forms.Timer { Interval = 300 };
        kapatici.Tick += delegate { if (Program.HavaIste.WaitOne(0)) HavaGoster(); if (Program.GecisIste.WaitOne(0)) GeriBasildi(); if (Program.KoruyucuIste.WaitOne(0)) KoruyucuGoster(); if (Program.KapatIste.WaitOne(0)) { kapatici.Stop(); Kapat(); } else { if (Program.AyarIste.WaitOne(0)) AyarAc(); PanelDinle(); } kapatici.Interval = panel != null && !panel.HasExited ? 50 : 300; };
        kapatici.Start();
        // Bilgisayar kilitlenince ekran hemen kararir
        Microsoft.Win32.SystemEvents.SessionSwitch += (o, e) =>
        {
            if (e.Reason == Microsoft.Win32.SessionSwitchReason.SessionLock) Koruma.Kilitli = true;
            else if (e.Reason == Microsoft.Win32.SessionSwitchReason.SessionUnlock) Koruma.Kilitli = false;
        };
        if (Kurulum.Magaza)
        {
            // Store guncellerken uygulamayla birlikte bekcisi de kapanir: son kare ekranda donup yanmasin diye dock once birakilir
            Kisayol.Kapaniyor = () => { dur = true; cizim.Join(1500); GriVer(null); Yol.Log("Windows kapatiyor, dock " + (Dock.Birak() ? "birakildi" : "BIRAKILAMADI")); fps.Durdur(); tepsi.Visible = false; Environment.Exit(0); };   // hemen cikmazsa guncelleme yarim dakika bekler
            RegisterApplicationRestart("--oturum", 11);              // guncelleme bitince yeniden acil
            try { var iste = UserNotificationListener.Current.RequestAccessAsync(); } catch (Exception e) { Yol.Log("Bildirim izni: " + e.Message); }
        }
        muzik.KapakIste = ayar.Acik("kapak", true) || ayar.Metin("muzik_tasarim", "") == "kapak";
        kulak.MikDegisti = k => { if (ayar.Acik("mikrofon", true)) Uyar(Uyari.Mikrofon(k)); };
        bildirim.ClaudeGeldi = () => { if (ayar.Acik("claude", true)) Uyar(Uyari.Claude()); };
        if (Program.TestOrnek) OrnekGoster();
        Baslat(delegate { PilYokla(); }, 1000, "pil");
        Baslat(delegate { for (int i = 0; i < 600 && !dur && !takvimIste; i++) Thread.Sleep(500); TakvimYokla(); }, 100, "takvim");
        Baslat(delegate { sistem.Olc(); }, 1000, "sistem");
        Baslat(delegate { muzik.Oku(); }, 500, "muzik");
        Baslat(delegate { for (int i = 0; i < 40 && !dur && !havaIste; i++) Thread.Sleep(500); HavaYokla(); }, 100, "hava");
        Baslat(delegate { fps.Olc(ayar.Acik("fps", true) && !dur); }, 1000, "fps");
        Baslat(delegate { dalga.Dinle(() => muzikte && !dur); }, 500, "ekolayzir");
        Baslat(delegate { kulak.Dinle(() => dur); }, 3000, "kulaklik");
        Baslat(delegate { if (ayar.Acik("bildirimler", true) || ayar.Acik("claude", true)) bildirim.Oku(); }, 2000, "bildirim");
        cizim = new Thread(CizimDongusu) { IsBackground = true };
        cizim.Start();
    }

    // 1. basis sistem durumu, 2. basis muzik
    volatile bool sistemAc;
    readonly Hava hava = new Hava();
    DateTime havaElle = DateTime.MinValue;           // menuden istenince bu ana kadar gorunur
    volatile int havaKapali = -1;                    // kisayolla kapatilan saat
    volatile bool havaIste;
    void HavaKapat() { lock (kilit) havaElle = DateTime.MinValue; havaKapali = DateTime.Now.Hour; }
    // Ekran koruyucuyu hemen gosterir: 1. basis acar, 2. basis kapatir. En cok 3 dakika surer; siyah ekranin onune gecmez.
    long korBas, korBitis;
    void KoruyucuGoster()
    {
        long an = DateTime.UtcNow.Ticks;
        bool ac = Interlocked.Read(ref korBitis) <= an;
        Interlocked.Exchange(ref korBas, an);
        Interlocked.Exchange(ref korBitis, ac ? an + 185 * 10000000L : 0);
        Yol.Log("Ekran koruyucu: " + (ac ? "acildi" : "kapandi"));
    }

    // Hava tusu: tek basis hava durumu, 450 ms icinde ikinci basis ekran koruyucu
    bool ciftBasis;
    readonly System.Windows.Forms.Timer ikinci = new System.Windows.Forms.Timer { Interval = 450 };
    void HavaTusu()
    {
        if (!ciftBasis) Siradaki();
        else if (ikinci.Enabled) { ikinci.Stop(); KoruyucuGoster(); }
        else ikinci.Start();
    }

    // ---- Kisa sureli ekranlar
    readonly List<Uyari> uyarilar = new List<Uyari>();
    readonly Takvim takvim = new Takvim(); volatile bool takvimIste = true;
    string toplantiKapali = ""; Karne karneKapali;
    void Uyar(Uyari u)
    {
        lock (kilit) { uyarilar.RemoveAll(x => x.Tur == u.Tur); if (u.Tur == "mikrofon") uyarilar.Insert(0, u); else uyarilar.Add(u); }
        Yol.Log("Uyari: " + u.Tur);
    }
    // Kademe 2'de (siyah ekran) hic cagrilmaz; o sirada gelen uyari iki dakikada eskir
    Uyari SiradakiUyari(DateTime utc)
    {
        while (uyarilar.Count > 0)
        {
            var u = uyarilar[0];
            if (u.Bitis == DateTime.MinValue && (utc - u.Dogus).TotalMinutes < 2) u.Bitis = utc.AddSeconds(u.Saniye);
            if (utc < u.Bitis) return u;
            uyarilar.RemoveAt(0);
        }
        return null;
    }
    // Hava tusu, ekrandaki kisa sureli sayfayi kapatir
    bool KisaKapat()
    {
        if (sayfa == Sayfa.Uyari && uyarilar.Count > 0) { uyarilar.RemoveAt(0); return true; }
        if (sayfa == Sayfa.Toplanti) { var e = takvim.Yakin(DateTime.UtcNow, 5); if (e != null) { toplantiKapali = e.Anahtar; return true; } }
        if (sayfa == Sayfa.Karne) { karneKapali = fps.Son; return true; }
        return false;
    }

    // Her kademede bir kez uyarir; pil degisince ya da sarja takilinca sifirlanir
    int pilUyari = 9, pilSayac;
    void PilYokla()
    {
        if (!kulak.Okundu || !kulak.Bagli) { pilSayac = 0; return; }
        if (kulak.Kabloda || kulak.Pil >= 4) { pilUyari = 9; pilSayac = 0; return; }
        if (!ayar.Acik("pil_uyari", true) || kulak.Pil > 2 || kulak.Pil >= pilUyari) { pilSayac = 0; return; }
        if (++pilSayac < 10 || Koruma.Kademe(ayar, Interlocked.Read(ref kulak.SonOlay)) == 2) return;    // baglanirken bir an 0 okunabilir
        pilUyari = kulak.Pil; pilSayac = 0; Uyar(Uyari.Pil(kulak.YuvaPil));
    }

    void TakvimYokla()
    {
        string a = ayar.Metin("takvim", "");
        if (a == "") { takvimIste = false; return; }
        if (Koruma.Kademe(ayar, Interlocked.Read(ref kulak.SonOlay)) == 2) { takvimIste = true; Thread.Sleep(3000); return; }   // ekran siyahken internete cikilmaz, acilinca hemen alinir
        takvimIste = false; takvim.Oku(a);
    }

    void OrnekGoster()
    {
        takvim.Ornek(new Etkinlik { Ad = Kurulum.Dil("Örnek toplantı", "Sample meeting"), Bas = DateTime.UtcNow.AddSeconds(35) });
        foreach (var u in new[] { Uyari.Pil(8), Uyari.Mikrofon(true), Uyari.Claude() }) { u.Saniye = 4; Uyar(u); }
    }

    double cpuOrt;
    KediHal KediDurumu(DateTime an)
    {
        if (!ayar.Acik("kedi", true)) return KediHal.Yok;
        if (muzik.Son.Caliyor && !muzik.Son.Film) return KediHal.Dans;
        if (cpuOrt >= 75) return KediHal.Ter;
        return an.Hour >= 23 || an.Hour < 7 ? KediHal.Uyku : KediHal.Yuru;
    }

    // Muzik calarken her basista sirayla: hava durumu, CPU, muzik. Muzik yokken hava durumunu acip kapatir.
    void Siradaki()
    {
        lock (kilit)
        {
            if (KisaKapat()) return;
            if (anaSayfa != Sayfa.Muzik) { HavaGoster(); return; }
            Interlocked.Exchange(ref korBitis, 0);
            if (sayfa == Sayfa.Hava || DateTime.UtcNow < havaElle) { havaElle = DateTime.MinValue; sistemAc = true; }
            else if (sistemAc) sistemAc = false;
            else { havaElle = DateTime.UtcNow.AddSeconds(60); havaIste = !hava.Taze; }
            Yol.Log("Sira: " + (sistemAc ? "sistem" : DateTime.UtcNow < havaElle ? "hava" : "muzik"));
        }
    }

    void HavaGoster()
    {
        Interlocked.Exchange(ref korBitis, 0);
        if (sayfa == Sayfa.Hava) { HavaKapat(); return; }   // ikinci basis kapatir
        lock (kilit) havaElle = DateTime.UtcNow.AddSeconds(60); havaIste = !hava.Taze;
    }

    // Saat basina 3 dakika kala bir kez alinir; olmazsa 20 saniyede bir yeniden denenir. Ekran kararmissa internete cikilmaz.
    void HavaYokla()
    {
        DateTime an = DateTime.Now;
        if (an.Minute == 1) havaKapali = -1;
        bool vakit = (an.Minute >= 57 && an.Hour != 23 || an.Minute == 0) && Koruma.Kademe(ayar, Interlocked.Read(ref kulak.SonOlay)) == 0 && ayar.Acik("hava", true);
        if (!hava.Taze && (vakit || havaIste)) { havaIste = false; hava.Oku(ayar); }
    }

    void GeriBasildi()
    {
        if (sayfa == Sayfa.Hava) { HavaKapat(); return; }
        Interlocked.Exchange(ref korBitis, 0);
        sistemAc = !sistemAc; Yol.Log("Gecis: " + (sistemAc ? "sistem" : "ana sayfa")); }

    void Baslat(Action i, int ms, string ad)
    {
        var t = new Thread(delegate()
        {
            string son = "";
            while (!dur)
            {
                try { i(); son = ""; }
                catch (Exception e) { if (e.Message != son) Yol.Log(ad + ": " + e.Message); son = e.Message; }
                Thread.Sleep(ms);
            }
        });
        t.IsBackground = true;
        t.Start();
    }

    public static Icon Simge()
    {
        using (var k = Assembly.GetExecutingAssembly().GetManifestResourceStream("icon.ico")) return new Icon(k, SystemInformation.SmallIconSize);
    }

    DateTime muzikSon = DateTime.MinValue;
    Sayfa anaSayfa = Sayfa.Sistem;

    // Akilli gecis kurallari
    string sonParca = "";
    Sayfa Sec(DateTime an, DateTime utc, Uyari uyari, Etkinlik top, bool topOne)
    {
        var calan = muzik.Son; bool muzikVar = calan.Caliyor && !(calan.Film && ayar.Acik("film_ayir", true));
        if (muzikVar && calan.Ad != sonParca)
        {
            // Sarki degisince hava ya da CPU acik kalmaz, muzik ekrani gelir
            if (sonParca != "" && (sistemAc || utc < havaElle)) { sistemAc = false; havaElle = DateTime.MinValue; Yol.Log("Sarki degisti, muzik ekrani"); }
            sonParca = calan.Ad;
        }
        if (zorla != null)
        {
            if (utc < zorlaBitis) return zorla.Value;
            zorla = null;
        }
        if (muzikVar) muzikSon = utc;
        if (uyari != null) return Sayfa.Uyari;
        if (top != null && (topOne || fps.Deger == 0)) return Sayfa.Toplanti;    // oyunda yalnizca ilk ve son saniyelerde
        var kr = fps.Son;
        if (kr != null && kr != karneKapali && fps.Deger == 0 && (utc - kr.An).TotalSeconds < 20 && ayar.Acik("oyun_karnesi", true)) return Sayfa.Karne;
        bool calar = !aynaVar && ayar.Acik("muzik", true) && (utc - muzikSon).TotalSeconds < ayar.Sayi("muzik_bekleme", 5);
        Sayfa ana = aynaVar ? Sayfa.Ayna : calar ? Sayfa.Muzik : Sayfa.Sistem;
        if (ana != anaSayfa) { anaSayfa = ana; sistemAc = false; }   // durum degisince secim sifirlanir
        // Saat basi 1 dakika CPU ekraninin yerine hava durumu. Muzik calarken ve karartilmis ekranda devreye girmez.
        if (hava.Taze && (utc < havaElle || an.Minute == 0 && an.Hour != havaKapali && ana == Sayfa.Sistem)) return Sayfa.Hava;
        if (ana == Sayfa.Muzik && !sistemAc && calan.Caliyor && muzik.Kapak != null && muzik.KapakSarki == calan.Ad && (utc - muzik.KapakAn).TotalSeconds < 6 && ayar.Acik("kapak", true)) return Sayfa.Kapak;
        return sistemAc ? Sayfa.Sistem : ana;
    }

    // Ayna modu: ana sayfa muzik ya da CPU yerine ekranda secilen alandir. Alan yoksa ya da goruntu alinamiyorsa dock modu gibi calisir.
    readonly Ayna ayna = new Ayna(); bool aynaVar, aynaHata; readonly Stopwatch aynaSaat = Stopwatch.StartNew(); long aynaSira;
    void AynaAl(int kad)
    {
        var aday = Ortak.Aday();                                  // panelde alan cizilirken dock sonucu hemen gosterir
        var alan = !aday.IsEmpty ? aday : ayar.Metin("mod", "dock").ToLowerInvariant() == "ayna" ? Ayna.Oku(ayar.Metin("ayna_alan", "")) : Rectangle.Empty;
        if (alan.IsEmpty) { aynaVar = false; return; }
        if (kad > 0 && aynaVar && !ayna.Donuk) return;            // ekran koruyucuda ekrana bakilmaz
        if (kad == 2) return;
        // Buyuk alani kucultmek islemciyi yorar: ne kadar surduyse sonraki kare o kadar seyrek alinir (saniyede yaklasik 5-15 kare; akicida sinir yok, 60'a kadar)
        if (aynaVar && aynaSaat.ElapsedMilliseconds < aynaSira) return;
        long basla = aynaSaat.ElapsedMilliseconds;
        string stil = ayar.Metin("ayna_stil", "resim").ToLowerInvariant(); ayna.Net = stil == "net"; ayna.Gri = stil == "gri";
        aynaVar = ayna.Al(alan, stil == "yazi");
        aynaSira = aynaSaat.ElapsedMilliseconds + (akici ? 0 : Math.Min(300, (aynaSaat.ElapsedMilliseconds - basla) * 4));
        if (aynaVar == aynaHata) { aynaHata = !aynaVar; Yol.Log("Ayna: " + (aynaVar ? "goruntu geldi" : "goruntu alinamiyor, dock modu")); }
    }

    [DllImport("winmm.dll")] static extern uint timeBeginPeriod(uint ms);
    [DllImport("winmm.dll")] static extern uint timeEndPeriod(uint ms);
    bool inceAdim; bool akici { get { return ayar.Metin("ayna_hiz", "normal").ToLowerInvariant() == "akici"; } }

    // ---- Gri ton: dock noktalari yalnizca yanik ya da sonuk olur. Dort hal saniyede 140 kez degisince goz aradaki tonlari gorur.
    // Dock'un ekrani saniyede yaklasik 108 kez tazelenir; kamerayla olculen hizlar icinde en az 140 titredi.
    [DllImport("kernel32.dll", EntryPoint = "CreateWaitableTimerExW")] static extern IntPtr ZamanlayiciAc(IntPtr a, IntPtr ad, uint tur, uint izin);
    [DllImport("kernel32.dll", EntryPoint = "SetWaitableTimer")] static extern bool ZamanlayiciKur(IntPtr h, ref long sure, int d, IntPtr f, IntPtr p, bool u);
    [DllImport("kernel32.dll")] static extern uint WaitForSingleObject(IntPtr h, uint ms);
    readonly object dockKilit = new object(); readonly AutoResetEvent griVar = new AutoResetEvent(false);
    volatile byte[][] griKare; long griZaman; Thread griIs;
    // true: gri ton az once kapandi
    bool GriVer(byte[][] k)
    {
        bool bitti = k == null && griKare != null; Interlocked.Exchange(ref griZaman, DateTime.UtcNow.Ticks); griKare = k;
        if (k == null) { if (bitti) lock (dockKilit) { } return bitti; }
        if (griIs == null) { griIs = new Thread(GriDongusu) { IsBackground = true, Priority = ThreadPriority.AboveNormal }; griIs.Start(); }
        griVar.Set(); return false;
    }
    void GriDongusu()
    {
        IntPtr z = ZamanlayiciAc(IntPtr.Zero, IntPtr.Zero, 2, 0x1F0003);       // eski Windows'ta yok; o zaman Sleep kullanilir
        var sw = Stopwatch.StartNew(); double sira = 0; int n = 0; long tam = 0;
        while (!dur)
        {
            // Cizim takilirsa ayni goruntu ekranda donup kalmasin diye 2 saniyeden eski kare yollanmaz
            if (griKare == null || DateTime.UtcNow.Ticks - Interlocked.Read(ref griZaman) > 20000000) { griVar.WaitOne(500); sira = sw.Elapsed.TotalMilliseconds; tam = 0; continue; }
            try
            {
                lock (dockKilit)
                {
                    var k = griKare; if (k == null) continue;
                    bool hepsi = sw.ElapsedMilliseconds - tam > 2000 || tam == 0; if (hepsi) tam = Math.Max(1, sw.ElapsedMilliseconds);
                    dock.Kare(k[n++ & 3], hepsi);
                }
            }
            catch (Exception e) { Yol.Log("gri: " + e.Message); Thread.Sleep(1000); }
            sira += 1000.0 / 140; double kalan = sira - sw.Elapsed.TotalMilliseconds; if (kalan < -20) sira = sw.Elapsed.TotalMilliseconds;
            if (kalan <= 0) continue;
            long s = -(long)(kalan * 10000); if (z == IntPtr.Zero || !ZamanlayiciKur(z, ref s, 0, IntPtr.Zero, IntPtr.Zero, false)) Thread.Sleep((int)Math.Ceiling(kalan)); else WaitForSingleObject(z, 50);
        }
    }

    void CizimDongusu()
    {
        byte[] ekran = new byte[1024], eski = null;
        DateTime bas = DateTime.UtcNow, gonderim = DateTime.MinValue, gecis = DateTime.MinValue;
        string parca = "";
        int kademe = -1;
        while (!dur)
        {
            var sw = Stopwatch.StartNew();
            try
            {
                DateTime an = DateTime.Now, utc = DateTime.UtcNow;
                byte[] yeni; byte[][] gri = null;
                bool dockta;
                lock (kilit)
                {
                    int kad = Koruma.Kademe(ayar, Interlocked.Read(ref kulak.SonOlay));
                    if (Interlocked.Read(ref kulak.SesOlay) > Interlocked.Read(ref korBas)) Interlocked.Exchange(ref korBitis, 0);   // tekerlek cevrilince dock'un ses ekranina yer ac
                    if (kad == 0 && utc.Ticks < Interlocked.Read(ref korBitis)) kad = 1;
                    AynaAl(kad);
                    if (kad == 0 && aynaVar && ayna.Donuk && Ortak.Aday().IsEmpty) kad = 1;     // OLED: 10 dakikadir hic degismeyen goruntu yerine gezen saat
                    // Uyari ve toplanti, gezen saatin yerine birkac saniye gecebilir. Siyah ekrani hicbir sey acamaz.
                    var uyari = kad < 2 ? SiradakiUyari(utc) : null;
                    var top = kad < 2 ? takvim.Yakin(utc, 5) : null;
                    if (top != null && top.Anahtar == toplantiKapali) top = null;
                    double kalan = top == null ? 0 : (top.Bas - utc).TotalSeconds; bool topOne = top != null && (kalan > 285 || kalan < 30);
                    if (kad == 1 && (uyari != null || topOne)) kad = 0;
                    cpuOrt += (Math.Max(0, sistem.Cpu) - cpuOrt) * .04;
                    Sayfa s = Sec(an, utc, uyari, top, topOne);
                    var sr = muzik.Son;
                    if (s != sayfa && (s == Sayfa.Hava || sayfa == Sayfa.Hava)) Yol.Log("Hava ekrani: " + (s == Sayfa.Hava ? "acildi" : "kapandi"));
                    if (s != sayfa && (Program.TestOrnek || Muzik.Test != DateTime.MaxValue)) Yol.Log("Sayfa: " + s);
                    if (s != sayfa) { eski = s == Sayfa.Kapak || sayfa == Sayfa.Kapak || s == Sayfa.Ayna || sayfa == Sayfa.Ayna ? null : ekran; sayfa = s; bas = utc; gecis = utc; }
                    if (s == Sayfa.Muzik && sr.Ad + sr.Sanatci != parca) { parca = sr.Ad + sr.Sanatci; bas = utc; }
                    // Piksel yanmasina karsi goruntu her dakika 1 piksel kayar
                    int kay = an.Minute % 3, asagi = an.Minute / 3 % 3;   // 9 konum, dakikada bir
                    muzikte = kad == 0 && muzik.Son.Caliyor && anaSayfa == Sayfa.Muzik && (ayar.Acik("ekolayzir", true) || ayar.Metin("muzik_tasarim", "") == "dalga");
                    sistem.Fps = fps.Deger;
                    // Ses degisince dock kendi ses ekranini gosterir; ustune yazmak titretiyor. O sirada ekran dock'un.
                    // Kararma kademelerinde uygulanmaz: OLED korumasi her zaman once gelir.
                    dockta = kad == 0 && utc.Ticks - Interlocked.Read(ref kulak.SesOlay) < 25000000;
                    if (kad > 0) { eski = null; kay = 0; asagi = 0; }
                    var du = new Durum { Hv = hava, Sis = sistem, Sarki = sr, Kulak = kulak, Bil = bildirim, Fps = fps.Deger, Kapak = muzik.KapakSarki == sr.Ad ? muzik.Kapak : null, Uy = uyari, Top = top, Kar = fps.Son, Ayna = ayna, Dalga = dalga.Acik && kad == 0 ? dalga.Seviye : null };
                    using (var b = kad > 0 ? cizer.BostaCiz(an, kad == 2, ayar.Acik("hava", true) ? hava : null, KediDurumu(an)) : cizer.Ciz(s, an, (utc - bas).TotalSeconds, du)) yeni = Cizer.Paketle(b, kay, asagi);
                    // Gri ton: ayni goruntunun dort hali; GriDongusu bunlari hizla sirayla yollar
                    if (s == Sayfa.Ayna && kad == 0 && !dockta && ayna.Faz != null)
                    {
                        gri = new byte[4][]; gri[0] = yeni; var ilk = ayna.Nokta;
                        for (int i = 1; i < 4; i++) { ayna.Nokta = ayna.Faz[i]; using (var b = cizer.Ciz(s, an, (utc - bas).TotalSeconds, du)) gri[i] = Cizer.Paketle(b, kay, asagi); }
                        ayna.Nokta = ilk;
                    }
                    if (kad != kademe)
                    {
                        int yanan = 0;
                        foreach (byte q in yeni) for (int i = 0; i < 8; i++) yanan += (q >> i) & 1;
                        Yol.Log("Koruma: " + new[] { "normal", "gezinen saat", "siyah" }[kad] + ", yanan piksel " + yanan + "/8192");
                        kademe = kad;
                        if (kad == 1 && !hava.Taze && ayar.Acik("hava", true)) havaIste = true;   // ekran koruyucu icin guncel bilgi
                    }
                }
                double p = (utc - gecis).TotalSeconds / 0.5;
                if (eski != null && p < 1) yeni = Cizer.Gecis(eski, yeni, p); else eski = null;
                bool ayni = true;
                for (int i = 0; i < yeni.Length && ayni; i++) ayni = yeni[i] == ekran[i];
                if (dockta) { GriVer(null); gonderim = DateTime.MinValue; Thread.Sleep(50); continue; }   // bitince tam kare yazilir
                bool tam = (utc - gonderim).TotalSeconds > 2;
                if (GriVer(gri)) tam = true;                         // gri ton yeni bitti
                if (gri == null && (!ayni || tam)) lock (dockKilit) dock.Kare(yeni, tam);
                Ortak.Yaz(yeni, dock.Bagli);
                if (tam) gonderim = utc;
                ekran = yeni;
            }
            catch (Exception e) { GriVer(null); Yol.Log("cizim: " + e.Message); Thread.Sleep(1000); }
            // Akicida Windows'un 15 ms'lik uyku adimi kabadir; ince adim yalnizca o sirada acik
            bool ince = sayfa == Sayfa.Ayna && kademe == 0 && akici;
            if (ince != inceAdim) { inceAdim = ince; if (ince) timeBeginPeriod(1); else timeEndPeriod(1); }
            Thread.Sleep((int)Math.Max(ince ? 2 : 10, (ince ? 16 : dalga.Acik || sayfa == Sayfa.Ayna ? 60 : 100) - sw.ElapsedMilliseconds));
        }
    }

    void Kapat()
    {
        dur = true;
        kisayol.Birak(); havaKisayol.Birak(); korKisayol.Birak();
        cizim.Join(4000); GriVer(null);
        fps.Durdur();
        Dock.Birak();
        tepsi.Visible = false;
        ExitThread();
    }
}

// ---------------------------------------------------------------- Kurulum (exe tek basina yeter)
static class Kurulum
{
    const string GOREV = "Dock Ekrani", BASLIK = Yol.AD, RUN = @"Software\Microsoft\Windows\CurrentVersion\Run";
    public static readonly string Hedef = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "ArctisOledDashboard");
    // Tasinir (portable) surum kurulmaz: bulundugu klasorde calisir, ayarlarini orada tutar, yuklu uygulamalara yazilmaz
    // Magaza (Store) surumunu Windows kurar, gunceller ve kaldirir; baslangici da paketin kendi gorevidir
#if STORE
    public static readonly bool Tasinir = true, Magaza = true;
#elif PORTABLE
    public static readonly bool Tasinir = true, Magaza = false;
#else
    public static readonly bool Tasinir = false, Magaza = false;
#endif
    static Windows.ApplicationModel.StartupTask Gorev() { return Muzik.Bekle(Windows.ApplicationModel.StartupTask.GetAsync("ArctisOledDashboard")); }
    static bool GorevAcik { get { var d = Gorev().State; return d == Windows.ApplicationModel.StartupTaskState.Enabled || d == Windows.ApplicationModel.StartupTaskState.EnabledByPolicy; } }
    static readonly bool TR = (Environment.GetEnvironmentVariable("DOCK_DIL") ?? CultureInfo.CurrentUICulture.TwoLetterISOLanguageName) == "tr";
    public static string Dil(string tr, string en) { return TR ? tr : en; }

    static bool Ayni(string a, string b) { return string.Equals(Path.GetFullPath(a).TrimEnd('\\'), Path.GetFullPath(b).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase); }
    // Yaninda ayar dosyasi olmayan ve kurulu yerinde durmayan exe: yeni indirilmis demektir
    public static bool Gerekli { get { return !Tasinir && !Ayni(Yol.Klasor, Hedef) && !File.Exists(Yol.Dosya(Yol.AYAR)); } }

    public static void AyarYaz(string klasor)
    {
        string f = Path.Combine(klasor, Yol.AYAR);
        if (File.Exists(f)) return;                                // kullanicinin ayarlarina dokunma
        using (var k = Assembly.GetExecutingAssembly().GetManifestResourceStream(Yol.AYAR))
        using (var c = new FileStream(f, FileMode.CreateNew)) k.CopyTo(c);
    }

    // 1.1.0'a kadar klasor DockEkrani, dosyalar DockEkran.exe ve ayarlar.ini idi. Ayarlar ve logo yeni klasore tasinir.
    // Eski klasorden yalnizca uygulamanin kendi dosyalari silinir; icinde baska bir sey varsa klasor kalir.
    static void EskiAyarTasi(string eski, string hedef)
    {
        foreach (var x in new[] { new[] { "ayarlar.ini", Yol.AYAR }, new[] { "logo.png", "logo.png" } })
        {
            string a = Path.Combine(eski, x[0]), b = Path.Combine(hedef, x[1]);
            if (File.Exists(a) && !File.Exists(b)) File.Copy(a, b);
        }
    }
    static void EskiSil(string eski)
    {
        if (!File.Exists(Path.Combine(eski, "DockEkran.exe"))) return;
        try
        {
            foreach (string ad in new[] { "DockEkran.exe", "ayarlar.ini", "logo.png", "dock.log" })
                for (int i = 0; ; i++)                             // kapanmakta olan bekci exe'yi kisa sure kilitler
                    try { File.Delete(Path.Combine(eski, ad)); break; }
                    catch (Exception) { if (i > 40) throw; Thread.Sleep(250); }
            if (Directory.GetFileSystemEntries(eski).Length == 0) Directory.Delete(eski);
        }
        catch (Exception e) { Yol.Log("Eski klasor: " + e.Message); }
    }

    static int Calistir(string exe, string arg)
    {
        using (var p = Process.Start(new ProcessStartInfo(exe, arg) { UseShellExecute = false, CreateNoWindow = true }))
            return p.WaitForExit(20000) ? p.ExitCode : -1;
    }
    static string Sistem32(string ad) { return Path.Combine(Environment.SystemDirectory, ad); }

    // Gorev Zamanlayici: baslangic klasorundeki programlar gibi sirada beklemez, oturum acilinca hemen baslar
    static bool GorevKur(string exe, string klasor)
    {
        string sid = WindowsIdentity.GetCurrent().User.Value, f = Path.Combine(Path.GetTempPath(), "ArctisOledDashboard-task.xml");
        string xml = "<?xml version=\"1.0\" encoding=\"UTF-16\"?><Task version=\"1.2\" xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\">" +
            "<Triggers><LogonTrigger><UserId>" + sid + "</UserId></LogonTrigger></Triggers>" +
            "<Principals><Principal id=\"A\"><UserId>" + sid + "</UserId><LogonType>InteractiveToken</LogonType><RunLevel>LeastPrivilege</RunLevel></Principal></Principals>" +
            "<Settings><MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy><DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries><StopIfGoingOnBatteries>false</StopIfGoingOnBatteries><ExecutionTimeLimit>PT0S</ExecutionTimeLimit><Priority>5</Priority></Settings>" +
            "<Actions Context=\"A\"><Exec><Command>" + SecurityElement.Escape(exe) + "</Command><Arguments>--oturum</Arguments><WorkingDirectory>" + SecurityElement.Escape(klasor) + "</WorkingDirectory></Exec></Actions></Task>";
        try { File.WriteAllText(f, xml, Encoding.Unicode); return Calistir(Sistem32("schtasks.exe"), "/Create /F /TN \"" + GOREV + "\" /XML \"" + f + "\"") == 0; }
        catch { return false; }
        finally { try { File.Delete(f); } catch { } }
    }

    // Windows acilinca baslat. Run kaydi, uygulamayi Windows'un Baslangic listesinde gosterir ama sirasi dakikalarca gelmeyebilir;
    // gorev ise hemen baslatir. Ikisi de --oturum ile acar: once gelen calisir, digeri sessizce kapanir. Listeden kapatilirsa ikisi de baslatmaz.
    const string ONAY = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
    static object KayitOku(string yol, string ad) { using (var k = Registry.CurrentUser.OpenSubKey(yol)) return k == null ? null : k.GetValue(ad); }
    static void KayitSil(string yol, string ad) { using (var k = Registry.CurrentUser.OpenSubKey(yol, true)) if (k != null) k.DeleteValue(ad, false); }
    public static bool ListedenKapali { get { try { var b = KayitOku(ONAY, BASLIK) as byte[]; return b != null && b.Length > 0 && (b[0] & 1) == 1; } catch { return false; } } }
    public static bool Baslangic { get { try { if (Magaza) return GorevAcik; var k = KayitOku(RUN, BASLIK) as string; return k != null && !ListedenKapali && (!Tasinir || k.IndexOf(Application.ExecutablePath, StringComparison.OrdinalIgnoreCase) >= 0); } catch { return false; } } }

    // secimiKoru: guncellemede Windows listesinden kapatilmis baslangici yeniden acma
    public static bool BaslangicAyarla(bool ac, string exe, string klasor, bool secimiKoru)
    {
        if (Magaza)
        {
            try { var t = Gorev(); if (ac) Muzik.Bekle(t.RequestEnableAsync()); else t.Disable(); } catch (Exception e) { Yol.Log("Baslangic: " + e.Message); }
            Yol.Log("Windows acilinca baslat: " + (Baslangic ? "acik" : "kapali"));
            return Baslangic == ac;                                             // Gorev Yoneticisi'nden kapatildiysa uygulama acamaz
        }
        bool gorev = ac && GorevKur(exe, klasor);
        if (!ac) Calistir(Sistem32("schtasks.exe"), "/Delete /F /TN \"" + GOREV + "\"");
        KayitSil(RUN, GOREV);                                                   // ilk surumun kaydi
        if (ac) using (var k = Registry.CurrentUser.CreateSubKey(RUN)) k.SetValue(BASLIK, "\"" + exe + "\" --oturum"); else KayitSil(RUN, BASLIK);
        if (!secimiKoru) KayitSil(ONAY, BASLIK);
        Yol.Log("Windows acilinca baslat: " + (!ac ? "kapali" : ListedenKapali ? "Windows listesinden kapatilmis" : gorev ? "acik" : "acik, gorev kurulamadi"));
        return Baslangic == ac;
    }

    static string EskiKisayol { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), "Dock Ekrani.lnk"); } }

    // Baslat menusu: uygulama acikken tiklaninca ayarlar acilir
    static string BaslatKisayol { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), BASLIK + ".lnk"); } }
    static void BaslatEkle(string exe, string klasor)
    {
        try
        {
            Type t = Type.GetTypeFromProgID("WScript.Shell");
            object k = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, Activator.CreateInstance(t), new object[] { BaslatKisayol });
            Action<string, string> Y = (ad, d) => k.GetType().InvokeMember(ad, BindingFlags.SetProperty, null, k, new object[] { d });
            Y("TargetPath", exe); Y("WorkingDirectory", klasor); Y("Description", BASLIK);
            k.GetType().InvokeMember("Save", BindingFlags.InvokeMethod, null, k, null);
        }
        catch (Exception e) { Yol.Log("Baslat menusu: " + e.Message); }
    }

    // Windows Ayarlar > Uygulamalar > Yuklu uygulamalar
    const string LISTE = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\ArctisOledDashboard";
    static void ListeyeYaz(string exe, string klasor)
    {
        using (var k = Registry.CurrentUser.CreateSubKey(LISTE))
        {
            k.SetValue("DisplayName", BASLIK); k.SetValue("DisplayVersion", Assembly.GetExecutingAssembly().GetName().Version.ToString(3)); k.SetValue("Publisher", "Kodpen");
            k.SetValue("DisplayIcon", exe); k.SetValue("InstallLocation", klasor); k.SetValue("InstallDate", DateTime.Now.ToString("yyyyMMdd", CultureInfo.InvariantCulture));
            k.SetValue("EstimatedSize", (int)Math.Max(1, new FileInfo(exe).Length / 1024)); k.SetValue("URLInfoAbout", "https://github.com/erdaltyy/arctis-oled-dashboard");
            k.SetValue("UninstallString", "\"" + exe + "\" --kaldir"); k.SetValue("QuietUninstallString", "\"" + exe + "\" --kaldir --sessiz");
            k.SetValue("NoModify", 1); k.SetValue("NoRepair", 1);
        }
    }

    public static int Kur(bool sessiz, string hedef)
    {
        string exe = Path.Combine(hedef, "ArctisOledDashboard.exe"), eski = Path.Combine(Path.GetDirectoryName(hedef.TrimEnd('\\')) ?? hedef, "DockEkrani"); bool var = File.Exists(exe) || File.Exists(Path.Combine(eski, "DockEkran.exe"));
        if (!sessiz && MessageBox.Show(var
            ? Dil("Dock Ekranı zaten kurulu. Bu sürümle güncellensin mi?\n\nAyarların korunur.", "The dashboard is already installed. Update it to this version?\n\nYour settings are kept.")
            : Dil("Dock Ekranı kurulsun mu?\n\nKullanıcı klasörüne kurulur ve oturum açınca kendiliğinden başlar. Yönetici izni gerekmez.\n\nGereken: USB ile bağlı Arctis Nova Pro Wireless dock.", "Install the dashboard?\n\nIt is installed to your user folder and starts when you sign in. No administrator rights needed.\n\nRequires an Arctis Nova Pro Wireless base station connected by USB."),
            BASLIK, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return 2;
        try
        {
            if (!Program.Bos()) Program.KapatIste.Set();
            Directory.CreateDirectory(hedef);
            // Calisan kopya ve bekcisi kapanana kadar dosya kilitlidir
            if (!Ayni(Application.ExecutablePath, exe))
                for (int i = 0; ; i++)
                    try { File.Copy(Application.ExecutablePath, exe, true); break; }
                    catch (IOException) { if (i > 60) throw; Thread.Sleep(250); }
            for (int i = 0; i < 40 && !Program.Bos(); i++) Thread.Sleep(250);
            Program.KapatIste.Reset();
            EskiAyarTasi(eski, hedef);
            AyarYaz(hedef);
            BaslangicAyarla(Ayar.Oku(Path.Combine(hedef, Yol.AYAR)).Acik("baslangic", true), exe, hedef, true);   // kullanici kapattiysa guncelleme yeniden acmaz
            if (File.Exists(EskiKisayol)) File.Delete(EskiKisayol);
            BaslatEkle(exe, hedef);
            ListeyeYaz(exe, hedef);
            EskiSil(eski);
            Process.Start(new ProcessStartInfo(exe) { UseShellExecute = false, WorkingDirectory = hedef });
        }
        catch (Exception e)
        {
            if (!sessiz) MessageBox.Show(Dil("Kurulamadı: ", "Installation failed: ") + e.Message, BASLIK, MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }
        if (!sessiz) MessageBox.Show(Dil("Hazır. Ekran birkaç saniye içinde dock'ta görünür.\n\nAyarlar: saatin yanındaki simgeye tıkla ya da Başlat menüsünde Arctis yaz. Simge görünmüyorsa saatin yanındaki ^ okuna bas.\nKaldırma: simgeye sağ tıkla.\nİndirdiğin dosyayı silebilirsin.", "Done. The screen appears on the base station in a few seconds.\n\nSettings: click the icon next to the clock, or type Arctis in the Start menu. If you do not see the icon, click the ^ arrow next to the clock.\nUninstall: right-click the icon.\nYou can delete the file you downloaded."), BASLIK, MessageBoxButtons.OK, MessageBoxIcon.Information);
        return 0;
    }

    // Baslangictan cikarir. Klasoru silmez: icinde kullanicinin ayarlari ve logosu olabilir
    public static bool Kaldir(bool sessiz)
    {
        if (!sessiz && MessageBox.Show(Dil("Dock Ekranı kaldırılsın mı?\n\nUygulama kapanır, bir daha kendiliğinden başlamaz ve dock kendi ekranına döner.", "Uninstall the dashboard?\n\nIt closes, no longer starts by itself, and the base station returns to its own screen."), BASLIK, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return false;
        try
        {
            BaslangicAyarla(false, "", "", false);
            if (File.Exists(EskiKisayol)) File.Delete(EskiKisayol);
            if (File.Exists(BaslatKisayol)) File.Delete(BaslatKisayol);
            Registry.CurrentUser.DeleteSubKeyTree(LISTE, false);
        }
        catch (Exception e) { Yol.Log("Kaldirma: " + e.Message); }
        if (!sessiz)
        {
            MessageBox.Show(Dil("Kaldırıldı. Şimdi açılacak klasörü silebilirsin.", "Uninstalled. You can now delete the folder that opens."), BASLIK, MessageBoxButtons.OK, MessageBoxIcon.Information);
            try { Process.Start("explorer.exe", "\"" + Yol.Klasor.TrimEnd('\\') + "\""); } catch { }
        }
        return true;
    }

    // ---- FPS izni: Performans Gunlugu Kullanicilari grubu
    static readonly SecurityIdentifier GRUP = new SecurityIdentifier("S-1-5-32-559");
    [DllImport("netapi32.dll", CharSet = CharSet.Unicode)] static extern int NetLocalGroupAddMembers(string sunucu, string grup, int seviye, ref IntPtr sid, int adet);
    public static bool FpsIzni { get { try { return WindowsIdentity.GetCurrent().Groups.Contains(GRUP); } catch { return true; } } }

    static string GrupAdi { get { string ad = GRUP.Translate(typeof(NTAccount)).Value; return ad.Substring(ad.IndexOf('\\') + 1); } }
    // Store paketi kendini yonetici olarak acamaz, ayni isi Windows'un net komutu yapar
    static ProcessStartInfo IzinKomutu { get {
        return Magaza ? new ProcessStartInfo(Sistem32("net.exe"), "localgroup \"" + GrupAdi + "\" \"" + WindowsIdentity.GetCurrent().Name + "\" /add") { UseShellExecute = true, Verb = "runas", WindowStyle = ProcessWindowStyle.Hidden }
                      : new ProcessStartInfo(Application.ExecutablePath, "--fps-izni " + WindowsIdentity.GetCurrent().User.Value) { UseShellExecute = true, Verb = "runas" }; } }

    // Yonetici olarak acilan kopya calistirir. 0: eklendi, 1378: zaten uye
    public static int GrubaEkle(string sid)
    {
        byte[] b; try { var s = new SecurityIdentifier(sid); b = new byte[s.BinaryLength]; s.GetBinaryForm(b, 0); } catch { return 87; }
        string ad = GrupAdi;
        IntPtr p = Marshal.AllocHGlobal(b.Length);
        try { Marshal.Copy(b, 0, p, b.Length); int k = NetLocalGroupAddMembers(null, ad, 0, ref p, 1); return k == 1378 ? 0 : k; }
        finally { Marshal.FreeHGlobal(p); }
    }

    public static void FpsIzniIste()
    {
        if (MessageBox.Show(Dil("Oyunda FPS görmek için hesabının Windows'un \"Performans Günlüğü Kullanıcıları\" grubuna eklenmesi gerekir.\n\nBu izin kalıcıdır ve hesabındaki bütün programlar için geçerlidir: sistemin performans kayıtlarını okuyabilirler. Oyunlara dokunulmaz.\n\nEklensin mi? Windows yönetici onayı isteyecek.", "To show FPS in games, your account has to be added to the Windows group \"Performance Log Users\".\n\nThis is permanent and applies to every program under your account: they can read the system's performance records. Games are not touched.\n\nAdd it? Windows will ask for administrator approval."), BASLIK, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        int kod = -1;
        try { using (var p = Process.Start(IzinKomutu)) { p.WaitForExit(); kod = p.ExitCode; } }
        catch (System.ComponentModel.Win32Exception) { return; }     // onay verilmedi
        Yol.Log("FPS izni: kod " + kod);
        MessageBox.Show(kod == 0 ? Dil("İzin eklendi. Oturumu kapatıp açınca geçerli olur.", "Permission added. It takes effect after you sign out and back in.") : Dil("İzin eklenemedi, kod ", "Could not add the permission, code ") + kod, BASLIK, MessageBoxButtons.OK, kod == 0 ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
    }
}

static class Program
{
    public static readonly EventWaitHandle KapatIste = new EventWaitHandle(false, EventResetMode.AutoReset, "DockEkraniKapat");

    public static readonly EventWaitHandle HavaIste = new EventWaitHandle(false, EventResetMode.AutoReset, "DockEkraniHava");
    public static readonly EventWaitHandle AyarIste = new EventWaitHandle(false, EventResetMode.AutoReset, "DockEkraniAyar");
    public static readonly EventWaitHandle KoruyucuIste = new EventWaitHandle(false, EventResetMode.AutoReset, "DockEkraniKoruyucu");
    // Ayar paneli ile uygulama arasinda
    public static readonly EventWaitHandle PanelIste = new EventWaitHandle(false, EventResetMode.AutoReset, "DockEkraniPanel"), PanelKapat = new EventWaitHandle(false, EventResetMode.AutoReset, "DockEkraniPanelKapat"), YukleIste = new EventWaitHandle(false, EventResetMode.AutoReset, "DockEkraniYukle"), GecisIste = new EventWaitHandle(false, EventResetMode.AutoReset, "DockEkraniGecis"),
        TusBirakIste = new EventWaitHandle(false, EventResetMode.AutoReset, "DockEkraniTusBirak"), TusKurIste = new EventWaitHandle(false, EventResetMode.AutoReset, "DockEkraniTusKur");

    // Bekci: uygulama nasil kapanirsa kapansin son kare ekranda takili kalmaz. Cokme ise uygulamayi yeniden baslatir,
    // cunku dock'un kendi paneli hic degismiyor ve OLED'i yakabilir. Duzgun kapanis (Cikis, --kapat) kodu 0'dir, o zaman baslatmaz.
    static void Bekci(int pid, int tekrar)
    {
        int kod = 0;
        var omur = Stopwatch.StartNew();
        try { using (var p = Process.GetProcessById(pid)) { var tut = p.Handle; p.WaitForExit(); kod = p.ExitCode; } } catch (Exception e) { Yol.Log("Bekci: " + e.Message); }
        Thread.Sleep(300);
        if (!Bos()) return;
        Yol.Log("Bekci: ekran dock paneline " + (Dock.Birak() ? "geri verildi" : "geri VERILEMEDI"));
        if (kod == 0 || kod == 0x40010004) return;    // 0x40010004: Windows oturumu kapaniyor
        new Fps().Durdur();                           // cokmeden kalan olcum oturumu
        tekrar = omur.Elapsed.TotalMinutes > 10 ? 1 : tekrar + 1;
        int bekle = tekrar <= 3 ? 2 : 60;             // art arda cokuyorsa bilgisayari yormadan dakikada bir dene
        Yol.Log("Bekci: uygulama coktu (kod " + kod + "), " + bekle + " saniye sonra yeniden baslatiliyor");
        Thread.Sleep(bekle * 1000);
        if (Bos()) Process.Start(new ProcessStartInfo(Application.ExecutablePath, "--tekrar " + tekrar) { UseShellExecute = false });
    }

    public static bool TestOrnek;                 // --test-ornek: uyari ekranlarini dock'ta sirayla gosterir
    [DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(int pid);
    public static bool Bos()
    {
        bool yeni;
        using (new Mutex(false, "DockEkraniTek", out yeni)) return yeni;
    }

    [STAThread]
    static int Main(string[] a)
    {
        if (a.Length > 0 && a[0] == "--oturum" && Kurulum.ListedenKapali) return 0;
        if (a.Length > 1 && a[0] == "--fps-izni") return Kurulum.GrubaEkle(a[1]);
        if (!Kurulum.Tasinir && a.Length > 0 && a[0] == "--kaldir") { Application.EnableVisualStyles(); if (Kurulum.Kaldir(Array.IndexOf(a, "--sessiz") > 0)) KapatIste.Set(); return 0; }
        if (!Kurulum.Tasinir && a.Length > 0 && a[0] == "--kur" || a.Length == 0 && Kurulum.Gerekli)
        {
            Application.EnableVisualStyles();
            int h = Array.IndexOf(a, "--hedef");
            return Kurulum.Kur(Array.IndexOf(a, "--sessiz") > 0, h > 0 && h + 1 < a.Length ? Path.GetFullPath(a[h + 1]) : Kurulum.Hedef);
        }
        if (a.Length > 1 && a[0] == "--onizleme") { Onizle(a[1]); return 0; }
        if (a.Length > 2 && a[0] == "--bekci") { Bekci(int.Parse(a[1]), int.Parse(a[2])); return 0; }
        if (a.Length > 1 && a[0] == "--ayar") { if (a.Length > 2) Panel.Goruntu = a[2]; Panel.Calistir(int.Parse(a[1])); return 0; }
        if (a.Length > 0 && a[0] == "--hava") { HavaIste.Set(); return 0; }
        if (a.Length > 0 && a[0] == "--koruyucu") { KoruyucuIste.Set(); return 0; }
        if (a.Length > 0 && a[0] == "--kapat") { KapatIste.Set(); return 0; }
        int tekrar = a.Length > 1 && a[0] == "--tekrar" ? int.Parse(a[1]) : 0;
        if (a.Length > 1 && a[0] == "--test-fps") Fps.Test = a[1];
        if (a.Length > 0 && a[0] == "--test-muzik") Muzik.Test = DateTime.UtcNow;
        if (a.Length > 0 && a[0] == "--test-cok") new Thread(() => { Thread.Sleep(3000); throw new Exception("deneme cokmesi"); }) { IsBackground = true }.Start();
        if (Array.IndexOf(a, "--test-ornek") >= 0) TestOrnek = true;
        if (a.Length > 1 && a[0] == "--test-bosta") Koruma.TestEk = int.Parse(a[1]);
        bool yeni;
        using (var mx = new Mutex(true, "DockEkraniTek", out yeni))
        {
            if (!yeni) { if (a.Length == 0) { AllowSetForegroundWindow(-1); AyarIste.Set(); } return 0; }   // zaten acikken yeniden calistirilirsa ayarlar acilir
            KapatIste.Reset(); AyarIste.Reset();
            if (Kurulum.Magaza && !File.Exists(Yol.Dosya(Yol.AYAR))) AyarIste.Set();     // Store'dan ilk acilis: ayarlar acilir ki uygulamanin nerede oldugu belli olsun
            try { Kurulum.AyarYaz(Yol.Klasor); } catch (Exception e) { Yol.Log("Ayar dosyasi yazilamadi: " + e.Message); }
            Process.Start(new ProcessStartInfo(Application.ExecutablePath, "--bekci " + Process.GetCurrentProcess().Id + " " + tekrar) { UseShellExecute = false });
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);   // hata penceresinde takilmasin, bekci yeniden baslatsin
            AppDomain.CurrentDomain.UnhandledException += (o, e) => { Yol.Log("COKTU: " + e.ExceptionObject); Environment.Exit(1); };
            Application.EnableVisualStyles();
            Application.Run(new Uygulama());
        }
        return 0;
    }

    public static Bitmap OrnekKapak()
    {
        var b = new Bitmap(256, 256);
        using (var g = Graphics.FromImage(b))
        {
            using (var f = new LinearGradientBrush(new Rectangle(0, 0, 256, 256), Color.FromArgb(10, 10, 25), Color.FromArgb(235, 180, 140), 90f)) g.FillRectangle(f, 0, 0, 256, 256);
            g.FillEllipse(Brushes.White, 84, 52, 100, 100);
            using (var f = new SolidBrush(Color.FromArgb(70, 60, 80))) g.FillPolygon(f, new[] { new System.Drawing.Point(-40, 256), new System.Drawing.Point(70, 150), new System.Drawing.Point(180, 256) });
            g.FillPolygon(Brushes.Black, new[] { new System.Drawing.Point(90, 256), new System.Drawing.Point(190, 170), new System.Drawing.Point(300, 256) });
        }
        return b;
    }

    // Tanitim resmi icin ayna modu ornegi: 0 video, 1 kare harita, 2 yazi seridi
    static Ayna OrnekAyna(int tur)
    {
        var z = tur == 0 ? new System.Drawing.Size(640, 320) : tur == 1 ? new System.Drawing.Size(300, 300) : new System.Drawing.Size(420, 90); var k = Ayna.Sigdir(z);
        using (var b = new Bitmap(z.Width, z.Height)) using (var kucuk = new Bitmap(k.Width, k.Height))
        {
            using (var g = Graphics.FromImage(b)) using (var yol = new Pen(Color.White, 16)) using (var f = new Font("Segoe UI", 64, FontStyle.Bold, GraphicsUnit.Pixel))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAlias;
                if (tur == 0) using (var o = OrnekKapak()) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.DrawImage(o, new Rectangle(0, 0, 640, 320), new Rectangle(0, 30, 256, 180), GraphicsUnit.Pixel); }
                else if (tur == 1)
                {
                    g.Clear(Color.FromArgb(60, 62, 66)); g.DrawBezier(yol, 60, 310, 60, 160, 230, 200, 230, -10); yol.Width = 7; yol.Color = Color.FromArgb(170, 170, 170);
                    g.DrawLine(yol, -10, 90, 310, 60); g.DrawLine(yol, 150, 310, 310, 200); g.FillEllipse(Brushes.Black, 113, 153, 50, 50); g.FillEllipse(Brushes.White, 122, 162, 32, 32);
                }
                else { g.Clear(Color.FromArgb(18, 18, 20)); g.DrawString("03:18  72%", f, Brushes.White, 4, 0); }
            }
            using (var g = Graphics.FromImage(kucuk)) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.DrawImage(b, 0, 0, k.Width, k.Height); }
            var gri = new byte[k.Width * k.Height]; for (int i = 0; i < gri.Length; i++) gri[i] = (byte)(kucuk.GetPixel(i % k.Width, i / k.Width).GetBrightness() * 255);
            var a = new Ayna(); a.Isle(gri, k, tur == 2, new DateTime(2026, 12, 27)); return a;
        }
    }

    // Sayfalari dock'a gondermeden buyutulmus PNG olarak kaydeder
    static void Onizle(string cikti)
    {
        try
        {
            var c = new Cizer(Ayar.Oku());
            var s = new Sistem(Ayar.Oku()); Thread.Sleep(1000); s.Olc();
            var m = new Muzik();
            try { m.Oku(); Yol.Log("Medya okundu, caliyor=" + m.Son.Caliyor); } catch (Exception e) { Yol.Log("Medya: " + e); }
            Yol.Log(string.Format("Olcum cpu={0} ram={1} gpu={2}", s.Cpu, s.Ram, s.Gpu));
            s.Cpu = 42; s.Ram = 58; s.Gpu = 87;   // onizleme icin ornek degerler
            var kisa = new Sarki { Ad = Kurulum.Dil("Örnek Şarkı", "Sample Song"), Sanatci = Kurulum.Dil("Örnek Sanatçı", "Sample Artist"), Caliyor = true, Konum = TimeSpan.FromSeconds(83), Sure = TimeSpan.FromSeconds(225) };
            DateTime an = new DateTime(2026, 12, 27, 20, 48, 36);
            var acik = new Kulaklik { Okundu = true, Bagli = true, Pil = 6, YuvaPil = 3, Anc = 2, Ses = 72 };
            var ancsiz = new Kulaklik { Okundu = true, Bagli = true, Pil = 6, YuvaPil = 3, Anc = 0, Ses = 0 };
            var b0 = new Bildirim();
            var b3 = new Bildirim { Toplam = 3, Ikon = "whatsapp" };
            Func<Sarki, Kulaklik, Bildirim, Durum> D = (x, y, z) => new Durum { Sis = s, Sarki = x, Kulak = y, Bil = z, Fps = x.Caliyor ? 144 : 0, Dalga = x.Caliyor ? new[] { .9f, 1f, .6f, .75f, .4f, .55f, .8f, .5f, .3f, .15f } : null };
            var bp = new Bildirim { Toplam = 1, Ikon = "" };
            DateTime a2 = an.AddMinutes(-20);
            Func<int, int, bool, Kulaklik, Bildirim, Bitmap> H = delegate(int kod, int der, bool gece, Kulaklik ku, Bildirim bi)
            { return c.Ciz(Sayfa.Hava, a2, 0, new Durum { Hv = new Hava { Derece = der, Kod = kod, Gece = gece, EnAz = der - 4, EnCok = der + 3 }, Sis = s, Kulak = ku, Bil = bi }); };
            Func<double, int, int, bool, KediHal, Bitmap> B = delegate(double sn, int kod, int der, bool gece, KediHal kh) { var h = new Hava { Derece = der, Kod = kod, Gece = gece }; h.Ornek(); return c.BostaCiz(an.AddSeconds(sn), false, h, kh); };
            var azPil = new Kulaklik { Okundu = true, Bagli = true, Pil = 2, YuvaPil = 8, Anc = 2, Ses = 72 };
            var sessiz = new Kulaklik { Okundu = true, Bagli = true, Pil = 6, YuvaPil = 3, Anc = 2, Ses = 72, Mik = 1 };
            Bitmap kap; using (var o = OrnekKapak()) kap = Kapak.Cevir(o);
            var kisaAd = new Sarki { Ad = Kurulum.Dil("Şarkı", "Song"), Sanatci = Kurulum.Dil("Sanatçı", "Artist"), Caliyor = true };
            var et = new Etkinlik { Ad = Kurulum.Dil("Haftalık toplantı", "Weekly meeting"), Bas = a2.ToUniversalTime().AddSeconds(272) };
            Func<Sayfa, Uyari, Kulaklik, Bildirim, Bitmap> K = (sy, uy, ku, bi) => c.Ciz(sy, a2, 0, new Durum { Sis = s, Sarki = kisaAd, Kulak = ku, Bil = bi, Kapak = kap, Uy = uy, Top = et, Kar = new Karne { Dakika = 84, Ort = 141, EnAz = 97 } });
            Func<int, Bitmap> Y = tur => c.Ciz(Sayfa.Ayna, a2, 0, new Durum { Sis = s, Kulak = acik, Bil = b0, Ayna = OrnekAyna(tur) });
            var ad = Kurulum.Dil("Müzik|Şarkı değişince|Müzik yokken|Oyunda|Oyun bitince|Toplantı yaklaşınca|Kulaklığın pili azalınca|Mikrofon kapanınca|Claude bildirim gönderince|Hava durumu, gündüz|Hava durumu, gece|Ekran koruyucu|Kedi: işlemci yorulunca|Kedi: müzik çalarken|Kedi: gece|Ayna modu: video|Ayna modu: kare alan|Ayna modu: yazı ve rakam",
                "Music|New song|No music|In a game|After a game|Meeting soon|Headset battery low|Microphone muted|Claude notification|Weather, day|Weather, night|Screensaver|Cat: CPU is busy|Cat: music is playing|Cat: at night|Mirror mode: video|Mirror mode: square area|Mirror mode: text and numbers").Split('|');
            var l = new[] { c.Ciz(Sayfa.Muzik, an, 1, D(kisa, acik, b3)), K(Sayfa.Kapak, null, acik, b0), c.Ciz(Sayfa.Sistem, a2, 0, D(new Sarki(), acik, b0)),
                            c.Ciz(Sayfa.Sistem, a2, 0, D(kisa, acik, b0)), K(Sayfa.Karne, null, acik, b0), K(Sayfa.Toplanti, null, acik, b3),
                            K(Sayfa.Uyari, Uyari.Pil(8), azPil, b0), K(Sayfa.Uyari, Uyari.Mikrofon(true), sessiz, b0), K(Sayfa.Uyari, Uyari.Claude(), acik, new Bildirim { Toplam = 1, Ikon = "claude" }),
                            H(0, 34, false, acik, b3), H(0, 7, true, ancsiz, bp), B(4, 3, 9, true, KediHal.Yuru),
                            B(23, 0, 34, false, KediHal.Ter), B(33, 73, -5, false, KediHal.Dans), B(47.5, 2, 22, true, KediHal.Uyku), Y(0), Y(1), Y(2) };
            const int k = 4, ara = 16, yazi = 44;
            using (var t = new Bitmap(3 * 128 * k + 4 * ara, l.Length / 3 * (64 * k + ara + yazi) + ara))
            {
                using (var g = Graphics.FromImage(t))
                using (var f = new Font("Segoe UI", 24, GraphicsUnit.Pixel))
                {
                    g.Clear(Color.FromArgb(70, 70, 75)); g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                    for (int n = 0; n < l.Length; n++) g.DrawString(ad[n], f, Brushes.White, ara + n % 3 * (128 * k + ara) - 4, ara + n / 3 * (64 * k + ara + yazi) + 64 * k + 4);
                }
                for (int n = 0; n < l.Length; n++)
                {
                    byte[] v = Cizer.Paketle(l[n], 0, 0);
                    int ox = ara + n % 3 * (128 * k + ara), oy = ara + n / 3 * (64 * k + ara + yazi);
                    for (int y = 0; y < 64 * k; y++) for (int x = 0; x < 128 * k; x++)
                    {
                        int q = y / k * 128 + x / k;
                        t.SetPixel(ox + x, oy + y, (v[q >> 3] & (128 >> (q & 7))) != 0 ? Color.White : Color.Black);
                    }
                }
                t.Save(cikti, ImageFormat.Png);
            }
        }
        catch (Exception e) { Yol.Log("onizleme: " + e); }
    }
}
