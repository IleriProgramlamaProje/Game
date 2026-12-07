# BUYRUK APK

[buyruk.apk](buyruk.apk), 7 Aralık 2026'da `main` dalındaki `15a31f0` commit'inden üretilmiş Android debug paketidir. Sürüm adı 0.3.1, sürüm kodu 8. Pakette `buyruk-senaryo-0.3.1` içeriği, tek hükümdar Aras Bey, sinematik, kart ve mekân ekranlarının ortam sesleri ve ses türü ayarları var. Rüzgâr kısılmış, iç mekânlarda ocak, mum ve meşale öne çıkarılmıştır. Paket Godot debug anahtarıyla imzalıdır. Aynı anahtarla imzalanmış önceki 0.3.1 (kod 6 ve 7) kurulumlarının üzerine kurulabilir. Sonraki kaynak kodu ve arayüz değişiklikleri için APK yeniden dışa aktarılmalıdır; bu dosyanın daha yeni bir `main`den derlendiği varsayılmaz.

PNG kaynakları gibi APK de **Git LFS** ile saklanır. GitHub dosya sayfasındaki indirme düğmesiyle APK indirilebilir. Depoyu klonlayanlar `git lfs install` ve `git lfs pull` çalıştırmalıdır.

SHA-256: `acea4e72624017018387c5eb67ded29900da5ee0fb9f7a94eb504e727c7d27f6`

Yeni ders içi debug sürümü Game deposu kökünden doğrulama aracı ile üretilir:

```sh
python3 araclar/hikaye_android.py --godot "$GODOT" --cikti /tmp/buyruk-ders.apk
```

Bu paketin sürüm adı ve kodu dışa aktarma sırasında 0.3.1 ve 8 olarak verildi. Depodaki `game/export_presets.cfg`, imzalı 0.3.0 ders sürümünün değerlerini (kod 3) korur.

APK yenilendiğinde bu tarih ve SHA-256 da güncellenir. İmzalama anahtarları, yerel export kimlik bilgileri, `.idsig` yan dosyaları ve eski `kaydir-karar-ver-h1.apk` Git dışında tutulur. Kamu paketi için [M5 yayın hazırlığı](../docs/m5_yayin.md).
