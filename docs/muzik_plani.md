# BUYRUK müzik planı

Bu belge oyunun bütün müziğini listeler. Parçalar ikiye ayrılıyor:

- **Suno ile üretilenler (M00–M28).** Melodili ve uzun parçalar. Hepsi sözsüz. Ücretsiz Suno hesabıyla üretildi.
- **Kodla üretilenler (K01–K09).** Kısa imzalar, synth atmosferleri, sinematik vuruşlar ve Suno parçalarından türetilen kesimler. Bunlar [ortam sesleri](ses_tasarimi.md) gibi kod ile üretilir. K01–K08 hazır.

Bütün müzik hazır ve oyunda: kodla üretilen parçalar ve Suno'dan gelen M00–M28 kendi yerlerinde çalıyor. Her sahnenin müziği o sahnenin ortam sesine göre dengelendi; ayrıntı [Oyundaki müzik sistemi](#oyundaki-müzik-sistemi) bölümünde.

Ana tema (M00), arkadaşımızın Suno ile ürettiği parçadır. Diğer parçalar ondan türemez. Bütün parçalar bir film müziği gibi orkestrayı, ortaçağ ve halk çalgılarını, elektronik dokuyu ve vurmalıları harmanlar.

## Müzik ilkeleri

1. **Film müziği gibi karışık.** Müziği modern bir oyun ya da sinema filmi gibi kurguluyoruz. Her parça birkaç dünyayı harmanlar:
   - orkestra (yaylılar, bakır ve tahta üflemeliler);
   - halk ve ortaçağ çalgıları;
   - elektronik doku (pad, nabız, alt ses);
   - vurmalılar.

   Hiçbir çalgı ya da tür baskın değildir. Piyano yalnız iki parçada çalar: babanın ağıtında (M07) ve jenerikte (M02), orada da başka çalgılarla birlikte.
2. **Ortaçağ rengi her parçada.** Her parçada en az bir ortaçağ ya da halk çalgısı vardır, ama parçayı tek başına taşımaz. Çalgılar: lavta, ud, kopuz, bağlama, hurdy-gurdy, ney, duduk, kaval, flüt, kemençe, at başı kemanı, santur, kanun, arp, zurna, çerçeve davulları, savaş davulları, örs.
3. **Sözsüz.** Bütün parçalar enstrümantaldir. Koro da kullanılmaz, çünkü Suno sözsüz koroda bile uydurma kelimeler söyleyebiliyor.
4. **Her kişinin ve devletin bir imza tınısı var.** Aynı kişi sahneye döndüğünde onun parçası ya da tınısı geri gelir. Oyuncu kimin geldiğini müzikten anlar.

   | Kim | İmza tınısı |
   | --- | --- |
   | Orhan Han (baba) | Piyano ve çello |
   | Selcen | Keman, arp ve santur |
   | Ahu | Müzik kutusu ve tahta flüt |
   | Aras ile Togan | Sevinçte hurdy-gurdy ve folk keman, acıda duduk ve çello |
   | Deniz (ozan) | Kopuz |
   | Karasu | At başı kemanı ve kabile davulları |
   | Demirhan, Kutalmış | Bakır üflemeliler, örs vuruşları ve duduk |
5. **Hikâye ilerledikçe müzik kararır.**
   - Bölüm I–II sıcak ve akustiktir: lavta, arp, flütler, yaylılar.
   - Bölüm III–IV'te gerilim artar: pizzicato, elektronik nabız, alçak yaylılar, duduk.
   - Bölüm V–VI'da hibrit orkestra, karanlık synth ve büyük davullar baskındır.
6. **Sessizlik de müziktir.** İhanetin, itirafın ve yargının konuşulduğu sahnelerde melodi çalmaz. Bu sahnelerde yalnız synth atmosferi (K03) ve nabız (K04) duyulur, sözler öne çıkar. Kart ekranında müzik dalga dalga gelir, arada ortam sesi kalır.
7. **Oyun bir daire çizer.** Açılış parçası M01 tek bir kopuz notasıyla biter. Final, M01'in ilk 40 saniyesiyle başlar.
8. **Hatıra boğuk duyulur.** Geçmişe dönen planlarda müzik de ortam sesi gibi uzaklaşır ve tizleri kısılır.

## Ücretsiz Suno hesabı

Aşağıdakiler bildiğim kadarıyladır. Suno'nun şartları sık değişiyor, üretime başlamadan güncel şartlara bakın.

- **İndirme.** Suno, 2025 sonunda ücretsiz hesaplarda indirmenin kaldırılacağını duyurmuştu. Bunun uygulanıp uygulanmadığını bilmiyorum. İlk iş olarak tek bir parça (M04) üretip indirmeyi deneyin. İndirilemiyorsa planı birlikte değiştiririz.
- **Lisans.** Ücretsiz planda parçaların sahibi Suno'dur ve parçalar yalnız ticari olmayan işlerde kullanılabilir. Ders projesi buna uyar. Oyun satılırsa ya da reklamla yayınlanırsa bu parçalar kullanılamaz. Emeği Geçenler'e "Müzik: Suno ile üretildi" satırı eklenecek. Varlık envanterine her parça `suno_ucretsiz_ticari_degil` olarak yazılacak. Kamu yayınından önce ekip [M5 yayın kurallarına](m5_yayin.md) göre karar verir.
- **Kredi.** Ücretsiz hesap günde 50 kredi verir. Her üretim 10 kredi harcar ve iki sürüm çıkarır, yani günde 10 sürüm. İki hesapla Öncelik 1'deki 12 parça yaklaşık iki üç günde biter. Teslim tarihi 20 Aralık olduğu için öncelik sırasına uyalım.
- **Adlar.** Suno'ya oyun ya da besteci adı yazmayın. Suno sanatçı adlarını kabul etmez. Ayrıca amacımız başka bir oyunun müziğini kopyalamak değil, aynı havada özgün parçalar yapmak. Tarz, tariflerde kelimelerle anlatıldı.

### Suno'da nasıl girilir

1. **Custom** modunu açın ve **Instrumental**'ı seçin.
2. Her parçanın `Title` ve `Style` satırlarını ilgili alanlara yapıştırın.
3. Hesapta **Exclude styles** alanı varsa her parçada şunu yazın:

   ```text
   vocals, choir, singing, humming, lyrics, rap, spoken word
   ```
4. Ayar varsa Weirdness'i yaklaşık %40'a, Style Influence'ı yaklaşık %70'e çekin.
5. Bir üretim iki sürüm verir. İkisi de olmadıysa bir kez daha üretin. En iyisini seçin, ikinci iyiyi de saklayın.

## Genel liste

M01–M13 (7 Aralık), M14–M28 ve M00 (8 Aralık) üretildi; bütün parçalar oyunda. Öncelik 1, en çok duyulan parçaları ve hikâyenin taşıyıcı anlarını kapsar. Öncelik 3 parçalarının yedekleri veride duruyor: dosyası silinirse yerinde parantezdeki parça çalar.

