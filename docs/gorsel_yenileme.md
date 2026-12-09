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

   Kareler `game/.godot/testler/kareler/` altına 450×800 boyutunda yazılır. Replikler oyuncu hemen dokunmuş gibi kapanır. Bir olaya bağlı çekim için sahne kimliğinin ardına olay eklenir: `ch03_s03+c010_a:33`, III.03'ü köye su yolu yardımı verilmiş gibi oynatır.
2. **Dekor.** Dekor SVG'sini aynı kompozisyonla yeniden çizin. Kapı, pencere ve masa gibi kodun koordinat verdiği yerler yerinde kalır. Duvar–zemin çizgisi karakterlerin ayaklarının en az 40 birim gerisinde olmalı. Dekor `araclar/sinematik/ortamlar.html` içindeki katmanında güncellenir, sonra `python araclar/sinematik/ortamlari_aktar.py` çalıştırılır. Yeni dekorun `.import` dosyasında `svg/scale=2.0` olur.
3. **Eşyalar.** Kodda çokgenle çizilen her eşya `Assets/hikaye/esya/` altında bir SVG olur ve `Esya(...)` ya da `EsyaAlanda(...)` ile çizilir. Eşya SVG'leri iki kat çözünürlükle yazılır: `width`/`height`, `viewBox`'ın iki katıdır. Yeni eşya eklendikten sonra Godot bir kez içe aktarma yapmalıdır (`--headless --import`). Eşyanın rengi sahnede yanındaki karakterden ve zeminden ayrışmalıdır. Örneğin kaftan, kırmızı giyen Aras'ın ve kırmızı kilimin önünde lacivert oldu. Eşyaya ton olarak `EsyaTonu` verilir: dekor ışığının yarıdan biraz fazlası, karakterlerden daha hafif. Böylece eşya ortamın ışığını alır ama rengi kaybolmaz.
4. **Işık ve gölge.** Dekor `HikayeSahneIsigi.cs` içindeki `DekorIsiklari` listesine ışık rengi ve gölge koyuluğuyla eklenir. Listeye giren dekorda karakterlerin altına temas gölgesi düşer ve karakterler o ışığı alır. Taşınan ya da yere konan eşyalara `ZeminGolgesi(...)` eklenir. Bölümler yenilenirken ışık yalnız denetlenmiş bölümlerde yanıyordu. Bölüm VI ile bütün bölümler yenilendi ve bu kapı kaldırıldı: listedeki dekor her sahnede ışık ve gölge verir. Bir dekorun ışığı değişirse onu kullanan bütün bölümlerin sahnelerinden kare alınıp denetlenir.
5. **Doğrulama.** Kareleri yeniden alıp önceki halleriyle yan yana koyun. Her önemli eşya tek bakışta tanınmalı, karakterler zemine basmalı. Dekor başka bölümlerde de kullanılıyorsa o sahnelerden de birkaç kare alın. Sonra hikâye testini ve ilgili bölümün çekim testini koşun.

### Godot'nun SVG çizicisiyle ilgili tuzaklar

Godot SVG'leri ThorVG ile çizer. Tarayıcıda doğru görünen bir çizim oyunda eksik çıkabilir:

- `<pattern>` dolguları desteklenmiyor; dolgu boş kalır. Taş örgüsü, çini ve baklava deseni gibi dokuları tek tek şekil olarak yazın.
- `clip-path` içindeki, yalnız `stroke` verilmiş `path`'ler `fill="none"` yazılmazsa çizilmez. Kafes, parmaklık ve çıta gibi çizgileri ince `rect`'lerle ya da `fill="none"` ile yazın.
- Bir dokuyu bir şeklin içinde tutmak için `clipPath` kullanın; yoksa doku gökyüzüne ya da komşu yüzeye taşar.

### Kart ekranı

Hikâye kartlarında sahne, sinematik dekorunun 159–519 arasındaki yatay bir kesitidir (`HikayeEkrani.SenaryoKartiniGoster`). Köyde kesit 223–583'tür. Köyün meydanı 500'de başlar; kesit kaymazsa sakinler evlerin dibinde durur. Kesit 480 × 720 çizim biriminde verilir ve dokunun gerçek genişliğine göre ölçeklenir. Böylece iki kat çözünürlükle içe aktarılan dekorlar da aynı yeri gösterir. `SahneGorunumu` kesitin altındaki zemini de çizer: kart kayarken karakterlerin altında düz renk yerine dekorun kendi zemini görünür. Her karakterin ayağının altına, çizimin arkasında kalan yumuşak bir temas gölgesi düşer.

