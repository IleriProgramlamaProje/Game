# BUYRUK M4 beta

2 Aralık 2026 tarihli ilk beta ölçümü. Ders teslimi için mobil kabul emülatörde yapıldı. Güncel imzalı APK ve son ölçümler [M5 ders sürümü raporunda](m5_yayin.md) yer alır. [Geliştirici dokümanı](senaryo/Buyruk-Gelistirici-Dokumani.pdf), s. 23–26.

## Doğrulama

Godot .NET 4.7.2 ile 13 test sahnesi ve 3 hikâye paketi doğrulandı. Hikâye sahnesinde 81.914 kontrol, ortak kart sözleşmesiyle kardeş AI deposunda 113 test geçti. Dört içerik mührü doğrulandı. İmzalı ders içi Android APK’sında `game/Veri` altındaki JSON dosyalarının baytları ve senaryonun 43 varlık eşlemesinin derlenmiş hedefleri kontrol edildi. Görsel eşlemeler mevcut portreleri ve geçici çizimleri içeriyor.

| Geliştirici dokümanı | Çalıştırılan kontroller |
| --- | --- |
| QA01–03 | Eski 600 kart, v1/v2 sözleşmesi, etki sınırları, yön, geçersiz karar, yinelenen dokunma ve sahne atlama |
| QA04–05 | 31 karakter, 23 rol, yaşam durumu, rota eşitlikleri ve rota kartlarının ayrımı |
| QA06–08 | IV.06 ve IV.07 ilişki sınırları, V.06 tutumlarının dokuz kombinasyonu, üç darbe durumu ve Elif’in beş kaderi |
| QA09–12 | İlişki ve bilgiye bağlı kararlar, sabit sahneler, siyasi sonuç kilidi, iki Altın Çağ varyantı ve G1–G6 uyumu |
| QA13–15 | Sekiz kriz kartı, blok kotası, siyasi sonuç sonrası kart kısıtı, kayıt tekrarı, bozuk kayıt ve grafik doğrulama |
| QA16 | Küçük ve büyük ekran yerleşimi otomatik testte, Android’de çevrimdışı akış, arka plandan ve işlem yeniden açılışından dönüş. Gerçek cihaz ölçümleri açık. |
| QA17 | İçerik mührü ve eski kayıt denetimi. Kamu ihracı aracı hem kaynak dosyaları hem de hazır APK içindeki `sadece_ders` kartlarını reddetti. |

## Simülasyon

96 tohum, toplam 19.206 karar. Her koşu I. bölümden epiloga kadar oyun motoruna gerçek A/B kararları gönderdi. Tohum seçimi ve karar politikaları farklı sonuçları bulmak için yönlendirildi. Dağılım bu örneklemin sonucudur. Tüm olası karar dizilerinin kapsamı ve oyuncu tercih sıklığı için ayrıca veri gerekir.

| Siyasi sonuç | 96 koşuda | Tam karar izi tohumu | İzde karar |
| --- | ---: | ---: | ---: |
| Altın Çağ · ideal | 3 | 29 | 200 |
| Altın Çağ · mütevazı | 44 | 4 | 199 |
| Demir Taht | 4 | 2 | 199 |
| İki Sancak | 1 | 12 | 199 |
| Kırık Taç | 11 | 0 | 200 |
| Sessiz Veda | 14 | 24 | 200 |
| Son Han | 19 | 1 | 199 |

- Rotalar Barış 44, Divan 37, Kılıç 15. Kişisel kapanışlar G1–G6 sırasıyla 20, 10, 15, 32, 13 ve 6.
- I–VI bölüm karar sayıları sırasıyla 18, 28, 40–41, 48, 43 ve 22–24. Koşu başına 199–201 karar, medyan 200. 96 koşunun tamamı 180–220 hedef bandında.
- Koşu başına 8–23 kriz, medyan 16. 19.206 kararın 10.268’i ekranda sola verildi (%53,46). Normal kartların 3.634 / 7.198’inde kaynak yönü ekranda ters gösterildi (%50,49).
- Rapor her sonuç için VI.06’da siyasi sonuç kilitlenmeden hemen önceki düğümü, devlet ve ilişki değerlerini, 31 karakterin durumunu, olay bayraklarını ve günlük kayıtlarının kimliklerini içerir. Tam karar izinde kaynak A/B seçimi, ekran yönü ve uygulanan etkiler yer alır.

## Android emülatör testi