| No | Ad | Öncelik | Nerede | Biçim |
| --- | --- | --- | --- | --- |
| M00 | Ana Tema (arkadaşın parçası) | hazır | Ana menü, ayarlar, kayıtlar, yeni oyun | Döngü |
| M01 | Çınarın Yemini | 1 | I.01 açılış; VI.10'da girişi döner | 3 dk, sonlu |
| M02 | Ulu Çınar | 2 | VI.10 final, Emeği Geçenler | 3 dk, sonlu |
| M03 | Divan | 1 | Divan ve meclis sahneleri | Döngü |
| M04 | Saray Günleri | 1 | Gündelik saray; kart ekranı gündüz (I–II) | Döngü |
| M05 | Kandil Işığında | 1 | Gece iç mekân, arşiv; kart ekranı gece | Döngü |
| M06 | Mühürsüz Mektup | 1 | Gizli mektuplar, entrika | Döngü |
| M07 | Ağıt | 1 | Orhan'ın ölümü ve cenazesi, Narin | 2,5 dk |
| M08 | Selcen | 1 | Selcen'in bütün sahneleri, aile epilogları | 2,5 dk |
| M09 | Taş ve Söz | 1 | Ahu, çocukluk bahçesi | 2,5 dk |
| M10 | Kardeşler | 1 | Aras ile Togan at sürer | 2 dk, sonlu |
| M11 | Yamaç | 1 | Yamaç hatırası, VI.05 kurtarış | 3 dk, sonlu |
| M12 | Şafak | 1 | V.09 yalnız gece ve gün doğumu, VI.08 | 3 dk, sonlu |
| M13 | Parçalanan Hanedan | 1 | Bölüm V krizi | Döngü |
| M14 | Sınır Hazırlığı | 2 | Kılıç rotası, ordular | Döngü |
| M15 | Karasu | 2 | Karasu heyeti, Batur, barış rotası | Döngü |
| M16 | Demirhan | 2 | Kutalmış Han | Döngü |
| M17 | Kızıl Geçit | 2 | Geçit, kervanlar | Döngü |
| M18 | Şenlik | 2 | Düğün hatırası, hasat şenliği | 2 dk, sonlu |
| M19 | Gölgeler | 2 | Kart ekranı, Bölüm III–IV | Döngü |
| M20 | Dar Zaman | 2 | Kart ekranı, Bölüm V–VI | Döngü |
| M21 | Altın Çağ | 2 | Siyasi son: Altın Çağ | 2,5 dk, sonlu |
| M22 | Demir Taht | 2 | Siyasi son: Demir Taht | 2,5 dk, sonlu |
| M23 | Kırık Taç | 2 | Siyasi son: Kırık Taç | 2,5 dk, sonlu |
| M24 | Son Han | 2 | Siyasi son: Son Han | 2,5 dk, sonlu |
| M25 | Sessiz Veda | 2 | Siyasi son: Sessiz Veda | 2,5 dk, sonlu |
| M26 | Açık Yol | 3 | Siyasi son: İki Sancak (yoksa M17) | 2,5 dk, sonlu |
| M27 | Çarşı | 3 | Çarşı sahneleri (yoksa yalnız ortam) | Döngü |
| M28 | Yalnız Bir Sabah | 3 | Epilog g3 (yoksa M05) | 2 dk, sonlu |

"Döngü" yazan parçaların büyük bir sonu olmamalı, tarifleri buna göre yazıldı. Döngü noktalarını ben keserim.

## Suno parçaları

### M00 · Ana Tema

Arkadaşımızın parçası. Ana menü, ayarlar, kayıtlar ve yeni oyun ekranlarında döngü olarak çalar. Hikâyesiz modun menüsünde de bu parça çalar.

### M01 · Çınarın Yemini · Öncelik 1

**Nerede:** I.01 açılış sinematiği. Finalde (VI.10) ilk 40 saniyesi geri döner.

**Nasıl bir şey:** Bir film açılışı.
1. Rüzgâr, tek bir duduk ve lavtayla açılır.
2. Yemin temasını yaylılar, alçak kornolar ve derin savaş davulları büyütür. Kılıç üçe bölünürken büyük vuruşlar düşer. Hurdy-gurdy demi ve karanlık bir synth dalgası ağırlık verir.
3. Köyler görününce arp, flütler ve kanunla umutlu, kırsal bir hale geçer.
4. Gece çöker ve parça tek bir kopuz notasıyla biter.

```text
Title: Çınarın Yemini
Style: Instrumental cinematic film score opening, medieval epic. Begins with soft wind, a solo duduk and a plucked lute. A slow oath theme grows with strings, low horns and deep war drums, huge hits as a sword is split in three, a hurdy-gurdy drone and a dark synth swell add weight. The middle turns pastoral and hopeful with harp, flutes and kanun, then fades into night and ends on a lone kopuz note. 70 BPM, grand but restrained.
```

### M02 · Ulu Çınar · Öncelik 2

**Nerede:** VI.10 final. Final M01'in girişiyle açılır, ardından bu parça başlar. Emeği Geçenler'de de bu parça çalar.

**Nasıl bir şey:** Jenerik süiti. Ana ezgi keman, ney, piyano ve lavta arasında elden ele geçer. Altta sıcak yaylılar ve kornolar var. Büyük çerçeve davulları ve yumuşak synth'le geniş, buruk bir doruğa çıkar. Sonunda geriye tek kopuz ve rüzgâr kalır.

```text
Title: Ulu Çınar
Style: Instrumental film end-credits suite for a medieval saga. The main melody passes between solo violin, ney, piano and lute over warm strings and horns, rises to a broad bittersweet peak with big frame drums and soft synth pads, then falls away to a lone kopuz and soft wind. 66 BPM, grateful and moving, clear ending.
```

### M03 · Divan · Öncelik 1

**Nerede:** I.04 ilk divan, II.07, III.07 üç talep, IV.01D, VI.06 son meclis. Divanda geçen kart blokları.

**Nasıl bir şey:** Siyasi dram müziği. Huzursuz bir yaylı ostinatosu, tıkırdayan pizzicato ve hafif bir elektronik nabız var. Alçak bakır üflemeliler kabarıp iner. Bir tanbur ya da lavta çizgisiyle yumuşak bir çerçeve davulu ortaçağ rengi verir. Müzik konuşmanın altında kalır.

```text
Title: Divan
Style: Instrumental political drama film score for a medieval royal council. Restless spiccato strings, ticking pizzicato, a subtle electronic pulse, low brass swells, a tanbur or lute line and a soft frame drum. Weight of power and quiet tension, 88 BPM, steady and loopable, no big climax, no fade-out, background under dialogue.
```

### M04 · Saray Günleri · Öncelik 1

**Nerede:** I.07 gündelik yönetim, IV.02D reform, VI.01 pazarın yeniden kurulması. Bölüm I–II'de gündüz kart ekranlarının fonu.

**Nasıl bir şey:** Sıcak bir ortaçağ günü. Lavta ve arp arpejleri üstünde kaval ya da blok flüt bir ezgi çalar. Altta yumuşak yaylılar, hafif el davulları ve tef var. Acelesizdir, kart ekranında okumayı bölmez.

```text
Title: Saray Günleri
Style: Instrumental warm medieval daytime music, lute and harp arpeggios, a recorder and kaval melody, soft strings, light hand drums and tambourine, pleasant castle life. 86 BPM, sparse, steady, loopable, no climax, background for reading.
```

### M05 · Kandil Işığında · Öncelik 1

**Nerede:** I.09 Elif kandil ışığında, III.03 kazınmış adlar, IV.07 mektup kayıtları. Gece kart ekranlarının fonu. Epilog g3'te M28 yoksa bu çalar.

**Nasıl bir şey:** Gece ambient'i. Seyrek santur ve lavta notaları, uzaktan nefesli bir ney, sıcak bir synth pad ve çok alçak bir çello. Mum ışığında eski defterler. Davul yoktur.

```text
Title: Kandil Işığında
Style: Instrumental night ambient, soft sparse santur and lute notes, a distant breathy ney, a warm analog synth pad and a faint low cello. Candlelight, stillness, reading old ledgers late at night. Very minimal and intimate, around 60 BPM, no drums, loopable.
```

### M06 · Mühürsüz Mektup · Öncelik 1

**Nerede:** I.09 kâğıt düştüğü an, II.08, III.01, IV.06, V.01'in başı.

**Nasıl bir şey:** Gerilim filmi gibi. Alçak bir ud ostinatosu, pizzicato yaylılar, kalp atışı gibi nabzı olan karanlık bir synth. Kemençe tekinsiz kaymalar yapar, arada boğuk bir çerçeve davulu vurur. Gerilim hep vardır ama patlamaz.

```text
Title: Mühürsüz Mektup
Style: Instrumental suspense film score, medieval court intrigue. Low oud ostinato, pizzicato strings, a dark synth texture with a soft heartbeat pulse, eerie bowed kemençe slides, occasional muted frame drum hits, a hint of Hijaz scale. Secrets and suspicion, 90 BPM, restrained tension that never resolves, steady and loopable, no climax.
```

