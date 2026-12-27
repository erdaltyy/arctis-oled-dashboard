// Tepsiden acilan ayar penceresi. Secilenler ArctisOledDashboard.ini'ye yazilir, dosyadaki aciklamalar korunur.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

static class Renk
{
    public static readonly Color Zemin = Color.FromArgb(24, 24, 27), Kutu = Color.FromArgb(39, 39, 42), Cizgi = Color.FromArgb(63, 63, 70),
        Yazi = Color.FromArgb(244, 244, 245), Soluk = Color.FromArgb(161, 161, 170), Vurgu = Color.FromArgb(234, 88, 12);
}

// Ac/kapa dugmesi: aslinda bir onay kutusu, yalnizca gorunusu farkli (klavye ve ekran okuyucu calisir)
class Anahtar : CheckBox
{
    public Anahtar() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true); Cursor = Cursors.Hand; }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.Clear(Renk.Zemin); g.SmoothingMode = SmoothingMode.AntiAlias;
        int h = Height * 5 / 8, w = h * 9 / 5, y = (Height - h) / 2, x = Width - w - 2;
        using (var p = new GraphicsPath())
        {
            p.AddArc(x, y, h, h, 90, 180); p.AddArc(x + w - h, y, h, h, 270, 180); p.CloseFigure();
            using (var b = new SolidBrush(!Enabled ? Renk.Kutu : Checked ? Renk.Vurgu : Renk.Cizgi)) g.FillPath(b, p);
            if (Focused && ShowFocusCues) using (var k = new Pen(Renk.Yazi)) g.DrawPath(k, p);
        }
        int d = h - 6; using (var b = new SolidBrush(Enabled ? Color.White : Renk.Cizgi)) g.FillEllipse(b, Checked ? x + w - d - 3 : x + 3, y + 3, d, d);
        TextRenderer.DrawText(g, Text, Font, new Rectangle(0, 0, x - 4, Height), Enabled ? Renk.Yazi : Renk.Soluk, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
    }
}

// Windows'un beyaz cerceveli acilir listesi yerine koyu gorunum
class Liste : ComboBox
{
    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
        if (m.Msg != 0xF) return;
        using (var g = Graphics.FromHwnd(Handle))
        {
            int w = SystemInformation.VerticalScrollBarWidth + 3, x = Width - w, o = x + w / 2, y = Height / 2, k = Math.Max(3, Height / 7);
            using (var b = new SolidBrush(Renk.Kutu)) g.FillRectangle(b, x, 1, w - 1, Height - 2);
            using (var c = new Pen(Focused ? Renk.Soluk : Renk.Cizgi)) { g.DrawRectangle(c, 0, 0, Width - 1, Height - 1); }
            using (var c = new Pen(Renk.Kutu)) g.DrawRectangle(c, 1, 1, Width - 3, Height - 3);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var c = new Pen(Renk.Soluk, 1.6f)) g.DrawLines(c, new[] { new Point(o - k, y - k / 2), new Point(o, y + k - k / 2), new Point(o + k, y - k / 2) });
        }
    }
}

