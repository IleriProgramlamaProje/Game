# BUYRUK ses tasarımı

Bu belge, Bölüm I–VI sinematiklerinin ortam seslerini sahne sahne listeler. Kart, mekân gezisi ve klasik oyun ekranlarının ortam sesi [Kart ve mekân ekranları](#kart-ve-mekân-ekranları) bölümündedir. Seslerin çoğunu kod ile kendimiz üretiyoruz; lisans durumları `ozgun_proje_sesi`. Kodla inandırıcı olmayan beş ses (horoz, kişneme, koyun, düğün, çarşı) CC0 lisanslı alan kayıtlarından kesildi; kaynakları [Dış kayıtlar](#dış-kayıtlar-cc0) bölümünde. Sinematiklerde seslendirme yok; konuşmalar altyazıyla akıyor. Bu yüzden oyuncunun mekânı duyması tamamen ortam katmanlarına ve sahnedeki eylem seslerine kalıyor.

- **Üretim:** [araclar/ses/ortam_sesleri_uret.py](../araclar/ses/ortam_sesleri_uret.py). Bu araç döngüleri ve olay seslerini OGG Vorbis olarak `game/Assets/hikaye/ses/` altına yazar. CC0 kayıtları [kayit.py](../araclar/ses/kayit.py) okur ve keser.
- **Karışım verisi:** [game/Veri/ortam_sesleri.json](../game/Veri/ortam_sesleri.json). Hangi dekorda hangi katmanın kaç dB çalacağı, hangi olayların hangi aralıkla duyulacağı ve sahnelerin vakit/hava bilgisi buradadır.
- **Oynatıcı:** `HikayeOrtamSesi.cs`. Ekranda görünen dekoru izler, katmanları 1,2 saniyelik geçişle değiştirir, seyrek olayları çalar ve sahne işaretlerini tetikler. Kart ve mekân ekranlarında aynı işi `MekanOrtamSesi.cs` yapar.

## İlkeler

1. **Dekor mekânı belirler.** Sinematik bir dekoru çizdiği anda o dekorun ortam tarifi devreye girer. Kesimde dekor değişirse katmanlar çapraz geçişle değişir. İki dekorda ortak olan katman, örneğin rüzgâr, kesilmeden sürer.
2. **Vakit ve hava sahneden gelir.** Aynı odada gündüz pencereden kuş, akşam ve gece cırcır duyulur; ocak ve mum akşam öne çıkar. Yağmur dış mekânda doğrudan, iç mekânda boğuk duyulur.
3. **Hatıra planları uzaklaşır.** Geçmişe dönen planlarda ortam alçalır ve tizleri kısılır. Böylece oyuncu anıyı şimdiki zamandan ayırır.
4. **Seyrek olaylar tekrar etmez.** Kuş ötüşü, öksürük, kâğıt ve zırh gibi kısa sesler her ortamda kendi aralığında rastgele zamanlanır. Her olayın iki ya da üç sağ/sol varyantı vardır ve hafif perde farkıyla çalar.
5. **Sahne işaretleri eylemi izler.** Kapı vuruşu, yüzük, nal ve satranç taşı gibi sesler çekim planındaki saniyeye bağlıdır. Ortam bunların altında kalır.
6. **Dönem ve yer.** Ses dünyası, Anadolu'da kurulmuş bir Türk beyliğinin saray, çarşı, köy ve sınırına göre kuruldu. Bu dünyada bakırcı çekici, koyun çanı, kervan çıngırağı, ishakkuşu, kopuz ve davul-zurna var. Kilise çanı, ezan, saat tıkırtısı ve barut sesi kullanılmaz.
7. **Düzeyler.** Döngüler yaklaşık −20 dBFS RMS, olay sesleri en çok −1 dBFS tepe değerle üretilir. Karışım düzeyleri JSON'daki dB değerleridir. Oyuncu bunları [ses ayarlarındaki](#ses-ayarları) altı kaydırıcıyla tür tür ölçekler.
8. **Rüzgâr fonda kalır.** Rüzgâr katmanları kuşun, suyun ve kalabalığın altında, eski düzeylerinin yaklaşık %15'inde (−16 dB) çalar. İç mekânda duvar ardındaki rüzgâr ancak sessizlikte duyulur (−18 dB). Oda ve salon tonu gibi sürekli gürültü yatakları da rüzgâr gibi duyulmasın diye 10 dB alçaktadır. İç mekânı ateş taşır: odalarda ocak ve mum, salon ve koridorlarda meşale gün boyu yanar.

## Ses kütüphanesi

### Ortam katmanları (döngüler)

Bütün döngüler periyodik üretilir. Gürültü frekans alanında döngü boyuyla sentezlenir. Olaylar ve yankı kuyrukları başa sarılır. Bu yüzden döngü noktasında tık ya da boşluk oluşmaz. 32 kHz, stereo.

| Katman | İçerik | Sentez | Süre |
| --- | --- | --- | --- |
| `oda_tonu` | Küçük taş odanın hava sesi | Alçak geçiren kahverengi gürültü, hafif oda yankısı | 24 sn |
| `salon_tonu` | Büyük taş salonun uğultusu | Geniş yankılı, yavaş dalgalanan alçak gürültü | 26 sn |
| `ocak` | Ocak ateşi: alev, çıtırtı, odun oturması | Alçak alev uğultusu, Poisson çıtırtıları, büyük patlamalar | 28 sn |
| `mesale` | İki meşale: rüzgârda titreyen alev | Bant geçiren alev gürültüsü, 8–14 Hz titreşim, çıtırtı | 22 sn |
| `mum` | Odadaki mumlar ve kandil | İnce, kıpırdayan alev; tek tük fitil çıtırtısı ve küçük kümeler; arada cereyanda titreyen alev. Sürekli gürültü yatağı bilerek ince. | 24 sn |
| `ruzgar_hafif` | Açık havada hafif esinti ve ot hışırtısı | Bantlara bölünmüş gürültüde esinti eğrisi | 30 sn |
| `ruzgar_sert` | Dağ geçidinde sert rüzgâr ve uğultu | Esinti eğrisi, dar bant ıslık, alçak uğultu | 30 sn |
| `ruzgar_ic` | Duvarın ardındaki rüzgâr, kepenk sarsıntısı | Boğuk esinti ve seyrek ahşap tıkırtısı | 28 sn |
| `yagmur` | Avluda yağmur: taşa düşen damla, oluk | Yoğun damla darbeleri, pembe gürültü, oluk akışı | 24 sn |
| `yagmur_ic` | Odadan duyulan yağmur | Boğuk yağmur, cama ve pervaza düşen damla | 24 sn |
| `damla` | Yağmur sonrası damlama ve su birikintisi | Seyrek kabarcık damlaları, açık hava yankısı | 26 sn |
| `yaprak` | Büyük ağaç ve bahçe yaprakları | Esintiye bağlı tiz tanecikli hışırtı | 28 sn |
| `cesme` | Taş yalağa akan çeşme | Su akışı ve yüzlerce kabarcık | 20 sn |
| `dere` | Ova su yolu ve dere | Alçak çağıltı ve kabarcık | 24 sn |
| `cirlak` | Gece cırcırböcekleri | 4–5 kHz darbeli taşıyıcılar, farklı uzaklıkta altı böcek | 24 sn |
| `kurbaga` | Uzaktan kurbağalar | Darbe katarları, uzak yankı | 26 sn |
| `kus_gun` | Gündüz kuş korosu: serçe, karatavuk, ispinoz | FM cıvıltı ve ıslık cümleleri | 32 sn |
| `kus_safak` | Şafak korosu, yoğun ve uzak | Daha çok kuş, uzun yankı | 32 sn |
| `tarla` | Ova: tarla kuşu, çekirge, böcek vızıltısı | Yüksek titrek ötüşler, darbeli çekirge, vızıltı | 30 sn |
| `pencere_gun` | Pencereden boğuk gün: kuş ve uzak şehir | `kus_gun` ve şehir uğultusunun boğuk karışımı | 30 sn |
| `pencere_gece` | Pencereden boğuk gece: cırcır, uzak köpek | Boğuk cırcır, seyrek uzak havlama | 30 sn |
| `sehir_uzak` | Saray dışından gelen şehir uğultusu | Uzak konuşma kalabalığı, tekerlek, çekiç | 30 sn |
| `carsi` | Yakın çarşı kalabalığı ve satıcı seslenmeleri | CC0 alan kaydı (Türkiye'de açık çarşı), çapraz geçişli döngü | 39 sn |
| `bakirci` | Bakırcı ve demirci çekiçleri | Kipli sentezle bakır levha, örs ve ritim | 24 sn |
| `han` | Han içi: alçak sohbet, kap kacak | Sıcak, yakın uğultu ve seramik tıkırtısı | 26 sn |
| `fisilti` | Divanda alçak sesle konuşanlar, kaftan hışırtısı | Fısıltı ve alçak uğultu, salon yankısı | 26 sn |
| `kalabalik_gergin` | Gece avlusunda gergin kalabalık | Yüksek sesli uğultu, bağırışlar, koşuşma | 24 sn |
| `uzak_kargasa` | Duvarın ardından kargaşa ve alarm davulu | `kalabalik_gergin` sesinin boğuk karışımı, uzak davul | 24 sn |
| `bayrak` | Rüzgârda sancak kumaşı | Düzensiz çırpınma darbeleri | 22 sn |
| `kervan` | Geçen kervan: büyük çıngıraklar, tekerlek, nal | Kipli çan, gıcırtı, yürüyüş ritmi | 30 sn |
| `koyun_canlari` | Otlayan sürünün çanları | Küçük çanların düzensiz kümeleri | 28 sn |
| `dugun` | Düğün: davul-zurna | CC0 alan kaydı (açık havada, ~75 m'den Türk düğünü), çapraz geçişli döngü | 35 sn |
| `kopuz_ezgi` | Deniz'in kopuzu | Karplus–Strong telleri, gövde rezonansı, Hüseyni dizisi | 32 sn |
| `ordu` | Kale dışında hazırlanan ordu | Uzak çekiç, zırh, nal, komut sesleri | 28 sn |

### Olay sesleri

Olay seslerinin her birinin iki ya da üç varyantı vardır. Her varyant farklı tohumla ve farklı stereo konumla üretilir. Oynatıcı bunlara ±%5 perde farkı ekler. İlk on bir tanesi önceki 12 kHz mono seslerin yerini alır ve aynı adla, çekim planlarındaki işaretlerden çağrılır. Eski `kapi` sesi bir vuruştu. Artık `kapi` açılan ve kapanan kapıdır, kapıya vuruş için `vurus` kullanılır.

| Ses | İçerik | Ses | İçerik |
| --- | --- | --- | --- |
| `nefes` | Derin nefes | `nal` | Toprakta nal vuruşu |
| `kapi` | Ahşap kapının açılışı, kapanışı ya da ağır kapı | `metal` | Yüzük, toka ya da kolye zinciri |
| `vurus` | Parmak eklemiyle ahşap kapıya vuruş | | |
| `kisneme` | At kişnemesi (CC0 kayıt) | `kopuz` | Tek kopuz vuruşu |
| `tas` | Taşın ya da satranç taşının tahtaya konuşu | `kagit` | Kâğıt çevirme |
| `ayak` | Taş zeminde tek adım | `yazi` | Altyazı daktilosu için kısa tık |
| `kus_serce` | Serçe cıvıltısı | `kus_karatavuk` | Karatavuk cümlesi |
| `guguk` | Guguk kuşu | `kumru` | Kumru ötüşü |
| `karga` | Karga | `atmaca` | Yırtıcı kuş çığlığı, dağ yankısı |
| `ishakkusu` | İshakkuşunun tek notası | `baykus` | Alaca baykuş |
| `kirlangic` | Ebabil sürüsünün geçişi | `horoz` | Köyde horoz ötüşü (CC0 kayıt) |
| `kopek` | Uzak köpek havlaması | `koyun` | Koyun melemesi; biri iki koyunun karşılıklı melemesi (CC0 kayıt) |
| `tavuk` | Tavuk gıdaklaması | `ari` | Yanından geçen arı |
| `at_horlama` | Atın burnundan solusu | `at_eseleme` | Atın toprağı eşelemesi |
| `adim_tas` | Taş koridorda geçen birkaç adım | `kosu` | Koşan adımlar |
| `oksuruk` | Öksürük, boğaz temizleme | `kumas` | Kaftan hışırtısı |
| `kapi_uzak` | Uzakta açılıp kapanan kapı | `tahta_gicirti` | Ahşap döşeme ya da sandalye gıcırtısı |
| `kepenk` | Rüzgârda kepenk sarsıntısı | `kalem` | Kamış kalem cızırtısı |
| `kandil_cit` | Kandil fitilinin cızırdaması | `odun_cat` | Ocakta odun patlaması |
| `fincan` | Seramik tıkırtısı | `kase` | Kâsenin tahtaya konuşu |
| `su_dok` | Testiden suyun dökülüşü | `muhur` | Mühür basılışı |
| `zirh` | Zincir zırh ve kemer şıngırtısı | `kilic_kin` | Kılıcın kınından çıkışı |
| `zincir` | Kapı zinciri | `tekerlek` | Geçen araba tekerleği |
| `can_tek` | Tek kervan çıngırağı | `cekic` | Örse vuruş |
| `koruk` | Demirci körüğü | `terazi` | Terazi kefesi ve sikke |
| `alkis` | Kısa kalabalık alkışı | `davul_tek` | Uzak davul vuruşları |
| `bagiris` | Uzaktan bağırış | `kilic_carpisma` | Uzak kılıç çarpışması |

## Ortam tarifleri (dekor başına)

Kesin dB değerleri JSON'dadır. Aşağıdaki tabloda katmanlar yüksekten alçağa sıralanır. Parantez içi, katmanın hangi vakitte çaldığını gösterir. Olaylarda verilen aralık, iki çalış arasındaki saniyedir.

| Dekor | Mekân | Katmanlar | Seyrek olaylar |
| --- | --- | --- | --- |
| `vadi`, `cinar` | Ulu Çınar ve vadi | kus_safak (şafak), kus_gun (gün/akşam), cirlak (gece), yaprak, dere, ruzgar_hafif | kus_karatavuk 6–14, guguk 18–40 (gün), kumru 14–30, ari 12–28 (gün), atmaca 30–60 |
| `kaleler` | Üç kale ve sancaklar | bayrak, ruzgar_sert | atmaca 10–20, zirh 8–16 |
| `gecit` | Kızıl Geçit | kervan, ruzgar_sert | atmaca 12–24, at_horlama 8–16 |
| `koy` | Köy: çeşme, demirci, sürü | koyun_canlari (gün/şafak/akşam), cirlak (akşam/gece), cesme, kus_gun (gün/şafak), ruzgar_hafif | horoz 20–45 (gün), kopek 14–30, koyun 10–22, tavuk 9–20 (gün), cekic 7–15 (gün), koruk 16–30 (gün) |
| `avlu` | Saray avlusu, ahırın önü | sehir_uzak (gün/akşam), ruzgar_hafif | at_horlama 7–15, at_eseleme 9–18, kus_serce 8–16 (gün), kopek 20–40 (gece) |
| `oda` | Aras ve Selcen'in odası | ocak, mum (akşam/gece), pencere_gece (akşam/gece), pencere_gun (gün), oda_tonu, kus_safak (şafak) | odun_cat 9–20 (akşam/gece), tahta_gicirti 18–40, kumas 15–30 |
| `cenaze` | Cenaze alanı, sabah | bayrak, sehir_uzak, ruzgar_hafif | karga 9–20, adim_tas 14–26, at_horlama 16–30, kumas 10–20 |
| `yas_odasi` | Narin'in odası | ocak, mum, pencere_gece (akşam/gece), pencere_gun (gün/şafak), oda_tonu | odun_cat 10–22, kumas 12–24, tahta_gicirti 20–40 |
| `koridor` | Saray koridoru | mesale, salon_tonu, ruzgar_ic | adim_tas 8–16, kapi_uzak 14–28, zirh 16–30 |
| `divan` | Divan salonu | fisilti, mesale, salon_tonu, pencere_gun (gün) | kagit 6–14, kumas 8–16, oksuruk 15–32, adim_tas 18–34, zirh 20–40 |
| `sofra` | Akşam sofrası | ocak, mum (akşam/gece), pencere_gece (akşam/gece), pencere_gun (gün), oda_tonu | fincan 6–14, kase 12–24, su_dok 20–40, odun_cat 10–20, kandil_cit 16–30 |
| `kabul` | Kabul odası | ocak, mum (akşam/gece), pencere_gun (gün/şafak), pencere_gece (akşam/gece), oda_tonu | kagit 10–20, kumas 12–22, fincan 18–36 |
| `carsi_gun` | Akçay çarşısı | carsi, bakirci (gün/şafak), sehir_uzak, ruzgar_hafif | kus_serce 8–16, terazi 10–22, tekerlek 16–32, tavuk 18–34, can_tek 20–40, kopek 22–44 |
| `saray_onu` | Saray önü meydanı | sehir_uzak, bayrak, ruzgar_hafif | zirh 7–15, at_horlama 10–20, kus_serce 9–18 (gün), kirlangic 18–36 (gün), adim_tas 12–24 |
| `arsiv` | Saray arşivi | mum, pencere_gece (akşam/gece), oda_tonu, pencere_gun (gün/şafak) | kagit 6–12, kalem 8–16, kandil_cit 10–20 (akşam/gece), tahta_gicirti 18–36 |
| `akcay_ovasi` | Akçay Ovası | tarla (gün/şafak/akşam), cirlak (gece), dere, ruzgar_hafif | kus_karatavuk 12–26, atmaca 20–40, at_horlama 14–28 |
| `saray_bahcesi` | Saray bahçesi | kus_gun (gün/şafak/akşam), cirlak (gece), cesme, yaprak | kus_karatavuk 7–15, kumru 12–24, ari 10–20 (gün), guguk 25–50 (gün), ishakkusu 6–12 (gece) |
| `gece_bahcesi` | Gece bahçesi | cirlak, cesme, kurbaga, yaprak | ishakkusu 4–9, baykus 18–36, kopek 30–60 |
| `dugun` | Düğün hatırası | dugun, ruzgar_hafif | alkis 10–20, kus_serce 12–24 |
| `misafir_odasi` | Misafir/konuk odası | ocak, mum (akşam/gece), pencere_gun (gün/şafak), pencere_gece (akşam/gece), oda_tonu | tas 14–28, fincan 14–28, kumas 12–24, odun_cat 12–24 (akşam/gece) |
| `elcilik_odasi` | Elçilik ve sınır konuk odası | mum, mesale (akşam/gece), pencere_gun (gün/şafak), pencere_gece (akşam/gece), oda_tonu | kagit 8–16, kalem 12–24, kumas 12–24, zirh 20–40 |
| `sinir_kapisi` | Kızıl Geçit kapısı | kervan, bayrak, cesme, ruzgar_sert | zirh 8–16, at_horlama 10–20, zincir 20–40, atmaca 18–36, can_tek 12–24 |
| `orhan_odasi` | Orhan'ın tozlu odası | mum, pencere_gun, oda_tonu, ruzgar_ic | tahta_gicirti 9–18, kepenk 16–32 |
| `yamac_alti` | Islak yamaç | damla, dere, ruzgar_hafif | at_horlama 10–20, karga 16–32, at_eseleme 12–24 |
| `kale_meclisi` | Kale meclisi | mesale, ordu, salon_tonu | zirh 6–12, kagit 10–20, kilic_kin 20–40 |
| `sinir_karakolu` | Sınır karakolu | bayrak, ocak, ruzgar_sert | zirh 6–14, at_horlama 9–18, atmaca 16–32, kilic_kin 18–36 |
| `kervan_hani` | Çiçek'in hanı | han, ocak, sehir_uzak | fincan 5–11, kase 9–18, su_dok 16–30, at_horlama 18–36, can_tek 14–28 |
| `ust_avlu_bes` | Sarayın üst avlusu, ikindi | bayrak, sehir_uzak, ruzgar_hafif | kirlangic 8–18, kus_serce 10–20, at_horlama 20–40 |
| `kriz_avlusu_bes` | Gece kriz avlusu | kalabalik_gergin, mesale, ruzgar_hafif | bagiris 4–9, kosu 6–12, zirh 5–10, kilic_carpisma 10–20, davul_tek 12–24, kopek 14–28 |
| `safak_odasi_bes` | Şafakta Aras'ın odası | kus_safak, mum, oda_tonu | horoz 16–32, tahta_gicirti 18–36, kumas 14–28 |
| `mahkeme_alti` | Mahkeme odası | fisilti, mesale, salon_tonu | oksuruk 8–16, kagit 7–14, kumas 9–18, adim_tas 16–30 |
| `hazine_odasi` | Hazine odası (yalnız kart ve mekân ekranı) | mesale, oda_tonu | kagit 9–18, terazi 10–22, metal 12–26, kalem 12–24, tahta_gicirti 20–40, muhur 24–48 |
| `kervansaray` | Kervansaray kapısı (yalnız kart ve mekân ekranı) | kervan, cirlak (gece), han, ruzgar_hafif | at_horlama 10–20, can_tek 10–22, kus_serce 10–20 (gün), tekerlek 16–32, kopek 25–50 |

Hava eklemeleri: Sahne `yagmur` ise dış dekorlara `yagmur`, iç dekorlara `yagmur_ic` eklenir. `damla` bütün dış dekorlara yağmur sonrası damlamayı ekler. `kargasa`, iç dekorlara `uzak_kargasa` katmanını ekler. Böylece kriz gecesinde divandan ya da koridordan dışarıdaki kargaşa duyulur.

## Kart ve mekân ekranları

Kart, sonuç, mekân gezisi ve klasik oyun ekranları aynı sahne görünümünü (`SahneGorunumu`) kullanır. Bu görünüm her zemin çizdiğinde `MekanOrtamSesi` o zeminin tarifine geçer. Sinematik dışında ortamsız ekran kalmaz.

- **Senaryo kartları** sinematik dekorunu gösterir ve o dekorun tarifini çalar. Kart, kendisini açan sinematiğin son vaktini, havasını ve kargaşasını sürdürür. I.02 yağmurlu gecede biterse ardından gelen kartta da boğuk yağmur ve gece katmanları duyulur. Hatıra şimdiki zamana taşınmaz. Kayıttan açılan kart, aynı bölüm kaynağının son sinematiğini esas alır; rota seçimi sahneleri sayılmaz.
- **Mekân çizimleri** JSON'daki `mekanlar` eşlemesiyle bir tarife bağlanır ve gündüz çalar:

  | Mekân çizimi | Tarif |
  | --- | --- |
  | `taht_salonu` | `divan` |
  | `koy_tarla` | `koy` |
  | `kale_surlari` | `kaleler` |
  | `hazine_odasi` | `hazine_odasi` |
  | `carsi` | `carsi_gun` |
  | `kervansaray` | `kervansaray` |

- **Düzey:** Kart okunurken ses dikkati bölmemeli. Bu yüzden katmanlar sinematik düzeyinin `kart_ortami.db` (−5 dB) altında çalar. Olay aralıkları da `aralik_carpani` (1,5) ile uzar.
- **Tek ses:** Aynı anda yalnız en son zemin çizilen görünür görünüm duyulur. Haritadan açılan mekân ziyareti alttaki kartı susturur; ziyaret kapanınca kartın sesi geri gelir. Sinematik açılınca kart görünümü gizlenir ve sesi 1,2 saniyede söner. Sinematiğin kendi ortamı başlar.
- **Testler:** Veri denetimi, her mekânın ve harita noktasının bir tarifi olduğunu kontrol eder. Senaryo testleri her kart ve sonuç ekranında ortamın çaldığını, vaktin önceki sinematikten geldiğini ve sinematik sırasında kart ortamının sustuğunu doğrular. Klasik oyun testi taht salonunda `divan`, gezilen mekânda o mekânın tarifini arar.

## Ses ayarları

Ayarlar ekranında ve oyun içi duraklatma menüsünde her ses türünün kendi kaydırıcısı var. Genel ses ana kanalı ölçekler. Müzik, ortam, efekt ve yazı kendi kanallarında çalar ve bu kanallar ana kanala akar. Rüzgâr ortam kanalında çalar: kaydırıcısı yalnız `ruzgar_` ile başlayan katmanların hedef düzeyine kazanç ekler (`HikayeAcilisSinematigi.DurumHedefleri`). Böylece hatıra süzgecinden de geçer ve ortam kaydırıcısıyla birlikte ölçeklenir. Düzeyler `user://ayarlar.cfg` dosyasına kaydedilir. Kaydırıcı oynatılınca o türden kısa bir örnek çalar; müzik o anda zaten duyuluyorsa müzik kaydırıcısı ayrı örnek çalmaz, çalan müzik yeni düzeyle sürer. Sıfıra çekilen tür tamamen susar, diğerleri etkilenmez. Rüzgâr örneği kaydırıcı oynadıkça yeni düzeyle sürer, bırakılınca susar. Geniş yatay ekranda kaydırıcılar ve hikâyesiz mod düğmeleri iki sütuna dizilir, ayarlar ekranı kaydırmadan sığar; telefonda tek sütundur.

| Kaydırıcı | Kanal | Kapsadığı sesler | Örnek | Kayıt anahtarı | Varsayılan |
| --- | --- | --- | --- | --- | --- |
| Genel ses | `Master` | Hepsi | `kopuz_1` | `ses` | %85 |
| Müzik | `Muzik` | Menü, sinematik ve kart ekranı müzikleri, bölüm açılışları ve vurgular. Kanalın üstünde hatıra süzgeci durur. Ayrıntı: [müzik planı](muzik_plani.md#oyundaki-müzik-sistemi). | `ozan_soran` | `ses_muzik` | %100 |
| Ortam sesleri | `Ortam` | Sinematik ve kart ekranı katmanları, seyrek olaylar. Sinematiğin `HikayeOrtam` kanalı (hatıra süzgeci) buraya akar. | `kus_karatavuk_1` | `ses_ortam` | %100 |
| Rüzgâr | `Ortam` (katman kazancı) | `ruzgar_hafif`, `ruzgar_sert`, `ruzgar_ic`; sıfırda bu katmanlar hiç çalmaz | `ruzgar_sert` katmanından 2,5 sn | `ses_ruzgar` | %100 |
| Sahne efektleri | `Efekt` | Çekim planındaki işaret sesleri (kapı, nal, yüzük, kılıç…) ve demo taht sesi | `kapi_1` | `ses_efekt` | %100 |
| Yazı sesi | `Yazi` | Sinematik altyazılarının daktilo tıkırtısı | `yazi_1` | `ses_yazi` | %100 |

Kaydırıcının kazancı düzeyin karesidir (`OyunAyarlari.KazancDb`): %70 yaklaşık −6 dB, %50 −12 dB, %25 −24 dB, %10 −40 dB. Kulak yüksekliği logaritmik duyduğu için kaydırıcının her yeri işe yarar; düz ölçekte %50 yalnız −6 dB'ye denk gelip kaydırıcının yarısı neredeyse hiç fark yaratmıyordu. Eski ölçekle kaydedilmiş ayarlar ilk açılışta aynı sesi verecek düzeye çevrilir (`olcek` anahtarı). Ana kanalın sonunda −0,5 dB tavanlı bir sınırlayıcı durur, müzik kanalında da efektlere yer açan yumuşak bir kısıcı vardır; ikisinin ayrıntısı [müzik planında](muzik_plani.md#oyundaki-müzik-sistemi).

Kanalları `OyunAyarlari.KanallariKur()` ana kanalın hemen arkasına kurar. Ses çalan her oynatıcı kanalını `OyunAyarlari.KanaliKur(tür)` ile alır. Menü testi her kaydırıcının yalnız kendi kanalını, rüzgâr kaydırıcısının yalnız rüzgâr katmanlarını değiştirdiğini ve kaydedildiğini, hikâye testleri de kart ve sinematik seslerinin doğru kanallarda çaldığını doğrular.

## Sahne sahne liste

Sütunlar:
- **Dekor sırası:** Kesimlere göre görünen dekorlardır. Ses, dekorla birlikte değişir.
- **Vakit/hava:** Senaryodaki sahne başlığından alındı.
- **Sahneye özel:** JSON'daki sahne kaydını gösterir. Burada ek katmanlar ve yeni ses işaretleri saniyeleriyle birlikte yazılıdır.
- **Plan işaretleri:** Çekim planındaki mevcut işaretlerdir. Bunlar yeni seslerle çalar.

### Bölüm I · Kuruluş ve yas

| Sahne | Dekor sırası | Vakit/hava | Sahneye özel | Plan işaretleri |
| --- | --- | --- | --- | --- |
| I.01 `ch01_s01` | vadi+çınar → kaleler (36,1) → geçit (41) → köy (44,3) → avlu (47,7) | şafak; 47,7'den sonra gece ve yağmur | Köyde 45,8'den sonra vakit geceye döner: cırcır girer, horoz susar. Kılıcın bölünmesinde (28,6) metal işareti kalır. | nefes ×3, nal ×3, metal, kişneme 49,2 |
| I.02 `ch01_s02` | oda → avlu (7,5) | gece, yağmur | Odada boğuk yağmur ve ocak; avluda yağmur ve atın solusu (12, 20) | vuruş ×3, nal ×4, metal 27,9 |
| I.03 `ch01_s03` | cenaze → yas odası (5,5) | sabah | Cenazede kopuz susar. Sancak inerken kumaş sesi, tabut taşıyanların adımları. Kargalar uzakta. | metal 5,1, kapı 29,3 |
| I.03 `ch01_s03_03` | koridor | sabah | Selim'in kutusu: kâğıt 5; kapı açılırken adım 25 | kapı 27 |
| I.04 `ch01_s04` | divan | gün | Divan dolu: fısıltı katmanı yüksek. Basamaktaki çizikte sessizlik için fısıltı 12–15 arası alçalır. | kapı 1,1, metal 19,6 |
| I.04 `ch01_s04_07` | koridor | gün | Togan'ın selamı: kumaş 2, zırh 3 | — |
| I.05 `ch01_s05` | sofra | akşam | Kaseler ve kandil: kase 3, su dök 7 | metal 1,5 |
| I.06 `ch01_s06` | kabul | gün | Mektup açılır: kâğıt 2, mühür 13 | — |
| I.07 `ch01_s07` | çarşı → divan (6,5) | gün | Demir'in çekici, Kaya'nın sürüsü (koyun 1,5) | metal 3, 3,7 |
| I.08 `ch01_s08` | saray önü | ikindi | Ekmek el değiştirir: kumaş 5; muhafız zırhı | metal 13,2 |
| I.08 `ch01_s08_03` | saray önü | ikindi | Eren'in vedası: adım 8 | — |
| I.09 `ch01_s09` | arşiv | gece | Tek kandil. Nöbetçi adımları 30; yüzük masaya 33,5 | metal 33,5 |

### Bölüm II · Tahtın Gölgesinde

| Sahne | Dekor sırası | Vakit/hava | Sahneye özel | Plan işaretleri |
| --- | --- | --- | --- | --- |
| II.01 `ch02_s01` | Akçay Ovası | sabah | Dörtnal yarışı: nal işaretleri. Duruşta atın solusu 13 ve 34 | nal ×6 |
| II.01 `ch02_s01_04` | Akçay Ovası | sabah | İniş: at eşeleme 7 | nal ×5 |
| II.02 `ch02_s02` | çarşı → saray önü (12,2) | gün | Deniz'in kopuzu ilk 12 saniye ezgi olarak çalar. Bakır tabaklar parlar. | metal, kopuz ×3 |
| II.02 `ch02_s02_07` | çarşı → ova (21) | gün | Dört dize: kopuz ezgisi ilk 18 saniyede alçak | kopuz ×4 |
| II.03 `ch02_s03` | saray önü → kabul (16,5) | öğle | Karasu heyeti: nal, zırh 4, sancak | kapı 2, nal 2,6 |
| II.04 `ch02_s04` | bahçe → saray önü (41) → bahçe (80) | akşam; 12–91 arası hatıra ve gün | Çocukların bahçesi: arı, guguk, çeşme. Heyetin ayrılışı: nal, kişneme 76 | nal 19, 78, 79 |
| II.05 `ch02_s05` | oda (sofra) → düğün (19) → kabul (41) → misafir odası (47…) | akşam; 19–41 arası hatıra ve gün | Düğünde davul-zurna ve alkış; kolye: metal | metal ×3 |
| II.05 `ch02_s05_04` | sofra → arşiv (13) | akşam | Kurutulmuş çiçek ve harita: kâğıt 14 | — |
| II.06 `ch02_s06` | kabul → misafir odası (15…) | akşam | Satranç: taş işaretleri | taş ×3, kapı 59,6 |
| II.07 `ch02_s07` | elçilik odası | gün | Belgeler örtüye: kâğıt 2, 14 | — |
| II.08 `ch02_s08` | elçilik odası | akşam | İki mühür: mühür 3 | kapı 32,5 |

### Bölüm III · Geçmişin Bedeli

| Sahne | Dekor sırası | Vakit/hava | Sahneye özel | Plan işaretleri |
| --- | --- | --- | --- | --- |
| III.01 `ch03_s01` | arşiv | sabah | Belgeler yan yana: kâğıt 4, 20 | taş 2,2, kapı 18,3, taş 47 |
| III.02 `ch03_s02` | sınır kapısı → sınır kalesi odası (20) | öğle | Ortak çeşme ve kervan; kale odasında rüzgâr duvar ardında | nal ×2, taş 22 |
| III.03 `ch03_s03` | arşiv → köy (16) → arşiv (29) | gün | Köyde sürü ve horoz | taş 30 |
| III.04 `ch03_s04` | arşiv → çarşı/geçit (4) | akşam | Eren'in hanı ya da kervanı | kapı 5,2 |
| III.05 `ch03_s05` | Orhan'ın odası → ova (18) → yamaç (30) | gün; 18–41 arası hatıra | Gençlik yarışı: nal; tozlu oda: gıcırtı | nal ×3 |
| III.05 `ch03_s05_03` | arşiv | akşam | Kutalmış'ın görüşmesi | kapı 1,5 |
| III.06 `ch03_s06` | misafir odası | akşam | Beşik eskizi: kâğıt 3 | — |
| III.06 `ch03_s06_03` | misafir odası → gece bahçesi (19) | akşam → gece | Bahçede ishakkuşu ve çeşme | kapı 19,2 |
| III.06 `ch03_s06_06` | gece bahçesi | gece | — | — |
| III.06 `ch03_s06_aciklik` | misafir odası | gece | — | kapı 1,4 |
| III.07 `ch03_s07` | divan | gece | Üç heyet: mühür masaya 15 | — |
| III.07 `ch03_s07_05` | divan | gece | — | taş 5,1 |
| III.07 rota görüşmeleri (`ch03_s07_rota_*_gorusme`, dört sahne) | divan | gece | İki heyetle eşitlik görüşmesi | — |

### Bölüm IV · Üç Yol

| Sahne | Dekor sırası | Vakit/hava | Sahneye özel | Plan işaretleri |
| --- | --- | --- | --- | --- |
| IV `rota_divan`, `rota_kilic`, `rota_baris` | divan / kale meclisi / elçilik odası | gün | Seçilen yolun dosyası açılır | taş 2 (Divan), metal 2 (Kılıç), taş ×2 (Barış) |
| IV.01D `ch04_s01d` | saray önü → divan (6) | gün | Kapıda yurttaş sırası: şehir uğultusu yüksek | kapı 3 |
| IV.01D `ch04_s01d_07` | divan | gün | — | taş 4 |
| IV.02D `ch04_s02d` | saray önü → köy (8) → arşiv (15/33) | gün | Sınır taşları ölçülür: taş, adım | taş 9,8, 19 |
| IV.01K `ch04_s01k` | kale meclisi | sabah | Pencere dışında ordunun hazırlığı | metal 2, taş 20 |
| IV.02K `ch04_s02k` | karakol → kapı (9) → köy (18) | gün | Kapı kapanır: zincir 9,5; su tası: su dök 30 | metal 2, nal ×2 |
| IV.02K `ch04_s02k_05` | sınır karakolu | gün | — | — |
| IV.01B `ch04_s01b` | elçilik odası | gün | Savcı'nın örnekleri: kâğıt 4 | taş 3 |
| IV.02B `ch04_s02b` | sınır kapısı | öğle | Kervan tekerleği 18 (Savcı'nın “Tekerlek” repliği) | nal ×2, taş 8 |
| IV.02B `ch04_s02b_04` | sınır kapısı | öğle | — | taş 5 |
| IV.03 `ch04_s03` | çarşı → han (6) → çarşı (21) | akşam | Han: ocak, sohbet, bakır kâse | metal 22 |
| IV.03 `ch04_s03_04` | çarşı | akşam | Hasat hazırlığı; kopuz ezgisi 16'dan sonra | kopuz ×4 |
| IV.04 `ch04_s04` | vadi+çınar | ikindi | Çınar yaprakları, dere | metal 5 |
| IV.05 `ch04_s05` | misafir odası | gün | — | kapı 1,5, 33 |
| IV.06 `ch04_s06` | misafir odası → oda (5/22) | gece | Mektup açılır: kâğıt 6 | taş 2 |
| IV.07 `ch04_s07` | arşiv | gece | — | taş 5 |
| IV.07 `ch04_s07_04` | oda → gece bahçesi (22) → arşiv (42) | gece | — | kapı 2,5, taş 32, kapı 51 |

### Bölüm V · Parçalanan Hanedan

| Sahne | Dekor sırası | Vakit/hava | Sahneye özel | Plan işaretleri |
| --- | --- | --- | --- | --- |
| V.01 `ch05_s01` | arşiv → bahçe (13) → arşiv (41) | gün | Ahu bankın yanında: çeşme, kumru | taş 4, 13,9 |
| V.02 `ch05_s02` | oda | akşam | — | kapı 3, taş 8 |
| V.02 `ch05_s02_03` | oda | akşam | Kolye masaya iner | metal 26 |
| V.03 `ch05_s03` | arşiv → divan (18) → Orhan'ın odası (24) | gece; 24'ten sonra hatıra | Suretler mühürlenir: mühür 6 | taş 5, kapı 13,4, taş 21 |
| V.03 `ch05_s03_04` | oda | gece | Elif kalemin yanına su bırakır: su dök 5 | taş 4 |
| V.04 `ch05_s04` | misafir odası | gün | Boş minderler: sessiz oda | metal 28, kapı 42,8, taş 72 |
| V.05 `ch05_s05` | üst avlu | ikindi | Eski at yolu: ebabil, sancak | nal ×2 |
| V.06 `ch05_s06` | divan → kriz avlusu (30) | akşam → gece, kargaşa | Divan duvarı ardında kargaşa | taş 5, kapı 30,8 |
| V.07 `ch05_s07` | arşiv → kriz avlusu (10) → arşiv (19) → koridor (38) | gece, kargaşa | Rüzgâr kapıya vurur: kepenk 3; kâğıt hışırtısı ve dışarıdaki adımlar kalır | kapı, ayak ×3, kâğıt (Elif dalları) |
| V.08 `ch05_s08` | oda → koridor (13) | gece | — | taş 14,8 |
| V.08 `ch05_s08_guvenlik` | kriz avlusu → divan (8) | gece, kargaşa | — | — |
| V.09 `ch05_s09` | oda → koridor (11) → şafak odası (25) | gece; 25'ten sonra şafak | Cemal kapıyı çalar; şafakta kuşlar | vuruş ×2 |
| V.09 `ch05_s09_03` | şafak odası | şafak | Yüzük takılır | metal 4,7 |

### Bölüm VI · Final

| Sahne | Dekor sırası | Vakit/hava | Sahneye özel | Plan işaretleri |
| --- | --- | --- | --- | --- |
| VI.01 `ch06_s01` | çarşı → arşiv (12) → divan (39) | sabah | Demir'in çekici yeniden başlar: örs 2, 3 | metal 4, taş 40 |
| VI.02 `ch06_s02` | köy → divan (12) | gün | Kazınmış sınır taşı: taş | taş 3 |
| VI.03 `ch06_s03` | mahkeme | gün | İdris defteri açar: kâğıt 2 | kapı 6 |
| VI.03 `ch06_s03_03` | mahkeme | gün | Hüküm: dinleyici fısıltısı alçalır | taş 11 |
| VI.04 `ch06_s04` | Narin'in odası | akşam | Sandık kapanır: kapak 3 | kapı 5,6 |
| VI.05 `ch06_s05` | yamaç → ova (9) → yamaç (16…) | gün, yağmur sonrası; 9–16 arası hatıra | Çamurlu yamaç, damlama; tutuş anında ses yavaşlar | nal 3, taş 9,4, nefes 24 |
| VI.06 `ch06_s06` | divan → elçilik odası (9) | gün | — | taş 7,8 |
| VI.06 `ch06_s06_04` | divan → elçilik odası (10/40) | gün | — | taş 33 |
| VI.06 `ch06_s06_son_meclis` | divan → elçilik → kriz avlusu (16) | gün | Son meclis | taş 5, 13 |
| VI.06 `ch06_s06_devir_*` | divan | gün | Devir: sessiz salon | taş 4–5 |
| VI.07A `ch06_s07a` | divan → vadi+çınar (9) | gün | Ortak mühürler; çınarda kopuz | taş, kopuz ×2 |
| VI.07B `ch06_s07b` | saray önü → divan (9) → oda (49) | gün | Meydanda tezahürat: alkış; boş salonda yalnız dışarıdan gelen ses | metal 12, kapı 27,8 |
| VI.07C `ch06_s07c` | sınır kapısı → elçilik (12) | bahar, gün | Açık geçit: kervan, çocuklar yolun iki yanında | kapı 4, nal 8, taş 32 |
| VI.07D `ch06_s07d` | divan → koridor (12) → ova (33) | gün | Togan'ın tahtı; eski at yolu | taş 8, nal 35 |
| VI.07E `ch06_s07e` | saray önü → divan (17) → vadi (30) | gün | Son Han: sancak iner, Deniz kalabalıkta | kapı 4, nal 32 |
| VI.07F `ch06_s07f` | divan → avlu (18) → ova (32/44) | gün | Sessiz Veda: kopuz | metal 20, kopuz 45, nal 47 |
| VI.08 `ch06_s08` | oda / misafir odası / şafak odası | gün | Ayna | nefes 1,7 |
| VI.09 `ch06_s09`, `_evlilik` | oda, misafir odası | akşam | — | metal 4, taş 9 |
| VI.09 `ch06_s09_03` | gece bahçesi | gece | — | — |
| VI.09 `ch06_s09_ahu` | bahçe | gün | — | — |
| VI.09 G1–G6 | oda, bahçe, elçilik, şafak odası, koridor, sınır kapısı, sofra | sahneye göre | G3 şafak; G6 akşam sofrası | plan işaretleri |
| VI.10 `ch06_s10` | vadi → köy (8) → oda (16) → arşiv (31) → bahçe (38) → çarşı (45) → vadi (52) | gün | Yaşlı Deniz'in kopuzu sahne boyunca alçak ezgi | kopuz ×3 |
| Epilog `karakter_albumu` | arşiv | akşam, hatıra | Karakter albümü: ortam baştan sona uzak ve boğuk | — |

## Dış kayıtlar (CC0)

İlk dinleme turunda beş ses yapay bulundu: `horoz`, `kisneme`, `koyun`, `dugun` ve `carsi`. Bunlar Freesound'daki CC0 lisanslı alan kayıtlarından kesildi. CC0 atıf istemez; kaynak yine de kayıt altında tutulur. `ordu` katmanındaki uzak kişnemeler de aynı kayıtlardan gelir. Diğer bütün sesler kodla üretilir.

| Ses | Kayıt | Yazar | Kesim |
| --- | --- | --- | --- |
| `horoz` ×2 | [rooster crows in the village](https://freesound.org/people/Garuda1982/sounds/627335/) | Garuda1982 | 1,95 ve 31,95 sn, 2,2'şer sn |
| `kisneme` ×2 | [horse's whinny](https://freesound.org/people/Kubuzz/sounds/347036/), [Horse_Whinny.wav](https://freesound.org/people/foxen10/sounds/149024/) | Kubuzz, foxen10 | 1,22 sn'den 2,8 sn; 3,34 sn'den 3,56 sn |
| `koyun` ×3 | [sheep bleat outdoors](https://freesound.org/people/Yuval/sounds/210511/) | Yuval | 1,0 / 5,8 / 27,1 sn |
| `dugun` | [distant Turkish wedding](https://freesound.org/people/Yuval/sounds/209982/) | Yuval | 599,48 sn'den 35,14 sn döngü |
| `carsi` | [Turkish Bazaar market ambient sounds](https://freesound.org/people/tomhannen/sounds/698089/) | tomhannen | 158,27 sn'den 38,75 sn döngü |

İşleme [`araclar/ses/kayit.py`](../araclar/ses/kayit.py) dosyasındadır:
- Olay seslerinde arka plan uğultusu tayf çıkarmayla kısılır ve 90 Hz altı kesilir.
- Döngülerde dikiş yeri, iki yanındaki kısa süreli tayfların en çok benzediği an olarak seçilir. Sonu başına 2,5 sn eş güçlü çapraz geçişle eklenir.
- Düğün kaydı bir şehirde yapıldı. Kesim, tiz bantta geniş bantlı olay (geçen araç) bulunmayan bir aralıktan alındı.
- Çarşı kaydı bugünkü bir pazardan. Satıcı sözlerinde dönem dışı bir kelime kulakla duyulursa kesim yeri `DONGULER` içinde değiştirilir.

Ham kayıtlar `araclar/ses/kayitlar/` altında durur ve depoya girmez. Yeniden üretmek için her kaydın önizleme dosyası (`kayit.py` içindeki `onizleme` adresi) bu klasöre indirilir. Kayıt yoksa üretici bu sesleri atlar ve depodaki dosyaları korur.

## Yeniden üretme

numpy ve ffmpeg gerekir. Bu makinede numpy, AI deposunun sanal ortamında kurulu.

```bash
../AI/.venv/bin/python araclar/ses/ortam_sesleri_uret.py
```

Araç iki işi birlikte yapar:
- Sesleri üretir ve her dosyanın süresini, tepe değerini, RMS değerini ve döngü sınırındaki sıçramasını `araclar/ses/uretim_raporu.json` dosyasına yazar.
- `--onizleme` verilirse dekor tariflerinden `araclar/ses/onizleme/` altına 20 saniyelik MP3 dinleme karışımları çıkarır. Bu klasör depoya girmez.

`--yalniz ad1,ad2` yalnız istenen katman ya da olay seslerini yeniden üretir. Ardından Godot içe aktarması çalıştırılır (`$GODOT --headless --path game --import`) ve `HikayeTesti` ortam sesi kontrolünü yapar.
