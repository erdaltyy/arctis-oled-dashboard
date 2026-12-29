# Arctis OLED Dashboard

[English](README.md) | Türkçe

SteelSeries **Arctis Nova Pro Wireless** dock'unun küçük OLED ekranını kullanışlı hale getiren Windows uygulaması.

![Dock ekranında sırayla müzik, albüm kapağı, oyun, toplantı, uyarılar, hava durumu ve ekran koruyucu](images/dock.tr.png)

*Dock 3D olarak modellenmiştir, ekranlar uygulamanın gerçek görüntüleridir.*

**[Microsoft Store'dan ücretsiz yükle](https://apps.microsoft.com/detail/9NVJCJFHTXZL?hl=tr-TR)** ya da [buradan indir](#kurulum). Store'daki adı Dock OLED Dashboard.

## Neler gösterir?

- **Her zaman:** saat, kısa tarih, ANC durumu, kulaklık ve yedek batarya, ses seviyesi
- **Müzik çalarken:** şarkı, sanatçı, ilerleme ve sese göre hareket eden ekolayzır
- **Müzik yokken:** CPU, RAM ve GPU kullanımı. Üç alandan istediğine işlemci ya da ekran kartı sıcaklığını koyabilirsin
- **Film izlerken:** CPU ekranı kalır. Tarayıcılar videoyu da müzik diye bildirdiği için 20 dakikadan uzun ya da tam ekran video film sayılır
- **Tam ekran oyunda:** FPS, CPU ve GPU
- **Solda:** bildirim sayısı ve son uygulamanın ikonu (bildirim metni okunmaz)
- **Saat başı 1 dakika:** hava durumu (konumunu seçersen)

Gerektiğinde birkaç saniyeliğine:

- **Şarkı değişince:** siyah beyaz albüm kapağı
- **Kulaklığın pili azalınca:** uyarı ve yedek pilin dolu olup olmadığı
- **Mikrofon kapanıp açılınca:** kısa bir bilgi; kapalıyken kulaklık simgesinin yerinde üstü çizili mikrofon durur
- **Toplantıya 5 dakika kala:** adı ve geri sayım (takvimini eklersen)
- **Oyun bitince:** oynama süresi, ortalama ve en düşük FPS (en yavaş %1 sayılmaz). Aşağıdaki FPS iznini ister
- **Claude masaüstü uygulaması bildirim gönderince:** "Claude seni bekliyor"

Hepsi tek tek kapatılabilir. Hava tuşuna basınca erken kapanırlar.

![Bütün ekranlar ve adları](images/screens.tr.png)

## Farklı tasarımlar

CPU ve müzik ekranlarının dörder tasarımı var. **Tüm ayarlar > Ekranlar** altından seçilir; oradaki **Varsayılan görünüme dön** düğmesi ilk hâline getirir.

![CPU ekranı için Rakamlar, Çubuklar, Göstergeler ve Canlı grafik; müzik ekranı için Sade, Kapaklı, Geniş dalga ve Dönen plak](images/designs.tr.png)

## Ayna modu

Ekranının istediğin bir parçası dock'ta canlı görünür: video, harita, ilerleme çubuğu, sayaç.

![Aynı sahne Resim, Net video ve Gri ton görünümünde, bir sayaç da Yazı görünümünde](images/mirror.tr.png)

1. Tepsi simgesine tıkla, **Ayna modu**'nu seç.
2. **Ekrandan alan seç**'e bas. Çerçeveyi sürükleyip taşı, köşesinden ya da fare tekerleğiyle büyüt, küçült, sonra **Bu alanı kullan**'a bas. Sonuç dock'ta canlı görünür.

Çerçeve dock ekranının oranını korur, görüntü ekranı tam doldurur. Kilit düğmesine basarsan istediğin şekli verebilirsin.

Alanın oranı bozulmaz. Yer kalırsa yanında ya da üstünde saat ve kulaklık pili durur. **Resim** tonları noktalarla gösterir; **Net video** karşıtlığı ve kenarları güçlendirir, film ve fotoğraf daha kolay seçilir; **Gri ton** gerçek ara tonlarla derinlik katar ama hafif titrer; **Yazı** yalnızca yazıyı bırakır, daha rahat okunur. **Akıcı** olabildiğince çok kare gösterir, işlemciyi yorabilir. Küçük alan daha net görünür. Uyarılar ve hava tuşu çalışmaya devam eder.

Alan bir pencereye değil, ekrandaki yere bağlıdır. Bazı film sitelerindeki korumalı videolar siyah görünebilir. Görüntü yalnızca bellekte işlenir; kaydedilmez, gönderilmez.

## OLED koruması

Ekran yanmasın diye koruma her zaman açıktır, kapatılamaz:

- 3 dakika dokunulmazsa yalnızca yavaşça gezinen bir saat ve üstünde yürüyen küçük bir kedi kalır. Kedi müzikte dans eder, işlemci yorulunca terler, gece uyur. Uyarılar birkaç saniyeliğine saatin yerine geçebilir.
- 30 dakika sonra ekran tamamen kararır. Bilgisayar kilitlenince hemen kararır. Uyarılar siyah ekranı hiçbir zaman açmaz.
- Saat ile simgeler her yarım saatte bir yer değiştirir.
- Ayna modunda noktaların en çok yaklaşık yarısı yanar. Aynı kalan parlak yerler 1 dakika sonra, sonra 5 dakikada bir kez daha kısılır. 10 dakika hiç değişmeyen görüntünün yerine gezen saat gelir.

## Kurulum

Gerekenler: Windows 11 ve USB ile bağlı Arctis Nova Pro Wireless dock. SteelSeries GG zorunlu değildir.

### Microsoft Store

**[Dock OLED Dashboard](https://apps.microsoft.com/detail/9NVJCJFHTXZL?hl=tr-TR)** uygulamasını ücretsiz yükle. Windows uyarı göstermez, güncellemeler kendiliğinden gelir. Yeni sürümler Microsoft incelediği için Store'a buradan birkaç gün sonra ulaşır.

Store sürümü ile aşağıdaki dosyadan yalnızca birini kullan, ikisi birlikte çalışmasın. Ayarlar birinden diğerine geçmez.

### GitHub'dan indir

1. **[ArctisOledDashboard.exe](https://github.com/erdaltyy/arctis-oled-dashboard/releases/latest/download/ArctisOledDashboard.exe)** dosyasını indir.
2. Çift tıkla ve **Evet** de.

Kullanıcı klasöründeki `ArctisOledDashboard` klasörüne kurulur, hemen açılır ve her oturum açılışında kendiliğinden başlar. Bunu ayarlardan ya da Windows'ta **Ayarlar > Uygulamalar > Başlangıç** listesinden kapatabilirsin. Yönetici izni gerekmez. Güncellemek için yeni sürümü indirip aynısını yap, ayarların korunur.

### Portable sürüm

Kurmak istemezsen **[ArctisOledDashboard-Portable.exe](https://github.com/erdaltyy/arctis-oled-dashboard/releases/latest/download/ArctisOledDashboard-Portable.exe)** dosyasını indir, kendine ait bir klasöre koy ve çift tıkla. Ayarlarını ve kaydını o klasörde tutar, ayarlardan açmadıkça Windows'la birlikte başlamaz. Kaldırmak için bu seçeneği açtıysan kapat, uygulamadan çık ve klasörü sil.

### Windows uyarı gösterirse

SmartScreen dosyayı ilk açışında durdurabilir. Dosya imzalı değil ve henüz az kişi indirdi, bu yüzden Windows onu tanımıyor. Uyarı her yeni sürümde yeniden çıkabilir.

Dosyayı bu sayfadan indirdiysen **Ek bilgi > Yine de çalıştır** seçebilirsin; yazılar biraz farklı olabilir. Önce dosyayı doğrulamak istersen SHA-256 değerini [sürüm sayfasında](https://github.com/erdaltyy/arctis-oled-dashboard/releases/latest) dosyanın yanında yazanla karşılaştır:

```powershell
Get-FileHash .\ArctisOledDashboard.exe
```

Virüs programın belirli bir tehdit adı söylüyorsa dosyayı çalıştırma ve [issue aç](https://github.com/erdaltyy/arctis-oled-dashboard/issues/new/choose). Uygulamayı kendin de derleyebilirsin (aşağıda).

## Ayarlar

Saatin yanındaki tepsi simgesine tıkla ya da Başlat menüsünde Arctis yaz. Windows simgeyi **^** okunun arkasına gizleyebilir; oradan görev çubuğuna sürüklersen hep görünür.

![Ayar paneli: dock modu, ayna modu ve bütün ayarlar](images/settings.tr.png)

Panelin üstünde dock ekranı canlı görünür. Fareyi bir kutunun üstüne getirince o ekranın örneği oynar. Değişiklikler hemen uygulanır, Kaydet düğmesi yoktur. Sağ üstteki ok paneli gizler; başka bir yere tıklayınca da gizlenir. Uygulamayı kapatmak için alttaki **Çıkış**'a bas.

Hava durumu için **Tüm ayarlar > Hava durumu**'nda şehrini ya da ilçeni arayıp listeden seç.

### Takvim

Takviminin gizli iCal bağlantısını **Tüm ayarlar > Takvim**'e yapıştırıp **Dene**'ye bas. Google Takvim'de bunu web sitesinde **Ayarlar > takvimin > Takvimi entegre et > iCal biçiminde gizli adres** altında bulursun. Outlook ve iCloud da takvimi yayımlayınca ya da paylaşınca benzer bir bağlantı verir.

Bu bağlantıya sahip olan herkes takvimini okuyabilir, kimseyle paylaşma. Uygulama onu yalnızca bilgisayarındaki `ArctisOledDashboard.ini` dosyasında tutar; bağlantıyı ve etkinlik adlarını kayda yazmaz. Tüm gün süren etkinlikler gösterilmez.

### Sıcaklıklar

Sıcaklık seçenekleri **Tüm ayarlar > Ekranlar** altında yalnızca bilgisayarın bu bilgiyi verebiliyorsa çıkar. Ekran kartı sıcaklığı çoğunlukla kendiliğinden okunur. Windows işlemci sıcaklığını uygulamalara vermez; [Core Temp](https://www.alcpu.com/CoreTemp/) ya da [HWiNFO](https://www.hwinfo.com/) açıkken onlardan okunur (HWiNFO'da **Shared Memory Support** açık olmalı). Bu uygulama sürücü kurmaz.

### Oyunda FPS

FPS, Windows'un kendi olay kayıtlarından sayılır, oyuna dokunulmaz. Windows buna yalnızca **Performans Günlüğü Kullanıcıları** grubundaki hesaplarda izin verir. Ayar panelinde **Tüm ayarlar > Ekranlar**'ı aç, **FPS için bir kez izin ver…** seç, yönetici onayını ver, sonra oturumu kapatıp aç.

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
- İnternete yalnızca hava durumu ve takvimin için bağlanır. [Open-Meteo](https://open-meteo.com)'ya yalnızca aradığın şehir adı ve seçtiğin yaklaşık konum gider. Takvim eklersen kendi sunucusundan 5 dakikada bir okunur. Ayrıntılar: [Gizlilik politikası](PRIVACY.tr.md).
- Claude uyarısı için bildirimi gönderen uygulamanın adına bakılır, metin okunmaz.
- Tek bir dock ve bilgisayarda denendi. Kullanmak kendi sorumluluğundadır.

## Sorun mu var?

[Issue aç](https://github.com/erdaltyy/arctis-oled-dashboard/issues/new/choose) ve şunları ekle: ne olduğu, ekran kartının modeli, Windows sürümün ve kullanıcı klasöründeki `ArctisOledDashboard\dock.log` dosyası (portable sürümde uygulamanın yanındaki `dock.log`). Kayıtta şarkı adı ya da bildirim metni yoktur, ama oynadığın oyunun adı ve hava derecesi bulunur; paylaşmadan önce göz at. `ArctisOledDashboard.ini` dosyasını paylaşma, içinde takvim bağlantın olabilir.

## Kaldırma

Ayar panelinde **Tüm ayarlar > Genel**'i aç, **Uygulamayı kaldır…** seç ya da Windows'ta **Ayarlar > Uygulamalar > Yüklü uygulamalar** listesinden kaldır. Ayarların, sen silene kadar `ArctisOledDashboard` klasöründe kalır.

## Kendin derlemek istersen

Ek program gerekmez, Windows'un kendi derleyicisi kullanılır. **Code > Download ZIP** ile indirip çıkar, klasörde PowerShell aç ve çalıştır:

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

Normal ve portable sürüm birlikte oluşur. Soru sormadan kurmak için `install.ps1` çalıştır.

---

Bu proje SteelSeries ile bağlantılı değildir. MIT lisansı ile paylaşılmıştır.