Yatay ekranda çizim ekrandan dar kalırsa `SahneGorunumu` çizimin sol ve sağ kenarındaki birer piksellik sütunu yanlara uzatır, üstüne de ekran kenarına doğru koyulaşan bir karartma koyar. Böylece çizim ortada düz renkli bir kutu gibi kalmaz. Bu yüzden çizimlerin en dış sütununda yalnız sade duvar, gök ve zemin olmalı. Kenara değen bir ev ya da ağaç yana doğru bant gibi uzar.

Orhan'ın odasında kesit 129–489'dur; yoksa duvardaki portrenin atlısı üst çubuğun altında kalır.

Kart uçarken görünen sahneyi denetlemek için çekim testleri görünür pencerede her kart için ek bir `-ucus.png` karesi kaydeder: Bölüm I'de `<kart>-ucus.png`, Bölüm II'de `II-kart-<sıra>-ucus.png`, Bölüm III'te `III-kart-<sıra>-ucus.png` (III–IV çekim testi). Bölüm IV'ün kart kareleri `IV-<rota>-C<kart>.png` adıyla aynı testte yazılır. Bölüm V'in kart kareleri V–VI çekim testinde `V-kart-<sıra>.png` adıyla yazılır. Bölüm VI'nın kart kareleri aynı testte `VI-C<kart>.png`, devir görüşmeleri `VI-devir-C<kart>-<sıra>.png` adıyla yazılır. Havuz kartları koşudan koşuya değişebilir; önce ve sonra karşılaştırmasında kartlar sıra numarasıyla değil, konuşanı ve metniyle eşleştirilir.

### Ortak eşya çizicileri

`Masa`, `Defter`, `Kase` ve `Kandil` bütün bölümlerin çekimlerinde kullanılır. Bu yardımcılar artık eşya SVG'leriyle çizer: masa tabla, kuşak ve tornalanmış ayaklardan; defter `kagit`'tan; kase sırlı çini kaseden; kandil pirinç kandilden oluşur. Bunlar değişince sonraki bölümlerdeki sahneler de değişir.

Bölüm III'ün yardımcılarından `Balmumu` (mühür), `Basaklar` (elde başak demeti) ve elde tutulan belgedeki mühür (`TutulanBelge`) IV–VI. bölümlerde de kullanılır; bunlar artık `muhur` ve `basak_demeti` çizimleriyle çizilir. Bölüm II'nin yardımcılarından `Kolye`, `HatiraTasi` ve `HaritaCizgileri` III. ve IV. bölümlerde de çağrılır; bunlar da artık `kolye`, `hatira_tasi` ve `harita` çizimlerini kullanır. Haritada Akçay kenti (52, 62), Karasu kenti (235, 108) ve Kızıl Geçit (146, 95) noktasındadır; çekimlerin bu noktalara verdiği halkalar ve yazılar yerinde kalır. Bölüm III'ten beri kullanılan `Yazarken` (elde yazan kalem) `kalem` çizimini kullanır. `Tas` yalnız satranç renklerinde (krem ve 453438) `satranc_ak` / `satranc_kara` çizimini kullanır. IV. bölümde haritanın üstündeki ordu taşları `harita_tasi` piyonudur ve ordunun rengine boyanır.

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
| III | 12 | Tamamı |
| IV | 16 | Tamamı |
| V | 13 | Tamamı |
| VI | 29 | Tamamı |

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

### Bölüm III

Yenilenen dekorlar: `sinir_kapisi`, `gecit`, `yamac_alti`, `orhan_odasi`, `gece_bahcesi`. Arşiv, elçilik odası, köy, çarşı, Akçay ovası, misafir odası ve divan sahneleri önceki bölümlerde yenilenen dekorları kullanır; bu bölümde onlara ışık, gölge ve eşya geldi.