### M07 · Ağıt · Öncelik 1

**Nerede:** I.02 eyersiz at görününce, I.03 Orhan'ın cenazesi, IV.02K'de Togan'ın Karasu'lu çocuğa su uzattığı an (yumuşak bölümü), VI.04 Narin sandığı kapatırken (sessiz bölümü).

**Nasıl bir şey:** Babanın ölümü. Piyano ve tek çello yalın, kırık bir ezgi çalar, yaylılar usulca kabarır. Uzaktan bir ney cevap verir, cenaze alayının adımı gibi alçak bir davul vurur. Ağlatır ama abartmaz.

```text
Title: Ağıt
Style: Instrumental heartbreaking lament for a father's death, solo piano and solo cello, soft strings swell gently, a distant ney answers, a slow low drum like a funeral procession. Grief and dignity at a royal funeral. Slow rubato, simple sincere melody, sparse, ends quietly.
```

### M08 · Selcen · Öncelik 1

**Nerede:** I.05 sofra, II.05, III.06, IV.05, V.02, V.04'ün sonu, VI.09. Epiloglar g1, g2 ve g4.

**Nasıl bir şey:** Aşk teması. Tek keman, arp ve santur arpejlerinin üstünde ezgiyi söyler. Ud ona karşı ezgiyle cevap verir, altta yumuşak yaylılar var. Şefkatli, içinde sessiz bir kaygı.

```text
Title: Selcen
Style: Instrumental romantic love theme, a solo violin melody over harp and santur arpeggios, soft strings and a warm oud countermelody. Tender with a hint of quiet worry, a young ruler and his wife by the fire. 70 BPM, lyrical, sparse, warm ending.
```

### M09 · Taş ve Söz · Öncelik 1

**Nerede:** II.03'te Ahu, Aras'ın kaşındaki izi gördüğü an. II.04 bahçe ve çocukluk hatırası, III.06'da Ahu, V.01'in sonu, VI.09'da Ahu. Epilog g5 ve g6.

**Nasıl bir şey:** Çocukluk anısı. Müzik kutusu ve celesta bir ezgi çalar. Arp, tahta flüt ve kopuz flajoletleri katılır, yaylılar hafiftir. Tatlı ve buruk.

```text
Title: Taş ve Söz
Style: Instrumental nostalgic childhood memory theme, music box and celesta melody with harp, a soft wooden flute, plucked kopuz harmonics and light strings. Innocence, a promise made by children in a palace garden, sweet and a little bittersweet. 76 BPM, delicate and airy, gentle ending.
```

### M10 · Kardeşler · Öncelik 1

**Nerede:** II.01'de Aras ile Togan baharda at sürer (II.01_04 dahil).

**Nasıl bir şey:** Macera. Hurdy-gurdy ve folk keman akılda kalan bir ezgi çalar, bağlama eşlik eder. Altta sürükleyici yaylılar, kahraman kornolar ve dörtnala davullar var. Kardeşliğin neşesi.

```text
Title: Kardeşler
Style: Instrumental energetic medieval adventure theme, two brothers galloping across spring hills. A catchy hurdy-gurdy and folk fiddle hook with bağlama, driving orchestral strings, heroic horns, galloping frame drums. Bright and joyful brotherhood, 128 BPM, cinematic and uplifting, clear ending.
```

### M11 · Yamaç · Öncelik 1

**Nerede:** III.05 Togan'ın çocukluk kılıcı ve yamaç hatırası (ilk, kırılgan bölümü). V.05 Togan babasının kemeriyle (ölçülü bölümü). VI.05'te "Ses yavaşlar" satırından başlayan kurtarış: oyunun duygusal doruğu.

**Nasıl bir şey:** Sessiz yaylıların üstünde kırılgan bir dudukla başlar. Zaman yavaşlar: derin bir kalp atışı, yükselen bir synth ve savaş davulları girer. Kornolarla bütün orkestra uzun dalgalar halinde güçlü bir doruğa çıkar: bir kardeş ötekini kurtarır. Sonra lavta ve çelloyla sıcak bir rahatlamaya çözülür.

```text
Title: Yamaç
Style: Instrumental emotional cinematic climax. Starts with a fragile solo duduk over quiet strings, a memory of a childhood accident on a rocky slope. Time slows: a deep heartbeat, a rising synth swell and big war drums build in long waves to a powerful heartfelt peak with full orchestra and horns as one brother saves the other, then resolves into warm relief with lute and cello. 60 BPM rubato, about 3 minutes, clear ending.
```

### M12 · Şafak · Öncelik 1

**Nerede:** V.09'da Aras odasında yalnızdır; V.09_03'te yüzüğü kendi isteğiyle takar ve güneş doğar. VI.08'de aynanın önünden meclise yürür (son bölümü).

**Nasıl bir şey:** Dönüm noktası. Tek ney ve alçak bir demle ıssız başlar. Yaylı ve lavta ostinatosu yavaş yavaş büyür, altına synth nabzı, timpani ve çerçeve davulları girer. Gün doğarken kornolar ve bütün yaylılarla soylu, umutlu bir doruğa çıkar.

```text
Title: Şafak
Style: Instrumental turning-point film score, a lonely ruler before dawn. Begins desolate with a solo ney over a low drone, a repeating string and lute ostinato slowly grows with pulsing synth, timpani and frame drums, at sunrise it rises to a noble, hopeful peak with horns and full strings. 66 BPM, long steady build, clear ending.
```

### M13 · Parçalanan Hanedan · Öncelik 1

**Nerede:** V.06 Togan ve Timur, V.07 rüzgâr kapılara vurur (alçak), V.08 saraydakileri kurtarma. VI.05'in başında insanlar kaçışırken.

**Nasıl bir şey:** Hibrit orkestra gerilimi. Staccato yaylılar, synth bas, büyük davullar ve karanlık bakır üflemeliler var. Hırıltılı bir hurdy-gurdy demi ve zurna çığlıkları ortaçağ sertliği verir. Durmayan ama ölçülü bir korku.

```text
Title: Parçalanan Hanedan
Style: Instrumental dark hybrid orchestral crisis music, a dynasty tearing apart. Driving staccato strings, pulsing synth bass, big war drums, dark low brass, a gritty hurdy-gurdy drone and distant zurna cries for a medieval edge. Fear and division inside a palace at night, 100 BPM, relentless but restrained, steady intensity, loopable, no fade-out.
```

### M14 · Sınır Hazırlığı · Öncelik 2

**Nerede:** IV.01K savaş haritası, IV.02K sınırda iki ordu. Kılıç rotasının kart ekranında alçak bölümleri.

**Nasıl bir şey:** Destansı bir savaş öncesi. Ağır savaş davulları, alçak bakır üflemeliler ve yaylı ostinatosu var. Karanlık bir synth bas altta durur, zurna ya da duduk çağrısı Anadolu rengi verir. Oyunda savaş sahnesi yok; bu parça savaştan önceki korkuyu ve kararlılığı anlatır.

```text
Title: Sınır Hazırlığı
Style: Instrumental epic medieval war preparation, an army readies at the border. Heavy war drums, low brass, a driving low string ostinato, a dark synth bass, a piercing zurna or duduk call for an Anatolian edge, banners in the wind. Dread and resolve before battle, 96 BPM, steady, loopable.
```

### M15 · Karasu · Öncelik 2

**Nerede:** II.03'te Karasu sancağı avluya girer, IV.01B iki hükümdarın masası. Batur'un geçtiği sahneler.

**Nasıl bir şey:** Bozkırdan gelen gururlu bir heyet. At başı kemanı ve bozkır lavtası riff çalar. Ağır kabile davulları, derin bir bas ve hafif bir folk-rock sertliği var. Oyuncu Karasu'yu müziğinden tanır.