// Tiklayip istenen tusa basilan kutu
class TusKutusu : TextBox
{
    string deger = "";
    public Action<string> Uyar = delegate { };
    public TusKutusu() { ReadOnly = true; ShortcutsEnabled = false; TextAlign = HorizontalAlignment.Center; Cursor = Cursors.Hand; }
    public string Deger { get { return deger; } set { deger = value.Trim(); Yaz(); } }
    void Yaz()
    {
        Text = Focused ? Kurulum.Dil("Tuşa bas…", "Press a key…") : deger == "" || deger == "yok" ? Kurulum.Dil("Yok", "None") : deger.Replace("Scroll", "Scroll Lock");
    }
    protected override void OnEnter(EventArgs e) { base.OnEnter(e); Yaz(); }
    protected override void OnLeave(EventArgs e) { base.OnLeave(e); Text = ""; BeginInvoke((Action)Yaz); }
    protected override bool ProcessCmdKey(ref Message m, Keys k)
    {
        Keys t = k & Keys.KeyCode;
        if (t == Keys.Tab || k == (Keys.Alt | Keys.F4)) return base.ProcessCmdKey(ref m, k);
        if (t == Keys.ControlKey || t == Keys.ShiftKey || t == Keys.Menu || t == Keys.LWin || t == Keys.RWin) return true;
        if (k == Keys.Escape) { Birak(); return true; }
        if (k == Keys.Back || k == Keys.Delete) { deger = "yok"; Birak(); return true; }
        bool tek = t >= Keys.F1 && t <= Keys.F24 || t == Keys.Scroll || t == Keys.Pause || t == Keys.Insert || t >= Keys.BrowserBack && t <= Keys.LaunchApplication2;
        // Harf ya da rakam tek basina alinirsa her programda yazi yazmayi bozar
        if (!tek && (k & (Keys.Control | Keys.Alt)) == 0) { Uyar(Kurulum.Dil("Bu tuşu Ctrl ya da Alt ile birlikte kullan.", "Combine this key with Ctrl or Alt.")); return true; }
        deger = ((k & Keys.Control) != 0 ? "Ctrl+" : "") + ((k & Keys.Alt) != 0 ? "Alt+" : "") + ((k & Keys.Shift) != 0 ? "Shift+" : "") + (t == Keys.Multiply ? "*" : t.ToString());
        Uyar(""); Birak(); return true;
    }
    void Birak() { var f = FindForm(); if (f != null) f.ActiveControl = null; }
}

