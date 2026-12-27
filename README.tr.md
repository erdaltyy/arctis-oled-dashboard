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
- **Saat başı 1 dakika:** hava durumu (konumunu yazarsan)

## OLED koruması

Ekran yanmasın diye koruma her zaman açıktır, kapatılamaz:

- 3 dakika dokunulmazsa yalnızca yavaşça gezinen bir saat kalır.
- 30 dakika sonra ekran tamamen kararır. Bilgisayar kilitlenince hemen kararır.
- Saat ile simgeler her yarım saatte bir yer değiştirir.

## Kurulum

Gerekenler: Windows 11 ve USB ile bağlı Arctis Nova Pro Wireless dock. Ek program gerekmez, Windows'un kendi derleyicisi kullanılır.

1. Bu sayfada **Code > Download ZIP** ile indir ve klasöre çıkar.
2. İstersen `ayarlar.ini` içine hava durumu için konumunu yaz.
3. Klasörde PowerShell aç ve sırayla çalıştır:

```powershell
powershell -ExecutionPolicy Bypass -File .\derle.ps1
```

```powershell
powershell -ExecutionPolicy Bypass -File .\kur.ps1
```

Uygulama `DockEkrani` adıyla kullanıcı klasörüne kurulur ve oturum açılınca kendiliğinden başlar. Ayarları sonradan oradaki `ayarlar.ini` dosyasından değiştirebilirsin.

### FPS için ek izin

FPS, Windows'un kendi olay kayıtlarından sayılır, oyuna dokunulmaz. Bunun için hesabının **Performans Günlüğü Kullanıcıları** grubunda olması gerekir. Yönetici PowerShell'de bir kez çalıştır, sonra oturumu kapatıp aç:

```powershell
Add-LocalGroupMember -SID S-1-5-32-559 -Member "$env:USERDOMAIN\$env:USERNAME"
```

Bu izin hesabındaki bütün programlar için geçerlidir. Geri almak için `Add` yerine `Remove` yaz. İzin vermezsen FPS dışındaki her şey çalışır.

## Ekran kartları

GPU yüzdesi ve FPS, Windows'un bütün markalar için ortak ölçümünden okunur; NVIDIA, AMD, Intel ve işlemciye dahili kartlar için ayrı program gerekmez. Birden çok kart varsa o an en çok çalışan gösterilir. Tek bir kartı sabitlemek için `ayarlar.ini` içine adından bir parça yaz: `ekran_karti = RTX`

Şimdiye kadar yalnızca Intel Arc A770 ve Intel UHD 730 ile denendi. NVIDIA ve AMD'de çalışması beklenir ama henüz denenmedi, sonucunu yazarsan seviniriz.

## Tuşlar

| Tuş | Ne yapar? |
|---|---|
| Scroll Lock (bazı klavyelerde `sc`) | Hava durumunu açar, kapatır. Müzik çalarken sırayla hava, CPU ve müzik |
| Scroll Lock, hızlıca iki kez | Ekran koruyucuyu açar, kapatır |
| Ctrl+Shift+F9 | Müzik çalarken CPU ekranına geçer, döner |

Hepsi `ayarlar.ini` içinden değiştirilebilir.

## Bilmen gerekenler

- Ses tekerleğini çevirince dock kısa süre kendi ses panelini gösterir.
- Dock'un kendi menüsü çalışmaya devam eder: tekerleği basılı tut.
- FPS yalnızca tam ekran ya da çerçevesiz oyunlarda görünür.
- İnternete yalnızca hava durumu için bağlanır ([Open-Meteo](https://open-meteo.com)) ve yalnızca yazdığın konumu gönderir.
- Tek bir dock ve bilgisayarda denendi. Kullanmak kendi sorumluluğundadır.

## Sorun mu var?

[Issue aç](https://github.com/erdaltyy/arctis-oled-dashboard/issues/new/choose) ve şunları ekle: ne olduğu, ekran kartının modeli, Windows sürümün ve kullanıcı klasöründeki `DockEkrani\dock.log` dosyası. Kayıtta şarkı adı ya da bildirim metni yoktur, ama oynadığın oyunun adı ve hava derecesi bulunur; paylaşmadan önce göz at.

## Kaldırma

Tepsi simgesinden **Çıkış** de, Görev Zamanlayıcı'daki "Dock Ekrani" görevini ve kullanıcı klasöründeki `DockEkrani` klasörünü sil.

---

Bu proje SteelSeries ile bağlantılı değildir. MIT lisansı ile paylaşılmıştır.