```text
Title: Karasu
Style: Instrumental proud steppe anthem, a foreign delegation arrives with banners. Horsehead fiddle and steppe lute riffs, heavy tribal drums, deep cinematic bass, wide open drones, a gritty folk-rock edge. Majestic and nomadic, 92 BPM, loopable.
```

### M16 · Demirhan · Öncelik 2

**Nerede:** I.06 taziye mektubu (sakin girişi), II.06 Kutalmış gelir, III.05_03, IV.04 çınarın altında, V.04 Selcen babasının karşısında (gergin bölümü).

**Nasıl bir şey:** Demir iradeli, yaşlı bir dağ hükümdarı. Ağır bakır üflemeliler, alçak çellolar ve derin davullar var. Örs vuruşları Demirhan'ın imzası olan demir sesini verir. Alçak bir duduk ezgi çalar. Vakur ve tehditkâr, altında babacan bir sıcaklık.

```text
Title: Demirhan
Style: Instrumental theme for an old iron-willed mountain king, heavy and dignified in slow 3/4. Low brass, deep cellos, big drums and metallic anvil strikes, a low duduk melody, cold stone fortress. Power and quiet menace with fatherly warmth underneath. 64 BPM, dark, loopable, no climax.
```

### M17 · Kızıl Geçit · Öncelik 2

**Nerede:** III.02 kızıl kayalar ve kervanlar, IV.02B ilk deneme kervanı. M26 yoksa İki Sancak sonu.

**Nasıl bir şey:** Açık dünya yolculuk müziği. Akustik gitar ve ud bir ezgi çalar, santur süsler. Altta geniş yaylılar ve yürüyüş adımında el davulları var. Umutlu ve ferah.

```text
Title: Kızıl Geçit
Style: Instrumental open-world travel theme, caravans crossing a red rock mountain pass. Acoustic guitar and oud melody with santur flourishes, wide sweeping strings, hand percussion at a walking pace. Sense of journey and two peoples meeting, hopeful and spacious, 90 BPM, steady and loopable.
```

### M18 · Şenlik · Öncelik 2

**Nerede:** IV.03_04 hasat şenliği (olduğu gibi). II.05 düğün hatırası (uzaktan ve boğuk).

**Nasıl bir şey:** Coşkulu bir köy şenliği. Davul ve zurna, keman, hurdy-gurdy ve çerçeve davullarıyla buluşur. Ayak vurduran bir dans ezgisi; düğün ve hasat sevinci. Bir son süslemeyle biter.

```text
Title: Şenlik
Style: Instrumental upbeat medieval folk dance, a village wedding and harvest festival. Davul and zurna meet fiddle, hurdy-gurdy and frame drums, foot-stomping rhythm, bright and lively, 116 BPM, ends with a final flourish.
```

### M19 · Gölgeler · Öncelik 2

**Nerede:** Bölüm III–IV kart ekranlarının fonu. Gece kartlarında M05 ile sırayla çalar.

**Nasıl bir şey:** Kart ekranı için sade ambient. Yavaş arp ve lavta notaları, arada nefesli bir ney cümlesi, yavaş değişen sıcak bir synth pad, uzaktan bir çello ve belli belirsiz bir çerçeve davulu nabzı. Sarayda güvensizlik var. Okumayı bölmez.

```text
Title: Gölgeler
Style: Instrumental minimal ambient background, uneasy calm. Slow harp and lute notes, a breathy ney phrase now and then, a warm evolving synth pad, a distant cello, a faint slow frame drum pulse. Distrust in the palace. 70 BPM, very quiet and minimal, steady, loopable, no climax, background for reading.
```

### M20 · Dar Zaman · Öncelik 2

**Nerede:** Bölüm V–VI kart ekranlarının fonu. Kriz kartlarında da bu çalar.

**Nasıl bir şey:** Karanlık ambient. Alçak bir synth demi, kemençe flajoletleri, seyrek ud notaları ve uzakta yavaş bir savaş davulu kalp atışı. Kriz hissedilir ama gösterilmez. Akılda kalan bir ezgisi yoktur.

```text
Title: Dar Zaman
Style: Instrumental dark ambient tension bed, a low synth drone, soft kemençe harmonics, sparse plucked oud notes, a slow distant war-drum heartbeat. A crisis felt but not shown. 64 BPM, very minimal and quiet, steady, loopable, no melodic hooks, background for reading.
```

### M21 · Altın Çağ · Öncelik 2

**Nerede:** VI.07a siyasi son "Altın Çağ" (ideal ve mütevazı hali).

**Nasıl bir şey:** Zafer var ama böbürlenme yok. Üç devlet aynı belgeye mühür basar, meclisin pencereleri açılır. Hurdy-gurdy ve ney ezgisi bütün orkestraya açılır. Yükselen yaylılar, sıcak kornolar, arp koşuları ve büyük çerçeve davulları var. Işık ve sevinç.

```text
Title: Altın Çağ
Style: Instrumental triumphant but humble finale anthem, three kingdoms seal a shared promise. A hurdy-gurdy and ney melody grows into full orchestra with soaring strings, warm horns, harp runs and big frame drums. Light and joy without arrogance, 76 BPM, broad and warm, clear ending.
```

### M22 · Demir Taht · Öncelik 2

**Nerede:** VI.07b siyasi son "Demir Taht".

**Nasıl bir şey:** Bedeli ağır bir zafer. Trampet ve savaş davullarıyla yavaş, minör bir askerî marş. Bakır üflemeliler, ağır yaylılar ve bir zurna çağrısı var. Gurur, savaşın bedeliyle karışır; kenarda yaralı aileler bekler. Görkemli başlar, sonra tek bir çelloya iner. Sahnedeki gibi kapılar kapanınca tek bir vuruşla kesilir.

```text
Title: Demir Taht
Style: Instrumental bittersweet military victory, a slow minor-key march with snare and war drums, low brass, heavy strings and a zurna call. Pride mixed with the cost of war, wounded families waiting at the edges. Grand at first, then hollow with a lonely solo cello. 70 BPM, ends abruptly with a single drum hit.
```

### M23 · Kırık Taç · Öncelik 2

**Nerede:** VI.07d siyasi son "Kırık Taç": Togan tahta zorla geçer.

**Nasıl bir şey:** Acı ve sessiz. Duduk ve çello çözülmeyen yavaş bir ezgi çalar. Altta karanlık bir synth pad, alçak bir kopuz demi ve seyrek bir davul var. Pişmanlık ve vakar. Çözülmeden biter.

```text
Title: Kırık Taç
Style: Instrumental bitter and quiet, a younger brother takes the throne by force. Solo duduk and cello play a slow unresolved melody over a dark synth pad and a low kopuz drone, sparse low drum. Regret and dignity, 60 BPM, restrained, ends unresolved.
```

### M24 · Son Han · Öncelik 2

**Nerede:** VI.07e siyasi son "Son Han": Akçay'ın sancağı iner.

**Nasıl bir şey:** Düşen bir hanedanın ağıtı. Yavaş bir yaylılar adagiosu, tek kemençe, yumuşak bir lavta ve uzaktan alçak bir korno. Sancak son kez iner, aileler başkentten ayrılır. Yine de çınar baharı görür: parça tek bir ney notasıyla, hafif bir umutla biter.

```text
Title: Son Han
Style: Instrumental elegy for a fallen dynasty, a slow string adagio with a solo kemençe, a soft lute and a distant low horn, a banner lowered for the last time, families leaving the capital. Deep grief with a faint hope like spring returning. 56 BPM, ends quietly with a single ney note.
```

### M25 · Sessiz Veda · Öncelik 2

**Nerede:** VI.07f siyasi son "Sessiz Veda": Aras yüzüğü kendi isteğiyle Togan'a verir.

**Nasıl bir şey:** Yumuşak bir veda. Parmakla çalınan akustik gitar ve lavta, yumuşak bir ney ezgisi, hafif yaylılar ve arp. Kabulleniş ve özgürlük, hafif ve aydınlık.

