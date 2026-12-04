# BUYRUK M6 yerel model entegrasyonu

Ana menüdeki **Yeni Oyuna Başla** hikâyeyi açar. Masaüstündeki genel kart yuvalarında oyun yerel Python model servisine dört devlet göstergesini ve hikâye planlayıcısının seçtiği rol ile konuyu gönderir. Varsayılan adres `http://127.0.0.1:8000/kart`. Farklı bir yerel adres için `BUYRUK_MODEL_URL` kullanılır.

- Özel senaryo kararları ve kriz kartları doğrudan senaryo paketinden gelir. Model cevabı rol ve konuya uymalı, yuvadaki gerekli ilişki tercihini karşılamalı ve kart biçiminden geçmelidir.
- Model kartı oyuncuya gösterilmeden önce kayıt geçmişine yazılır. Aynı kart, yön ve sonuç servis kapalıyken de geri yüklenir. Servis kapalı, yavaş veya geçersiz yanıt veriyorsa hikâyenin 687 kartlık çevrimdışı havuzundaki planlı kart gösterilir. Android hikâyede bu havuzu kullanır.
- **Ayarlar → Hikâyesiz Mod Oyna** ayrı bir geliştirici girişidir. Kendi 600 Gemma öğretmen kartına ve eski serbest oyun kayıtlarına sahiptir.

## Yerel modelle deneme

Servisin `--model` ve `--tokenizer` seçenekleri BUYRUK modelini açar. Testte gerçek üretim için yerel Gemma 4 E2B Instruct Q4_0 ve llama.cpp b12774 kullanıldı. Projeye özel ağırlığın eğitimi ekip görevi olarak sürüyor. [Kart API’si](../../Docs/api.md) · [Gemma model dosyası](https://huggingface.co/ggml-org/gemma-4-E2B-it-GGUF)

Bu bilgisayardaki kurulum Workspace kökünden üç terminalle çalıştırılabilir. Bunlar yerel GPU ve hazır dosyaların konumlarıdır.

```sh
M6_DIR="$PWD/.tools/m6"
RUNTIME="$M6_DIR/llama-b12774"
LD_LIBRARY_PATH="$RUNTIME" "$RUNTIME/llama-server" \
  -m "$M6_DIR/gemma-4-E2B-it-Q4_0.gguf" --device Vulkan1 -ngl 99 \
  -c 1024 -np 1 --reasoning off --alias gemma-4 --host 127.0.0.1 --port 18080
```

```sh
cd AI
.venv/bin/python -m ai.sunucu.kart_sunucusu --yerel-model-api http://127.0.0.1:18080/v1 --model-adi gemma-4
```

```sh
cd Game
BUYRUK_MODEL_URL=http://127.0.0.1:8000/kart "$GODOT" --path game
```

Yerel Gemma denemesinde doğrulamayı geçen canlı bir Hancı kartı Godot’ta kaydırılarak oynandı ve sonucu açıldı. Model sunucusunun üretim süresi 2,846 saniyeydi. Ayrı testte 2,5 saniyelik geçerli yanıt kabul edildi ve 3,2 saniyelik yanıt yedek desteye döndü. Bağlantı testi aynı zamanda eksik ve bozuk yanıtı, HTTP hatasını, oyun ortasında sunucunun kapanmasını ve eski kayıttan devam etmeyi sınar. Kısa model kartı ve 360 × 800 boyutta uzun model kartı sunumu grafik modunda kontrol edildi.

Aynı istemler ve tohumlarla altı rol-konu çifti üzerinde yapılan 12’şer üretimde serbest yanıtların 0/12’si, JSON şemasıyla kısıtlanan yanıtların 12/12’si kart biçimine uydu. Kısıtlı yanıtlardan 7’si içerik doğrulamasını da geçti. Bunların 4’ü 3 saniyelik oyun hedefi içinde, 3’ü servisin 2,9 saniyelik üretim bütçesi içinde tamamlandı. Bu küçük örneklem Gemma denemesine aittir. Projeye özel checkpoint ile kart kalitesi ve gerçek oynanış doğrulaması eğitimden sonra yapılır.

Game deposu kökünden doğrulama:

```sh
dotnet build game/Game.csproj
"$GODOT" --headless --path game res://Testler/ModelBaglantisiTesti.tscn
"$GODOT" --headless --path game res://Testler/ModelBaglantisiTesti.tscn -- --gercek-model=http://127.0.0.1:8000/kart
```

Birleşik akışın gerçek model testi için aynı kart servisi açıkken:

```sh
"$GODOT" --headless --path game res://Testler/ModelBaglantisiTesti.tscn -- --gercek-hikaye-model=http://127.0.0.1:8000/kart
```

Bu testte Bölüm II’nin normal havuzunda yerel Gemma bir Sınır Beyi kartı üretti. Kart kaydedildi, yüklendi ve normal hikâye arayüzünde karara bağlandı. Denetimli HTTP testi ayrıca model servisi kapatıldığında aynı kartın yüklenmesini ve sonraki yuvada çevrimdışı kartın açılmasını doğrular.