- **Sınır kapısı:** iki yanda kızıl kayalıklar, kayaların arasında teraslı buğday tarlaları ve kavaklar; önde iki burçlu sur ile kitabeli kapı kulesi. Kemerin ardında öte yakanın yolu ve ekinleri görünür. Kapı açıklığı x 196–284, eşik 440'tır (IV. bölümdeki kanatlar bu açıklığa oturur). Sungur artık kapı kulesinin üstünde, mazgalların önünde nöbet tutar. Sağ burcun dibindeki mermer çeşmenin iki yanında çocukların testileri durur.
- **Geçit:** gün batımında iki yanda kızıl kaya duvarları, geçidin ağzında uzak dağlar. Kervan yolu soldan aşağıdan sağa çıkar (ayak hattı y = 666 − 0,42x); I.01'in kervanı bu yolda yürür. III.04'te Eren ile Savcı tabanın arkasında, geçidin ağzına doğru yürür.
- **Yamaç altı:** bulutlu ikindide otlu yamaç, ortadan geçen patika ve patikanın ön kenarının altındaki kaygan, ıslak taş yüzü. Ön kenar (0, 516) – (200, 506) – (300, 503) – (480, 478) çizgisidir. III.05'te Aras bu kenardan sola, VI.05'te Togan sağa kayar. Eskiden kodla çizilen gri kaya kütlesi artık dekorun içindedir.
- **Orhan'ın odası:** ortada yaldızlı çerçevede Orhan'ın şaha kalkmış atı üstündeki portresi, köşelerinde yas şeridi. Solda kalkan, yay ve sadak; sağda kafesli pencereden düşen ışık ve sandık. Duvar ile zemin 420'de birleşir.
- **Gece bahçesi:** dolunay, yıldızlar, mazgallı bahçe duvarı ve sağda kemerli küçük kapı. Yol bu kapıya çıkar; III.06'da Ahu uzaklaşırken bu yolda yürür. Solda dalından fener sarkan yaşlı çınar, önde ay ışığını yansıtan havuz.

Eşya çizimleri (9): testi, toprak defteri (bazı aile adları kazınmış), köyün su yolu dilekçesi, aynı dilekçenin çaprazla işaretlenmiş boş tarlalı hâli, Togan'ın çocukluk kılıcı, kılıç askısı, beşik eskizi, içinde kurutulmuş çiçek olan deri kap, rota dosyasının kapağı. III.01'deki iki buyruk ve III.02'de Batur'un bıraktığı belge artık `suret` çizimidir; Selcen'in masasındaki aile mektubu `mektup_acik`'tır. Dosya kapağı açık renk çizilir ve kodda heyetin rengiyle boyanır.

III.03'ün köy çekiminde Gökçe'nin yanında anlamsız kalan zikzak çizgi kaldırıldı. Su yolu yardımı verilmediyse bunun izi arşivdeki dilekçenin altındaki boş tarla çizimindedir.

Her sahneden bir önce ve sonra çifti: [gorsel_bolum3.jpg](raporlar/gorsel_bolum3.jpg).

### Bölüm IV

Yenilenen dekorlar: `kale_meclisi`, `sinir_karakolu`, `kervan_hani`, `vadi` ve `cinar`. Divan, arşiv, elçilik odası, sınır kapısı, çarşı, köy, misafir odası ve gece bahçesi sahneleri önceki bölümlerde yenilenen dekorları kullanır. Bu bölümde onlara ışık, gölge ve eşya geldi. Rota seçimi sahneleri (`rota_divan`, `rota_kilic`, `rota_baris`) de ışık listesine girdi.