```text
Title: Sessiz Veda
Style: Instrumental tender farewell, a ruler gives up his ring of his own free will. Fingerpicked acoustic guitar and lute, a gentle ney melody, light strings and harp. Peaceful acceptance and freedom, warm and light, 68 BPM, clear soft ending.
```

### M26 · Açık Yol · Öncelik 3

**Nerede:** VI.07c siyasi son "İki Sancak". Üretilmezse M17'nin aydınlık bölümü çalar.

**Nasıl bir şey:** Geçidin iki yanında iki sancak. Kapılar açılır, çocuklar birbirine koşar. Uçuşan flütler, parlak yaylılar, sıcak kornolar ve yürüyen davullar var; folk keman ve hurdy-gurdy ezgiyi taşır. İçten ve sevinçli.

```text
Title: Açık Yol
Style: Instrumental bright uplifting orchestral theme, gates open on a mountain pass and children run to each other. Playful flutes, bright strings, warm horns, light marching percussion, a folk fiddle and hurdy-gurdy melody. Joyful and moving, 100 BPM, clear ending.
```

### M27 · Çarşı · Öncelik 3

**Nerede:** IV.03'te Aras kılık değiştirip Cemal'le çarşıya çıkar. Üretilmezse bu sahnede yalnız ortam sesi çalar.

**Nasıl bir şey:** Neşeli bir pazar. Zıplayan pizzicato yaylılar, klarnet ve ud ezgisi, tahta kaşıklar ve hafif el davulları. Soytarı Cemal'in esprisi parçada hissedilir.

```text
Title: Çarşı
Style: Instrumental playful comedic bazaar music, bouncy pizzicato strings, clarinet and oud melody, wooden spoons and light hand percussion, a jester's humor in a sunny medieval market. 108 BPM, cheerful, loopable.
```

### M28 · Yalnız Bir Sabah · Öncelik 3

**Nerede:** Epilog g3 "Yalnız bir sabah". Üretilmezse M05 çalar.

**Nasıl bir şey:** Tek ud ve parmakla çalınan bir akustik gitar, altta belli belirsiz sıcak bir pad. Açık pencerenin önünde yalnız bir adam ve bir bardak çay. Sakin bir kabulleniş.

```text
Title: Yalnız Bir Sabah
Style: Instrumental quiet solitary morning, a soft solo oud and a gentle fingerpicked acoustic guitar over a faint warm pad, a man alone with tea by an open window. Calm acceptance, 60 BPM, very sparse, gentle ending.
```

## Kodla üretilenler

Synth atmosferleri, sinematik vuruşlar ve tel sentezi kodla iyi sonuç verir. Bu yüzden bu gruba kısa, ezgisi az ve ses tasarımına yakın parçaları aldım. Uzun ve melodili parçalar Suno'da. Dinleyip beğenmediğiniz bir parça olursa Suno'ya taşırız.

K01–K08 üretildi. Dosyalar `game/Assets/muzik/kod/` altında OGG olarak duruyor. Üretim aracı [araclar/ses/muzik_uret.py](../araclar/ses/muzik_uret.py), ölçümler `araclar/ses/muzik_raporu.json` dosyasında. Dinleme dosyası `araclar/ses/onizleme/muzik_kod.mp3`; bu dosya Git'e girmez.

```sh
../AI/.venv/bin/python araclar/ses/muzik_uret.py [--yalniz ad1,ad2] [--onizleme]
```

Telefon hoparlörü 100 Hz'in altını pek vermez. Bu yüzden vuruşların ve kalp atışının alt sesinin yanında 100–200 Hz'lik bir gövde ve hafif doyurma da var.

| No | Dosyalar | Ne | Nerede |
| --- | --- | --- | --- |
| K01 | `ozan_soran`, `ozan_gecen`, `ozan_cozulen` | Deniz'in kopuzundan 5–7 notalık kısa bir ezgi. Üç hali var: soran (yedinci derecede askıda kalır), geçen ve çözülen (dügâhta durur). Uzun notalar tremoloyla, altta Re demiyle çalınır; 6–7 sn. | Rota girişleri, II.02_07'deki dört dize, IV.02B_04 sınır taşı. K02'de de çalar. |
| K02 | `bolum_1` … `bolum_6` | Gürültü yükselişi, sinematik vuruş, kalın synth vuruşu ("braam") ve yavaş sönen bir akor. Üstünde K01 ezgisi çalar; 9–10 sn. Akor bölüm bölüm karanlaşır: I'de aydınlık sus2, V'te Frig ve triton, VI'da boş beşliler ve çözülen ezgi. IV'te "üç yol" için ezgi iki yana yankılanır, V'te kopuz biraz akortsuz çalar. | Bölüm açılışları |
| K03 | `atmosfer_sakin`, `atmosfer_gergin`, `atmosfer_karanlik` | Yavaş değişen synth pad ve drone'lar, 30 sn döngü. Sakin: geniş majör akor ve tiz parıltılar. Gergin: küçük ikili sürtüşme ve yavaş titreşim. Karanlık: alçak triton, alt ses ve boğuk gümbürtü. | Sözlerin öne çıktığı sahneler: Eren, Selim'in itirafı, yargı, rota görüşmeleri |
| K04 | `nabiz_56`, `nabiz_72` | Kalp atışı (iki vuruşlu), alt ses ve boğuk tokmak; dakikada 56 ve 72 vuruş. 16 vuruşluk döngü. K03'ün altında çalar. | IV.07_04 itiraf, V.03 ihanet belgeleri, VI.03 yargı, VI.06 son meclis |
| K05 | `muhur` | Tahta mühür darbesi, sinematik vuruş, kalın synth vuruşu ve uzun yankı; 6 sn. | III.07_05'te Aras mührü koyar ve oda kararır. Siyasi sonların (VI.07) açılışı. |
| K06 | `kriz` | Kısa yükseliş ve alçak vuruş; 2,6 sn. Oyunda çok alçak çalar. | Bir gösterge kritik sınıra gelince: kart ekranları, hikâyesiz mod |
| K07 | `son_halk`, `son_ordu`, `son_para`, `son_yonetim` | Her göstergeye ayrı bir kısa son müziği, 6–9 sn. Halk: minör akorun üstünde inen kopuz ezgisi. Ordu: üç savaş davulu ve kalın synth vuruşu. Para: dökülen metal tınılar ve aşağı kayan bir ton. Yönetim: tahta vuruşlar, alçak bir akor ve vuruş. | Göstergelerden biri 0 ya da 100 olunca |
| K08 | `deniz_calisma`, `deniz_tek_tel` | Çalışma (31 sn): Deniz telini akort eder, ezgiyi iki kez yarıda bırakıp baştan alır, bir yanlış perdeye basıp düzeltir. Sonunda ezgi son notasına varmadan askıda kalır; Cemal'in "türkünün sonu" esprisi buna dayanıyor. Tek tel (4 sn): Deniz tellere bir kez vurur, sonra avucuyla susturur. | II.02 pazar, I.03 cenaze |
| K09 | Suno parçalarından | Dosya üretmekten çok, gelen Suno parçalarının oyuna hazırlanması. Ayrıntılar aşağıda. | Bütün oyun |

K09'u [muzik_hazirla.py](../araclar/ses/muzik_hazirla.py) yapar. Ham MP3'leri `muzik_ham/` altından okur, OGG'leri `game/Assets/muzik/suno/` altına yazar. Ölçümler `araclar/ses/muzik_hazirlik_raporu.json` dosyasında.

```sh
../AI/.venv/bin/python araclar/ses/muzik_hazirla.py [--yalniz M03_divan,M04_saray_gunleri] [--onizleme]
```

