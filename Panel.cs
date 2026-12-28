// Saatin yaninda acilan ayar paneli (WPF). Ayri bir surec olarak calisir; degisen ayar hemen dosyaya yazilir ve uygulamaya haber verilir.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Tus = System.Windows.Forms.Keys;
using Yan = System.Windows.Controls.Dock;

class Panel : Window
{
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int boy);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();

    public static string Goruntu;                                  // gelistirici icin: sayfalarin resmini bu klasore kaydeder
    public static void Calistir(int ana)
    {
        SetProcessDPIAware();
        var u = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
        u.DispatcherUnhandledException += (o, e) => { Yol.Log("Ayar paneli: " + e.Exception); };
        var p = new Panel(); u.MainWindow = p;
        // Uygulama kapaninca panel de kapanir, yoksa guncelleme exe dosyasini degistiremez
        new Thread(delegate() { try { using (var s = Process.GetProcessById(ana)) s.WaitForExit(); } catch (ArgumentException) { } Environment.Exit(0); }) { IsBackground = true }.Start();
        new Thread(delegate() { while (true) { Program.PanelIste.WaitOne(); p.Dispatcher.BeginInvoke((Action)p.OneGel); } }) { IsBackground = true }.Start();
        new Thread(delegate() { while (true) { Program.PanelKapat.WaitOne(); p.Dispatcher.BeginInvoke((Action)p.SimgeTik); } }) { IsBackground = true }.Start();
        p.Show(); p.OneGel();
        if (Goruntu != null) p.Dispatcher.BeginInvoke((Action)p.GoruntuAl, DispatcherPriority.ApplicationIdle);
        u.Run();
    }

    static string D(string tr, string en) { return Kurulum.Dil(tr, en); }
    Ayar ayar = Ayar.Oku();
    readonly Grid kok, govde; readonly Image ekran; readonly TextBlock yok, etiket; readonly StackPanel koruma;
    readonly WriteableBitmap resim = new WriteableBitmap(128, 64, 96, 96, PixelFormats.BlackWhite, null);
    readonly byte[] kare = new byte[1024]; readonly DateTime acilis = DateTime.UtcNow;
    TextBlock not; bool anaSayfa, seciliyor, kapaniyor; Action geri; bool kalici; int disarida;

    Panel()
    {
        Title = D("Dock Ekranı", Yol.AD); Width = 360; Height = 540; WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; ShowInTaskbar = false; Topmost = true;
        WindowStartupLocation = WindowStartupLocation.Manual; Yerles();
        using (var k = Assembly.GetExecutingAssembly().GetManifestResourceStream("Panel.xaml")) kok = (Grid)XamlReader.Load(k);
        Renkler(); Content = kok;
        govde = (Grid)kok.FindName("Govde"); ekran = (Image)kok.FindName("Ekran"); yok = (TextBlock)kok.FindName("Yok"); etiket = (TextBlock)kok.FindName("Etiket"); koruma = (StackPanel)kok.FindName("Koruma");
        var ks = Simge("\uEA18", 12); ks.Margin = new Thickness(0, 1, 5, 0); ks.SetResourceReference(TextBlock.ForegroundProperty, "Soluk"); koruma.Children.Add(ks); koruma.Children.Add(Yazi(D("OLED koruması açık", "Burn-in protection on"), true));
        ekran.Source = resim; AutomationProperties.SetName(ekran, D("Dock ekranının canlı görüntüsü", "Live picture of the dock screen"));
        yok.Text = D("Dock bulunamadı. USB kablosunu kontrol et.", "Base station not found. Check the USB cable.");
        var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(70) }; t.Tick += delegate { Canli(); }; t.Start(); Canli();
        yaz.Tick += delegate { Kaydet(); };
        var giz = (Button)kok.FindName("Gizle"); giz.Click += delegate { Kapan(); }; giz.ToolTip = D("Gizle. Yeniden açmak için saatin yanındaki simgeye tıkla.", "Hide. Click the icon next to the clock to open it again."); Ad(giz, D("Paneli gizle", "Hide the panel"));
        // Baska pencereye gecince panel onun ustunde kalmaz. Takvim sayfasinda baglanti kopyalanip donulecegi icin kapanmaz, arkaya gecer
        Deactivated += delegate { if (Goruntu != null) return; if (kalici && !seciliyor) Topmost = false; else if (!seciliyor) Kapan(); };
        Activated += delegate { if (Goruntu == null) Topmost = true; };
        Closing += delegate { kapaniyor = true; Kaydet(); };
        PreviewKeyDown += Tuslar;
        AnaSayfa();
    }
    void Yerles() { if (Goruntu != null) { ShowActivated = false; Left = Top = -20000; return; } var c = SystemParameters.WorkArea; Left = c.Right - Width - 12; Top = c.Bottom - Height - 12; }
    void Kapan() { if (!kapaniyor) Close(); }
    // Simgeye yeniden tiklandi: panel kapanir, arkada bekleyen takvim sayfasi one gelir
    void SimgeTik() { if (seciliyor) return; if (kalici && !IsActive) OneGel(); else Kapan(); }
    void OneGel() { if (kapaniyor || Goruntu != null) return; Yerles(); Activate(); SetForegroundWindow(new WindowInteropHelper(this).Handle); }
    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e); IntPtr h = new WindowInteropHelper(this).Handle; int yuvarlak = 2, koyu = Koyu ? 1 : 0;
        try { DwmSetWindowAttribute(h, 33, ref yuvarlak, 4); DwmSetWindowAttribute(h, 20, ref koyu, 4); } catch (Exception) { }
    }

    static bool Koyu { get { if (Environment.GetEnvironmentVariable("DOCK_TEMA") == "acik") return false; try { return (int)Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1) == 0; } catch (Exception) { return true; } } }
    void Renkler()
    {
        bool k = Koyu; Action<string, string, string> R = (ad, koyu, acik) => { var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(k ? koyu : acik)); b.Freeze(); kok.Resources[ad] = b; };
        R("Zemin", "#202022", "#F3F3F5"); R("Kutu", "#2B2B2E", "#FFFFFF"); R("Ustunde", "#37373B", "#EBEBEE"); R("Secili", "#3D3D42", "#FFFFFF"); R("Oluk", "#19191B", "#E6E6E9");
        R("Cizgi", "#3E3E43", "#D9D9DD"); R("Yazi", "#F4F4F5", "#1B1B1D"); R("Soluk", "#ABABB3", "#5C5C63"); R("Vurgu", "#C84B0C", "#C2410C"); R("VurguUst", "#D65A1B", "#A8380A"); R("Kaydir", "#5E5E66", "#B4B4BA");
    }
    void Canli()
    {
        // Windows odagi hic vermediyse Deactivated gelmez: panel 10 saniye kullanilmadan ustte kalmaz
        disarida = IsActive || IsMouseOver || kalici || seciliyor || Goruntu != null ? 0 : disarida + 1; if (disarida > 140) { disarida = 0; Kapan(); return; }
        var o = ornek; double sn = (DateTime.UtcNow - ornekBas).TotalSeconds;
        if (o != null && DateTime.UtcNow < ornekSon)
        {
            try { using (var b = o(sn)) resim.WritePixels(new Int32Rect(0, 0, 128, 64), Cizer.Paketle(b, 0, 0), 16, 0); } catch (Exception e) { Yol.Log("Ornek: " + e.Message); ornek = null; }
            etiket.Text = ornekAd; koruma.Visibility = yok.Visibility = Visibility.Collapsed; ekran.Visibility = Visibility.Visible; return;
        }
        ornek = null; koruma.Visibility = Visibility.Visible; etiket.Text = D("Dock'ta şu an", "On the dock now");
        bool var = Ortak.Oku(kare); resim.WritePixels(new Int32Rect(0, 0, 128, 64), kare, 16, 0);
        bool goster = var || (DateTime.UtcNow - acilis).TotalSeconds < 2;
        yok.Visibility = goster ? Visibility.Collapsed : Visibility.Visible; ekran.Visibility = goster ? Visibility.Visible : Visibility.Collapsed;
    }

    // ---- Ornek: fare bir kutunun ustundeyken ya da kutu degisince o ekranin nasil gorunecegi onizlemede oynar. Dock'a gonderilmez.
    Func<double, System.Drawing.Bitmap> ornek; string ornekAd; DateTime ornekBas, ornekSon;
    static readonly DateTime AN = new DateTime(2026, 12, 27, 20, 28, 0);
    void OrnekGoster(string k, bool acik, bool surekli)
    {
        var c = new Cizer(Ayar.Gorunum(ayar)); var u = DateTime.UtcNow;
        var ku = new Kulaklik { Okundu = true, Bagli = true, Pil = 6, YuvaPil = 3, Anc = 2, Ses = 72 };
        Func<Durum> Y = () => new Durum { Sis = Sistem.Ornek(), Sarki = new Sarki(), Kulak = ku, Bil = new Bildirim() };
        Func<Durum, global::Sayfa, Func<double, System.Drawing.Bitmap>> C = (d, s) => sn => c.Ciz(s, AN.AddSeconds(sn), 1 + sn, d);
        Func<double, System.Drawing.Bitmap> yeni = C(Y(), global::Sayfa.Sistem); string ad = "";
        if (k == "alanlar") { ad = D("Örnek: CPU ekranı", "Example: CPU screen"); yeni = C(Y(), global::Sayfa.Sistem); }
        else if (k == "muzik")
        {
            ad = acik ? D("Örnek: müzik çalarken", "Example: while music plays") : D("Kapalı: müzikte de bu ekran kalır", "Off: this screen stays during music");
            if (acik) yeni = sn => { var d = Y(); d.Sarki = new Sarki { Ad = D("Örnek Şarkı", "Sample Song"), Sanatci = D("Örnek Sanatçı", "Sample Artist"), Caliyor = true, Konum = TimeSpan.FromSeconds(83), Sure = TimeSpan.FromSeconds(225) };
                d.Kapak = OrnekKapak; d.Dalga = new float[10]; for (int i = 0; i < 10; i++) d.Dalga[i] = (float)(.55 + .4 * Math.Sin(sn * (5 + i % 4) + i * 1.7)); return c.Ciz(global::Sayfa.Muzik, AN.AddSeconds(sn), 1 + sn, d); };
        }
        else if (k == "fps") { ad = acik ? D("Örnek: tam ekran oyunda", "Example: in a full-screen game") : D("Kapalı: oyunda FPS yerine RAM", "Off: RAM instead of FPS in games"); if (acik) { var d = Y(); d.Fps = 144; yeni = C(d, global::Sayfa.Sistem); } }
        else if (k == "hava") { ad = acik ? D("Örnek: saat başı 1 dakika", "Example: one minute every hour") : D("Kapalı: saat başında da bu ekran kalır", "Off: this screen stays on the hour"); if (acik) { var d = Y(); d.Hv = new Hava { Derece = 24, EnAz = 17, EnCok = 27, Kod = 0 }; d.Hv.Ornek(); yeni = C(d, global::Sayfa.Hava); } }
        else if (k == "bildirimler") { ad = acik ? D("Örnek: solda ikon ve bildirim sayısı", "Example: icon and count on the left") : D("Kapalı: solda ikon ve sayı yok", "Off: no icon and count on the left"); if (acik) { var d = Y(); d.Bil = new Bildirim { Toplam = 3, Ikon = "whatsapp" }; yeni = C(d, global::Sayfa.Sistem); } }
        else if (k == "takvim") { ad = D("Örnek: toplantıya 5 dakika kala", "Example: 5 minutes before a meeting"); var d = Y(); d.Top = new Etkinlik { Ad = D("Haftalık toplantı", "Weekly meeting"), Bas = AN.ToUniversalTime().AddSeconds(272) }; yeni = C(d, global::Sayfa.Toplanti); }
        else if (k == "kedi")
        {
            int dk = Sayi("sadelesme_dk", 3, 1, 10); ad = acik ? D("Örnek: " + dk + " dakika dokunmayınca", "Example: after " + dk + " min without input") : D("Kapalı: saat tek başına gezer", "Off: the clock drifts alone");
            yeni = sn => c.BostaCiz(AN.AddSeconds(4 + sn), false, null, acik ? KediHal.Yuru : KediHal.Yok);
        }
        if (ornek == null || ornekAd != ad) ornekBas = u;
        ornek = yeni; ornekAd = ad; ornekSon = surekli ? DateTime.MaxValue : u.AddSeconds(5); Canli();
    }
    static System.Drawing.Bitmap ornekKapak; static System.Drawing.Bitmap OrnekKapak { get { if (ornekKapak == null) using (var o = Program.OrnekKapak()) ornekKapak = Kapak.Cevir(o); return ornekKapak; } }
    void OrnekBirak() { if (ornekSon == DateTime.MaxValue) ornekSon = DateTime.UtcNow.AddMilliseconds(400); }

    // ---- Kayit: degisiklikler toplanir, kisa bir an sonra hepsi birden yazilir
    readonly Dictionary<string, string> bekleyen = new Dictionary<string, string>(); readonly DispatcherTimer yaz = new DispatcherTimer();
    void Degis(string k, string v, int ms) { bekleyen[k] = v; yaz.Stop(); yaz.Interval = TimeSpan.FromMilliseconds(ms); yaz.Start(); }
    void Kaydet()
    {
        yaz.Stop(); if (bekleyen.Count == 0) return;
        try { Ayar.Yaz(new List<KeyValuePair<string, string>>(bekleyen)); bekleyen.Clear(); ayar = Ayar.Oku(); Program.YukleIste.Set(); }
        catch (Exception e) { Yol.Log("Ayar yazilamadi: " + e.Message); Soyle(D("Kaydedilemedi: ", "Could not save: ") + e.Message); }
    }
    string M(string k, string v) { string s; return bekleyen.TryGetValue(k, out s) ? (s == "" ? v : s) : ayar.Metin(k, v); }
    bool Acik(string k) { string s; return bekleyen.TryGetValue(k, out s) ? s == "evet" : ayar.Acik(k, true); }
    void Soyle(string s) { if (not != null) { not.Text = s; not.Visibility = s == "" ? Visibility.Collapsed : Visibility.Visible; } }

    // ---- Parcalar
    object S(string ad) { return kok.Resources[ad]; }
    TextBlock Simge(string kod, double boy) { return new TextBlock { Text = kod, Style = (Style)S("Simge"), FontSize = boy }; }
    TextBlock Yazi(string s, bool soluk) { var t = new TextBlock { Text = s, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center }; if (soluk) { t.SetResourceReference(TextBlock.ForegroundProperty, "Soluk"); t.FontSize = 12; } return t; }
    static T Ad<T>(T e, string s) where T : DependencyObject { AutomationProperties.SetName(e, s); return e; }
    // Simge + baslik + soluk aciklama
    FrameworkElement Satir(string simge, string baslik, string alt)
    {
        var d = new DockPanel();
        if (simge != null) { var i = Simge(simge, 16); i.Width = 20; i.Margin = new Thickness(0, 0, 12, 0); DockPanel.SetDock(i, Yan.Left); d.Children.Add(i); }
        var y = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; y.Children.Add(Yazi(baslik, false)); if (alt != null) y.Children.Add(Yazi(alt, true));
        d.Children.Add(y); return d;
    }
    Button Dugme(object ic, string stil, Action a) { var b = new Button { Content = ic, Style = (Style)S(stil) }; b.Click += delegate { a(); }; return b; }
    Border Kutu(UIElement ic) { var b = new Border { CornerRadius = new CornerRadius(6), BorderThickness = new Thickness(1), Padding = new Thickness(12, 8, 12, 8), MinHeight = 44, Child = ic, Margin = new Thickness(0, 0, 0, 6) }; b.SetResourceReference(Border.BackgroundProperty, "Kutu"); b.SetResourceReference(Border.BorderBrushProperty, "Cizgi"); return b; }
    Border SagLi(string simge, string baslik, string alt, FrameworkElement sag) { var d = new DockPanel(); DockPanel.SetDock(sag, Yan.Right); sag.VerticalAlignment = VerticalAlignment.Center; sag.Margin = new Thickness(10, 0, 0, 0); Ad(sag, baslik); d.Children.Add(sag); d.Children.Add(Satir(simge, baslik, alt)); return Kutu(d); }
    // Click yerine: ekran okuyucular ve otomasyon dugmeyi tiklamadan degistirir
    bool icten; void Degisince(ToggleButton t, Action a) { RoutedEventHandler h = delegate { if (icten) return; icten = true; try { a(); } finally { icten = false; } }; t.Checked += h; t.Unchecked += h; }
    CheckBox Anahtar(string simge, string baslik, string alt, bool acik, Action<bool> a)
    {
        var c = Ad(new CheckBox { Style = (Style)S("Anahtar"), Content = Satir(simge, baslik, alt), IsChecked = acik, Margin = new Thickness(0, 0, 0, 6) }, baslik); if (alt != null) AutomationProperties.SetHelpText(c, alt);
        Degisince(c, () => a(c.IsChecked == true)); return c;
    }
    CheckBox Anahtar(string simge, string baslik, string alt, string k) { return Anahtar(simge, baslik, alt, Acik(k), b => Degis(k, b ? "evet" : "hayir", 0)); }
    Border Secim(string grup, string[] ad, int secili, Action<int> a)
    {
        var g = new UniformGrid { Rows = 1 };
        for (int i = 0; i < ad.Length; i++) { int n = i; var r = Ad(new RadioButton { GroupName = grup, Style = (Style)S("Secenek"), Content = ad[i], IsChecked = i == secili }, ad[i]); r.Checked += delegate { a(n); }; g.Children.Add(r); }
        var b = new Border { CornerRadius = new CornerRadius(8), Padding = new Thickness(3), Child = g }; b.SetResourceReference(Border.BackgroundProperty, "Oluk"); return b;
    }

    // ---- Sayfa gecisi
    void Goster(UIElement e, bool ileri)
    {
        govde.Children.Clear(); govde.Children.Add(e);
        if (!SystemParameters.ClientAreaAnimation || Goruntu != null) return;
        var s = TimeSpan.FromMilliseconds(180); var y = new QuadraticEase { EasingMode = EasingMode.EaseOut };
        govde.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, s)); ((TranslateTransform)govde.RenderTransform).BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(ileri ? 24 : -24, 0, s) { EasingFunction = y });
    }
    void Sayfa(string baslik, Action geriGit, Action<StackPanel> doldur)
    {
        anaSayfa = kalici = false; geri = geriGit; ornek = null; Tusler(false);
        var d = new DockPanel { Margin = new Thickness(0, 8, 0, 0) };
        var u = new DockPanel { Margin = new Thickness(10, 0, 10, 6) }; DockPanel.SetDock(u, Yan.Top); d.Children.Add(u);
        var g = Ad(Dugme(Simge("\uE72B", 14), "Duz", geriGit), D("Geri", "Back")); u.Children.Add(g);
        u.Children.Add(new TextBlock { Text = baslik, FontSize = 15, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 0, 0) });
        not = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(16, 6, 16, 12), Visibility = Visibility.Collapsed }; AutomationProperties.SetLiveSetting(not, AutomationLiveSetting.Polite); DockPanel.SetDock(not, Yan.Bottom); d.Children.Add(not);
        var p = new StackPanel { Margin = new Thickness(16, 2, 6, 10) }; doldur(p);
        d.Children.Add(new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Visible, Content = p, Focusable = false });
        Goster(d, true); Dispatcher.BeginInvoke((Action)delegate { g.Focus(); }, DispatcherPriority.Input);
    }

    // ---- Ilk sayfa: Dock modu / Ayna modu
    bool Aynada { get { return M("mod", "dock").ToLowerInvariant() == "ayna"; } }
    void AnaSayfa()
    {
        anaSayfa = true; kalici = false; geri = null; not = null; ornek = null; Tusler(false);
        var d = new DockPanel { Margin = new Thickness(16, 10, 16, 0) };
        var m = Secim("mod", new[] { D("Dock modu", "Dock mode"), D("Ayna modu", "Mirror mode") }, Aynada ? 1 : 0, n => { Degis("mod", n == 1 ? "ayna" : "dock", 0); AltKisim(); });
        DockPanel.SetDock(m, Yan.Top); d.Children.Add(m);
        var alt = new DockPanel { Margin = new Thickness(0, 4, -8, 6) }; DockPanel.SetDock(alt, Yan.Bottom); d.Children.Add(alt);
        var t = new StackPanel { Orientation = Orientation.Horizontal }; t.Children.Add(Yazi(D("Tüm ayarlar", "All settings"), false)); var ok = Simge("\uE76C", 10); ok.Margin = new Thickness(6, 1, 0, 0); t.Children.Add(ok);
        var tum = Ad(Dugme(t, "Duz", () => Tumu(true)), D("Tüm ayarlar", "All settings")); DockPanel.SetDock(tum, Yan.Right); alt.Children.Add(tum);
        var c = new StackPanel { Orientation = Orientation.Horizontal }; var cs = Simge("\uE7E8", 13); cs.Margin = new Thickness(0, 1, 7, 0); c.Children.Add(cs); c.Children.Add(Yazi(D("Çıkış", "Exit"), false));
        var cik = Ad(Dugme(c, "Duz", CikisSayfa), D("Çıkış", "Exit")); cik.HorizontalAlignment = HorizontalAlignment.Left; cik.Margin = new Thickness(-8, 0, 0, 0); alt.Children.Add(cik);
        altKisim = new Grid { Margin = new Thickness(0, 12, 0, 0) }; d.Children.Add(altKisim); AltKisim(); Goster(d, false);
    }
    Grid altKisim;
    // Cikinca dock'un kendi ekrani geri gelir ve o ekranin yanma korumasi yoktur; bu yuzden once sorulur
    void CikisSayfa()
    {
        Sayfa(D("Çıkış", "Exit"), AnaSayfa, p =>
        {
            p.Children.Add(Kutu(Satir("\uEA18", D("OLED koruması da kapanır", "Burn-in protection stops too"), D("Dock kendi ekranına döner ve o ekran hep aynı kalabilir.", "The dock returns to its own screen, which may stay the same all day."))));
            if (!Kurulum.Tasinir || Kurulum.Magaza) { var y = Yazi(D("Başlat menüsünden yeniden açabilirsin.", "You can open the app again from the Start menu."), true); y.Margin = new Thickness(2, 2, 2, 12); p.Children.Add(y); }
            var v = Dugme(D("Açık kalsın", "Keep it running"), "Ana", AnaSayfa); v.Margin = new Thickness(0, 0, 0, 6); p.Children.Add(v);
            var c = Dugme(D("Uygulamadan çık", "Exit the app"), "Kart", () => { Kaydet(); Program.KapatIste.Set(); }); c.Height = 40; p.Children.Add(c);
        });
    }
    void AltKisim() { altKisim.Children.Clear(); altKisim.Children.Add(Aynada ? AynaKismi() : DockKismi()); }

    UIElement DockKismi()
    {
        var g = new UniformGrid { Columns = 3, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(-4) };
        Action<FrameworkElement, string, string, string, bool, Action<ToggleButton>> K = (simge, ad, nezaman, k, acik, a) =>
        {
            var ic = new DockPanel(); simge.HorizontalAlignment = HorizontalAlignment.Left; simge.VerticalAlignment = VerticalAlignment.Top; DockPanel.SetDock(simge, Yan.Top); ic.Children.Add(simge);
            var y = new StackPanel { VerticalAlignment = VerticalAlignment.Bottom }; y.Children.Add(new TextBlock { Text = ad, FontSize = 12.5, FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis });
            y.Children.Add(new TextBlock { Text = nezaman, FontSize = 11, Opacity = .85, TextTrimming = TextTrimming.CharacterEllipsis }); ic.Children.Add(y);
            var t = Ad(new ToggleButton { Style = (Style)S("Kutucuk"), Content = ic, IsChecked = acik, Margin = new Thickness(4) }, ad); AutomationProperties.SetHelpText(t, nezaman);
            Degisince(t, () => { a(t); if (anaSayfa) OrnekGoster(k, t.IsChecked == true, t.IsMouseOver); });
            var bekle = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) }; bekle.Tick += delegate { bekle.Stop(); if (t.IsMouseOver) OrnekGoster(k, t.IsChecked == true, true); };
            t.MouseEnter += delegate { bekle.Start(); }; t.MouseLeave += delegate { bekle.Stop(); OrnekBirak(); };
            g.Children.Add(t);
        };
        Func<string, Action<ToggleButton>> A = k => t => Degis(k, t.IsChecked == true ? "evet" : "hayir", 0);
        K(Simge("\uEC4F", 20), D("Müzik", "Music"), D("Çalarken", "When playing"), "muzik", Acik("muzik"), A("muzik"));
        K(Simge("\uE7FC", 20), "FPS", D("Oyunda", "In games"), "fps", Acik("fps"), A("fps"));
        bool yer = M("hava_enlem", "") != "", tak = M("takvim", "") != "";
        K(Simge("\uE753", 20), D("Hava", "Weather"), yer ? D("Saat başı", "Every hour") : D("Konum seç", "Pick a city"), "hava", yer && Acik("hava"), t => { if (!yer) { Degis("hava", "evet", 0); HavaSayfa(AnaSayfa); } else A("hava")(t); });
        K(Simge("\uEA8F", 20), D("Bildirim", "Notifications"), D("Sol kenarda", "On the left"), "bildirimler", Acik("bildirimler"), A("bildirimler"));
        K(Simge("\uE787", 20), D("Takvim", "Calendar"), tak ? D("5 dk kala", "5 min before") : D("Bağlantı ekle", "Add a link"), "takvim", tak, t => { t.IsChecked = tak; TakvimSayfa(AnaSayfa); });
        K(Kedi(), D("Kedi", "Cat"), D("Boştayken", "When idle"), "kedi", Acik("kedi"), A("kedi"));
        return g;
    }
    static FrameworkElement Kedi()
    {
        var g = new GeometryGroup(); const double k = 1.7; var s = Cizer.OTUR1;
        for (int y = 0; y < s.Length; y++) for (int x = 0; x < s[y].Length; x++) if (s[y][x] == '#') g.Children.Add(new RectangleGeometry(new Rect(x * k, y * k, k + .05, k + .05)));
        var p = new System.Windows.Shapes.Path { Data = g, Height = 20 }; p.SetBinding(System.Windows.Shapes.Shape.FillProperty, new System.Windows.Data.Binding("Foreground") { RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.FindAncestor, typeof(ToggleButton), 1) }); return p;
    }

    static readonly string[] STIL = { "resim", "net", "gri", "yazi" };
    UIElement AynaKismi()
    {
        var p = new StackPanel(); var alan = Ayna.Oku(M("ayna_alan", ""));
        var ic = new StackPanel { Orientation = Orientation.Horizontal }; var i = Simge("\uE7A8", 16); i.Margin = new Thickness(0, 0, 10, 0); ic.Children.Add(i); ic.Children.Add(Yazi(alan.IsEmpty ? D("Ekrandan alan seç", "Select an area on screen") : D("Başka alan seç", "Select another area"), false));
        p.Children.Add(Ad(Dugme(ic, "Ana", AlanSecimi), D("Ekrandan alan seç", "Select an area on screen")));
        var y = Yazi(alan.IsEmpty ? D("Çerçeveyi dock'ta görünecek yere taşı. Seçene kadar dock modu görünür.", "Move the frame over what the dock should show. Until then the dock mode stays.")
            : D("Seçili alan ", "Selected area ") + alan.Width + " × " + alan.Height + D(". Küçük alan daha net görünür.", ". Smaller areas look sharper."), true); y.Margin = new Thickness(2, 8, 2, 14); p.Children.Add(y);
        p.Children.Add(Secim("stil", new[] { D("Resim", "Picture"), D("Net video", "Clear video"), D("Gri ton", "Greys"), D("Yazı", "Text") }, Math.Max(0, Array.IndexOf(STIL, M("ayna_stil", "resim").ToLowerInvariant())), n => { Degis("ayna_stil", STIL[n], 0); AltKisim(); }));
        bool gri = M("ayna_stil", "resim").ToLowerInvariant() == "gri"; if (gri) { var gy = Yazi(D("Derinlik katar ama hafif titrer. Rahatsız ederse Resim'e dön.", "Adds depth but flickers slightly. Picture does not flicker."), true); gy.Margin = new Thickness(2, 6, 2, 0); p.Children.Add(gy); }
        var h = Secim("hiz", new[] { D("Normal", "Normal"), D("Akıcı", "Smooth") }, M("ayna_hiz", "normal").ToLowerInvariant() == "akici" ? 1 : 0, n => Degis("ayna_hiz", n == 1 ? "akici" : "normal", 0)); h.Margin = new Thickness(0, 8, 0, 0); p.Children.Add(h);
        var ha = Yazi(D("Akıcı: saniyede olabildiğince çok kare gösterir, bu yüzden işlemciyi yorabilir.", "Smooth: shows as many frames per second as it can, so it can use a lot more CPU."), true); ha.Margin = new Thickness(2, 6, 2, 0); p.Children.Add(ha);
        var z = Yazi(D("Uyarılar ve hava tuşu bu modda da çalışır.", "Alerts and the weather key work in this mode too."), true); z.Margin = new Thickness(2, 8, 2, 0); if (!gri) p.Children.Add(z);
        return p;
    }
    void AlanSecimi()
    {
        seciliyor = true; Kaydet(); Hide();
        try { bool kilit = M("ayna_oran", "kilitli").ToLowerInvariant() != "serbest"; var r = AlanSec.Sec(Ayna.Oku(M("ayna_alan", "")), ref kilit); if (!r.IsEmpty) { Degis("ayna_oran", kilit ? "kilitli" : "serbest", 0); Degis("ayna_alan", Ayna.Yaz(r), 0); Degis("mod", "ayna", 0); Kaydet(); } }
        catch (Exception e) { Yol.Log("Alan secimi: " + e); }
        Show(); OneGel(); AltKisim();
        Dispatcher.BeginInvoke((Action)delegate { seciliyor = false; }, DispatcherPriority.ApplicationIdle);
    }

    // ---- Tum ayarlar
    void Tumu(bool ileri)
    {
        Sayfa(D("Tüm ayarlar", "All settings"), AnaSayfa, p =>
        {
            Action<string, string, Action<Action>> N = (simge, ad, git) => { var d = new DockPanel(); var ok = Simge("\uE76C", 10); DockPanel.SetDock(ok, Yan.Right); d.Children.Add(ok); d.Children.Add(Satir(simge, ad, null));
                var b = Ad(Dugme(d, "Kart", () => git(() => Tumu(false))), ad); b.HorizontalContentAlignment = HorizontalAlignment.Stretch; b.Height = 42; b.Margin = new Thickness(0, 0, 0, 6); p.Children.Add(b); };
            N("\uE7F4", D("Ekranlar", "Screens"), EkranSayfa); N("\uEA8F", D("Uyarılar", "Alerts"), UyariSayfa); N("\uE753", D("Hava durumu", "Weather"), HavaSayfa); N("\uE787", D("Takvim", "Calendar"), TakvimSayfa);
            N("\uEA18", D("OLED koruması", "Burn-in protection"), KorumaSayfa); N("\uE765", D("Tuşlar", "Shortcuts"), TusSayfa); N("\uE713", D("Genel", "General"), GenelSayfa);
        });
    }
    // Kendi actigi soru pencereleri panelle birlikte kapanmasin: panel gizlenir, soru bitince geri gelir
    void Soru(Action a)
    {
        seciliyor = true; Hide();
        var t = new Thread(delegate() { try { a(); } catch (Exception e) { Yol.Log("Soru: " + e); } Dispatcher.BeginInvoke((Action)delegate { Show(); OneGel(); Dispatcher.BeginInvoke((Action)delegate { seciliyor = false; }, DispatcherPriority.ApplicationIdle); }); }) { IsBackground = true };
        t.SetApartmentState(ApartmentState.STA); t.Start();
    }
    // Solda ekranin adi, sagda tasarim listesi; secilince ornegi onizlemede oynar
    FrameworkElement Tasarim(string simge, string baslik, string anahtar, string ornekKodu, string[] kod, string[] ad)
    {
        var d = new DockPanel(); var l = Ad(Liste(ad, Math.Max(0, Array.IndexOf(kod, M(anahtar, kod[0]).ToLowerInvariant())), i => { Degis(anahtar, kod[i], 0); Kaydet(); OrnekGoster(ornekKodu, true, false); }), baslik + D(" tasarımı", " design"));
        l.Width = 128; l.VerticalAlignment = VerticalAlignment.Center; DockPanel.SetDock(l, Yan.Right); d.Children.Add(l); d.Children.Add(Satir(simge, baslik, null)); return d;
    }
    // Sicaklik yalnizca bu bilgisayarda o an gercekten okunabiliyorsa secenek olur
    void AlanSecici(StackPanel yer, int cpuIsi, int gpuIsi)
    {
        while (yer.Children.Count > 1) yer.Children.RemoveAt(1);
        var g = new UniformGrid { Rows = 1, Margin = new Thickness(-3, 8, -3, 2) }; yer.Children.Add(g);
        var kod = new List<string>(); foreach (string s in Sistem.Alanlar) if (s != "cpu_isi" && s != "gpu_isi" || (s == "cpu_isi" ? cpuIsi : gpuIsi) > 0) kod.Add(s);
        var ad = new List<string>(); foreach (string s in kod) ad.Add(s.Substring(0, 3).ToUpperInvariant() + (s.EndsWith("_isi") ? " °C" : " %"));
        var secili = Sistem.AlanSec(ayar);
        for (int i = 0; i < 3; i++)
        {
            int n = i, s = kod.IndexOf(secili[i]); if (s < 0) s = kod.IndexOf(secili[i].Substring(0, 3));
            var l = Ad(Liste(ad, s, x =>
            {
                var y = Sistem.AlanSec(ayar); y[n] = kod[x];                                 // yalnizca secilen alan degisir
                Degis("alanlar", string.Join(", ", y), 0); Kaydet(); OrnekGoster("alanlar", true, false);
            }), (n + 1) + D(". alan", ". slot")); l.Margin = new Thickness(3, 0, 3, 0); g.Children.Add(l);
        }
    }

    void EkranSayfa(Action don)
    {
        Sayfa(D("Ekranlar", "Screens"), don, p =>
        {
            var al = new StackPanel(); al.Children.Add(Tasarim("\uE950", D("CPU ekranı", "CPU screen"), "cpu_tasarim", "alanlar", new[] { "rakam", "cubuk", "gosterge", "grafik" }, new[] { D("Rakamlar", "Numbers"), D("Çubuklar", "Bars"), D("Göstergeler", "Gauges"), D("Canlı grafik", "Live graph") })); p.Children.Add(Kutu(al));
            AlanSecici(al, 0, 0);
            new Thread(delegate()
            {
                int c = 0, g = 0; try { c = Isi.Cpu(); g = new Sistem(ayar).GpuIsiOku(); } catch (Exception) { }
                Dispatcher.BeginInvoke((Action)delegate { if (c > 0 || g > 0) AlanSecici(al, c, g); });
            }) { IsBackground = true }.Start();
            p.Children.Add(Kutu(Tasarim("\uE8D6", D("Müzik ekranı", "Music screen"), "muzik_tasarim", "muzik", new[] { "sade", "kapak", "dalga", "plak" }, new[] { D("Sade", "Simple"), D("Kapaklı", "Cover"), D("Geniş dalga", "Wide wave"), D("Dönen plak", "Record") })));
            var sf = Dugme(D("Varsayılan görünüme dön", "Restore the default look"), "Kart", () => { Degis("cpu_tasarim", "rakam", 0); Degis("muzik_tasarim", "sade", 0); Degis("alanlar", "cpu, ram, gpu", 0); Kaydet(); EkranSayfa(don); OrnekGoster("alanlar", true, false); Soyle(D("CPU ve müzik ekranı varsayılana döndü.", "The CPU and music screens are back to default.")); }); sf.Margin = new Thickness(0, 0, 0, 14); p.Children.Add(sf);
            p.Children.Add(Anahtar("\uEC4F", D("Çalan şarkı", "Now playing"), null, "muzik"));
            p.Children.Add(Anahtar("\uE8B2", D("Filmi müzikten ayır", "Tell films from music"), D("Film ve dizide CPU ekranı kalır", "The CPU screen stays during films"), "film_ayir"));
            p.Children.Add(Anahtar("\uE8B9", D("Albüm kapağı", "Album cover"), D("Şarkı değişince birkaç saniye", "For a few seconds on a new song"), "kapak"));
            p.Children.Add(Anahtar("\uE9E9", D("Ekolayzır", "Equalizer"), D("Ses göstergesi müziğe göre oynar", "The volume bar moves with the music"), "ekolayzir"));
            p.Children.Add(Anahtar("\uE7FC", D("Oyunda FPS", "FPS in games"), D("Tam ekran oyunlarda", "In full-screen games"), "fps"));
            if (!Kurulum.FpsIzni) { var b = Dugme(D("FPS için bir kez izin ver…", "Allow FPS once…"), "Kart", () => Soru(Kurulum.FpsIzniIste)); b.Margin = new Thickness(0, 0, 0, 6); p.Children.Add(b); }
            p.Children.Add(Anahtar("\uE9D9", D("Oyun özeti", "Game summary"), D("Oyun kapanınca 20 saniye", "20 seconds after a game closes"), "oyun_karnesi"));
            p.Children.Add(Anahtar("\uE753", D("Saat başı hava durumu", "Hourly weather"), null, "hava"));
            p.Children.Add(Anahtar("\uE91C", D("Bildirim sayısı", "Notification count"), D("Metin okunmaz", "The text is not read"), "bildirimler"));
        });
    }
    void UyariSayfa(Action don)
    {
        Sayfa(D("Uyarılar", "Alerts"), don, p =>
        {
            p.Children.Add(Anahtar("\uE83F", D("Kulaklık pili azalınca", "Headset battery low"), null, "pil_uyari"));
            p.Children.Add(Anahtar("\uE720", D("Mikrofon kapanınca", "Microphone muted"), null, "mikrofon"));
            p.Children.Add(Anahtar("\uE8BD", D("Claude seni bekleyince", "Claude is waiting"), D("Masaüstü uygulaması bildirim gönderince", "When the desktop app sends a notification"), "claude"));
            var t = Dugme(D("Toplantı uyarısı: takvim ekle…", "Meeting alert: add a calendar…"), "Kart", () => TakvimSayfa(() => UyariSayfa(don))); if (M("takvim", "") != "") t.Content = D("Toplantı uyarısı açık: takvimi değiştir…", "Meeting alert on: change calendar…"); p.Children.Add(t);
        });
    }

    class Yer { public string Ad, En, Boy; }
    void HavaSayfa(Action don)
    {
        Sayfa(D("Hava durumu", "Weather"), don, p =>
        {
            var su = Yazi("", true); Action guncel = () => su.Text = M("hava_enlem", "") == "" ? D("Konum yok. Şehrini ara ve seç.", "No location. Search and pick your city.") : D("Konum: ", "Location: ") + M("hava_yer", M("hava_enlem", "") + " , " + M("hava_boylam", "")); guncel(); su.Margin = new Thickness(2, 0, 2, 8);
            p.Children.Add(Anahtar("\uE753", D("Saat başı göster", "Show every hour"), D("1 dakika görünür", "For one minute"), "hava")); p.Children.Add(su);
            var d = new DockPanel { Margin = new Thickness(0, 0, 0, 8) }; var ara = Ad(new TextBox { Style = (Style)S("Yazilan") }, D("Şehir ya da ilçe", "City")); ara.SetResourceReference(TextBox.CaretBrushProperty, "Yazi");
            var l = new StackPanel(); Button b = null;
            Action git = () => YerAra(ara.Text.Trim(), b, sonuc =>
            {
                l.Children.Clear();
                foreach (var x in sonuc) { var y = x; var k = Ad(Dugme(new TextBlock { Text = y.Ad, TextTrimming = TextTrimming.CharacterEllipsis }, "Kart", () => { Degis("hava_enlem", y.En, 0); Degis("hava_boylam", y.Boy, 0); Degis("hava_yer", y.Ad, 0); Degis("hava", "evet", 0); l.Children.Clear(); ara.Text = ""; guncel(); Soyle(D("Kaydedildi.", "Saved.")); }), y.Ad);
                    k.HorizontalContentAlignment = HorizontalAlignment.Left; k.Margin = new Thickness(0, 0, 0, 4); l.Children.Add(k); }
            });
            b = Dugme(D("Ara", "Search"), "Kart", git); b.Height = 34; b.Margin = new Thickness(6, 0, 0, 0); DockPanel.SetDock(b, Yan.Right); d.Children.Add(b); d.Children.Add(ara); ara.KeyDown += (o, e) => { if (e.Key == Key.Enter) { e.Handled = true; git(); } };
            p.Children.Add(d); p.Children.Add(l);
            var n = Yazi(D("Aradığın ad ve yaklaşık konum yalnızca Open-Meteo'ya gönderilir.", "The name you search and the approximate location are sent only to Open-Meteo."), true); n.Margin = new Thickness(2, 2, 2, 8); p.Children.Add(n);
            if (M("hava_enlem", "") != "") p.Children.Add(Dugme(D("Konumu sil", "Remove location"), "Kart", () => { foreach (string k in new[] { "hava_enlem", "hava_boylam", "hava_yer" }) Degis(k, "", 0); guncel(); }));
        });
    }
    void YerAra(string s, Button b, Action<List<Yer>> bitti)
    {
        if (s.Length < 2 || !b.IsEnabled) return;
        b.IsEnabled = false; Soyle(D("Aranıyor…", "Searching…"));
        new Thread(delegate()
        {
            var l = new List<Yer>(); string hata = "";
            try
            {
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;   // TLS 1.2
                var q = (HttpWebRequest)WebRequest.Create("https://geocoding-api.open-meteo.com/v1/search?count=6&language=" + D("tr", "en") + "&name=" + Uri.EscapeDataString(s));
                q.Timeout = 10000; string y;
                using (var c = q.GetResponse()) using (var o = new StreamReader(c.GetResponseStream(), Encoding.UTF8)) y = o.ReadToEnd();
                foreach (Match m in Regex.Matches(y, "\\{\"id\":[^{}]*\\}"))
                {
                    string ad = Al(m.Value, "name"), il = Al(m.Value, "admin1"), ulke = Al(m.Value, "country");
                    if (il != "" && il != ad) ad += ", " + il; if (ulke != "") ad += ", " + ulke;
                    l.Add(new Yer { Ad = ad, En = Yuvarla(m.Value, "latitude"), Boy = Yuvarla(m.Value, "longitude") });
                }
                if (l.Count == 0) hata = D("Bulunamadı. Başka bir yazımla dene.", "Not found. Try another spelling.");
            }
            catch (Exception e) { Yol.Log("Yer arama: " + e.Message); hata = D("Aranamadı. İnternet bağlantını kontrol et.", "Search failed. Check your connection."); }
            Dispatcher.BeginInvoke((Action)delegate { b.IsEnabled = true; Soyle(hata); bitti(l); });
        }) { IsBackground = true }.Start();
    }
    static string Al(string s, string k) { var m = Regex.Match(s, "\"" + k + "\":\"((?:[^\"\\\\]|\\\\.)*)\""); return m.Success ? Regex.Unescape(m.Groups[1].Value).Replace("\r", " ").Replace("\n", " ") : ""; }
    // Iki basamak yaklasik 1 km demektir, hava durumu icin yeter
    static string Yuvarla(string s, string k) { return double.Parse(Regex.Match(s, "\"" + k + "\":(-?[0-9.]+)").Groups[1].Value, CultureInfo.InvariantCulture).ToString("0.00", CultureInfo.InvariantCulture); }

    void TakvimSayfa(Action don)
    {
        Sayfa(D("Takvim", "Calendar"), don, p =>
        {
            kalici = true;
            var a = Yazi(D("Takviminin gizli iCal bağlantısını yapıştır. Toplantıya 5 dakika kala dock'ta geri sayım görünür.", "Paste your calendar's secret iCal link. A countdown appears on the dock 5 minutes before a meeting."), true); a.Margin = new Thickness(2, 0, 2, 8); p.Children.Add(a);
            var d = new DockPanel(); var k = Ad(new PasswordBox { Style = (Style)S("Yazilan"), Password = M("takvim", "") }, D("Takvim bağlantısı", "Calendar link")); k.SetResourceReference(PasswordBox.CaretBrushProperty, "Yazi");
            Button b = null; b = Dugme(D("Dene", "Test"), "Kart", () => TakvimDene(k.Password.Trim(), b)); b.Height = 34; b.Margin = new Thickness(6, 0, 0, 0); DockPanel.SetDock(b, Yan.Right); d.Children.Add(b); d.Children.Add(k); p.Children.Add(d);
            k.PasswordChanged += delegate
            {
                string s = k.Password.Trim(); bool iyi = s == "" || Takvim.Gecerli(s);
                Soyle(iyi ? "" : D("Bağlantı https:// ile başlamalı.", "The link must start with https://")); if (iyi) Degis("takvim", s, 600); else bekleyen.Remove("takvim");
            };
            var n = Yazi(D("Bağlantı yalnızca bu bilgisayarda kalır. Kapatmak için kutuyu boşalt.", "The link stays on this PC. Empty the box to turn it off."), true); n.Margin = new Thickness(2, 8, 2, 0); p.Children.Add(n);
        });
    }
    void TakvimDene(string s, Button b)
    {
        if (!Takvim.Gecerli(s)) { Soyle(D("Bağlantı https:// ile başlamalı.", "The link must start with https://")); return; }
        b.IsEnabled = false; Soyle(D("Takvim okunuyor…", "Reading the calendar…"));
        new Thread(delegate()
        {
            string y;
            try
            {
                var l = Takvim.Coz(Takvim.Indir(s), DateTime.UtcNow, 24 * 7); l.RemoveAll(x => x.Bas < DateTime.UtcNow);
                y = l.Count == 0 ? D("Bağlandı. Bir hafta içinde etkinlik yok.", "Connected. No events within a week.")
                    : D("Bağlandı. Sıradaki: ", "Connected. Next: ") + l[0].Bas.ToLocalTime().ToString("ddd HH:mm", new CultureInfo(D("tr-TR", "en-US"))) + "  " + l[0].Ad;
            }
            catch (Exception e) { Yol.Log("Takvim deneme: " + e.Message); y = D("Takvim okunamadı. Bağlantıyı kontrol et.", "Could not read the calendar. Check the link."); }
            Dispatcher.BeginInvoke((Action)delegate { b.IsEnabled = true; Soyle(y); });
        }) { IsBackground = true }.Start();
    }

    ComboBox Liste(IEnumerable<string> l, int secili, Action<int> a) { var c = new ComboBox { Style = (Style)S("Liste") }; foreach (string s in l) c.Items.Add(new ComboBoxItem { Content = s }); c.SelectedIndex = secili; c.SelectionChanged += delegate { a(c.SelectedIndex); }; return c; }
    ComboBox Dakika(string k, int[] secim, int v)
    {
        var l = new List<int>(secim); if (!l.Contains(v)) { l.Add(v); l.Sort(); }
        var c = Liste(l.ConvertAll(n => n + D(" dk", " min")), l.IndexOf(v), i => Degis(k, l[i].ToString(), 0)); c.Width = 90; return c;
    }
    int Sayi(string k, int v, int en, int enCok) { int n; return Math.Max(en, Math.Min(enCok, int.TryParse(M(k, ""), out n) ? n : v)); }
    void KorumaSayfa(Action don)
    {
        Sayfa(D("OLED koruması", "Burn-in protection"), don, p =>
        {
            p.Children.Add(Kutu(Satir("\uEA18", D("Koruma her zaman açık", "Protection is always on"), D("Ekran yanmasın diye kapatılamaz.", "It cannot be turned off."))));
            p.Children.Add(SagLi("\uE823", D("Gezen saat", "Drifting clock"), D("Dokunulmazsa", "When idle for"), Dakika("sadelesme_dk", new[] { 1, 2, 3, 5, 10 }, Sayi("sadelesme_dk", 3, 1, 10))));
            p.Children.Add(SagLi("\uE708", D("Tamamen siyah", "Fully black"), D("Dokunulmazsa", "When idle for"), Dakika("kararma_dk", new[] { 5, 10, 15, 20, 30 }, Sayi("kararma_dk", 30, 1, 30))));
            p.Children.Add(Anahtar(null, D("Saatin üstünde kedi", "Cat on the clock"), null, "kedi"));
            var n = Yazi(D("Ayna modunda uzun süre aynı kalan parlak yerler ayrıca karartılır.", "In mirror mode, bright spots that stay the same are dimmed too."), true); n.Margin = new Thickness(2, 2, 2, 0); p.Children.Add(n);
        });
    }

    // ---- Tuslar
    Button dinleyen; string dinlenen; readonly Dictionary<string, Button> tusDugme = new Dictionary<string, Button>();
    static string TusAdi(string s) { return s == "" || s.ToLowerInvariant() == "yok" ? D("Yok", "None") : s.Replace("Scroll", "Scroll Lock"); }
    string TusDegeri(string k) { return M(k, k == "gecis_tusu" ? "Ctrl+Shift+F9" : k == "hava_tusu" ? "Ctrl+Shift+F10" : "2x"); }
    void Tusler(bool dinle) { if (dinleyen == null || dinle) return; dinleyen.Content = TusAdi(dinlenen == "koruyucu_tusu" && TusDegeri(dinlenen) == "2x" ? "" : TusDegeri(dinlenen)); dinleyen = null; Program.TusKurIste.Set(); }
    void TusSayfa(Action don)
    {
        Sayfa(D("Tuşlar", "Shortcuts"), don, p =>
        {
            tusDugme.Clear(); bool iki = TusDegeri("koruyucu_tusu").Trim().ToLowerInvariant() == "2x"; Border korKutu = null;
            Func<string, string, string, Border> T = (simge, ad, k) =>
            {
                Button b = null; b = Dugme(TusAdi(k == "koruyucu_tusu" && iki ? "" : TusDegeri(k)), "Kart", () => { if (dinleyen == b) { Tusler(false); return; } Tusler(false); dinleyen = b; dinlenen = k; b.Content = D("Tuşa bas…", "Press a key…"); Soyle(D("Silmek için Backspace, vazgeçmek için Esc.", "Backspace removes it, Esc cancels.")); Program.TusBirakIste.Set(); });
                b.LostKeyboardFocus += delegate { if (dinleyen == b) { Tusler(false); Soyle(""); } };
                b.MinWidth = 120; tusDugme[k] = b; var s = SagLi(simge, ad, null, b); return s;
            };
            p.Children.Add(T("\uE753", D("Hava", "Weather"), "hava_tusu")); p.Children.Add(T("\uE8AB", D("Müzik / CPU", "Music / CPU"), "gecis_tusu"));
            korKutu = T("\uE708", D("Koruyucu", "Screensaver"), "koruyucu_tusu"); korKutu.Visibility = iki ? Visibility.Collapsed : Visibility.Visible;
            p.Children.Add(Anahtar(null, D("Hava tuşuna iki kez basınca ekran koruyucu", "Double-press Weather for the screensaver"), null, iki, b => { Degis("koruyucu_tusu", b ? "2x" : "yok", 0); korKutu.Visibility = b ? Visibility.Collapsed : Visibility.Visible; tusDugme["koruyucu_tusu"].Content = TusAdi(""); }));
            p.Children.Add(korKutu);
            var bas = Yazi(D("Şimdi dock'ta göster", "Show on the dock now"), true); bas.Margin = new Thickness(2, 10, 0, 6); p.Children.Add(bas);
            var g = new UniformGrid { Rows = 1, Margin = new Thickness(-3, 0, -3, 0) }; p.Children.Add(g);
            Action<string, EventWaitHandle> G = (ad, o) => { var b = Ad(Dugme(ad, "Kart", () => o.Set()), ad + D(", şimdi göster", ", show now")); b.Margin = new Thickness(3, 0, 3, 0); b.Padding = new Thickness(4, 0, 4, 0); g.Children.Add(b); };
            G(D("Hava", "Weather"), Program.HavaIste); G(D("Müzik / CPU", "Music / CPU"), Program.GecisIste); G(D("Koruyucu", "Screensaver"), Program.KoruyucuIste);
        });
    }
    void Tuslar(object o, KeyEventArgs e)
    {
        var k = e.Key == Key.System ? e.SystemKey : e.Key; var mo = Keyboard.Modifiers;
        if (dinleyen == null)
        {
            if (k == Key.Escape && !(Keyboard.FocusedElement is ComboBoxItem)) { e.Handled = true; if (geri != null) geri(); else Kapan(); }
            return;
        }
        if (k == Key.Tab || k == Key.F4 && mo == ModifierKeys.Alt) return;
        e.Handled = true;
        if (k == Key.LeftCtrl || k == Key.RightCtrl || k == Key.LeftShift || k == Key.RightShift || k == Key.LeftAlt || k == Key.RightAlt || k == Key.LWin || k == Key.RWin) return;
        if (k == Key.Escape && mo == ModifierKeys.None) { Tusler(false); Soyle(""); return; }
        string v;
        if (k == Key.Back || k == Key.Delete) v = "yok";
        else
        {
            var t = (Tus)KeyInterop.VirtualKeyFromKey(k); if (t == Tus.None) return;
            bool tek = t >= Tus.F1 && t <= Tus.F24 || t == Tus.Scroll || t == Tus.Pause || t == Tus.Insert || t >= Tus.BrowserBack && t <= Tus.LaunchApplication2;
            // Harf ya da rakam tek basina alinirsa her programda yazi yazmayi bozar
            if (!tek && (mo & (ModifierKeys.Control | ModifierKeys.Alt)) == 0) { Soyle(D("Bu tuşu Ctrl ya da Alt ile birlikte kullan.", "Combine this key with Ctrl or Alt.")); return; }
            v = ((mo & ModifierKeys.Control) != 0 ? "Ctrl+" : "") + ((mo & ModifierKeys.Alt) != 0 ? "Alt+" : "") + ((mo & ModifierKeys.Shift) != 0 ? "Shift+" : "") + (t == Tus.Multiply ? "*" : t.ToString());
            foreach (var x in tusDugme.Keys) if (x != dinlenen && string.Equals(TusDegeri(x), v, StringComparison.OrdinalIgnoreCase)) { Soyle(D("Bu tuş başka bir işte kullanılıyor.", "This key is already used.")); return; }
        }
        Degis(dinlenen, v, 0); Kaydet(); Tusler(false); Soyle("");
    }

    void GenelSayfa(Action don)
    {
        Sayfa(D("Genel", "General"), don, p =>
        {
            CheckBox c = null; c = Anahtar("\uE7E8", D("Windows açılınca başlat", "Start with Windows"), null, Kurulum.Baslangic, b =>
            {
                string hata = null; try { if (!Kurulum.BaslangicAyarla(b, System.Windows.Forms.Application.ExecutablePath, Yol.Klasor.TrimEnd('\\'), false)) hata = ""; } catch (Exception e) { hata = e.Message; }
                if (hata == null) { Degis("baslangic", b ? "evet" : "hayir", 0); Soyle(""); } else { c.IsChecked = !b; Soyle(D("Başlangıç ayarı değiştirilemedi. ", "Could not change the startup setting. ") + hata); }
            }); p.Children.Add(c);
            var isim = new TextBox { Style = (Style)S("Yazilan"), Width = 140, MaxLength = 24, Text = M("isim", "") }; isim.SetResourceReference(TextBox.CaretBrushProperty, "Yazi"); isim.TextChanged += delegate { Degis("isim", isim.Text.Trim(), 600); };
            p.Children.Add(SagLi("\uE77B", D("İsim", "Name"), D("Açılışta görünür", "Shown at startup"), isim));
            var yer = new StackPanel(); yer.Children.Add(Satir("\uE950", D("Ekran kartı", "Graphics card"), null)); p.Children.Add(Kutu(yer));
            string ist = M("ekran_karti", "");
            new Thread(delegate()
            {
                string[] k; try { k = new Sistem(ayar).Kartlar; } catch (Exception) { k = new string[0]; }
                Dispatcher.BeginInvoke((Action)delegate
                {
                    var l = new List<string> { D("Otomatik (en çok çalışan)", "Automatic (busiest)") }; int s = 0;
                    foreach (string x in k) if (!l.Contains(x)) { l.Add(x); if (ist != "" && s == 0 && x.IndexOf(ist, StringComparison.OrdinalIgnoreCase) >= 0) s = l.Count - 1; }
                    if (ist != "" && s == 0) { l.Add(ist); s = l.Count - 1; }
                    var li = Ad(Liste(l, s, i => Degis("ekran_karti", i == 0 ? "" : l[i], 0)), D("Ekran kartı", "Graphics card")); li.Margin = new Thickness(0, 8, 0, 2); yer.Children.Add(li);
                });
            }) { IsBackground = true }.Start();
            var dg = new UniformGrid { Rows = 1, Margin = new Thickness(-3, 0, -3, 6) }; p.Children.Add(dg);
            Action<string, Action> B = (ad, a) => { var b = Dugme(ad, "Kart", a); b.Margin = new Thickness(3, 0, 3, 0); b.Padding = new Thickness(4, 0, 4, 0); dg.Children.Add(b); };
            B(D("Ayar dosyasını aç", "Open settings file"), () => { Kaydet(); try { Process.Start("notepad.exe", "\"" + Yol.Dosya(Yol.AYAR) + "\""); } catch (Exception e) { Soyle(e.Message); } });
            B(D("Yeniden yükle", "Reload it"), () => { ayar = Ayar.Oku(); Program.YukleIste.Set(); GenelSayfa(don); Soyle(D("Ayar dosyası yeniden okundu.", "Settings file read again.")); });
            if (!Kurulum.Tasinir) { var k = Dugme(D("Uygulamayı kaldır…", "Uninstall the app…"), "Kart", () => { Kaydet(); Soru(() => { if (Kurulum.Kaldir(false)) Program.KapatIste.Set(); }); }); k.Margin = new Thickness(0, 0, 0, 6); p.Children.Add(k); }
            var v = Yazi(D("Sürüm ", "Version ") + Assembly.GetExecutingAssembly().GetName().Version.ToString(3), true); v.Margin = new Thickness(2, 4, 0, 0); p.Children.Add(v);
        });
    }

    // Sayfalari resim olarak kaydeder (--ayar <pid> <klasor>)
    void GoruntuAl()
    {
        Action don = () => { };
        var l = new[] { new KeyValuePair<string, Action>("ana", AnaSayfa), new KeyValuePair<string, Action>("tumu", () => Tumu(true)), new KeyValuePair<string, Action>("ekranlar", () => EkranSayfa(don)), new KeyValuePair<string, Action>("uyarilar", () => UyariSayfa(don)), new KeyValuePair<string, Action>("hava", () => HavaSayfa(don)),
            new KeyValuePair<string, Action>("takvim", () => TakvimSayfa(don)), new KeyValuePair<string, Action>("koruma", () => KorumaSayfa(don)), new KeyValuePair<string, Action>("tuslar", () => TusSayfa(don)), new KeyValuePair<string, Action>("genel", () => GenelSayfa(don)), new KeyValuePair<string, Action>("cikis", CikisSayfa),
            new KeyValuePair<string, Action>("o-kedi", () => { AnaSayfa(); OrnekGoster("kedi", true, true); }), new KeyValuePair<string, Action>("o-kedisiz", () => OrnekGoster("kedi", false, true)), new KeyValuePair<string, Action>("o-muzik", () => OrnekGoster("muzik", true, true)), new KeyValuePair<string, Action>("o-fps", () => OrnekGoster("fps", true, true)), new KeyValuePair<string, Action>("o-hava", () => OrnekGoster("hava", true, true)),
            new KeyValuePair<string, Action>("o-bildirim", () => OrnekGoster("bildirimler", true, true)), new KeyValuePair<string, Action>("o-takvim", () => OrnekGoster("takvim", true, true)), new KeyValuePair<string, Action>("o-alan", () => { bekleyen["alanlar"] = "cpu, cpu_isi, ram"; OrnekGoster("alanlar", true, true); }), new KeyValuePair<string, Action>("ayna", () => { bekleyen["mod"] = "ayna"; bekleyen["ayna_alan"] = "0,0,640,320"; AnaSayfa(); }) };
        int i = 0; var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(700) }; l[0].Value();
        t.Tick += delegate
        {
            var b = new RenderTargetBitmap((int)Width * 2, (int)Height * 2, 192, 192, PixelFormats.Pbgra32); b.Render(kok);
            var k = new PngBitmapEncoder(); k.Frames.Add(BitmapFrame.Create(b)); using (var f = File.Create(Path.Combine(Goruntu, "panel-" + l[i].Key + ".png"))) k.Save(f);
            if (++i == l.Length) { t.Stop(); Close(); } else l[i].Value();
        }; t.Start();
    }
}
