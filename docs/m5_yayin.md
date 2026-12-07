# BUYRUK M5 yayın hazırlığı

0.3.0 Android ders sürümü, sürüm kodu 3. Ekip içeriğin proje kapsamında üretildiğini belirtti. Bu teslimde mobil kabul emülatörde yürütülür. Kendi telefonundaki deneme proje sahibinin tercihine bırakılmıştır. Üç kişilik tam oynanış çalışması bu teslimin kabul koşulu değildir. [Geliştirici dokümanı](senaryo/Buyruk-Gelistirici-Dokumani.pdf), s. 23–26.

## Görsel ve kayıt uyumu

- Tam senaryoya Orhan, Narin, Togan, Ahu, Kutalmış, Batur ve Eren için ayrı portreler eklendi. Aras’ın, Ahu’nun ve Togan’ın çocukluk ve gençlik çizimleri, Selcen’in gençliği ve Deniz’in yaşlılığı için sekiz ayrı çizim kullanıldı. Mevcut karakter çizimleri korunuyor.
- 19 S1 sahnesi, sahneye bağlı sekiz motiften birini kullanan sonlu Godot animasyonuyla açılır. Altyazı, duraklatma ve atlama mevcut kontrol akışında çalışır.
- Tam hikâyenin görsel eşlemeleri yeni içerik mührüne dahil edildi. Önceki `f541f1d3e5b96c030ae4c21ff67b68ff0c14970710b78aad681aad0d413a48ed` mühürlü beta kaydı aynı tohumla yeniden yürütülerek checkpoint’i birebir tutarsa güncel içerikle açılır. İlk başarılı işlem güncel mührü ve tek olay ilerlemesini atomik olarak yazar. Klasik oyun, demo ve İlk buyruk kayıt biçimi ayrı kalır.

## Doğrulama ve ders içi APK

İçerik mührü `9afb5f2c814614c7f0f1ed67612a9ffec1364e41edab6b56a822c54b02cfd8de`. Hikâye sahnesinde 82.188 kontrol geçti. 96 tam oyun yedi final sonucuna erişti. Simülasyonda ulaşılan durumlar kopyalanarak 134 özel kartın A ve B dallarının her biri sonuçtan sonraki adıma kadar yürütüldü. Android emülatöründe yeni S1 ekranı, eski VI. bölüm beta kaydının açılması ve sonraki kaydırmada aynı kaydın yeni mühürle bir olay ilerlemesi gözlendi.

İmzalı release çıktısı `exports/buyruk-0.3.0-ders-release.apk`. SHA-256 `af6a12fd5b68dfd90561010bf501f823b786b8ac4c6ac3972ce88f192ffbfe63`. İmza, 49 varlık eşlemesi ve APK içindeki iki font lisans belgesi doğrulandı. Paket mevcut proje test sertifikasıyla imzalandı.

Ders release derlemeleri Android 16 emülatöründe uçak modunda, Wi-Fi kapalıyken çalıştırıldı. 1080 × 2400 boyutta eski kayıttan açılan VI. bölüm kartı kaydırıldı ve Android ana ekrandan dönüşte sonuç ekranı korundu. 720 × 1280 boyutta Kırık Taç üzerinden epilog, karakter albümü ve son ekran oynandı. VI. bölümde ölçülen PSS yaklaşık 628 MiB. İki soğuk aktivite başlangıcında 1.480 ve 1.664 ms ölçüldü. 64 sunumluk pencerede kart beklerken ortalama 60,0 FPS, kaydırma çevresinde ortalama 57,3 FPS ve en uzun kare aralığı 47,6 ms ölçüldü. Mobil kare ve bellek verisi emülatör ile host GPU’ya aittir. Son imzalı APK eski beta kaydını açarak kaydırma sonucunu güncel mühürle diske yazdı.

AI ham kaynaktan yeniden üretilen 687 kartlık deste ve rol bazlı kalite raporu, repolardaki karşılıklarıyla bayt düzeyinde eşleşti. 113 AI testi geçti.

Game kökünden, `GODOT` Godot 4.7.2 .NET çalıştırıcısı olacak şekilde çalıştırın. Gereksinimler .NET SDK, Poppler, JDK, Android SDK ve aynı sürümün .NET Android export şablonlarıdır. Boş proje önbelleğinde önce `dotnet build game/Game.csproj` ve `"$GODOT" --headless --editor --path game --import` çalıştırın.

```sh
python3 araclar/hikaye_android.py --ders-surumu --godot "$GODOT" --apksigner "$APKSIGNER" \
  --cikti /tmp/buyruk-0.3.0-ders-release.apk
python3 araclar/hikaye_beta.py --godot "$GODOT" --apk /tmp/buyruk-0.3.0-ders-release.apk \
  --ai-python ../AI/.venv/bin/python --rapor /tmp/buyruk-denge.json
python3 araclar/hikaye_android.py --envanter > /tmp/buyruk-yayin-envanteri.json
```

Game GitHub iş akışı aynı içerik ve Godot testlerini PR’larda ve `main` güncellemelerinde çalıştırır. Kardeş AI deposundaki ortak sözleşme kontrolü yerelde `--ai-python` ile çalışır. APK doğrulaması gömülü JSON baytlarını, yazı tipi lisans belgelerini ve hikâye varlıklarının yüklenen eşleme hedeflerini kontrol eder.

Ders release komutundan önce Godot Android imzalama ayarına proje sertifikasını verin. `APKSIGNER` Android SDK aracını göstermeli. Test amacıyla debug derlemek için `--ders-surumu` ve `--apksigner` bayraklarını kaldırın ve ayrı bir APK yolu kullanın.