- **Sessizlik.** Baştaki ve sondaki sessizlik kırpılır. Sonlu parçalar 2 saniyelik bir sönmeyle kapanır.
- **Döngüler.** `muzik.json`da döngü işaretli parçalarda (M00, M03–M06, M13–M17, M19, M20, M27) araç döngünün başını ve sonunu kendisi seçer. Önce çevrelerindeki ±3 saniyenin tınısı ve armonisi birbirine en çok benzeyen aday çiftler bulunur. Sonra her adayın sonu, vuruşları başınkilerle örtüşecek biçimde ±0,4 saniye kaydırılır. Tını ve ritim puanı en yüksek aday seçilir. Döngü yalnız bu bölümdür: giriş ve kapanış döngüye girmez. Dikişte son 1,5 saniye, başın hemen öncesiyle eş güçlü çapraz geçer. `--onizleme` her dikişin 6 saniye öncesini ve sonrasını `araclar/ses/onizleme/dikisler.mp3` dosyasına dizer.
- **Kart dalgaları.** Ayrı kesim gerekmedi. Kart ekranı döngünün rastgele bir yerinden başlar, 6 saniyede açılır, 60–90 saniye sonra 8 saniyede söner.
- **Finalin dönüşü.** M01'in ilk 40 saniyesi, 5 saniyelik sönmeyle `M01_donus` olarak kesildi.
- **Demir Taht'ın sonu.** Suno sürümü tek vuruşla bitmiyor, son iki saniyede söner; girişi ise ilk 20 saniyede yükselir. Bu yüzden VI.07b'de M22, mühürden 4 saniye sonra girer ve sinematikte kapı kapandığı anda (27,8 sn, kapı sesiyle) 1,5 saniyede söner. Ani bir kesik yerine kapının vuruşu müziğin son anını taşır. Sahnenin geri kalanı sessiz geçer.
- **Düzey.** Her parça −16 LUFS'a getirilir, −1 dBFS üstündeki tepeler yumuşak sınırlanır. Ton kaydırma gerekmedi.

| Döngü | Ham süre | Döngü bölümü | Döngü süresi | Tını benzerliği | Ritim örtüşmesi |
| --- | --- | --- | --- | --- | --- |
| M00 | 176 sn | 13,7–95,2 sn | 82 sn | 0,65 | 0,35 |
| M03 | 167 sn | 44,4–121,0 sn | 77 sn | 0,43 | 0,32 |
| M04 | 179 sn | 47,2–141,9 sn | 95 sn | 0,45 | 0,35 |
| M05 | 218 sn | 28,4–150,7 sn | 122 sn | 0,65 | 0,44 |
| M06 | 187 sn | 25,8–154,5 sn | 129 sn | 0,62 | 0,28 |
| M13 | 185 sn | 60,4–149,2 sn | 89 sn | 0,59 | 0,29 |
| M14 | 199 sn | 43,6–154,7 sn | 111 sn | 0,41 | 0,40 |
| M15 | 203 sn | 69,5–167,7 sn | 98 sn | 0,69 | 0,41 |
| M16 | 222 sn | 12,2–150,9 sn | 139 sn | 0,71 | 0,57 |
| M17 | 216 sn | 59,8–161,6 sn | 102 sn | 0,34 | 0,29 |
| M19 | 210 sn | 23,7–175,3 sn | 152 sn | 0,46 | 0,17 |
| M20 | 193 sn | 24,1–147,8 sn | 124 sn | 0,59 | 0,27 |
| M27 | 155 sn | 40,5–124,9 sn | 84 sn | 0,46 | 0,62 |

Ritim örtüşmesi, dikişin iki yanındaki vuruş zarflarının ilintisidir. Parçanın kendi ölçü tekrarı aynı ölçüyle 0,24–0,48 verir. M03–M06 ve M14–M16'da dikiş bu düzeyde ya da üstünde. M13'te biraz altında: 0,29'a karşı 0,48. M17'nin tını benzerliği listenin en düşüğü (0,34). M19'un ritim örtüşmesi en düşük: 0,17'ye karşı parçanın kendi tekrarı 0,31. Ritmi daha iyi oturan adaylarda tını benzerliği 0,2'ye düşüyor; M19 seyrek vuruşlu bir kart fonu olduğu için aracın seçimi bırakıldı. Dinlemede takılırsa M13, M17 ya da M19'un döngüsü elle seçilir.

## Sahne sahne müzik haritası

"Ortam" yazan yerde müzik çalmaz, yalnız ortam sesi duyulur. Hatıra planlarında müzik süzgeçten geçer.

### Bölüm I · Bir Hükümdarın Doğuşu

Açılışta K02-I çalar. Kart ekranlarında gündüz M04, gece M05 çalar.

| Sahne | Ne oluyor | Müzik |
| --- | --- | --- |
| I.01 `ch01_s01` | Çınarın altında üç kardeşin yemini, kılıç üçe bölünür | M01; saray kapısında yağmur başlarken (47 sn) müzik 2 sn'de söner |
| I.02 `ch01_s02` | Kapıya üç vuruş, Orhan'ın eyersiz atı | Odada ortam; avluda at görününce (8 sn) M07 yavaşça girer |
| I.03 `ch01_s03` | Orhan'ın cenazesi | Deniz telleri susturur (K08 tek tel), 3 sn sonra M07 |
| `ch01_s03_03` | Selim'in yüzük kutusu, bakır ayna | K03 sakin |
| I.04 `ch01_s04`, `_07` | İlk divan, boş taht | M03 |
| I.05 `ch01_s05` | Selcen'le sofra | M08 |
| I.06 `ch01_s06` | Demirhan'ın taziye mektubu | M16 (sakin giriş) |
| I.07 `ch01_s07` | Gündelik yönetim | M04 |
| I.08 `ch01_s08`, `_03` | Ekmek çaldığı söylenen genç Eren | K03 sakin |
| I.09 `ch01_s09` | Elif kandil ışığında, mühürsüz kâğıt | M05; Elif kâğıdı okuyunca M06 |

### Bölüm II · Tahtın Gölgesinde

Açılışta K02-II çalar. Kart ekranlarında gündüz M04, gece M05 çalar.

| Sahne | Ne oluyor | Müzik |
| --- | --- | --- |
| II.01 `ch02_s01`, `_04` | Aras ile Togan at sürer | M10 |
| II.02 `ch02_s02` | Pazar; Deniz türküsünü çalışır, Cemal takılır | K08 (sahnenin içinden) ve ortam |
| `ch02_s02_07` | Eski ozanın dört dizesi | K01, sonra sessizlik; dizeler müziksiz okunur |
| II.03 `ch02_s03` | Karasu sancağı avluda, Ahu kaşındaki izi görür | M15; Ahu'nun ilk sözüyle M09 |
| II.04 `ch02_s04` | Bahçedeki girinti, çocukluk hatırası | M09 (hatıra planında süzgeçli) |
| II.05 `ch02_s05` | Kolye, düğün hatırası | M08; düğün hatırasında (19–41 sn) M18 uzaktan ve süzgeçli |
| `ch02_s05_04` | Kurutulmuş bahar çiçeği | M08 |
| II.06 `ch02_s06` | Kutalmış Han gelir | M16 |
| II.07 `ch02_s07` | İki devletin belgeleri aynı masada | M03 |
| II.08 `ch02_s08` | Aynı tarihli iki mühürlü suret | M06 |

### Bölüm III · Geçmişin Bedeli

Açılışta K02-III çalar. Kart ekranlarında M19, gece M05 çalar.

| Sahne | Ne oluyor | Müzik |
| --- | --- | --- |
| III.01 `ch03_s01` | Gönderilmemiş mektup ile suret yan yana | M06 |
| III.02 `ch03_s02` | Kızıl kayalar, kervanlar, çeşmenin iki yanı | M17 |
| III.03 `ch03_s03` | Kazınmış aile adları | M05 |
| III.04 `ch03_s04` | Eren tanık olarak döner | K03 sakin |
| III.05 `ch03_s05` | Orhan'ın portresi, Togan'ın çocukluk kılıcı, yamaç hatırası | M11 kırılgan ilk bölüm (hatıra süzgeci) |
| `ch03_s05_03` | Kutalmış ile kısa karşılaşma | M16 kısa |
| III.06 `ch03_s06`, `_03`, `_aciklik` | Selcen, çocuk yatağı çizimi, pencere | M08 |
| `ch03_s06_03` (Ahu kısmı), `_06` | Ahu ile ayrılış | M09 |
| III.07 `ch03_s07` | Üç grup, üç talep | M03 |
| `ch03_s07_05` | Aras mührü dosyaya koyar, oda kararır | K05, sonra sessizlik |
| Rota görüşmeleri | İkili görüşmeler, rota kapıları | K03 gergin |

