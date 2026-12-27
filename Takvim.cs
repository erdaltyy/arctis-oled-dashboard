// Takvim baglantisindaki (iCal / .ics) yaklasan etkinlikleri bulur. Google, Outlook ve iCloud'un verdigi baglantilarla calisir.
// Baglanti gizlidir: yalnizca takvimin kendi sunucusuna istek gider, baglanti ve etkinlik adlari gunluge yazilmaz.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;

class Etkinlik
{
    public string Ad = ""; public DateTime Bas;        // UTC
    public string Anahtar { get { return Ad + Bas.Ticks; } }
}

class Takvim
{
    volatile Etkinlik[] liste = new Etkinlik[0];
    public DateTime Alindi = DateTime.MinValue;

    public void Unut() { liste = new Etkinlik[0]; Alindi = DateTime.MinValue; }
    public void Ornek(Etkinlik e) { liste = new[] { e }; Alindi = DateTime.UtcNow; }
    public void Oku(string adres) { liste = Coz(Indir(adres), DateTime.UtcNow, 26).ToArray(); Alindi = DateTime.UtcNow; }

    // Baslamasina en cok "dakika" kalan ya da yeni baslamis etkinlik
    public Etkinlik Yakin(DateTime utc, int dakika)
    {
        foreach (var e in liste) { double k = (e.Bas - utc).TotalSeconds; if (k > -30 && k <= dakika * 60) return e; }
        return null;
    }

    public static string Duzelt(string s) { s = s.Trim(); return s.StartsWith("webcal://", StringComparison.OrdinalIgnoreCase) ? "https://" + s.Substring(9) : s; }
    public static bool Gecerli(string s) { Uri u; return Uri.TryCreate(Duzelt(s), UriKind.Absolute, out u) && u.Scheme == "https"; }

    public static string Indir(string adres)
    {
        if (!Gecerli(adres)) throw new Exception("takvim baglantisi https ile baslamali");
        ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;   // TLS 1.2
        var q = (HttpWebRequest)WebRequest.Create(Duzelt(adres));
        q.Timeout = 20000; q.ReadWriteTimeout = 20000; q.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
        using (var y = q.GetResponse()) using (var o = new StreamReader(y.GetResponseStream(), Encoding.UTF8))
        {
            var s = new StringBuilder(); var b = new char[65536]; int n;
            while ((n = o.Read(b, 0, b.Length)) > 0) { s.Append(b, 0, n); if (s.Length > 40000000) throw new Exception("takvim cok buyuk"); }
            string t = s.ToString();
            if (t.IndexOf("BEGIN:VCALENDAR", StringComparison.OrdinalIgnoreCase) < 0) throw new Exception("baglanti takvim dosyasi vermiyor");
            return t;
        }
    }

