# Sinematik görsel yenileme

Sinematiklerin arka planları ve sahne içi eşyaları sahne sahne yenileniyor. Fikir ve kurgu aynı kalıyor, çizimler değişiyor. İki sorunu çözüyoruz:

1. **Neyin ne olduğu anlaşılmıyor.** Eşyalar kodla çizilen düz çokgenlerdi. Örneğin I.03'te Orhan'ın kaftanı masada kızarmış et gibi duruyordu. Artık her eşya `game/Assets/hikaye/esya/` altında kendi SVG çizimidir. Bir eşyayı tanıtan ayrıntıları taşır: kaftanın kürk yakası, kordon düğmeleri ve kuşağı; tabutun yas örtüsü ve sırıkları.
2. **Karakterler havada duruyor.** Arka planlarda duvar ile zemin, karakterlerin ayaklarının hemen üstünde birleşiyordu. Bu yüzden karakterler duvara yapışık ya da havada görünüyordu. Karakterlerin üstüne düşen ışık da her sahnede aynıydı. Yenilenen her dekorda şu üç şey var:
   - zemin, karakterlerin ayaklarının gerisine kadar uzanır;
   - karakterin ve eşyanın ayağının altına yumuşak bir temas gölgesi düşer;
   - karakterler dekorun ışık rengini alır.

## Yöntem

Her sahne için:

1. **Mevcut durum.** Sahnenin metnini `game/Veri/Hikaye/Senaryo/sahneler.json` dosyasından okuyun. Sahnenin önemli anlarının karelerini alın:

   ```sh
   araclar/sinematik/kareler.sh ch01_s03:2,8,22,40.5
   python araclar/sinematik/pafta.py /tmp/pafta.png ch01_s03-2.png ch01_s03-22.png
   ```

   Kareler `game/.godot/testler/kareler/` altına 450×800 boyutunda yazılır. Replikler oyuncu hemen dokunmuş gibi kapanır.
2. **Dekor.** Dekor SVG'sini aynı kompozisyonla yeniden çizin. Kapı, pencere ve masa gibi kodun koordinat verdiği yerler yerinde kalır. Duvar–zemin çizgisi karakterlerin ayaklarının en az 40 birim gerisinde olmalı. Dekor `araclar/sinematik/ortamlar.html` içindeki katmanında güncellenir, sonra `python araclar/sinematik/ortamlari_aktar.py` çalıştırılır. Yeni dekorun `.import` dosyasında `svg/scale=2.0` olur.
3. **Eşyalar.** Kodda çokgenle çizilen her eşya `Assets/hikaye/esya/` altında bir SVG olur ve `Esya(...)` ya da `EsyaAlanda(...)` ile çizilir. Eşya SVG'leri iki kat çözünürlükle yazılır: `width`/`height`, `viewBox`'ın iki katıdır. Yeni eşya eklendikten sonra Godot bir kez içe aktarma yapmalıdır (`--headless --import`). Eşyanın rengi sahnede yanındaki karakterden ve zeminden ayrışmalıdır. Örneğin kaftan, kırmızı giyen Aras'ın ve kırmızı kilimin önünde lacivert oldu. Eşyaya ton olarak `EsyaTonu` verilir: dekor ışığının yarıdan biraz fazlası, karakterlerden daha hafif. Böylece eşya ortamın ışığını alır ama rengi kaybolmaz.
4. **Işık ve gölge.** Dekor `HikayeSahneIsigi.cs` içindeki `DekorIsiklari` listesine ışık rengi ve gölge koyuluğuyla eklenir. Listeye giren dekorda karakterlerin altına temas gölgesi düşer ve karakterler o ışığı alır. Taşınan ya da yere konan eşyalara `ZeminGolgesi(...)` eklenir. Işık, ton ve gölgeler yalnız `YenilenenBolumler` listesindeki bölümlerde yanar (şimdilik `ch01_` ve `ch02_`). Böylece paylaşılan bir dekor yenilense de denetlenmemiş bölümlerin tonu değişmez.
5. **Doğrulama.** Kareleri yeniden alıp önceki halleriyle yan yana koyun. Her önemli eşya tek bakışta tanınmalı, karakterler zemine basmalı. Dekor başka bölümlerde de kullanılıyorsa o sahnelerden de birkaç kare alın. Sonra hikâye testini ve ilgili bölümün çekim testini koşun.

### Godot'nun SVG çizicisiyle ilgili tuzaklar

Godot SVG'leri ThorVG ile çizer. Tarayıcıda doğru görünen bir çizim oyunda eksik çıkabilir:

- `<pattern>` dolguları desteklenmiyor; dolgu boş kalır. Taş örgüsü, çini ve baklava deseni gibi dokuları tek tek şekil olarak yazın.
- `clip-path` içindeki, yalnız `stroke` verilmiş `path`'ler `fill="none"` yazılmazsa çizilmez. Kafes, parmaklık ve çıta gibi çizgileri ince `rect`'lerle ya da `fill="none"` ile yazın.
- Bir dokuyu bir şeklin içinde tutmak için `clipPath` kullanın; yoksa doku gökyüzüne ya da komşu yüzeye taşar.