- **Kale meclisi:** kirişli tavan ve demir halkalı avize. Ortada altın çınarlı Akçay sancağı, iki yanında meşaleler var. Kemerli iki pencereden ordugâhın çadırları görünür. Solda mızrak sehpası ve kırmızı kalkan, sağda lamel zırh sehpası durur. Duvar ile zemin 400'de birleşir. Taş zeminde perspektifli derzler ve bir kilim vardır.
- **Sınır karakolu:** bulutlu güz göğü, kızıl kaya sırtları ve iki kuleli karakol. Kapı açıklığı sınır kapısıyla aynıdır: x 196–284, kemer tepesi 342, eşik 442. Kulelerde kırmızı flamalar, solda kazıklı barikat, sağda saman balyaları ve yalak var. Toprak yolda tekerlek izleri görünür.
- **Kervan hanı:** duvar ile zemin 430'da birleşir. Solda kemerli kapıdan güneşli avlu, revaklar ve çökmüş bir deve görünür. Ortada bakır kaplar, testiler ve çini kâselerle dolu raflar, kafesli pencere ve sedir yer alır. Sağda davlumbazlı ocakta ateş yanar; kazandan buhar çıkar, yanında odun yığını durur. Tavandan kuru biber dizileri sarkar.
- **Vadi:** gün batımında güneş ufka oturur; yanındaki dağlar alçalır ve güneş görünür kalır. Ovada kavaklı ırmak akar. Ön çayırda otlar, çiçekler ve taşlar var. Uzak sırttaki nöbetçiler 437–440 hizasında durur.
- **Çınar:** dekorun üstüne ayrı katman olarak çizilir. Alacalı gövde x 164–262 arasındadır, kökler 496'ya iner. Üç kalın dal ve gölgeli, orta, ışıklı yaprak kümelerinden oluşan sık bir taç var. Tacın sağ alt kenarı 250'nin üstünde kalır, böylece güneş görünür. Tacın en üst sırası koyu yeşildir; kamera taçtan yukarı kayınca ekranın üstü düz gölge olarak devam eder.

Eşya çizimleri (28): kale kapısı kanadı, yük arabası, tekerlek, kırık tekerlek, mızraklı nöbetçi ve kaftanı, mızrak, çocuk ve entarisi, fincan, bakır kâse, un, tuz ve kırmızı toprak torbaları, yırtık Akçay sancağı, sınır taşı ve üstündeki üç sancak işareti, kuru dal, menteşe, bohça, kurdele, harita taşı, ölçü kazığı, sancak direği ve bezi, kurucu kılıç, çoban değneği, mum.

- **Ortak yardımcılar:** `KapiKanatlari`, `Araba`, `Nobetci`, `Cocuk` ve `SuTasi` artık çizim kullanır. Kapı kanatları kemer açıklığına tam oturur, kapanırken menteşelerine doğru daralır. Nöbetçinin ve çocuğun kaftanı açık renk çizilir, kodda kumaş rengine boyanır. Nöbetçi mızrağını öne eğerek yolu keser. Bu yardımcılar V. ve VI. bölümlerde de kullanılır. O bölümlerde ışık kapalı olduğu için eski tonla çizilirler.
- **Sahne eşyaları:** IV.01B'de Savcı'nın üç torbası (un, tuz, geçitten alınmış kırmızı toprak) masaya iner. IV.02B'de Batur eski sınır taşının tozunu sildikçe üç sancak işareti belirir. IV.03'te Çiçek'in çorbası kâsede, Mahmud'un gösterdiği iş bakır kâsededir. Çocukların elindeki yanlış renkli bez Karasu kurdelesidir. Demir yeni kapı menteşesini, Alper bir askerin ailesine giden bohçayı gösterir. IV.04'te Kutalmış'ın elindeki Demirhan'ın kılıç parçasıdır. Kuru dalın iki yarısı ortada eğilip buluşur. Çınardaki üç çentik I.01'deki oyma yerindedir ve ağaçla birlikte salınır. IV.05–06'da masadaki iki fincan durur. IV.02D'de köyün toprağı, iki ölçü kazığı arasına gerilen iple yeniden ölçülür.
- **Sancak:** `Sancak` (I.01, I.03, II, IV ve VI) artık direk ve dalgalanan bez çizimidir. Bez dilimler hâlinde çizilir; serbest ucu rüzgârda daha çok dalgalanır, kıvrımların gölgeli yüzü koyulaşır.

Her sahneden bir önce ve sonra çifti: [gorsel_bolum4.jpg](raporlar/gorsel_bolum4.jpg).

### Bölüm V

Yenilenen dekorlar: `ust_avlu_bes`, `kriz_avlusu_bes` ve `safak_odasi_bes`. Arşiv, oda, divan, Orhan'ın odası, misafir odası, saray bahçesi ve koridor sahneleri önceki bölümlerde yenilenen dekorları kullanır; bu bölümde onlara ışık, gölge ve eşya geldi.