    // ---- iCalendar (RFC 5545)
    class Alan { public string Ad, Deger; public Dictionary<string, string> Ek = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); }
    class Kural { public DateTime Bas; public string Tekrar; public TimeSpan Fark; }
    class Ham { public Alan Bas, Rid; public string Uid = "", Ad = "", Tekrar; public bool Iptal; public List<Alan> Haric = new List<Alan>(); }

    static Alan Ayir(string s)
    {
        bool tirnak = false; int i = 0;
        for (; i < s.Length; i++) { if (s[i] == '"') tirnak = !tirnak; else if (s[i] == ':' && !tirnak) break; }
        if (i >= s.Length) return null;
        var a = new Alan { Deger = s.Substring(i + 1) };
        var p = s.Substring(0, i).Split(';'); a.Ad = p[0].ToUpperInvariant();
        for (int k = 1; k < p.Length; k++) { int e = p[k].IndexOf('='); if (e > 0) a.Ek[p[k].Substring(0, e)] = p[k].Substring(e + 1).Trim('"'); }
        return a;
    }

    static string Metin(string s)
    {
        var b = new StringBuilder();
        for (int i = 0; i < s.Length; i++)
            if (s[i] == '\\' && i + 1 < s.Length) { char c = s[++i]; b.Append(c == 'n' || c == 'N' ? ' ' : c); } else b.Append(s[i]);
        return b.ToString().Trim();
    }

    static bool Tarih(string s, out DateTime t)
    {
        s = s.Trim().TrimEnd('Z', 'z');
        return DateTime.TryParseExact(s, new[] { "yyyyMMdd'T'HHmmss", "yyyyMMdd'T'HHmm", "yyyyMMdd" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out t);
    }

    static TimeSpan Fark(string s)
    {
        s = s.Trim(); int isaret = s.StartsWith("-") ? -1 : 1; s = s.TrimStart('+', '-');
        return new TimeSpan(isaret * int.Parse(s.Substring(0, 2)), isaret * int.Parse(s.Substring(2, 2)), 0);
    }

    static DateTime Utc(DateTime yerel, string bolge, bool z, Dictionary<string, List<Kural>> bolgeler)
    {
        if (z) return DateTime.SpecifyKind(yerel, DateTimeKind.Utc);
        List<Kural> l;
        if (bolge != null && bolgeler.TryGetValue(bolge, out l) && l.Count > 0)
        {
            Kural sec = l[0]; DateTime son = DateTime.MinValue;
            foreach (var k in l)
            {
                DateTime en = DateTime.MinValue;
                if (k.Tekrar == null) { if (k.Bas <= yerel) en = k.Bas; }
                else foreach (var x in Tekrarla(k.Bas, k.Tekrar, yerel, v => DateTime.SpecifyKind(v, DateTimeKind.Utc))) en = x;
                if (en > son) { son = en; sec = k; }
            }
            return DateTime.SpecifyKind(yerel - sec.Fark, DateTimeKind.Utc);
        }
        TimeZoneInfo tz = TimeZoneInfo.Local;
        if (bolge != null) try { tz = TimeZoneInfo.FindSystemTimeZoneById(bolge); } catch { }
        yerel = DateTime.SpecifyKind(yerel, DateTimeKind.Unspecified);
        if (tz.IsInvalidTime(yerel)) yerel = yerel.AddHours(1);
        return TimeZoneInfo.ConvertTimeToUtc(yerel, tz);
    }

    static readonly string[] GUN = { "SU", "MO", "TU", "WE", "TH", "FR", "SA" };

    // Bir aydaki uygun gunler, sirali
    static List<DateTime> AyGunleri(int yil, int ay, DateTime bas, List<KeyValuePair<int, int>> gun, List<int> ayGun, List<int> sira)
    {
        var r = new List<DateTime>(); int n = DateTime.DaysInMonth(yil, ay);
        for (int d = 1; d <= n; d++)
        {
            var t = new DateTime(yil, ay, d); bool ok = true;
            if (ayGun.Count > 0) ok = ayGun.Contains(d) || ayGun.Contains(d - n - 1);
            if (ok && gun.Count > 0)
            {
                ok = false; int bastan = (d - 1) / 7 + 1, sondan = -((n - d) / 7 + 1);
                foreach (var g in gun) if (g.Value == (int)t.DayOfWeek && (g.Key == 0 || g.Key == bastan || g.Key == sondan)) ok = true;
            }
            if (ayGun.Count == 0 && gun.Count == 0) ok = d == bas.Day;
            if (ok) r.Add(t + bas.TimeOfDay);
        }
        if (sira.Count == 0) return r;
        var s = new List<DateTime>();
        for (int i = 0; i < r.Count; i++) if (sira.Contains(i + 1) || sira.Contains(i - r.Count)) s.Add(r[i]);
        return s;
    }

    static List<int> Sayilar(Dictionary<string, string> k, string ad)
    {
        var r = new List<int>(); string s; int n;
        if (k.TryGetValue(ad, out s)) foreach (string x in s.Split(',')) if (int.TryParse(x.Trim().TrimStart('+'), NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) r.Add(n);
        return r;
    }

    // Tekrarlanan etkinligin "son" anina kadarki yerel baslangiclari, sirali
    static IEnumerable<DateTime> Tekrarla(DateTime bas, string kural, DateTime son, Func<DateTime, DateTime> utc)
    {
        var k = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (string p in kural.Split(';')) { int e = p.IndexOf('='); if (e > 0) k[p.Substring(0, e).Trim()] = p.Substring(e + 1).Trim(); }
        string f; if (!k.TryGetValue("FREQ", out f)) f = ""; f = f.ToUpperInvariant();
        var l = Sayilar(k, "INTERVAL"); int ara = l.Count > 0 ? Math.Max(1, l[0]) : 1;
        l = Sayilar(k, "COUNT"); int adet = l.Count > 0 ? l[0] : int.MaxValue;
        DateTime bitis = DateTime.MaxValue; string u; bool bitisUtc = false;
        if (k.TryGetValue("UNTIL", out u) && Tarih(u, out bitis)) { bitisUtc = u.EndsWith("Z", StringComparison.OrdinalIgnoreCase); if (u.Length == 8) bitis = bitis.AddDays(1).AddSeconds(-1); }
        var gun = new List<KeyValuePair<int, int>>(); string g;
        if (k.TryGetValue("BYDAY", out g)) foreach (string x in g.ToUpperInvariant().Split(','))
        {
            string y = x.Trim(); if (y.Length < 2) continue; int d = Array.IndexOf(GUN, y.Substring(y.Length - 2)), o = 0;
            if (y.Length > 2) int.TryParse(y.Substring(0, y.Length - 2).TrimStart('+'), NumberStyles.Integer, CultureInfo.InvariantCulture, out o);
            if (d >= 0) gun.Add(new KeyValuePair<int, int>(o, d));
        }
        List<int> ayGun = Sayilar(k, "BYMONTHDAY"), aylar = Sayilar(k, "BYMONTH"), sira = Sayilar(k, "BYSETPOS");
        int verilen = 0;
        for (int i = 0; i < 40000; i++)
        {
            var a = new List<DateTime>(); DateTime donem;
            if (f == "DAILY")
            {
                donem = bas.AddDays((double)i * ara); bool ok = aylar.Count == 0 || aylar.Contains(donem.Month);
                if (gun.Count > 0) ok &= gun.Exists(x => x.Value == (int)donem.DayOfWeek);
                if (ayGun.Count > 0) ok &= ayGun.Contains(donem.Day);
                if (ok) a.Add(donem);
            }
            else if (f == "WEEKLY")
            {
                donem = bas.AddDays(-(((int)bas.DayOfWeek + 6) % 7) + 7.0 * i * ara);       // haftanin pazartesisi
                for (int d = 0; d < 7; d++) { var t = donem.AddDays(d); if ((gun.Count == 0 ? t.DayOfWeek == bas.DayOfWeek : gun.Exists(x => x.Value == (int)t.DayOfWeek)) && (aylar.Count == 0 || aylar.Contains(t.Month))) a.Add(t); }
            }
            else if (f == "MONTHLY")
            {
                donem = new DateTime(bas.Year, bas.Month, 1).AddMonths(i * ara);
                if (aylar.Count == 0 || aylar.Contains(donem.Month)) a = AyGunleri(donem.Year, donem.Month, bas, gun, ayGun, sira);
            }
            else if (f == "YEARLY")
            {
                donem = new DateTime(bas.Year + i * ara, 1, 1);
                for (int m = 1; m <= 12; m++) if (aylar.Count == 0 ? m == bas.Month : aylar.Contains(m)) a.AddRange(AyGunleri(donem.Year, m, bas, gun, ayGun, sira));
            }
            else { if (bas <= son) yield return bas; yield break; }                        // desteklenmeyen kural: yalnizca ilk gun
            if (donem > son) yield break;
            foreach (var t in a)
            {
                if (t < bas) continue;
                if (t > son || ++verilen > adet || (bitisUtc ? utc(t) : t) > bitis) yield break;
                yield return t;
            }
        }
    }

    public static List<Etkinlik> Coz(string ics, DateTime simdi, int saat)
    {
        var bolgeler = new Dictionary<string, List<Kural>>(StringComparer.OrdinalIgnoreCase);
        var hamlar = new List<Ham>();
        var satirlar = new List<string>();
        foreach (string s in ics.Replace("\r\n", "\n").Split('\n'))
            if (s.Length > 0 && (s[0] == ' ' || s[0] == '\t') && satirlar.Count > 0) satirlar[satirlar.Count - 1] += s.Substring(1); else satirlar.Add(s);

        Ham e = null; Kural k = null; List<Kural> bolge = null; int ic = 0;
        foreach (string s in satirlar)
        {
            var a = Ayir(s); if (a == null) continue;
            string d = a.Deger.Trim().ToUpperInvariant();
            if (a.Ad == "BEGIN")
            {
                if (d == "VEVENT") { e = new Ham(); ic = 0; } else if (e != null) ic++;
                else if (d == "VTIMEZONE") bolge = new List<Kural>();
                else if (bolge != null && (d == "STANDARD" || d == "DAYLIGHT")) k = new Kural();
                continue;
            }
            if (a.Ad == "END")
            {
                if (e != null && ic > 0) ic--;
                else if (d == "VEVENT" && e != null) { if (e.Bas != null) hamlar.Add(e); e = null; }
                else if (d == "VTIMEZONE") bolge = null;
                else if (k != null && (d == "STANDARD" || d == "DAYLIGHT")) { bolge.Add(k); k = null; }
                continue;
            }
            if (e != null)
            {
                if (ic > 0) continue;                                 // hatirlatici gibi ic bolumler
                if (a.Ad == "DTSTART") e.Bas = a; else if (a.Ad == "RECURRENCE-ID") e.Rid = a; else if (a.Ad == "UID") e.Uid = a.Deger; else if (a.Ad == "SUMMARY") e.Ad = Metin(a.Deger);
                else if (a.Ad == "RRULE") e.Tekrar = a.Deger; else if (a.Ad == "EXDATE") e.Haric.Add(a); else if (a.Ad == "STATUS") e.Iptal = d == "CANCELLED";
            }
            else if (k != null)
            {
                if (a.Ad == "DTSTART") Tarih(a.Deger, out k.Bas); else if (a.Ad == "RRULE") k.Tekrar = a.Deger; else if (a.Ad == "TZOFFSETTO") k.Fark = Fark(a.Deger);
            }
            else if (bolge != null && a.Ad == "TZID") bolgeler[a.Deger] = bolge;
        }

        Func<Alan, string> B = a => { string z; return a.Ek.TryGetValue("TZID", out z) ? z : null; };
        Func<string, bool> Z = s => s.Trim().EndsWith("Z", StringComparison.OrdinalIgnoreCase);
        // Serinin tek tek degistirilmis gunleri: asil tekrardan cikarilir, kendi kaydi kullanilir
        var degisen = new HashSet<string>(); DateTime t0;
        foreach (var h in hamlar) if (h.Rid != null && Tarih(h.Rid.Deger, out t0)) degisen.Add(h.Uid + "|" + Utc(t0, B(h.Rid), Z(h.Rid.Deger), bolgeler).Ticks);

        DateTime ilk = simdi.AddMinutes(-2), son = simdi.AddHours(saat);
        var r = new List<Etkinlik>();
        foreach (var h in hamlar)
        {
            if (h.Iptal || h.Bas.Deger.IndexOf('T') < 0 || !Tarih(h.Bas.Deger, out t0)) continue;       // tum gun surenler hatirlatilmaz
            string bg = B(h.Bas); bool z = Z(h.Bas.Deger);
            if (h.Tekrar == null || h.Rid != null)
            {
                if (t0 < ilk.AddDays(-2) || t0 > son.AddDays(2)) continue;
                var u = Utc(t0, bg, z, bolgeler); if (u >= ilk && u <= son) r.Add(new Etkinlik { Ad = h.Ad, Bas = u });
                continue;
            }
            var haric = new HashSet<long>(); DateTime x;
            foreach (var a in h.Haric) foreach (string s in a.Deger.Split(',')) if (Tarih(s, out x)) haric.Add(Utc(x, B(a), Z(s), bolgeler).Ticks);
            foreach (var y in Tekrarla(t0, h.Tekrar, son.AddDays(2), v => Utc(v, bg, z, bolgeler)))
            {
                if (y < ilk.AddDays(-2)) continue;
                var u = Utc(y, bg, z, bolgeler);
                if (u >= ilk && u <= son && !haric.Contains(u.Ticks) && !degisen.Contains(h.Uid + "|" + u.Ticks)) r.Add(new Etkinlik { Ad = h.Ad, Bas = u });
            }
        }
        r.Sort((p, q) => p.Bas.CompareTo(q.Bas));
        return r;
    }
}