### Kart ekranı

Hikâye kartlarında sahne, sinematik dekorunun 159–519 arasındaki yatay bir kesitidir (`HikayeEkrani.SenaryoKartiniGoster`). Köyde kesit 223–583'tür. Köyün meydanı 500'de başlar; kesit kaymazsa sakinler evlerin dibinde durur. Kesit 480 × 720 çizim biriminde verilir ve dokunun gerçek genişliğine göre ölçeklenir. Böylece iki kat çözünürlükle içe aktarılan dekorlar da aynı yeri gösterir. `SahneGorunumu` kesitin altındaki zemini de çizer: kart kayarken karakterlerin altında düz renk yerine dekorun kendi zemini görünür. Her karakterin ayağının altına, çizimin arkasında kalan yumuşak bir temas gölgesi düşer.

Yatay ekranda çizim ekrandan dar kalırsa `SahneGorunumu` çizimin sol ve sağ kenarındaki birer piksellik sütunu yanlara uzatır, üstüne de ekran kenarına doğru koyulaşan bir karartma koyar. Böylece çizim ortada düz renkli bir kutu gibi kalmaz. Bu yüzden çizimlerin en dış sütununda yalnız sade duvar, gök ve zemin olmalı. Kenara değen bir ev ya da ağaç yana doğru bant gibi uzar.

Kart uçarken görünen sahneyi denetlemek için Bölüm I–II çekim testi, görünür pencerede her kart için ek bir `-ucus.png` karesi kaydeder (Bölüm I'de `<kart>-ucus.png`, Bölüm II'de `II-kart-<sıra>-ucus.png`).

### Ortak eşya çizicileri

`Masa`, `Defter`, `Kase` ve `Kandil` bütün bölümlerin çekimlerinde kullanılır. Bu yardımcılar artık eşya SVG'leriyle çizer: masa tabla, kuşak ve tornalanmış ayaklardan; defter `kagit`'tan; kase sırlı çini kaseden; kandil pirinç kandilden oluşur. Bunlar değişince sonraki bölümlerdeki sahneler de değişir.

Bölüm II'nin yardımcılarından `Kolye`, `HatiraTasi` ve `HaritaCizgileri` III. ve IV. bölümlerde de çağrılır; bunlar da artık `kolye`, `hatira_tasi` ve `harita` çizimlerini kullanır. Haritada Akçay kenti (52, 62), Karasu kenti (235, 108) ve Kızıl Geçit (146, 95) noktasındadır; çekimlerin bu noktalara verdiği halkalar ve yazılar yerinde kalır. `Tas` yalnız satranç renklerinde (krem ve 453438) `satranc_ak` / `satranc_kara` çizimini kullanır; IV. bölümdeki renkli taşlar eskisi gibi çizilir.

## Dekorların kullanımı

Dekorlar sahneler arasında paylaşılır. Bir dekor yenilenince onu kullanan bütün sahneler etkilenir. En çok kullanılanlar şunlar:

| Dekor | Çağrı |
| --- | --- |
| `arsiv` | 15 |
| `divan` | 11 |
| `oda` | 8 |
| `saray_onu` | 7 |
| `koridor`, `akcay_ovasi` | 6'şar |
| `vadi`, `elcilik_odasi` | 5'er |

## Durum

93 sinematik var:

| Bölüm | Sinematik | Yenilenen |
| --- | --- | --- |
| I | 12 | Tamamı |
| II | 11 | Tamamı |
| III | 12 | — |
| IV | 16 | — |
| V | 13 | — |
| VI | 29 | — |

### Bölüm I

Yenilenen dekorlar: `koy`, `kaleler`, `oda`, `avlu`, `cenaze`, `yas_odasi`, `koridor`, `divan`, `sofra`, `kabul`, `carsi_gun`, `saray_onu`, `arsiv`.

Eşya çizimleri (38): ahşap yüzey, akçe, bakır ayna, başak demeti, çekiç, defter, kaftan gövdesi ve kolu, kâğıt, kandil, kapı kanadı, kase, kasnak, kervan yükü, kılıcın üç parçası, kilitli sandık, kopuz, kova, koyun, masa ayağı, masa kuşağı, masa tablası, kilimli masa üstü, açık ve katlı mektup, minder, oda masası, örs, sargı kumaşı, sehpa, sepet, somun, tabut, yarım ekmek, yüzük kutusu, yüzük.

Her sahneden bir önce ve sonra çifti: [gorsel_bolum1.jpg](raporlar/gorsel_bolum1.jpg). I.03 pilotu: [gorsel_pilot_I03.png](raporlar/gorsel_pilot_I03.png).

### Bölüm II

Yenilenen dekorlar: `akcay_ovasi`, `saray_bahcesi`, `misafir_odasi`, `elcilik_odasi`, `dugun`. Çarşı, saray önü, kabul, sofra ve arşiv sahneleri Bölüm I'de yenilenen dekorları kullanır; bu bölümde onlara ışık, gölge ve eşya geldi.

