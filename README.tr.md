# Arctis OLED Dashboard

[English](README.md) | Türkçe

SteelSeries **Arctis Nova Pro Wireless** dock'unun küçük OLED ekranını kullanışlı hale getiren Windows uygulaması.

![Dock ekranında sırayla müzik, oyun, hava durumu ve ekran koruyucu](images/dock.png)

*Dock 3D olarak modellenmiştir, ekranlar uygulamanın gerçek görüntüleridir. Bütün ekranlar büyük boy: [onizleme.png](onizleme.png)*

## Neler gösterir?

- **Her zaman:** saat, kısa tarih, ANC durumu, kulaklık ve yedek batarya, ses seviyesi
- **Müzik çalarken:** şarkı, sanatçı, ilerleme ve sese göre hareket eden ekolayzır
- **Müzik yokken:** CPU, RAM ve GPU kullanımı
- **Tam ekran oyunda:** FPS, CPU ve GPU
- **Solda:** bildirim sayısı ve son uygulamanın ikonu (bildirim metni okunmaz)
- **Saat başı 1 dakika:** hava durumu (konumunu seçersen)

## OLED koruması

Ekran yanmasın diye koruma her zaman açıktır, kapatılamaz:

- 3 dakika dokunulmazsa yalnızca yavaşça gezinen bir saat kalır.
- 30 dakika sonra ekran tamamen kararır. Bilgisayar kilitlenince hemen kararır.
- Saat ile simgeler her yarım saatte bir yer değiştirir.

## Kurulum

Gerekenler: Windows 11 ve USB ile bağlı Arctis Nova Pro Wireless dock.

1. **[ArctisOledDashboard.exe](https://github.com/erdaltyy/arctis-oled-dashboard/releases/latest/download/ArctisOledDashboard.exe)** dosyasını indir.
2. Çift tıkla ve **Evet** de.

Kullanıcı klasöründeki `DockEkrani` klasörüne kurulur, hemen açılır ve her oturum açılışında kendiliğinden başlar. Bunu ayarlardan ya da Windows'ta **Ayarlar > Uygulamalar > Başlangıç** listesinden kapatabilirsin. Yönetici izni gerekmez. Güncellemek için yeni sürümü indirip aynısını yap, ayarların korunur.

**Windows "bilinmeyen yayımcı" uyarısı gösterebilir**, çünkü dosya imzalı değil. İndirilen dosyaya güvenmek istemezsen kendin derleyebilirsin (aşağıda).

## Ayarlar

Saatin yanındaki tepsi simgesine çift tıkla ya da Başlat menüsünde Arctis yaz. Windows simgeyi **^** okunun arkasına gizleyebilir; oradan görev çubuğuna sürüklersen hep görünür.

![Ayar penceresi](images/ayarlar.png)

Hava durumu için şehrini ya da ilçeni arayıp listeden seç.

### Oyunda FPS

FPS, Windows'un kendi olay kayıtlarından sayılır, oyuna dokunulmaz. Windows buna yalnızca **Performans Günlüğü Kullanıcıları** grubundaki hesaplarda izin verir. Tepsi simgesine sağ tıkla, **Oyunda FPS göster (izin ver)…** seç, yönetici onayını ver, sonra oturumu kapatıp aç.

Bu izin hesabındaki bütün programlar için geçerlidir. İzin vermezsen FPS dışındaki her şey çalışır. Geri almak için yönetici PowerShell'de:

```powershell
Remove-LocalGroupMember -SID S-1-5-32-559 -Member "$env:USERDOMAIN\$env:USERNAME"
```

## Ekran kartları

GPU yüzdesi ve FPS, Windows'un bütün markalar için ortak ölçümünden okunur; NVIDIA, AMD, Intel ve işlemciye dahili kartlar için ayrı program gerekmez. Birden çok kart varsa o an en çok çalışan gösterilir. Ayarlardan tek bir kartı sabitleyebilirsin.

Şimdiye kadar yalnızca Intel Arc A770 ve Intel UHD 730 ile denendi. NVIDIA ve AMD'de çalışması beklenir ama henüz denenmedi, sonucunu yazarsan seviniriz.

## Tuşlar

| Tuş | Ne yapar? |
|---|---|
| Scroll Lock (bazı klavyelerde `sc`) | Hava durumunu açar, kapatır. Müzik çalarken sırayla hava, CPU ve müzik |
| Scroll Lock, hızlıca iki kez | Ekran koruyucuyu açar, kapatır |
| Ctrl+Shift+F9 | Müzik çalarken CPU ekranına geçer, döner |

Hepsi ayarlardan değiştirilebilir.

## Bilmen gerekenler

- Ses tekerleğini çevirince dock kısa süre kendi ses panelini gösterir.
- Dock'un kendi menüsü çalışmaya devam eder: tekerleği basılı tut.
- FPS yalnızca tam ekran ya da çerçevesiz oyunlarda görünür.
- İnternete yalnızca hava durumu için bağlanır ([Open-Meteo](https://open-meteo.com)) ve yalnızca aradığın şehir adını ve seçtiğin yaklaşık konumu gönderir.
- Tek bir dock ve bilgisayarda denendi. Kullanmak kendi sorumluluğundadır.

## Sorun mu var?

[Issue aç](https://github.com/erdaltyy/arctis-oled-dashboard/issues/new/choose) ve şunları ekle: ne olduğu, ekran kartının modeli, Windows sürümün ve kullanıcı klasöründeki `DockEkrani\dock.log` dosyası. Kayıtta şarkı adı ya da bildirim metni yoktur, ama oynadığın oyunun adı ve hava derecesi bulunur; paylaşmadan önce göz at.

## Kaldırma

Tepsi simgesine sağ tıkla ve **Kaldır…** seç ya da Windows'ta **Ayarlar > Uygulamalar > Yüklü uygulamalar** listesinden kaldır. Ayarların, sen silene kadar `DockEkrani` klasöründe kalır.

## Kendin derlemek istersen

Ek program gerekmez, Windows'un kendi derleyicisi kullanılır. **Code > Download ZIP** ile indirip çıkar, klasörde PowerShell aç ve çalıştır:

```powershell
powershell -ExecutionPolicy Bypass -File .\derle.ps1
```

Sonra `DockEkran.exe` dosyasına çift tıkla ya da soru sormadan kurmak için `kur.ps1` çalıştır.

---

Bu proje SteelSeries ile bağlantılı değildir. MIT lisansı ile paylaşılmıştır.