Android 16 (API 36.1), 1080 × 2400, 2 GB RAM, host GPU (Radeon 680M). Oyun uçak modunda ve Wi‑Fi kapalıyken açıldı. Hikâye menüsünden yeni senaryo başlatıldı. Android ana ekrana gidip oyuna dönüldüğünde kayıt baytları eşleşti. İlk sahne atlandığında kayıt `ch01_s01` düğümünden `ch01_s02` düğümüne bir olay ilerledi.

VI. bölümde 190 karar tamamlanmış sentetik kayıt açıldı. Sola kaydırma, sonuç ekranını açtı ve kayıt sıra numarasını 443’ten 444’e çıkardı. İşlem kapatılıp yeniden açıldığında sonuç ekranı ve kayıt aynı kaldı.

| Ölçüm | Emülatörde gözlenen |
| --- | --- |
| İşlem soğuk başlangıcı | Android `am start -W TotalTime` ile 1.669, 1.879 ve 1.886 ms. Bu ölçüm Android aktivitesinin açılışını kapsar. |
| Uygulama PSS | I. bölümde 679 MiB, VI. bölümde 719 MiB. Teker anlık ölçüm. |
| SurfaceFlinger sunumları | VI. bölümde kart beklerken 63 karede 60,0 FPS. Kaydırma çevresindeki 64 karede 53,9 FPS, en uzun kare aralığı 81,2 ms. Ölçüm Godot SurfaceView katmanına aittir. |
| Kaydırma ve kayıt | 250 ms ADB kaydırması başlatıldığından yeni kayıt okunana kadar 785 ms. Tek örnek, ADB işlem ve sorgu süreleri dahil. |

Emülatörün SwiftShader yazılım sürücüsünde Godot gölgeleyicisi GL uniform sınırını aştı ve oyun tuvali gri kaldı. Yukarıdaki ölçümlerde host GPU kullanıldı. APK 120 MiB olarak raporlandı. SHA-256 `a47399039ebb4dcf32108353160f09fc6c980ed99d9384f6e0e917494d3701a1`.

## Yeniden üretme

Game kökünde, Android SDK, JDK ve kullanılan Godot sürümünün .NET Android dışa aktarma şablonları kurulu olmalı. `GODOT` değişkeni Godot .NET çalıştırıcısını göstermeli.

```bash
python3 araclar/hikaye_android.py --godot "$GODOT" --cikti /tmp/buyruk-beta.apk
python3 araclar/hikaye_beta.py --godot "$GODOT" --apk /tmp/buyruk-beta.apk \
  --ai-python ../AI/.venv/bin/python --rapor /tmp/buyruk-denge.json \
  --mobil-kayit /tmp/buyruk-mobil-kayit
```

`--ai-python` ve `--mobil-kayit` isteğe bağlıdır. Mobil kayıtlar tohum 0 ile 0 ve 190 karar sonrasında oluşturulur. İlki ve ikincisi aynı içerik mührüne bağlıdır. Emülatör testlerinde boş uygulama verisi kullanın.

`python3 araclar/hikaye_android.py --kamu` kaynakları, `--kamu --apk APK` hazır çıktıyı denetler. Güncel paket 600 klasik kart, 10 H1 yedek kartı ve 687 ortak hikâye kartında `sadece_ders` içerdiği için iki denetim de kamu yayınına kapalı. Ders içi beta debug APK ile yürütülür.

## İsteğe bağlı gerçek cihaz ve oyuncu ölçümü

- Düşük ve orta sınıf fiziksel Android telefonlarda soğuk açılışı, I. ve VI. bölümde PSS’yi, uzun oturumda sıcaklığı, kaydırma tepkisini ve sahne geçişini ölçün. Aktif geçişlerde kare sürelerini en az 30 FPS hedefiyle karşılaştırın. Emülatör ölçümleri bu cihaz kabulüne dahil edilmedi.
- Senaryoyu ilk kez gören en az üç kişinin altı bölümü bitirdiği oturumları ve ekip tekrarlarını kaydedin. Anonim kodla her bölümde sahne okuma, kart kararı ve sonuç okuma sürelerini, toplam karar sayısını ve engelleri kaydedin. Duraklamaları oynanış süresinden ayrı tutun. Toplam aktif sürenin medyan ve aralığını 5–7 saat hedefiyle karşılaştırın. Bu çalışmada ilk oyuncu süresi ölçülmedi.