- **Üst avlu:** gün batımında güneş dağların üstünde, mazgallı avlu duvarının ardındadır. Ovada eski at sürme yolu kıvrılır; yol boyunca çit dikmeleri ve kavaklar var. Duvar güneşe karşı gölgede kalır, mazgal dişlerinin gölgesi taş zemine uzanır. Solda binek taşı, sağda at yalağı durur. Duvar ile zemin 442'de birleşir.
- **Kriz avlusu:** yıldızlı, rüzgârlı gece ve hilâl. Arkada iki katlı saray cephesi var: altta karanlık revak kemerleri, üstte kimi yanık pencereler. Ortada kapı kulesi ve demir çivili kapalı kapı; kanatların arasından ışık sızar. Duvar ile zemin 392'de birleşir. İki mangalın ışığı taş zemine düşer, rüzgârın savurduğu yapraklar zeminde dağınıktır.
- **Şafak odası:** büyük kemerli pencerenin (iç açıklık x 204–372, eşik 352) ardında şafak göğü, uzak dağlar ve Akçay'ın damları görünür. Bir damdan gecenin kargaşasından kalma ince bir duman yükselir. Pencerenin iki yanında açılmış kepenkler var. Solda kitaplı niş ve sandık, sağda işlemeli duvar örtüsü durur. Duvar ile zemin 446'da birleşir; pencereden düşen ışık tahta zemine ve kilime uzanır.

Eşya çizimleri (8): kamış kalem, mangal, kapı sürgüsü, masada duran portre çerçevesi ve tuvali, şafak güneşi, V.09'un balkonu, koridor kapısının aralığından görünen oda.

- **Ortak yardımcılar:** `Yazarken` ve `BesKalem` artık `kalem` çizimini kullanır; III–VI'daki yazma anları da değişti. `BesKolye` Selcen'in kolyesini `kolye`, `AltiYuzuk` Orhan'ın yüzüğünü `yuzuk` çizimiyle çizer. Bu yardımcılar VI. bölümde de kullanılır. `Sancak` ölçek, direk boyu ve rüzgâr alır. `Nobetci` ölçek alır; uzaktaki nöbetçiler eski boyda kalır.
- **Kriz avlusu:** sancaklar direk ve dalgalanan bez çizimidir. Darbe gecesinde sağdaki sancak ve muhafızları Togan'ın morunu taşır, rüzgâr sertleşir. Öteki durumlarda iki sancak da Akçay'ındır. Duvar diplerindeki kandillerin yerinde alevli iki demir mangal var. V.08'in savunmasında iki hizmetli kapının sürgüsünü taşır.
- **Koridor:** Bölüm I'de yenilenen koridorun zemini 474'te başlar. V.07, V.08 ve V.09'da karakterler bu çizginin üstünde, duvarın önünde duruyordu; artık 506–524 arasında, zeminde durur. V.07'deki nöbetçiler ve çocuklar yakın planda Aras'la aynı ölçektedir. Devrilen kandil lambrinin üstünden zemine düşer, kâğıtlar koridora saçılır. V.09'da Aras kapının sol kanadını içeri açar; aralıktan odasının kandil ışığı görünür.
- **V.09:** Orhan'ın portresi, metindeki gibi masada duran küçük, köşesi yas şeritli bir çerçevedir; yanında yüzük durur. Sabah Aras balkona çıkıp avluya bakar: taş payeler, kemer, korkuluk ve balkon döşemesi tek çizimdir. V.09'un sonunda güneş, sıcak hâlesiyle pencerede doğar.
- **V.04:** Kutalmış'ın gösterdiği iki minder `minder` çizimidir.

Her sahneden bir önce ve sonra çifti: [gorsel_bolum5.jpg](raporlar/gorsel_bolum5.jpg).

### Bölüm VI

Yenilenen dekor: `mahkeme_alti`. Bölüm VI'nın öteki sahneleri I–V'te yenilenen dekorları kullanır: çarşı, arşiv, divan, köy, yas odası, yamaç, Akçay ovası, elçilik odası, kriz avlusu, vadi ve çınar, saray önü, oda, sınır kapısı, koridor, avlu, misafir odası, şafak odası, gece bahçesi, saray bahçesi ve sofra. Bu bölümde hepsine ışık, gölge ve eşya geldi.