class AyarPenceresi : Form
{
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int boy);
    [DllImport("user32.dll")] static extern IntPtr SetThreadDpiAwarenessContext(IntPtr c);

    class Yer { public string Ad, En, Boy; public override string ToString() { return Ad; } }

    readonly Ayar ayar; readonly Action birak, geri;
    readonly float olcek; readonly Font normal, baslik, kucuk;
    readonly Anahtar muzik, kapak, dalga, fps, karne, bildirim, claude, pil, mik, hava, kedi, cift, acilis; readonly bool acilisVar;
    readonly TextBox ara, isim, takvim; readonly ComboBox yerler, kart, sade, kara;
    readonly TusKutusu gecisTus, havaTus, korTus; readonly Label not; readonly Button araDugme, takDugme;
    readonly Yer eskiYer;

    int S(double x) { return (int)Math.Round(x * olcek); }

    // birak/geri: tus secilirken genel kisayollar gecici olarak birakilir, yoksa basilan tus pencereye ulasmaz
    public static bool Goster(string[] kartlar, Action birak, Action geri)
    {
        IntPtr eski = IntPtr.Zero;
        try { eski = SetThreadDpiAwarenessContext((IntPtr)(-2)); } catch (EntryPointNotFoundException) { }   // yuksek olcekte bulanik olmasin
        try { using (var p = new AyarPenceresi(Ayar.Oku(), kartlar, birak, geri)) return p.ShowDialog() == DialogResult.OK; }
        finally { if (eski != IntPtr.Zero) SetThreadDpiAwarenessContext(eski); }
    }

    AyarPenceresi(Ayar a, string[] kartlar, Action birak, Action geri)
    {
        ayar = a; this.birak = birak; this.geri = geri;
        using (var g = Graphics.FromHwnd(IntPtr.Zero)) olcek = g.DpiX / 96f;
        normal = new Font("Segoe UI", S(14), GraphicsUnit.Pixel); baslik = new Font("Segoe UI Semibold", S(12), GraphicsUnit.Pixel); kucuk = new Font("Segoe UI", S(12), GraphicsUnit.Pixel);
        AutoScaleMode = AutoScaleMode.None; Font = normal; BackColor = Renk.Zemin; ForeColor = Renk.Yazi;
        Text = Kurulum.Dil("Dock Ekranı ayarları", "Dashboard settings"); Icon = Uygulama.Simge();
        FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = false; StartPosition = FormStartPosition.CenterScreen; ShowInTaskbar = true;
        ClientSize = new Size(S(1000), S(488));
        int L = 28, O = 352, R = 676, W = 296;

        // ---- sol
        int y = 22;
        Baslik(Kurulum.Dil("EKRANLAR", "SCREENS"), L, y); y += 24;
        muzik = Ac(Kurulum.Dil("Çalan şarkı", "Now playing"), "muzik", L, y, W); y += 32;
        kapak = Ac(Kurulum.Dil("Şarkı değişince albüm kapağı", "Album cover on song change"), "kapak", L, y, W); y += 32;
        dalga = Ac(Kurulum.Dil("Sese göre dalgalanan çubuk", "Equalizer"), "ekolayzir", L, y, W); y += 32;
        fps = Ac(Kurulum.Dil("Oyunda FPS", "FPS in games"), "fps", L, y, W); y += 32;
        karne = Ac(Kurulum.Dil("Oyun bitince özet", "Summary after a game"), "oyun_karnesi", L, y, W); y += 32;
        if (!Kurulum.FpsIzni)
        {
            var izin = new LinkLabel { Text = Kurulum.Dil("FPS için bir kez izin gerekiyor. İzin ver…", "FPS needs a one-time permission. Allow…"), Font = kucuk, LinkColor = Renk.Vurgu, ActiveLinkColor = Renk.Yazi, AutoSize = true, Location = new Point(S(L), S(y - 4)) };
            izin.LinkClicked += delegate { new Thread(Kurulum.FpsIzniIste) { IsBackground = true }.Start(); };
            Controls.Add(izin); y += 20;
        }
        bildirim = Ac(Kurulum.Dil("Bildirim sayısı", "Notification count"), "bildirimler", L, y, W); y += 32;
        claude = Ac(Kurulum.Dil("Claude bildirim gönderince uyar", "Alert when Claude notifies"), "claude", L, y, W); y += 32;
        pil = Ac(Kurulum.Dil("Kulaklık pili azalınca uyar", "Low headset battery alert"), "pil_uyari", L, y, W); y += 32;
        mik = Ac(Kurulum.Dil("Mikrofon kapalı uyarısı", "Microphone muted alert"), "mikrofon", L, y, W); y += 32;
        hava = Ac(Kurulum.Dil("Saat başı hava durumu", "Hourly weather"), "hava", L, y, W); y += 32;
        kedi = Ac(Kurulum.Dil("Ekran koruyucuda kedi", "Cat on the screensaver"), "kedi", L, y, W);

        // ---- orta
        L = O; y = 22;

        Baslik(Kurulum.Dil("HAVA DURUMU KONUMU", "WEATHER LOCATION"), L, y); y += 26;
        ara = Kutu(new TextBox(), L, y, W - 80); ara.AccessibleName = Kurulum.Dil("Şehir ya da ilçe ara", "Search city");
        araDugme = Dugme(Kurulum.Dil("Ara", "Search"), L + W - 72, y, 72, false); araDugme.Click += delegate { YerAra(); }; y += 36;
        ara.KeyDown += (o, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; YerAra(); } };
        yerler = Listele(L, y, W); yerler.AccessibleName = Kurulum.Dil("Konum", "Location"); y += 34;
        string en = a.Metin("hava_enlem", ""), boy = a.Metin("hava_boylam", "");
        yerler.Items.Add(new Yer { Ad = Kurulum.Dil("Konum yok", "No location"), En = "", Boy = "" });
        if (en != "" && boy != "") yerler.Items.Add(eskiYer = new Yer { Ad = a.Metin("hava_yer", en + " , " + boy), En = en, Boy = boy });
        yerler.SelectedIndex = yerler.Items.Count - 1;
        Aciklama(Kurulum.Dil("Aradığın ad ve yaklaşık konum yalnızca Open-Meteo'ya gönderilir.", "The name you search and the approximate location are sent only to Open-Meteo."), L, y, W, 34); y += 50;

        Baslik(Kurulum.Dil("TAKVİM", "CALENDAR"), L, y); y += 26;
        takvim = Kutu(new TextBox(), L, y, W - 80); takvim.UseSystemPasswordChar = true; takvim.Text = a.Metin("takvim", ""); takvim.AccessibleName = Kurulum.Dil("Takvim bağlantısı", "Calendar link");
        takDugme = Dugme(Kurulum.Dil("Dene", "Test"), L + W - 72, y, 72, false); takDugme.Height = S(27); takDugme.Click += delegate { TakvimDene(); }; y += 34;
        Aciklama(Kurulum.Dil("Takviminin gizli iCal bağlantısını yapıştır. Toplantıya 5 dakika kala geri sayım görünür. Bağlantı yalnızca bu bilgisayarda kalır.", "Paste your calendar's secret iCal link. A countdown appears 5 minutes before a meeting. The link stays on this PC."), L, y, W, 52); y += 66;

        Baslik(Kurulum.Dil("BAŞLANGIÇ", "STARTUP"), L, y); y += 22;
        acilis = Ac(Kurulum.Dil("Windows açılınca başlat", "Start with Windows"), null, L, y, W); acilis.Checked = acilisVar = Kurulum.Baslangic; y += 38;
        Etiket(Kurulum.Dil("Açılıştaki isim", "Name at startup"), L, y, 130);
        isim = Kutu(new TextBox(), L + W - 150, y, 150); isim.MaxLength = 24; isim.Text = a.Metin("isim", ""); isim.AccessibleName = Kurulum.Dil("Açılıştaki isim", "Name at startup");

        // ---- sag
        y = 22;
        Baslik(Kurulum.Dil("KISAYOLLAR", "SHORTCUTS"), R, y); y += 26;
        gecisTus = Tus(Kurulum.Dil("Müzik / CPU geçişi", "Music / CPU"), a.Metin("gecis_tusu", "Ctrl+Shift+F9"), R, y, W); y += 36;
        havaTus = Tus(Kurulum.Dil("Hava durumu", "Weather"), a.Metin("hava_tusu", "Ctrl+Shift+F10"), R, y, W); y += 36;
        string kor = a.Metin("koruyucu_tusu", "2x"); bool iki = kor.Trim().ToLowerInvariant() == "2x";
        korTus = Tus(Kurulum.Dil("Ekran koruyucu", "Screensaver"), iki ? "yok" : kor, R, y, W); y += 32;
        cift = Ac(Kurulum.Dil("Koruyucu: hava tuşuna iki kez bas", "Screensaver: double-press Weather"), null, R, y, W); y += 44;
        cift.CheckedChanged += delegate { korTus.Enabled = !cift.Checked; }; cift.Checked = iki;

        Baslik(Kurulum.Dil("EKRAN KARTI", "GRAPHICS CARD"), R, y); y += 26;
        kart = Listele(R, y, W); kart.AccessibleName = Kurulum.Dil("Ekran kartı", "Graphics card"); y += 46;
        kart.Items.Add(Kurulum.Dil("Otomatik (en çok çalışan)", "Automatic (busiest)")); kart.SelectedIndex = 0;
        string ist = a.Metin("ekran_karti", "");
        foreach (string k in kartlar) { if (kart.Items.Contains(k)) continue; kart.Items.Add(k); if (ist != "" && kart.SelectedIndex == 0 && k.IndexOf(ist, StringComparison.OrdinalIgnoreCase) >= 0) kart.SelectedItem = k; }
        if (ist != "" && kart.SelectedIndex == 0) { kart.Items.Add(ist); kart.SelectedItem = ist; }

        Baslik(Kurulum.Dil("OLED KORUMASI", "BURN-IN PROTECTION"), R, y); y += 26;
        sade = Dakika(Kurulum.Dil("Gezen saat, dokunulmazsa", "Drifting clock after"), new[] { 1, 2, 3, 5, 10 }, Math.Max(1, Math.Min(10, a.Sayi("sadelesme_dk", 3))), R, y, W); y += 34;
        kara = Dakika(Kurulum.Dil("Tamamen siyah", "Fully black after"), new[] { 5, 10, 15, 20, 30 }, Math.Max(1, Math.Min(30, a.Sayi("kararma_dk", 30))), R, y, W); y += 32;
        Aciklama(Kurulum.Dil("Koruma her zaman açıktır, kapatılamaz.", "Protection is always on and cannot be turned off."), R, y, W, 34);

        // ---- alt
        not = new Label { ForeColor = Renk.Vurgu, Font = kucuk, Location = new Point(S(28), S(442)), Size = new Size(S(720), S(20)), AutoEllipsis = true, UseMnemonic = false, TextAlign = ContentAlignment.MiddleLeft }; Controls.Add(not);
        var iptal = Dugme(Kurulum.Dil("Vazgeç", "Cancel"), 1000 - 28 - 200, 436, 94, false); iptal.DialogResult = DialogResult.Cancel;
        var tamam = Dugme(Kurulum.Dil("Kaydet", "Save"), 1000 - 28 - 98, 436, 98, true); tamam.Click += delegate { Kaydet(); };
        CancelButton = iptal;
        foreach (var t in new[] { gecisTus, havaTus, korTus }) { t.Uyar = s => not.Text = s; t.Enter += delegate { this.birak(); }; t.Leave += delegate { this.geri(); }; }
        Shown += delegate { ActiveControl = null; TopMost = true; TopMost = false; Activate(); };   // baska pencerenin arkasinda kalmasin
    }

    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); int bir = 1; try { DwmSetWindowAttribute(Handle, 20, ref bir, 4); } catch { } }
    protected override void Dispose(bool d) { base.Dispose(d); if (d) { normal.Dispose(); baslik.Dispose(); kucuk.Dispose(); } }

    void Baslik(string s, int x, int y) { Controls.Add(new Label { Text = s, Font = baslik, ForeColor = Renk.Soluk, AutoSize = true, Location = new Point(S(x) - 2, S(y)) }); }
    void Etiket(string s, int x, int y, int w) { Controls.Add(new Label { Text = s, Location = new Point(S(x) - 3, S(y)), Size = new Size(S(w), S(26)), TextAlign = ContentAlignment.MiddleLeft }); }
    void Aciklama(string s, int x, int y, int w, int h) { Controls.Add(new Label { Text = s, Font = kucuk, ForeColor = Renk.Soluk, Location = new Point(S(x) - 2, S(y)), Size = new Size(S(w), S(h)) }); }
    Anahtar Ac(string s, string k, int x, int y, int w) { var c = new Anahtar { Text = s, Location = new Point(S(x), S(y)), Size = new Size(S(w), S(30)), Checked = k != null && ayar.Acik(k, true) }; Controls.Add(c); return c; }
    T Kutu<T>(T c, int x, int y, int w) where T : TextBox { c.BackColor = Renk.Kutu; c.ForeColor = Renk.Yazi; c.BorderStyle = BorderStyle.FixedSingle; c.Location = new Point(S(x), S(y)); c.Width = S(w); Controls.Add(c); return c; }
    TusKutusu Tus(string s, string v, int x, int y, int w) { Etiket(s, x, y, w - 150); var c = Kutu(new TusKutusu { Deger = v, AccessibleName = s }, x + w - 150, y, 150); return c; }
    ComboBox Listele(int x, int y, int w) { var c = new Liste { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat, BackColor = Renk.Kutu, ForeColor = Renk.Yazi, Location = new Point(S(x), S(y)), Width = S(w) }; Controls.Add(c); return c; }
    Button Dugme(string s, int x, int y, int w, bool ana)
    {
        var c = new Button { Text = s, FlatStyle = FlatStyle.Flat, BackColor = ana ? Renk.Vurgu : Renk.Kutu, ForeColor = Renk.Yazi, Location = new Point(S(x), S(y)), Size = new Size(S(w), S(ana || s != araYazi ? 32 : 27)), Cursor = Cursors.Hand };
        c.FlatAppearance.BorderSize = 0; Controls.Add(c); return c;
    }
    static string araYazi { get { return Kurulum.Dil("Ara", "Search"); } }
    ComboBox Dakika(string s, int[] secim, int v, int x, int y, int w)
    {
        Etiket(s, x, y, w - 100); var c = Listele(x + w - 90, y, 90); c.AccessibleName = s;
        var l = new List<int>(secim); if (!l.Contains(v)) { l.Add(v); l.Sort(); }
        foreach (int n in l) c.Items.Add(n + Kurulum.Dil(" dk", " min"));
        c.SelectedIndex = l.IndexOf(v); return c;
    }
    static string Sayi(ComboBox c) { return c.Text.Split(' ')[0]; }

    void YerAra()
    {
        string s = ara.Text.Trim(); if (s.Length < 2 || !araDugme.Enabled) return;
        araDugme.Enabled = false; not.Text = Kurulum.Dil("Aranıyor…", "Searching…");
        new Thread(delegate()
        {
            var l = new List<Yer>(); string hata = "";
            try
            {
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;   // TLS 1.2
                var q = (HttpWebRequest)WebRequest.Create("https://geocoding-api.open-meteo.com/v1/search?count=8&language=" + Kurulum.Dil("tr", "en") + "&name=" + Uri.EscapeDataString(s));
                q.Timeout = 10000; string y;
                using (var c = q.GetResponse()) using (var o = new StreamReader(c.GetResponseStream(), Encoding.UTF8)) y = o.ReadToEnd();
                foreach (Match m in Regex.Matches(y, "\\{\"id\":[^{}]*\\}"))
                {
                    string ad = Al(m.Value, "name"), il = Al(m.Value, "admin1"), ulke = Al(m.Value, "country");
                    if (il != "" && il != ad) ad += ", " + il; if (ulke != "") ad += ", " + ulke;
                    l.Add(new Yer { Ad = ad, En = Yuvarla(m.Value, "latitude"), Boy = Yuvarla(m.Value, "longitude") });
                }
                if (l.Count == 0) hata = Kurulum.Dil("Bulunamadı. Başka bir yazımla dene.", "Not found. Try another spelling.");
            }
            catch (Exception e) { Yol.Log("Yer arama: " + e.Message); hata = Kurulum.Dil("Aranamadı. İnternet bağlantını kontrol et.", "Search failed. Check your connection."); }
            try
            {
                BeginInvoke((Action)delegate
                {
                    araDugme.Enabled = true; not.Text = hata; if (l.Count == 0) return;
                    while (yerler.Items.Count > (eskiYer == null ? 1 : 2)) yerler.Items.RemoveAt(yerler.Items.Count - 1);
                    int ilk = yerler.Items.Count; foreach (var x in l) yerler.Items.Add(x);
                    yerler.SelectedIndex = ilk; hava.Checked = true; if (l.Count > 1) { yerler.Focus(); yerler.DroppedDown = true; }
                });
            }
            catch (InvalidOperationException) { }                         // pencere bu arada kapandi
        }) { IsBackground = true }.Start();
    }
    void TakvimDene()
    {
        string s = takvim.Text.Trim(); if (!takDugme.Enabled) return;
        if (!Takvim.Gecerli(s)) { not.Text = Kurulum.Dil("Bağlantı https:// ile başlamalı.", "The link must start with https://"); return; }
        takDugme.Enabled = false; not.Text = Kurulum.Dil("Takvim okunuyor…", "Reading the calendar…");
        new Thread(delegate()
        {
            string y;
            try
            {
                var l = Takvim.Coz(Takvim.Indir(s), DateTime.UtcNow, 24 * 7); l.RemoveAll(x => x.Bas < DateTime.UtcNow);
                y = l.Count == 0 ? Kurulum.Dil("Bağlandı. Bir hafta içinde etkinlik yok.", "Connected. No events within a week.")
                    : Kurulum.Dil("Bağlandı. Sıradaki: ", "Connected. Next: ") + l[0].Bas.ToLocalTime().ToString("ddd HH:mm", new CultureInfo(Kurulum.Dil("tr-TR", "en-US"))) + "  " + l[0].Ad;
            }
            catch (Exception e) { Yol.Log("Takvim deneme: " + e.Message); y = Kurulum.Dil("Takvim okunamadı. Bağlantıyı kontrol et.", "Could not read the calendar. Check the link."); }
            try { BeginInvoke((Action)delegate { takDugme.Enabled = true; not.Text = y; }); } catch (InvalidOperationException) { }
        }) { IsBackground = true }.Start();
    }

    static string Al(string s, string k) { var m = Regex.Match(s, "\"" + k + "\":\"((?:[^\"\\\\]|\\\\.)*)\""); return m.Success ? Regex.Unescape(m.Groups[1].Value).Replace("\r", " ").Replace("\n", " ") : ""; }
    // Iki basamak yaklasik 1 km demektir, hava durumu icin yeter
    static string Yuvarla(string s, string k) { return double.Parse(Regex.Match(s, "\"" + k + "\":(-?[0-9.]+)").Groups[1].Value, CultureInfo.InvariantCulture).ToString("0.00", CultureInfo.InvariantCulture); }

    void Kaydet()
    {
        string tak = takvim.Text.Trim(); if (tak != "" && !Takvim.Gecerli(tak)) { not.Text = Kurulum.Dil("Takvim bağlantısı https:// ile başlamalı.", "The calendar link must start with https://"); return; }
        var kul = new List<string>();
        foreach (var t in new[] { gecisTus, havaTus, korTus })
            if (t.Enabled && t.Deger != "yok" && t.Deger != "") { if (kul.Contains(t.Deger.ToLowerInvariant())) { not.Text = Kurulum.Dil("Aynı tuş iki yerde kullanılıyor.", "The same key is used twice."); return; } kul.Add(t.Deger.ToLowerInvariant()); }
        var v = new List<KeyValuePair<string, string>>(); Action<string, string> E = (k, d) => v.Add(new KeyValuePair<string, string>(k, d)); Func<Anahtar, string> B = c => c.Checked ? "evet" : "hayir";
        E("muzik", B(muzik)); E("ekolayzir", B(dalga)); E("fps", B(fps)); E("bildirimler", B(bildirim)); E("hava", B(hava));
        E("kapak", B(kapak)); E("oyun_karnesi", B(karne)); E("claude", B(claude)); E("pil_uyari", B(pil)); E("mikrofon", B(mik)); E("kedi", B(kedi)); E("takvim", tak);
        var yer = (Yer)yerler.SelectedItem; E("hava_enlem", yer.En); E("hava_boylam", yer.Boy); if (yer != eskiYer) E("hava_yer", yer.En == "" ? "" : yer.Ad);
        E("gecis_tusu", gecisTus.Deger); E("hava_tusu", havaTus.Deger); E("koruyucu_tusu", cift.Checked ? "2x" : korTus.Deger);
        E("ekran_karti", kart.SelectedIndex == 0 ? "" : kart.Text); E("sadelesme_dk", Sayi(sade)); E("kararma_dk", Sayi(kara)); E("isim", isim.Text.Trim());
        E("baslangic", B(acilis));
        try { if (acilis.Checked != acilisVar && !Kurulum.BaslangicAyarla(acilis.Checked, Application.ExecutablePath, Yol.Klasor.TrimEnd('\\'), false)) { not.Text = Kurulum.Dil("Başlangıç ayarı değiştirilemedi.", "Could not change the startup setting."); return; } }
        catch (Exception e) { not.Text = Kurulum.Dil("Başlangıç ayarı değiştirilemedi: ", "Could not change the startup setting: ") + e.Message; return; }
        try { Ayar.Yaz(v); } catch (Exception e) { not.Text = Kurulum.Dil("Kaydedilemedi: ", "Could not save: ") + e.Message; return; }
        DialogResult = DialogResult.OK;
    }
}