- **Akçay ovası:** atlılar ön tepenin yamacında durur. Aşağıda ırmak, bentli su yolu, tarlalar ve iki köy; sağda Togan'ın gösterdiği kayalık sırt ve taş gözcü kulesi görünür. Atların altına gölge düşer.
- **Saray bahçesi:** duvar ile zemin 448'de birleşir. Girinti duvarın dibindedir (314, 433). Solda çocukların tırmandığı yaşlı dut ağacı, ortada çizgilerin çizildiği toprak alan, kenarlarda gül ve lale tarhları vardır.
- **Misafir odası:** duvar ile zemin 400'de birleşir. Sağdaki açık kapıdan Selim odaya girer ve zeminde durur. Ortada kafesli gece penceresi ve sedir, solda ibrikli raf nişi ve sandık vardır.
- **Elçilik odası:** iki sancak birbirinden ayrışır. Akçay'ınki kırmızı zeminde altın çınar, Karasu'nunki deniz yeşili zeminde dalgalardır. Masadaki örtüler aynı renklerdedir.
- **Düğün avlusu:** kemerli revak, fener ve flama dizileri, çiçekli ağaçlar. Orhan ile Kutalmış sekide bakır sinilerin ardında oturur. Avludaki vazolarda Selcen'in sonra deftere koyduğu çiçeklerden vardır.

Eşya çizimleri (16): armut, bakırcı tezgâhı, su tası, bahar çiçeği, çiçek vazosu, harita, hatıra taşı, kolye, kolye kutusu, masa örtüsü, balmumu mühür, oyuncak at, iki satranç taşı, düğün sinisi, mühürlü suret. Masa örtüsü ile mühür açık renk çizilir ve kodda devletin rengiyle boyanır.

Her sahneden bir önce ve sonra çifti: [gorsel_bolum2.jpg](raporlar/gorsel_bolum2.jpg).

### Mekânlar: sonsuz mod, harita ve dekorsuz kartlar

`game/Assets/mekanlar/` altındaki altı çizim (`taht_salonu`, `hazine_odasi`, `kale_surlari`, `carsi`, `kervansaray`, `koy_tarla`) dekorlarla aynı üslupta yeniden çizildi. Bu çizimler şu yerlerde kullanılır: sonsuz modun taht salonu ve harita ziyaretleri, hikâyede haritadan açılan mekânlar ve sinematik dekoru tanımlı olmayan kart düğümleri. Bölüm I–II'de bunlar I.01, I.02, I.04, I.07, I.09, II.04, II.08 ve kart havuzlarıdır; bu kartlar konuşanın rolüne göre mekân alır.

Çizimler 400 × 300 birimdir ve 1200 × 900 piksel içe aktarılır. Yerleşim `SahneGorunumu` ile bağlıdır:

- Taht kipinde hükümdar (200, 207) ayak noktasında 106 birim boyda durur. Konuşan (262, 272) noktasında 124 birim boydadır. Bu kip, rolün mekânı ne olursa olsun kullanılır. Bu yüzden her mekânda ortada, 200 dolayında hükümdarın basacağı zemin vardır: taht salonunda kürsünün üstü, ötekilerde kapının, kemerin ya da köy yolunun önü.
- Mekân kipinde sakinler 272–278 hizasında, 118 birim boyda durur. Arka duvar ya da sur dibi 190–200 arasındadır.
- Çizimin üst kenarının ortası (tavan, gök) ve alt kenarının solu (zemin) ekranın çizim dışında kalan yerlerini boyar. Kararma yalnız üstte ve alttadır; yan kenarlar sade kalır, yatay ekranda yana doğru uzar.

Mekân SVG'leri hikâye paketinin varlık envanterinde özetlidir. Çizim değişince `varlik_envanteri.json` içindeki `sha256` güncellenir ve manifest `araclar/hikaye_paketi_muhurle.py` ile yeniden mühürlenir. Eski içerik özeti `onceki_gorsel_hash` alanına, ondan öncekiler `eski_gorsel_hashleri` listesine geçer. Bu özetlerle yazılmış kayıtlar açılmaya devam eder.

### Bölüm I–II'nin kapanışı

- **V.01 bankı:** saray bahçesinin duvarı 448'e indiği için V.01'deki bank artık `tas_bank` çizimidir: kalın taş tabla, iki oymalı ayak ve kendi yer gölgesi. Bölüm V'te ışık kapalı olduğu için gölge çizimin içindedir.
- **Köy:** Bölüm III, IV ve VI'nın köy çekimlerinde oyuncular 480–510 hizasında durur. Köy dekoru bu çekimlerde 64 birim yukarı alınır (`KoyMeydani`). Böylece oyuncular Bölüm I'deki gibi meydanda, yalağın önünde ve örsün hizasında durur. VI.02 kartının kesiti de aynı nedenle aşağı kayar.

Önce ve sonra çiftleri: [gorsel_mekanlar.jpg](raporlar/gorsel_mekanlar.jpg).

### Açık konular

- `cenaze`, `kaleler` ve `dugun` dışındaki yenilenen dekorların hepsi sonraki bölümlerde de kullanılıyor. Bu sahnelerde yeni dekor görünür ama ışık ve gölge o bölüm yenilenene kadar kapalı kalır.