### Bölüm IV · Üç Yol

Açılışta K02-IV çalar. Kart ekranlarında M19 çalar. Kılıç rotasında M14'ün alçak bölümleri çalar.

| Sahne | Ne oluyor | Müzik |
| --- | --- | --- |
| `rota_divan`, `rota_kilic`, `rota_baris` | Rota girişi | K01 |
| IV.01D `ch04_s01d`, `_07` | Divan halka açılır | M03 |
| IV.02D `ch04_s02d` | Reform sinematiği | M04 |
| IV.01K `ch04_s01k` | Savaş haritası | M14 |
| IV.02K `ch04_s02k` | Sınırda iki ordu | M14 |
| `ch04_s02k_05` | Togan Karasu'lu çocuğa su uzatır | M07 yumuşak bölüm |
| IV.01B `ch04_s01b` | İki hükümdarın masası, un, tuz ve kızıl toprak | M15 |
| IV.02B `ch04_s02b` | İlk deneme kervanı | M17 |
| `ch04_s02b_04` | Sınır taşındaki üç sancak işareti | K01 ve M17'nin kuyruğu |
| IV.03 `ch04_s03` | Aras kılık değiştirip çarşıda | M27 (yoksa ortam) |
| `ch04_s03_04` | Hasat şenliği | M18 |
| IV.04 `ch04_s04` | Kutalmış ile çınarın altında | M16 |
| IV.05 `ch04_s05` | Selcen Ahu'yu odasında ağırlar | M08 |
| IV.06 `ch04_s06` | Kutalmış'ın mektubu, Togan'a destek planı | M06 |
| IV.07 `ch04_s07` | Elif mektup kayıtlarını karşılaştırır | M05 |
| `ch04_s07_04` | Selim gece itiraf eder | K03 gergin ve K04 |

### Bölüm V · Parçalanan Hanedan

Açılışta K02-V çalar. Kart ekranlarında M20 çalar. Kriz kartlarında K06 duyulur.

| Sahne | Ne oluyor | Müzik |
| --- | --- | --- |
| V.01 `ch05_s01` | Ahu'nun raporu ortaya çıkar | M06; Aras taşı sorunca M09 |
| V.02 `ch05_s02`, `_03` | Selcen ile evlilik | M08 |
| V.03 `ch05_s03` | Selim'in ihaneti belgelenir | K03 karanlık ve K04 |
| `ch05_s03_04` | Elif bir kâse su bırakır | Sessizlik |
| V.04 `ch05_s04` | Selcen babasının karşısında | M16; Aras "Geçişin kimin hayatından..." deyince M08 |
| V.05 `ch05_s05` | Togan, babasının kemeri | M11 ölçülü bölüm |
| V.06 `ch05_s06` | Togan ve Timur, Kutalmış'ın teklifi | M13 |
| V.07 `ch05_s07` | Rüzgâr kapılara vurur, Elif arşivde | M13 alçak |
| V.08 `ch05_s08`, `_guvenlik` | Saraydakileri kurtarmak | M13 |
| V.09 `ch05_s09`, `_03` | Aras yalnız; yüzüğü takar, güneş doğar | M12 |

### Bölüm VI · Son Buyruk

Açılışta K02-VI çalar. Kart ekranlarında M20 çalar.

| Sahne | Ne oluyor | Müzik |
| --- | --- | --- |
| VI.01 `ch06_s01` | Pazar yeniden kurulur | M04 |
| VI.02 `ch06_s02` | Eren'in babasının sınır taşı | K03 sakin |
| VI.03 `ch06_s03`, `_03` | Selim'in yargılanması | K03 gergin ve K04 |
| VI.04 `ch06_s04` | Narin sandığı kapatır | M07 sessiz bölüm |
| VI.05 `ch06_s05` | Geçitte Togan düşer, Aras tutar | M13; ses yavaşlayınca (9 sn, yamaç hatırası) M11 |
| VI.06 `ch06_s06`, `_04`, `_son_meclis` | Son meclis | M03 ve K04 |
| Devir görüşmeleri | Togan yönetimi devralır | K03 gergin ve K04 |
| VI.07a | Altın Çağ | K05, 4 sn sonra M21 |
| VI.07b | Demir Taht | K05, 4 sn sonra M22; kapılar kapanınca (27,8 sn) 1,5 sn'de söner, sahne sessiz biter |
| VI.07c | İki Sancak | K05, 4 sn sonra M26 (yoksa M17) |
| VI.07d | Kırık Taç | K05, 4 sn sonra M23 |
| VI.07e | Son Han | K05, 4 sn sonra M24 |
| VI.07f | Sessiz Veda | K05, 4 sn sonra M25 |
| VI.08 `ch06_s08` | Ayna, meclise yürüyüş | M12 son bölüm |
| VI.09 `ch06_s09`, `_evlilik` | Selcen | M08 |
| `ch06_s09_03`, `_ahu` | Ahu | M09 |
| Epilog g1 · Bizim evimiz | Bahçede çocuklar | M08 |
| Epilog g2 · Yeni bir söz | Yeniden başlamak | M08 |
| Epilog g3 · Yalnız bir sabah | Aras yalnız, Cemal'le çay | M28 (yoksa M05) |
| Epilog g4 · İki ayrı hayat | Ayrı yollar | M08 sade bölüm |
| Epilog g5 · Saklanan taş | Ahu taşı gösterir | M09 |
| Epilog g6 · Aynı masanın iki ucu | Uzlaşma | M09 |
| VI.10 `ch06_s10` | Yılların geçişi, Ulu Çınar | M01'in ilk 40 sn'si (`M01_donus`), ardından M02 |

### Ekranlar

| Ekran | Müzik |
| --- | --- |
| Ana menü, ayarlar, kayıtlar, yeni oyun | M00 |
| Emeği Geçenler | M02 |
| Bölüm başlığı | K02 |
| Kart ekranı | Bölümün kart fonu, dalga dalga: 60–90 sn müzik, ardından 40–120 sn yalnız ortam. Gece biten sinematiğin kartlarında gece fonu, IV'te kılıç rotasında M14 de girer. Karar bir göstergeyi kritik sınıra getirince K06 |
| Hikâyesiz mod | M04, M03 ve M19'dan dalgalar; kritik göstergede K06, oyun sonunda K07 |

## Üretim adımları

1. **Deneme.** M04'ü üretin ve indirmeyi deneyin. WAV varsa WAV, yoksa MP3 indirin.
2. **Öncelik 1.** M01 ve M03–M13. İki hesapla yaklaşık iki üç gün sürer.
3. **Öncelik 2, sonra 3.** Öncelik 2, Öncelik 3 ve M00 geldi (8 Aralık). Bütün parçalar tamam.
4. **Dosyalar.** `M04_saray_gunleri.mp3` gibi adlandırıp `Game/muzik_ham/` klasörüne koyun. Bu klasör Git'e girmez.
5. **Kayıt.** Her parça için hangi hesapla, hangi tarihte üretildiğini ve Suno bağlantısını `muzik_ham/kayit.txt` dosyasına yazın. Lisans kaydı buradan çıkacak.
6. **Hazırlık.** Ben parçaları keser, döngüler, düzeyler ve oyuna bağlarım.
7. **Dinleme.** Oyunda dinleyip notlarınızı verirsiniz. Gerekirse o parçayı yeniden ürettiririz.

## Oyundaki müzik sistemi