- **Mahkeme salonu:** taş tonozlu bir salon. Ortada demir parmaklıklı, sivri kemerli bir pencere var; üstünde Akçay çınarının taş kitabesi, iki yanında duvar kandilleri durur. Solda kayıt defterleriyle dolu bir niş, sağda demir çivili bir kapı var. Duvar ile zemin 432'de birleşir; pencereden düşen ışık taş döşemeye uzanır. Aras 477'de, Selim 478'de, İdris masanın ardında 453'te durur.

Eşya çizimleri (11): sandalye, boy aynası ve camı, sandığın gövdesi ve kapağı, katlanmış kaftan, arazi taşı, kese, yol taşı, kolye kutusunun gövdesi ve kapağı.

- **VI.01:** Demir'in örsü ve çekici Bölüm I'in `ors` ve `cekic` çizimleridir; çekiç bilekten döner. Elif yoksa arşivde onun sandalyesi boş durur.
- **VI.02:** Eren'in babasının sınır taşı `arazi_tasi` çizimidir: adı kazınmış, yüzü çiziklerle dolu eski bir taş.
- **VI.04:** Narin'in sandığı gövde ve kapaktan oluşur. Sandıkta iki çocukluk kılıcı (`cocuk_kilici`) ve katlanmış bir kaftan durur. Kapak kapanınca bunlar içeride kalır.
- **VI.05:** yoldaki taş `yol_tasi` çizimidir. Anıdaki dizgin dikişli bir deri kayıştır.
- **VI.07b:** Orhan'ın portresi divanın duvarında asılıdır. Bu, V.09'daki portrenin gölgesiz, duvara asılı hâlidir. Aras'ın yanındaki boş sandalye `sandalye` çizimidir.
- **VI.07c:** sınır kapısının kanatları Bölüm IV'ün `kale_kapisi_kanadi` çizimidir. Kanatlar artık Aras ile Batur'un arkasında açılır.
- **VI.07d ve VI.07f:** Aras'ın yanına aldığı kişisel eşyaları `bohca` çizimidir.
- **VI.08:** ayna, ayaklı eski bir boy aynasıdır (`boy_aynasi`). Odada sancağın, şafak odasında duvar örtüsünün önünde, yerde durur; pencerenin önü açık kalır. Yansıma camın içinde, çerçevenin arkasında çizilir. Sessiz vedada Aras'ın katladığı kaftan `katli_kaftan` çizimidir.
- **VI.09:** Ahu'nun taşı Bölüm II'nin `hatira_tasi` çizimidir: elde deri ipinden sarkar, masada ipiyle birlikte yatar. Ahu sonunda taşı deri kesesine koyar. Selcen'in kolye kutusu gövde ve kapaktan oluşur; kolye içine konunca kapak kapanır.
- **VI.07a ve VI.10:** çınar, IV.04'teki gibi vadinin üstünde rüzgârda salınır ve yaprak döker. Yılların geçişi, çınarın gövdesinde I.01'den kalan üç çentikle açılır. Bu çentikleri IV.04 ile ortak `CinarCentikleri` çizer. Narin'in aile sandığı da gövde ve kapaktan oluşur.
- **Işık:** bölüm kapısı (`YenilenenBolumler`) kaldırıldı. Karakter albümü de arşivin ışığını alır.

Her sahneden bir önce ve sonra çifti: [gorsel_bolum6.jpg](raporlar/gorsel_bolum6.jpg).

### Bölüm I–III'ün kapanışı

- **I.01 açılışı:** kardeşlerin kurduğu kılıç `kurucu_kilic` çizimidir. Vadi ve çınar Bölüm IV'te yeniden çizildiği için açılış da yeni dekoru kullanır.
- **I.02 (boş eyer):** masadaki mum `mum` çizimidir, alevi kodda titrer. Togan'ın elinden Aras'ınkine geçen yüzük `yuzuk` çizimidir.
- **I.07:** Kaya'nın elindeki değnek `coban_degnegi` çizimidir.
- **III.05 kartı:** Orhan'ın odasının kart kesiti yukarı kaydı; portrenin atlısı artık üst çubuğun altında kalmıyor.

