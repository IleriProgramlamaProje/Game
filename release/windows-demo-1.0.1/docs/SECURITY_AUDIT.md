# Yayın öncesi içerik ve sır kontrolü

Tarih: 6 Aralık 2026. Araç: resmî GitHub dağıtımından indirilen ve yayımlanmış SHA-256 listesiyle doğrulanan Gitleaks 8.30.1. Sır değerleri rapor/terminal çıktısında maskelendi.

- Güncel uzak main'in 46 erişilebilir commit'i tarandı: bulgu yok.
- Gönderilecek donmuş sürüm klasörü, kodlar ve belgeler tarandı: bulgu yok.
- Doğrulanan ZIP'in açılmış çalışma yükünde 168,82 MB içerik tarandı. İlk taramada 11 generic-api-key adayı bulundu; aşağıdaki kaynak bağlamları incelenerek gerçek erişim sırrı olmadıkları belirlendi. Yalnız bu satır parmak izlerini ayıran yerel inceleme listesiyle tekrar taramada ek bulgu yok. Geniş bir klasör/kural istisnası repoya eklenmedi.
- 10 MB üzerindeki model/native runtime ikilileri bu düzenli ifade taramasında atlandı. Bu dosyaların onaylı dağıtım SHA-256 eşleşmesi ve paket envanteri kontrol edildi. Checkpoint'in 32.377 baytlık `data.pkl` metadata girdisi kod çalıştırmadan ZIP okuyucuyla çıkarılıp ayrıca tarandı: bulgu yok. Bu kontroller hiçbir tarayıcının bütün olası sırları yakalayacağı garantisi değildir.
- Yayın commit'inin erişilebilir geçmişi de push öncesi yeniden taranmalıdır. LFS yükleme/uzaktan geri indirme doğrulaması içerik taramasından ayrı bir teslim kontrolüdür.

## İncelenen 11 aday

| Kaynak bileşeni | Konum | Neden sır değil |
|---|---|---|
| huggingface_hub | `_eval_results.py:62` | Kitaplığın örnek kullanım dokümanındaki verify_token değeri. |
| huggingface_hub | `cli/auth.py:65` | Kullanıcıdan alınan `token` değişkenini login'e ileten fonksiyon çağrısı; gömülü anahtar yok. |
| huggingface_hub | `constants.py:327` | Device-code OAuth akışının herkese açık istemci kimliği; istemci sırrı değil. |
| NumPy | `random/tests/test_generator_mt19937.py:29,30,35,36,41,42` | MT19937 rastgele sayı üretecinin sabit test durumundaki key/digest alanları. |
| PyTorch | `testing/_internal/common_modules.py:2845,2867` | Attention key-padding-mask değişkenleri; erişim anahtarı değil. |

Bunlar orijinal üçüncü taraf dağıtımının kod/örnekleri; kullanıcıya ait oturum dosyası değildir. Onaylı EXE ZIP'i değiştirilmedi. Kullanıcının kendi/test sırasında oluşturduğu hükümdarlıklar, ayar dosyaları, ham HTTP/oyun günlükleri, hesap önbellekleri, `.env`, PDB/derleme önbellekleri ve ilgisiz eğitim çıktıları seçilerek dışarıda bırakıldı. ZIP'in önceki gizlilik denetimi ve kaynak kanıtının gerekli alanları da `docs` altındadır.

Modelin kaynakta LFS dosyası olarak verilmesi yeniden derleme için gereklidir; aynı model oynanabilir, bağımsız dağıtımın içinde de bulunur. Eski dağıtım ZIP'leri, açılmış runtime'ın ikinci Git kopyası, ince ayarlı checkpoint'ler ve eğitim/sınav veri setleri bu sürüm klasörüne eklenmedi. Kaynak/test fixture dosyaları korunur; çalıştırmayla üretilmiş test kayıtları korunmaz.