Müzik ayrı bir ses kanalında (`Muzik`) çalar. Ayarlar ekranında ve oyun içi menüde altıncı kaydırıcı "Müzik"tir; kayıt anahtarı `ses_muzik`.

- **Yönetmen.** [MuzikYonetmeni.cs](../game/Betikler/Arayuz/MuzikYonetmeni.cs) ağacın köküne bir kez eklenir. Sahne değişse de susmaz; menüden hikâyeye geçerken müzik kesilmez.
- **Veri.** [muzik.json](../game/Veri/muzik.json) şunları tutar: parçaların döngü bilgisi ve dB düzeyi, ekranların müziği, bölüm açılışları ve kart fonları, hikâyesiz modun dalgaları ve sonları, her sahnenin müziği.
- **Sahne.** Her sinematik kendi yatağını çalar. Yatak bir ya da birkaç katmandır, örneğin `atmosfer_gergin` ile `nabiz_56`. Sahne içi geçişler iki türlü işaretlenir. Anlatım altyazıya girmediği için anlatımdaki anlar saniyeyle (`an`) verilir. Konuşmalar metinle (`metin`) verilir. Sahne açılırken bir vurgu da çalabilir, örneğin rota girişinde K01, siyasi sonda K05. Vurgudan sonra yatak `gecikme` saniye bekler.
- **Geçiş.** Parçalar 2,5 saniyede birbirine geçer. Kazanç eş güçlü bir S eğrisiyle değişir: başta ve sonda yavaş, ortada hızlı. Böylece açılış ve sönüş ani duyulmaz, çapraz geçişte ortada ses çukuru da olmaz. Ardışık sahnelerde aynı parça sürüyorsa kesilmez; iki sahnenin dengesi farklıysa düzeyi geçiş süresinde kayar. Sönmekte olan parça yeniden istenirse kaldığı yerden yükselir. Sahne içi işaretler en az 1,5 saniyede geçer. Sonlu bir parçanın ardından başka parça gelecekse (VI.10'da `M01_donus` → M02), ilki bitmeden son 2,5 saniyesinde çapraz geçilir. Menüye dönünce ya da müzik susunca çalan vurgu da aynı sürede söner. Kodla üretilen tek seferlik parçalar 8 ms'lik yumuşak bir girişle başlar, ilk örnekte tık duyulmaz.
- **Bölüm açılışı.** Yeni bölüme geçilince K02 çalar, sahnenin müziği 6 saniye sonra girer. Kayıttan açılınca bölüm açılışı yeniden çalmaz.
- **Kart ekranı.** İlk 6–14 saniye yalnız ortam duyulur. Sonra bölümün kart fonu 6 saniyede açılır, 60–90 saniye çalar, 8 saniyede söner. Ardından 40–120 saniye yalnız ortam kalır. Döngü parçalar rastgele bir yerinden başlar. Kart dalgaları sinematik düzeyinin 6 dB altındadır; kart ortamı da sahnenin 5 dB altında çaldığı için müzikle ortam arasındaki oran sinematiktekine yakın kalır. Kartlar arka arkaya açılırken dalga bozulmaz.
- **Hatıra.** Sinematiğin hatıra planlarında müzik kanalı da ortam sesiyle aynı süzgeçten geçer (2400 Hz).
- **Eksik parça.** Dosyası olmayan parça sessizce atlanır. Yedeği tanımlıysa yedek çalar: M26 yoksa M17, M28 yoksa M05. VI.10'da `M01_donus` yoksa M02 hemen başlar.
- **Hikâyesiz mod.** Hükümdar seçimi menü müziğini sürdürür. Oyunda M04, M03 ve M19 dalga dalga çalar. Karar bir göstergeyi kritik aralığa sokunca K06, oyun sonunda o göstergenin K07 parçası çalar.
- **Düzey.** Bütün müzik oyunda yaklaşık −21 LUFS duyulur. Kodla üretilen parçaların dB değerleri buna göre verildi. Suno parçaları −16 LUFS'a getirildi ve `muzik.json`da −5 dB çalar.
- **Ortamla denge.** Müzik ortam sesini bastırmamalı, onun altında da kalmamalı. Hedef, müzik yatağının ortam katmanlarından 5,5 dB yüksek duyulmasıdır: müzik önde, kuş, ateş, kalabalık ve rüzgâr altında açıkça duyulur. [muzik_dengele.py](../araclar/ses/muzik_dengele.py) her sinematik için müziğin ve o sahnede çalan ortam katmanlarının yüksekliğini ölçer, farkı hedefe getiren ayarı sahnenin `db` alanına yazar. Ayar ±3 dB ile sınırlıdır: kalabalık avluda müzik en çok 3 dB yükselir, sessiz odada en çok 3 dB alçalır. Müziği olan 90 sahne ölçüldü, 87'sine ayar yazıldı. Fark önce 1,5–10,3 dB arasında dağılırken şimdi 4,5–7,3 dB arasında, ortancası 5,5 dB. Sahne sahne sonuç `araclar/ses/muzik_denge_raporu.json` dosyasında.
- **Efektlere yer açma.** Kapı, nal, kılıç gibi sahne efektleri müziğin altında kaybolmasın diye müzik kanalında efekt kanalını dinleyen bir sıkıştırıcı durur. Efekt çalarken müzik 5 ms içinde efektin gücüne göre kısılır: vurucu bir efekt (tepe −12 dBFS) yaklaşık 4 dB, yumuşak olanlar daha az. Efekt bitince müzik yarım saniyede geri gelir. Kısma oranı yumuşaktır (1,25), müzik pompalamaz. Eşik efekt kaydırıcısına göre kayar: efekt kısıldıkça müzik daha az kısılır, efekt kapalıysa hiç kısılmaz.
- **Taşma koruması.** Ana kanalın sonunda −0,5 dB tavanlı bir sınırlayıcı durur. Müzik, ortam ve efekt aynı anda tepe yapınca ses kırpılıp cızırdamaz; olağan düzeylerde devreye girmez.

### Suno parçası eklemek

1. Ham MP3'ü `muzik_ham/` altına `muzik.json`daki adıyla koyun, örneğin `M14_sinir_hazirligi.mp3`. `kayit.txt` dosyasına bir satır ekleyin.
2. `muzik_hazirla.py --yalniz M14_sinir_hazirligi --onizleme` çalıştırın. Araç 96 kbps OGG'yi `game/Assets/muzik/suno/` altına yazar.
3. Godot'ta içe aktarın (`--headless --import`). Kodda değişiklik gerekmez; parça sahnelerinde, kart ekranlarında ve menülerde kendiliğinden çalar.
4. Yeni parça bir sahneye girdiyse dengeyi yeniden ölçün: önce ortam dökümünü alın (`Godot --headless --path game res://Testler/HikayeTesti.tscn -- --ortam-dokumu`), sonra `python araclar/ses/muzik_dengele.py` çalıştırın. Döküm Git'e girmez.
5. Müzik testi veriyi denetler. Dosyası olmayan, adı tanımsız ya da işareti çekimde yerini bulamayan parça hata verir. Sahne ayarlarının ±3 dB içinde, işaret geçişlerinin en az 1,5 saniye olduğunu ve her parçanın OGG olarak içe aktarıldığını da denetler.

### Kalanlar

- **Boyut.** M00–M28 ve `M01_donus` 96 kbps OGG ile 48 MB, kodla üretilen parçalar 3 MB tutuyor.
- **Jenerik ve lisans.** Emeği Geçenler'de müzik satırı var: Suno ile, ücretsiz hesapla, ticari olmayan kullanım için üretildi. Parça başına kayıt `muzik_ham/kayit.txt` dosyasında; Suno bağlantıları MP3'lerin içindeki Suno kimliğinden dolduruldu; hesap sütunu üreten kişi tarafından doldurulacak. Hikâye varlık envanteri yalnız hikâye paketinin varlıklarını tuttuğu için müzik oraya girmedi. `muzik_ham/` klasörü Git'e girmez.
