# BUYRUK Windows demosu 1.0.1

Bu klasör 6 Aralık 2026'da **EXE üzerinden doğrulanan sürümün donmuş kaynaklarını ve dağıtımını** içerir. Dal güncel main (25799eb) üzerinden açılmıştır. Repo kökündeki daha yeni hikâye/sinematik projesi korunur; bu EXE'nin tam kaynak karşılığı burada `source/game` altındadır. Kök `game` klasörünü derlemek bu eski demo EXE'sini yeniden oluşturmaz.

## EXE ile oynama

Git LFS dosyalarının içeriğini indirin:

```powershell
git lfs install
git lfs pull --include="release/windows-demo-1.0.1/**"
```

[Doğrulanan Windows ZIP](dist/BUYRUK-Windows-x64-20261206.zip) dosyasının tamamını kısa, yazılabilir bir klasöre çıkarın (ör. `C:\BUYRUK`). İçindeki `BUYRUK-Windows-x64-20261206/BUYRUK.exe` dosyasını açın. EXE'yi yanındaki DLL/runtime/model klasörlerinden ayırmayın. ZIP, Git LFS'de saklanır; LFS pointer metni ZIP değildir. GitHub dosya sayfasındaki indirme düğmesiyle de gerçek içeriği edinebilirsiniz.

Godot editörü, Python kurulumu, .NET SDK veya komut gerekmez. Başlatıcı model sunucusunu arka planda açar; ilk yüklenirken veya sunucu kullanılamazken oyun yedek desteyle devam eder. **Yeni Oyun → Başla → Beyim/Hatunum** ile oynayın; kartı sağa/sola kaydırın. **Kaydet ve Çık**, ardından **Kayıtlı Oyun** ile kaldığınız yerden devam edin.

Kayıtlar `%APPDATA%\Godot\app_userdata\BUYRUK\hukumdarliklar`, günlükler `%LOCALAPPDATA%\BUYRUK-Demo\logs` altında oluşur. Kişisel/sentetik oyun kayıtları ve ham günlükler repoya alınmaz. Birim testlerinin kaynakları ve sabit örnek fixture dosyaları, çalıştırma sonrası kayıt dosyalarından ayrıdır.

## İçerik

- `source/game`: bu EXE'nin C# kodu, sahneleri, tema/görselleri ve 600 kartlık yerel destesi.
- `source/AI-github/ai`: gerçek üretici, HTTP sunucusu, havuz, Bekçi, son doğrulayıcı ve ilgili regresyon testleri. Eğitim iş akışları ve sınav verileri dahil değildir.
- [Ön eğitimli 30M checkpoint](source/exports/BUYRUK/30m-v3-karsilastirma/egitim/en_iyi.pt): Git LFS, SHA-256 `677405c545358df827338cc517353d332dd6a648bfbaf92325442a872bf06369`.
- [Tokenizer](source/AI-github/data/uretilen/egitim/duz/tokenizer.json): checkpoint ile eşleşen dondurulmuş dosya.
- `source/docs/Docs/tema.json`: Python modüllerinin ortak teması; oyun temasıyla aynı içerik.
- `tools/Launcher`: ZIP'teki BUYRUK.exe başlatıcısının C# kaynağı.
- `tools/Build-Windows.ps1`, `tools/package_runtime.py`: yeniden derleme/paketleme; orijinal ZIP'in Python/.NET runtime dosyalarını kullanır. İkinci bir runtime kopyası Git'e eklenmez.
- `docs`: son kabul raporu, gerekli kaynak kanıtı ve bağımlılık sürümleri. ZIP içinde tam dosya listesi/manifest/SHA-256 listesi vardır; ZIP yanındaki SHA dosyası arşivin tamamını kapsar.

## Kaynaktan yeniden oluşturma

Windows x64, .NET 10 SDK, Godot 4.7.2 **Mono** ve bu sürümün Windows x64 Mono export şablonları gerekir. Önce `git lfs pull` tamamlanmalıdır. Paket 30M **ön eğitimli** checkpoint'i kullanır; ince ayarlı sürüm dahil değildir.

```powershell
powershell.exe -NoProfile -File .\tools\Build-Windows.ps1 -ValidateOnly
powershell.exe -NoProfile -File .\tools\Build-Windows.ps1 -GodotExe "C:\Godot\Godot_v4.7.2-stable_mono_win64.exe"
```

Komutları bu klasörde çalıştırın. Çıktı `build/` altındadır; bu klasör Git'e girmez. Önceki çıktı otomatik silinmez. Yeni derlemenin ayrı EXE kabul testi gerekir; son kabul raporu orijinal ZIP içindir. Bu yayın işinde orijinal, doğrulanmış ZIP yeniden derlenmedi veya değiştirilmedi. Yeniden derleme sarmalayıcısının önkoşul kontrolü/sözdizimi ayrıca kontrol edilir; tüm yeniden derleme bu yayın işinde tekrarlanmaz.

Python kaynak testleri için ZIP'teki runtime bağımlılık sürümleri `docs/requirements-runtime.txt`, ek pytest sürümü `source/AI-github/requirements-test.txt` dosyasındadır. `source/AI-github` altında `python -m pytest ai/testler -q` yalnız eklenen ilgili çalışma zamanı testlerini çalıştırır; eğitim/sınav yoktur. Türkçe tema yolu CWD'den bağımsız çözülür.

## Doğrulama ve sınırlar

[Son kabul raporu](docs/WINDOWS_EXE_TEST_REPORT.md): 73 Python regresyonu, eksik/geçersiz tema için 2 kontrol, gerçek sahne geçişiyle 3 Escape kontrolü; görünür EXE'de iki açılışta model kartı, üç Ayarlar/Escape dönüşü, sunucusuz yedek karar ve kaydet/kapat/aç/yükle sonrası dördüncü karar geçti. `MODEL_SOURCE_CHECK.json`, yalnız gerekli kaynak/model özetlerini içerir; ham oturum kaydı değildir.

- CPU hızlı seçimlerde yedek desteye ihtiyaç duyar; havuz üretimi hızlandırmaz, gecikmeyi gizler.
- Bekçi/son doğrulayıcı biçimi denetler; **anlamsal doğruluk ve kusursuz Türkçe garanti değildir**.
- Bu revizyonda 20 normal + 20 hızlı tam prova, temiz ikinci Windows bilgisayarı, Android ve bütün ekran çözünürlükleri test edilmedi.
- Dağıtım imzasızdır; başka Windows cihazlarının uygulama denetimi çalıştırmayı engelleyebilir. Sistem sürücüleri/Windows bileşenleri paket dışındadır.
- Normal kapanış süreç temizliği doğrulandı; başlatıcı zorla sonlandırılırsa aynı garanti verilmez.
- Kartların mevcut ders kullanım lisansı ve üçüncü taraf bildirimleri korunur; bu yayın ticari kullanım izni iddiası değildir.