## İsteğe bağlı fiziksel cihaz ve oyuncu ölçümü

Düşük ve orta sınıf fiziksel telefonlarda paket SHA-256’sını, model/Android sürümünü ve her koşulun sonucunu kaydedin. Uçak modunda soğuk başlatma, kayıt yükleme, sahne geçişi, kaydırma, arka plana alma, PSS, kare süresi ve oturum sıcaklığı için [M4 adımlarını](m4_beta.md) izleyin.

5–7 saat hedefini ileride ölçmek için ilk oyun ve ekip tekrarlarında anonim oturum kodu, bölüm başına S1/S2/S3 aktif saniyesi ve karar sayısı kaydedin. S3’e karar okuma, kaydırma ve sonuç ekranı süresi dahildir. Ara ve uygulama arka plandayken geçen süreleri aktif süreye eklemeyin. CSV başlık satırı `kod,tur,bolum,s1_saniye,s2_saniye,s3_saniye,karar`. Kod `P01` biçiminde, tür `ilk` veya `tekrar` olur. Her oyuncu için 1–6 bölümler birer kez yer alır. Cihaz seri numarası, isim ve iletişim bilgisi toplamayın.

```sh
python3 araclar/hikaye_oyuncu_raporu.py olcumler.csv --apk-sha256 "$APK_SHA256" > /tmp/buyruk-oyuncu-raporu.json
```

## Kamuya açık paket

Bu içerikte 600 klasik kart, 10 H1 kartı ve 687 ortak hikâye kartı `sadece_ders` etiketli. Kamu ihracı bu içerikte kapanır. Ekipçe doğrulanan kaynak/lisans kayıtlarını veya dağıtım izni olan yedek içeriği aynı oyun sözleşmesiyle inceleyin. Depodaki eski UI çizimleri, portreler, ses ve kaynak anlatı için de yayın onayı envanterde doğrulanmalıdır. Dosyalara ait mevcut lisans belgeleri yazı tipleriyle birlikte pakete girer.

Kamu ön kontrolü `python3 araclar/hikaye_android.py --kamu --onay ONAY.json`. Onay JSON’unda `commit` yayınlanacak Game commit’ini, `imza_sha256` onaylı Android yayın sertifikasını gösterir. `lisans_kayitlari`, `--envanter` çıktısındaki üç grubun her biri için `sha256` ve `belge` alanlarını taşır. `m4_cihaz_raporu`, `m4_oyuncu_raporu` ve `ekip_onayi` kanıtların referansıdır. Araç kayıtların güncel kaynak ve sertifika özetleriyle eşleşmesini denetler. Belgelerin içeriğini ve gerçek yayın iznini ekip onaylar.

### Lisansı ekip onayı bekleyen varlıklar (6 Aralık)

Senaryo envanterinde (`Veri/Hikaye/Senaryo/varlik_envanteri.json`) 49 varlık `ozgun_proje_cizimi`; aşağıdaki 9 varlık `ekip_dogrulamasi_bekliyor`. Bunlar kullanıcı tarafından sağlanan görsel ve sesler ([arayüz notu](arayuz_assets.md)); pakette ayrı lisans belgeleri yok. Kaynağını bilen ekip üyesi kaydı `ozgun_proje_cizimi` ya da gerçek lisansıyla günceller, belgeyi `lisans_kayitlari` içinde gösterir. `hukumdar_bey.svg`'ye 6 Aralık'ta proje içinde yalnız Aras'ın kaş yara izi eklendi.

| Kimlik | Tür | Dosya |
| --- | --- | --- |
| `hukumdar_bey` | portre | `Assets/karakterler/hukumdar_bey.svg` |
| `carsi` | mekan | `Assets/mekanlar/carsi.svg` |
| `hazine_odasi` | mekan | `Assets/mekanlar/hazine_odasi.svg` |
| `kale_surlari` | mekan | `Assets/mekanlar/kale_surlari.svg` |
| `kervansaray` | mekan | `Assets/mekanlar/kervansaray.svg` |
| `koy_tarla` | mekan | `Assets/mekanlar/koy_tarla.svg` |
| `taht_salonu` | mekan | `Assets/mekanlar/taht_salonu.svg` |
| `demo_acilis` | sahne | `Sahneler/HikayeAcilis.tscn` |
| `demo_taht_sesi` | ses | `Assets/hikaye/taht_acilis.wav` |

Sinematiklerin ve kart ekranlarının ortam seslerinin çoğu kodla üretildi. `horoz`, `kisneme`, `koyun`, `dugun` ve `carsi` dosyaları ile `ordu` katmanındaki kişnemeler Freesound'daki CC0 alan kayıtlarından kesildi. Kayıtların adresleri [ses tasarımında](ses_tasarimi.md#dış-kayıtlar-cc0); CC0 atıf istemez.

Ön kontrol geçince onaylı yayın anahtarı Godot Android export ayarına dışarıdan verilir. Kamu APK üretiminde araç gerçek imzayı Android SDK `apksigner` ile doğrular.

```sh
python3 araclar/hikaye_android.py --kamu --onay ONAY.json --apksigner "$APKSIGNER" \
  --godot "$GODOT" --cikti /tmp/buyruk-0.3.0.apk
```

Oluşan kamu APK’sının SHA-256’sını, gerçek telefon smoke testini ve ekip inceleme bağlantılarını yayın kaydına ekleyin.
