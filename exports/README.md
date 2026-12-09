# BUYRUK APK

[buyruk.apk](buyruk.apk), 10 Aralık 2026'da `main` dalındaki `e38fa8f` commit'inden üretilmiş Android debug paketidir. Sürüm adı 0.3.3, sürüm kodu 10. Pakette `buyruk-senaryo-0.3.1` içeriği, tek hükümdar Aras Bey, sinematik, kart ve mekân ekranlarının ortam sesleri, ses türü ayarları ve bütün müzik var: Suno ile üretilen M00–M28 ile kodla üretilen parçalar. Bu sürümde altı bölümün bütün sinematikleri yenilenmiş görselleriyle gelir: dekorlar ve sahne eşyaları yeniden çizildi, karakterler dekorun ışığını ve ayak altı gölgesini alır ([görsel yenileme](../docs/gorsel_yenileme.md)). Paket Godot debug anahtarıyla imzalıdır. Aynı anahtarla imzalanmış önceki 0.3.1 ve 0.3.2 (kod 6–9) kurulumlarının üzerine kurulabilir. Sonraki kaynak kodu ve arayüz değişiklikleri için APK yeniden dışa aktarılmalıdır; bu dosyanın daha yeni bir `main`den derlendiği varsayılmaz.

PNG kaynakları gibi APK de **Git LFS** ile saklanır. GitHub dosya sayfasındaki indirme düğmesiyle APK indirilebilir. Depoyu klonlayanlar `git lfs install` ve `git lfs pull` çalıştırmalıdır.

SHA-256: `83eb9165200f02a70bf4b84b356fce36b11ac324a5c410eb75aff62631f3f73e`

Yeni ders içi debug sürümü Game deposu kökünden doğrulama aracı ile üretilir:

```sh
python3 araclar/hikaye_android.py --godot "$GODOT" --cikti /tmp/buyruk-ders.apk
```

Bu paketin sürüm adı ve kodu dışa aktarma sırasında 0.3.3 ve 10 olarak verildi. Depodaki `game/export_presets.cfg`, imzalı 0.3.0 ders sürümünün değerlerini (kod 3) korur.

APK yenilendiğinde bu tarih ve SHA-256 da güncellenir. İmzalama anahtarları, yerel export kimlik bilgileri, `.idsig` yan dosyaları ve eski `kaydir-karar-ver-h1.apk` Git dışında tutulur. Kamu paketi için [M5 yayın hazırlığı](../docs/m5_yayin.md).