### Mekânlar: sonsuz mod, harita ve dekorsuz kartlar

`game/Assets/mekanlar/` altındaki altı çizim (`taht_salonu`, `hazine_odasi`, `kale_surlari`, `carsi`, `kervansaray`, `koy_tarla`) dekorlarla aynı üslupta yeniden çizildi. Bu çizimler şu yerlerde kullanılır: sonsuz modun taht salonu ve harita ziyaretleri, hikâyede haritadan açılan mekânlar ve sinematik dekoru tanımlı olmayan kart düğümleri. Bölüm I–II'de bunlar I.01, I.02, I.04, I.07, I.09, II.04, II.08 ve kart havuzlarıdır; bu kartlar konuşanın rolüne göre mekân alır.

Çizimler 400 × 300 birimdir ve 1200 × 900 piksel içe aktarılır. Yerleşim `SahneGorunumu` ile bağlıdır:

- Taht kipinde hükümdar (200, 207) ayak noktasında 106 birim boyda durur. Konuşan (262, 272) noktasında 124 birim boydadır. Bu kip, rolün mekânı ne olursa olsun kullanılır. Bu yüzden her mekânda ortada, 200 dolayında hükümdarın basacağı zemin vardır: taht salonunda kürsünün üstü, ötekilerde kapının, kemerin ya da köy yolunun önü.
- Mekân kipinde sakinler 272–278 hizasında, 118 birim boyda durur. Arka duvar ya da sur dibi 190–200 arasındadır.
- Çizimin üst kenarının ortası (tavan, gök) ve alt kenarının solu (zemin) ekranın çizim dışında kalan yerlerini boyar. Kararma yalnız üstte ve alttadır; yan kenarlar sade kalır, yatay ekranda yana doğru uzar.

Mekân SVG'leri hikâye paketinin varlık envanterinde özetlidir. Çizim değişince `varlik_envanteri.json` içindeki `sha256` güncellenir ve manifest `araclar/hikaye_paketi_muhurle.py` ile yeniden mühürlenir. Eski içerik özeti `onceki_gorsel_hash` alanına, ondan öncekiler `eski_gorsel_hashleri` listesine geçer. Bu özetlerle yazılmış kayıtlar açılmaya devam eder.

### Bölüm I–II'nin kapanışı

- **V.01 bankı:** saray bahçesinin duvarı 448'e indiği için V.01'deki bank artık `tas_bank` çizimidir: kalın taş tabla, iki oymalı ayak ve kendi yer gölgesi. Gölgesi çizimin içindedir; ayrıca yer gölgesi eklenmez.
- **Köy:** Bölüm III, IV ve VI'nın köy çekimlerinde oyuncular 480–510 hizasında durur. Köy dekoru bu çekimlerde 64 birim yukarı alınır (`KoyMeydani`). Böylece oyuncular Bölüm I'deki gibi meydanda, yalağın önünde ve örsün hizasında durur. VI.02 kartının kesiti de aynı nedenle aşağı kayar.

Önce ve sonra çiftleri: [gorsel_mekanlar.jpg](raporlar/gorsel_mekanlar.jpg).

### Açık konular

Açık konu kalmadı. Bölüm VI yenilenmeden önce burada duran üç konu bu bölümde kapandı:

- Paylaşılan dekorlar (sınır kapısı, gece bahçesi, Orhan'ın odası, yamaç, vadi ve çınar, kriz avlusu, şafak odası) sonraki bölümlerde yeni çizimleriyle görünüyor ama ışık ve gölge almıyordu. Bütün bölümler yenilendiği için ışık kapısı kaldırıldı; bu dekorlar her sahnede ışık ve gölge verir.
- VI.07c'de sınır kapısının kanatları Aras ile Batur'un önüne düşüyordu. Kanatlar artık karakterlerden önce, onların arkasında çizilir.
- VI.08'de ayna, şafak odasında pencerenin önüne düşen düz dikdörtgenlerdi. Ayna artık ayaklı bir boy aynası çizimidir ve pencerenin yanında durur.
