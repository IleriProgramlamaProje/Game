# Windows EXE 1.0.1 — 6 Aralık 2026

## Düzeltmeler

Python gerçek sunucusu oyun projesindeki harici `game/Veri/tema.json` dosyasına bağlıydı. Oyun verileri PCK'e girdiği için EXE paketinde bu yol yoktu. Sunucunun ve test sunucusunun varsayılanı artık filtreyle birlikte `ai.ortak.ayarlar.TEMA_DOSYASI`; pakette gerçek dosya `docs/Docs/tema.json` konumunda. Göreli PROJE_DOCS_DIR değeri CWD'ye değil paket köküne göre çözülür. Paket hazırlama/sonlandırma dosyanın varlığını ve 23 tekil rolünü doğrular; PCK içindeki tema ile dış tema byte düzeyinde karşılaştırılır.

Escape, GeriDon içindeki sahne değişiminden sonra eski düğümün GetViewport çağrısını yapıyordu; düğüm o anda ağaçtan çıktığı için NullReferenceException oluşuyordu. SetInputAsHandled artık sahne değişiminden önce çağrılır. Eski menü testlerinin sahte sahne geçiş callback'i bu kopmayı gizliyordu; yeni regresyon testi gerçek ChangeSceneToFile ile üç kez geçiş yapar.

## Gerçek testler

| Kontrol | Sonuç |
|---|---|
| Python tema/API/havuz/doğrulayıcı/Bekçi regresyonu | 73 geçti. İlk kısıtlı çalışmada localhost bağlantısı WinError 10013 ile engellendi; aynı testler localhost erişimi verilerek 73/73 geçti. |
| Eksik/geçersiz tema paketleme önkoşulu | 2 test geçti; eksik dosya açık hata, geçersiz roller reddedildi. |
| Gerçek sahne sökümü Escape regresyonu | Başsız oyun çalıştırıcısında 3 gerçek geçiş, çıkış 0. Editör penceresi kullanılmadı. |
| Windows Release export | Yeni EXE/PCK ve Game.dll üretildi; son export günlüğünde ERROR/WARNING yok. |
| Çalışma klasöründen bağımsız EXE | İki kez C:/Windows/Temp çalışma klasöründen BUYRUK.exe başlatıldı; oyun ve sunucu otomatik açıldı. |
| Gerçek model, ilk açılış | Soytarı kartı ekranda görüldü. Aktif kartın kaynak alanı `model`; HTTP havuz teslimi 200/isabet. |
| Gerçek model, kayıttan devam | İkinci açılışta Kale Kumandanı kartı ekranda görüldü; kaynak `model` ve havuz isabeti yeniden doğrulandı. |
| Ön eğitimli model | İki başlangıçta SHA-256 677405c545358df827338cc517353d332dd6a648bfbaf92325442a872bf06369, 29.410.304 parametre, CPU, Bekçi açık. |
| Sunucusuz yedek deste | Yalnız başlatıcının sunucusu/işçisi kapatıldı; bağlantı reddi doğrulandı. Model kartından sonra altin-0001141 Çiftçi kartı geldi; kaynak altin_set ve bu kartta sağ karar işlendi. |
| EXE Ayarlar → Escape | Üç ayrı aç/dön işlemi geçti. İki EXE koşusunun Godot günlüklerinde ERROR, Exception veya NullReferenceException yok. |
| Kaydet/kapat/aç/yükle | Aynı Beyim, 3 karar, 0 yıl, 45/45/45/45, Beylerbeyi Ali/altin-0000709 korundu. Tam oyun anlığı, oturum kimliği ve karakter sözlüğü eşit. |
| Yükledikten sonra devam | Aynı hükümdarlıkta 4. karar işlendi; geçmiş 4, göstergeler 50/40/55/45. Sonraki kart gerçek model kaynağıyla geldi. |
| Normal kapanış | İki koşu çıkış 0; başlatıcı kapanışı kaydedildi. Son kapanışta paket süreci ve port 8000 dinleyicisi kalmadı. |

Paket Python'uyla farklı CWD ve göreli tema ayarında ortak modül yolları ayrıca denetlendi (`THEME_PATH_CHECK.json`). Modelin kaynak kaydı ve gerçek havuz teslim süreleri `MODEL_SOURCE_CHECK.json` içinde yalnız gerekli alanlarla verilir; bunlar uçtan uca bütün istekler için performans garantisi değildir. Ham oyun/test kayıtları, oturum kimlikleri ve günlükler dağıtıma alınmaz.

Bir model adayı son doğrulayıcı tarafından reddedildi; geçersiz kart oyuna verilmedi. Anlamsal/Türkçe içerik kusurları yine mümkündür; bu iş veri temizliği veya üretim kuralları değişikliği içermez. CPU hızlı kararlarda yedeğe ihtiyaç duyar. Temiz başka Windows cihazı, Android, bütün çözünürlükler ve 20 normal + 20 hızlı karar tam provası bu revizyonda yapılmadı. İmzasız dağıtımın başka cihazdaki Windows politikasıyla kabulü garanti değildir. Yeni eğitim ve sınav yapılmadı.
