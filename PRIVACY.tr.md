# Gizlilik politikası

[English](PRIVACY.md) | Türkçe

Bu politika **Dock OLED Dashboard** (Microsoft Store) ve **Arctis OLED Dashboard** (GitHub) için geçerlidir. İkisi aynı uygulamadır, Kodpen yapar.

Son güncelleme: 29 Aralık 2026

**Kısaca:** Uygulamada hesap, reklam ve takip yoktur, bize hiçbir şey göndermez. Yalnızca hava durumu ve takvim için, onları da sen ayarlarsan internete bağlanır.

## Bilgisayarında kullandığı bilgiler

Uygulama ekranı çizmek için bu bilgilere ihtiyaç duyar. Hiçbiri başka bir yere gönderilmez.

| Bilgi | Ne için |
|---|---|
| Çalan şarkının adı, sanatçısı, süresi ve albüm kapağı | Müzik ekranı |
| Bilgisayardan çıkan sesin yüksekliği | Ekolayzır. Ses yalnızca ölçülür, kaydedilmez. Mikrofon dinlenmez |
| Ekranda seçtiğin alan, yalnızca ayna modunda | Dock'ta göstermek. Görüntü yalnızca bellekte işlenir, kaydedilmez. Yalnızca alanın yeri ve boyu saklanır |
| Bildirim sayısı ve bildirimi gönderen uygulamaların adı | Sayı, uygulama ikonu ve Claude uyarısı. Uygulama bildirim metnini okumaz |
| İşlemci, bellek ve ekran kartı kullanımı, ekran kartlarının adı | Sistem ekranı |
| Tam ekrandaki programın adı ve karelerinin zamanı | FPS ve oyun sonu özeti |
| Klavye ve fareye en son ne zaman dokunduğun, bilgisayarın kilitli olup olmadığı | Yanma koruması. Yazdıkların okunmaz, uygulama yalnızca kendi kısayol tuşlarına tepki verir |
| Kulaklık pili, ses seviyesi, ANC ve mikrofonun kapalı olup olmadığı | Durum simgeleri |
| Windows kullanıcı adın ya da yazdığın isim | Açılıştaki karşılama |

## İnternete gönderilenler

**Hava durumu, yalnızca şehir ararsan ya da konum seçersen.** Uygulama Windows konumunu kullanmaz. [Open-Meteo](https://open-meteo.com)'ya şunları gönderir:

- aradığın şehrin adı ve dilin (Türkçe ya da İngilizce)
- seçtiğin konum, yaklaşık 1 km'ye yuvarlanmış olarak, hava durumu her alındığında (ayar dosyasına elle yazdığın koordinatlar yazdığın gibi gider)

Her web sitesi gibi Open-Meteo da IP adresini görür. Kayıtlarını 90 gün sonra sildiğini belirtiyor: [Open-Meteo gizlilik](https://open-meteo.com/en/terms#privacy) (İngilizce).

**Takvim, yalnızca takvim bağlantısı eklersen.** Uygulama takvimi yazdığın adresten yaklaşık 5 dakikada bir indirir. O sunucu, örneğin Google ya da Microsoft, isteği ve IP adresini görür. Etkinlik adları ve saatleri başka bir yere gönderilmez.

Bu bağlantılar şifrelidir (HTTPS). Bu bilgiler bize gelmez. Hiçbir veriyi satmayız ve paylaşmayız.

## Saklananlar

Her şey yalnızca senin bilgisayarında saklanır:

- **Ayar dosyası:** seçimlerin, yazdığın isim, hava durumu konumun ve takvim bağlantın. Düz metin dosyasıdır, kimseyle paylaşma: takvim bağlantısını alan kişi takvimini okuyabilir.
- **Kayıt dosyası:** saatiyle birlikte teknik mesajlar, oynadığın oyunların adı, ekran kartı, kulaklık durumu ve bulunduğun yerin sıcaklığı. Takvime ulaşılamazsa sunucusunun adı yazılabilir, bağlantın yazılmaz. Şarkı adı, etkinlik adı ve bildirim metni içermez. Yaklaşık 200 KB olunca silinip baştan başlar.

Şarkılar, albüm kapakları, takvim etkinlikleri ve bildirimler yalnızca uygulama çalışırken bellekte durur.

## Seçimlerin

- **Verilerini görmek ya da değiştirmek:** tepsi simgesine tıkla. Ayar dosyası **Tüm ayarlar > Genel**'den açılır.
- **Ayna modu:** ayarlarda **Dock modu**'nu seç. Uygulama artık ekrana bakmaz.
- **Hava durumu:** ayarlarda **Konumu sil** seç.
- **Takvim:** ayarlardaki takvim bağlantısını sil.
- **Bildirimler:** **Bildirim sayısı** ve **Claude seni bekleyince** seçeneklerini kapat ya da Windows gizlilik ayarlarından uygulamanın bildirim erişimini kaldır.
- **Albüm kapağı, ekolayzır ve FPS:** ayarlardan kapatınca uygulama bunları okumayı da bırakır. Ancak müzik ekranı olarak **Kapaklı** seçiliyse kapak okunur, **Geniş dalga** seçiliyse ses ölçülür.
- **Çalan şarkı:** kapatınca şarkı ekranda görünmez. Uygulama kedi dans edebilsin diye çalan şarkıya yalnızca bellekte bakmaya devam eder.
- **Hepsini silmek:** Store sürümünü kaldırınca ayarları ve kaydı da silinir. GitHub sürümlerinde kaldırdıktan sonra uygulamanın klasörünü sil.

## Microsoft Store ve GitHub

Microsoft Store'dan indirirsen indirme işlemi Microsoft'un [kendi gizlilik bildirimine](https://www.microsoft.com/privacy/privacystatement) tabidir. Microsoft bize özet sayılar ve çökme raporları gösterebilir. Bunları kimseyi tanımak için kullanmayız.

GitHub'da sorun bildirirsen yazdığın ve eklediğin her şey herkese açıktır. Kayıt dosyasını paylaşmadan önce içine bak.

## Çocuklar

Uygulama çocuklara yönelik değildir ve bilerek kimseden bilgi toplamaz.

## Değişiklikler ve iletişim

Uygulama bilgileri yeni bir şekilde kullanmaya başlarsa önce bu sayfa güncellenir. Eski halleri [sayfa geçmişinde](https://github.com/erdaltyy/arctis-oled-dashboard/commits/main/PRIVACY.tr.md) görünür.

Verilerin bize gelmediği için sana gösterebileceğimiz ya da silebileceğimiz bir şey yoktur. Soruların için [sorun bildir](https://github.com/erdaltyy/arctis-oled-dashboard/issues/new/choose), ama kişisel bilgi yazma.
