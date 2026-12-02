# BUYRUK hikâye entegrasyonu

Ana menüde **Hikâye**, İlk buyruk kesitini ve iki bölümlük demoyu açar. Demoda Aras Han sabittir. Togan ile iki özel kararda iki olumlu seçim sadakat, karışık seçim müzakere, iki olumsuz seçim rakip sahnesini açar. Sadakat ve diğer yolların siyasi kapanışları ile epilogları farklıdır. Demodaki sahne, metin ve süreler altyapı örnekleridir.

M0 paket, kart ve kayıt sözleşmesi kardeş Docs deposundaki hikaye_sozlesmesi.md dosyasındadır.

## M1 İlk buyruk kesiti

Ana menüde **Hikâye → İlk buyruk** ile açılır ve ayrı bir kayıt kullanır. Kesit, güncel senaryonun 8–10. sayfalarındaki I.04 Divan diyaloğunu, sırayla C002–C006 kararlarını ve kapanışı içerir. Hekim Umay, Timur, Kemal, Elif ve Selim mevcut rol portrelerini kullanır. Togan kapanışta anlatı metninde anılır.

C006 sonrasında kesite özgü bir test kapısı, Selim’in 50 başlangıç ilişkisinden ulaştığı 55 veya 45 değerini ayrı checkpoint’lerde doğrular. İki dal aynı kaynak kapanışını oynatır ve siyasi/kişisel final seçmeden kesiti tamamlar. Bu ilişki ölçütü tam senaryoda yeni bir rota kuralı oluşturmaz.

`game/Veri/Hikaye/IlkBuyruk/manifest.json` paylaşılan katalog, denge, deste, havuz, devlet ve varlık dosyalarını `ortak_dosyalar` alanında belirtir. Bunlar ana hikâye dizininden okunur ve kesitin içerik özetine dahildir. Günlük kayıtları her paketin kendi düğümlerine bağlıdır. `kesit: true` paketinde `slice_end` bir terminal düğümüdür. Düğümdeki `source_ref` özgün sahne numarasını, `kart_id` ise ayrı `ozel_kartlar.json` dosyasındaki C kimliğini taşır.

Kesiti değiştirince içerik sürümünü artır ve Game kökünden `python3 araclar/hikaye_paketi_muhurle.py game/Veri/Hikaye/IlkBuyruk --ortak game/Veri/Hikaye` ile manifest özetini güncelle. Aynı komuta `--check` ekleyerek doğrula. Hikâye testi 32 A/B birleşimini, iki kapı sonucunu, kart/sonuç/kapı sonrası yeniden açmayı ve ana menüye dönüş seçeneğini sınar.

## Veri dosyaları

Paket kökü `game/Veri/Hikaye/`. JSON alanlarının adları büyük/küçük harfe duyarlıdır. Doğrulayıcı yinelenen alanları, bilinmeyen alanları, geçersiz referansları ve döngüleri reddeder.

| Dosya | Alanlar ve davranış |
| --- | --- |
| `manifest.json` | `schema_version` veri yapısının sürümüdür. `content_version` içerik sürümüdür. `baslangic` ilk düğümdür. `oyuncu`, `kriz_politikasi`, sürümlü `deste` ve `dugum_dosyalari` paket yapılandırmasıdır. |
| `karakterler.json` | Kalıcı `id`, varsa tekil kart `rol`ü, `isim`, `unvan`, `unvan_sonda`, `cinsiyet`, `portre`, isteğe bağlı `baslangic_iliskisi`, `baslangic_durumu`, `biyografi_kayitlari`. Durumlar `canli`, `olu`, `ayrilmis`, `tanisilmadi`. |
| `devletler.json` | Harita için kalıcı `id`, `isim` ve varsa `hukumdar_id`. Başlangıç verisinde Akçay, Karasu ve Demirhan yer alır. |
| `denge.json` | `min`, `max`, `varsayilan`, `istenen`, `diger`, `belirsiz`. Prototip 0–100, 50 ve ±2 kullanır. Belirsiz veya etiketsiz kart ilişkiyi değiştirmez. |
| `chapterlar.json` | Sıralı sayısal `id`, `baslik`, `sure_hedef_sn`, `giris`. Süre bir tasarım hedefidir. |
| `dugumler/*.json` | `id`, `tip`, `chapter`, isteğe bağlı `sure_hedef_sn`, `sahne_id`, `bilgi_ac`, `durum_degisimleri`, `gerekli_bilgi`, `gerekli_dugum`, `gerekli_durum`. Geçiş için `sonraki` veya kapıda `dallar` ve `fallback` kullanılır. |
| `kart_havuzlari.json` | `id`, `roller`, `konular`. Boş konu listesi o role ait bütün konu başlıklarını kabul eder. |
| `kartlar.json` | `schema_version` ve `kartlar`. AI/Godot ortak sözleşmesi kardeş Docs deposundaki `kart_formati.md` dosyasındadır. |
| `sahneler.json` | `id`, isteğe bağlı `varlik` ve `muzik`, en az bir `satirlar` girdisi. Satırlar `konusan_id`, `metin`, isteğe bağlı `portre`, `mekan`, `hareket` ve `muzik` taşır. `hareket: "sabit"` varsayılan giriş hareketini kapatır. Diğer özel hareketler sahne varlığındaki animasyon anahtarıyla eşleşir. Satır müziği sahne müziğine göre önceliklidir. |
| `varliklar.json` | Varlık kimliğinden `res://` yoluna eşleme. Sinematik, `play` adlı sonlu Godot animasyonunu içerir. Geliştirmede eksik varlık uyarı üretir, portre için açık yer tutucu kullanılabilir. Yayın doğrulaması eksik dosyayı reddeder. |
| `gunluk.json` | `id`, isteğe bağlı `karakter_id`, `baslik`, `metin`, `seviye`, `dugum`, isteğe bağlı `yerine_gectigi` ve `sekme`. Seviyeler `soylenti`, `taniklik`, `dogrulanmis`. Sekmeler `kimlik`, `gecmis`, `kisilik`, `baglar`. Yeni açılan bilgi belirtilen eski kaydın yerini alır. |
| `finaller.json` | Öncelik sıralı `siyasi` ve `epilog`, `rota_fallback`, zorunlu `siyasi_fallback` ve `epilog_fallback`. Bir finalde `id`, `baslik`, `sahne_id`, isteğe bağlı `kosul`, `rota`, `gerekli_durum` vardır. |

### Düğüm ve koşul alanları

- `cinematic` ve `dialogue` sırasıyla S1 ve S2 sahnesini çalıştırır. Oynatıcı bitişi motora bildirir. S1 atlaması aynı bitişi üretir. Günlüğe girme ve duraklatma sahne konumunu değiştirmez.
- `card_block` için `havuz`, `kart_sayisi`, rol başına `kotalar` yazılır. Kota belirli tercihli kartı sayar. İlk ayrılan kartlar kota içindir. Oyun boyunca kullanılmış olaylar ve erişilemeyen roller elenir. Art arda aynı rol seçilmez. Plan kurulamazsa düğüm adıyla hata verilir.
- `story_card` için `konusan_id`, `metin`, isteğe bağlı `istedigi`, `sol` ve `sag` kullanılır. Her seçenek `etiket`, `sonuc`, `iliski_etkisi`, `devlet_etkisi` taşır. Boş etki sözlükleri geçerlidir. Özel ilişki etkisi konuşanın standart etkisine göre önceliklidir.
- `reveal` tamamlanınca bilgiyi Günlük'e ekler. İsteğe bağlı `sunum` değeri `mektup` veya `harita` olabilir.
- `gate` için `strateji: "first_match"` veya `"argmax"` kullanılır. Her dalın `hedef`i vardır. İlk eşleşmede `kosul` zorunludur. Argmax'ta `puan`, isteğe bağlı `esitlik_puani` ve benzersiz `oncelik` gerekir. Sayısal öncelikte küçük değer önce gelir. `rota_kaydet` seçilen hedef kimliğini siyasi rota olarak tutar. `fallback` her kapıda zorunludur.
- `ending`, sıralı koşullarla bir siyasi sonuç ve bir epilog seçer. Yaşam koşulları uyumsuz epilogu eler. Oynatım bittikten sonra jenerik ve ana menü erişilebilir.

Örnek koşul `{"relationship":"togan","gte":65}`. Ortalama için `relationship_average`, grubun minimumu için `relationship_min` kullanılır. Her ikisi de karakter kimliği dizisi alır. Operatörler `gte`, `gt`, `lte`, `lt`, `eq`. Sağ taraf sayı veya ilişki ifadesi olabilir. Örneğin `{"subtract":[{"relationship":"selcen"},{"relationship":"ahu"}],"gte":10}`. `all` ve `any` koşul dizisi, `not` tek koşul alır. Ortalama ve fark hesapları kesirlerle karşılaştırılır. İlk eşleşme kapılarında doğrulayıcı ilişki aralıklarını bölerek dal çiftlerinin çakışmasını arar. Kanıtlanan çakışmalarda sıralı önceliği bildirir. Çok geniş bir arama sınırına ulaşırsa bu dal çiftini inceleme uyarısıyla gösterir.

### Bilgi, geçmiş olaylar ve siyasi son

- `yalniz_oyuncu: true` olan Günlük bilgisi açılınca oyuncu okuyabilir. Bir sonraki sahne bu bilgiyi `arasa_bildirilir` ile Aras'a aktarabilir. Bu liste yalnız oyuncunun gördüğü kayıtları aktarır. Görünürlük belirtilmezse mevcut paketlerde olduğu gibi bilgi iki tarafta da açılır.
- Özel kart seçeneği `olaylar` listesini karar uygulanınca, düğüm ise kendi `olaylar` listesini tamamlanınca kaydeder. Bir dal, düğüm veya finalin `gerekli_gecmis` koşulu `olaylar`, `gerceklesmemis_olaylar`, `oyuncu_bilgileri`, `aras_bilgileri` ve kesinleşmiş `siyasi_sonlar` üzerinden önceki sonucu sınayabilir. Olaylar puanlarla yeniden hesaplanmaz. Eksik ya da çelişkili kimlikleri paket doğrulayıcısı reddeder.
- `political_ending` uygun siyasi sonucu seçip sahnesini oynatır ve `sonraki` düğümden kişisel kapanışa geçer. Bu düğümden sonra siyasi sonuç sabit kalır, genel kart bloğu ve yeni bir siyasi final açılamaz. Sonraki `ending` yalnızca epilogu oynatır. Bir epilogun `siyasi_sonlar` listesi onu ilgili siyasi sonuçlarla sınırlandırır. Önceden siyasi son seçilmemişse `ending` önceki paketlerdeki gibi her iki sahneyi sırayla oynatır.
- Yeni bilgiler ve siyasi sonuç olay geçmişinden tekrar kurulur ve kayıt noktasındaki değerlerle karşılaştırılır.

### Kayıt ve sürüm geçişi

Demo tek hikâye slotunu `user://hikaye_demo.json` altında tutar. Güvenli nokta, kart açılışı, karar sonucu, sahne giriş/çıkışı veya final adımıdır. Ara sahne, altyazı ya da animasyon ortasından çıkıldığında o sahnenin giriş checkpoint'i açılır. Tekrar oynatma geçmişi ilişkileri, devlet farklarını, kaynak/gösterilen yönleri, yaşam durumunu, rota kapılarını ve kart sırasını tekrar hesaplayıp kayıtla karşılaştırır. Serbest kayıtlar kendi menüsünden açılır.

İçerik güncellenirken düğüm ve karakter ID'leri korunur. Kaydın şeması, içerik sürümü ve içerik özeti doğrulanır. Önceki demo kaydı ait olduğu sürümle açılır. Gelecekte geçiş gerekiyorsa eski paketi saklayın ve sürümden sürüme açık ID eşlemesi, silme politikası ve tekrar oynatma testi ekleyin. Bilinmeyen ID'yi başka bir düğüme tahminen bağlamayın. `raporla` kriz politikası devletin 0/100 sınırındaki etkilerini kayıt ve sonuç ekranında gösterir, sonraki hikâye düğümüne geçişi sürdürür.

## Senaryo yazarı için uygulama

1. Paketi Godot projesi altında kopyala ve içerik sürümünü artır. Paket dosyalarının kökten göreli yollarını koru.
2. Örneğin `demo_muzakere` düğümünün `sahne_id` değerini yeni bir S2 kaydına bağla. `sahneler.json` içinde yeni kimlik, konuşan ve metin tanımla. Yeni kişi ekliyorsan benzersiz ID, yaşam durumu ve portre varlığı ekle. Var olan rolün kimliğini ikinci bir kişiye verme.
3. Paket değiştikten sonra Game kökünden `python3 araclar/hikaye_paketi_muhurle.py game/Veri/YeniHikaye` ile manifest özetini güncelle. Ardından `"$GODOT" --headless --path game res://Araclar/HikayeDogrulama.tscn -- --paket=res://Veri/Hikaye --yayin` çalıştır. Yer tutucularla çalışırken `--yayin` seçeneğini kaldır. Alternatif paketi geliştirme derlemesinde `"$GODOT" --path game -- --hikaye-paket=res://Veri/YeniHikaye` ile aç. Bu komut yazar denemesine ayrı bir kayıt slotu ayırır.
4. `res://Testler/HikayeTesti.tscn` ile demo ve `Testler/Veri/Hikaye/` altındaki altı bölüm test paketini çalıştır. İlki üç Togan dalını, ikincisi altı siyasi ve üç kişisel sonuç için 18 veri kombinasyonunu sınar. Gerçek senaryo eklendiğinde gerçek rota oynanışlarını ve platformları ayrıca ölç.
5. Altı bölümün hedef toplamı 355 dakikadır. Süre ve denge ölçümleri sonrasında kotaları ve eşikleri veriyle güncelle. Yayın paketinde varlıkları ve kart lisanslarını tekrar denetle.

Kart havuzunun üretim komutu AI deposunun `ai/disa_aktarma/README.md` dosyasında, kalite raporu aynı dizinde yer alır. Nihai senaryo ve sanat çalışması geldikçe test paketindeki örnek olayları temel alarak gerçek içerik paketini doğrula.

## Kabul kanıtı

| İş | Kontrol |
| --- | --- |
| T01–T02 Kart sözleşmesi ve havuz | Aynı JSON örneği AI ve Godot testlerinde okunur. Gerçek Git LFS girdisinden 23 rol ve 10 etiketli rol için üretilen 687 kart, ikinci üretimde bayt düzeyinde aynı çıktı. Serbest oyunun 600 kartlık destesi açıldı. |
| T03–T05 Karakter, ilişki ve hikâye grafiği | Aras ve 23 rol sabit. Tercihin iki yönü, belirsizlik, sınır farkı, geçersiz özel etki, çift karar, ortalama, eşitlik, kapı eşikleri, üç demo dalı ve altı bölümlük veri paketi test edildi. |
| T06 Sunum | Açılış animasyonu, duraklatma/devam, atlama, S2'den karta geçiş, sahne üstünde Günlük ve sonuç ekranı grafik testinde çalıştırıldı. |
| T07–T08 Kart planı ve kayıt | Kritik altı rolün belirli tercih kotası, tekrar yasağı, ölü/ayrılmış kişinin elenmesi, yetersiz havuz hatası ve aynı kart sırasıyla kayıt dönüşü sınandı. Altı bölümlük test paketindeki IV–VI. bölüm ilişki kapılarının yüksek ve düşük dallarına kart seçimleriyle ulaşıldı. Selcen ile Ahu arasındaki yakın puanlar ek kartları açtı. |
| T09 Günlük ve profiller | Kayıtlar izinli düğümde açıldı, bir üst bilgi seviyesi eskisinin yerini aldı, sonraki bilgi önceden görünmedi. Profiller ve ilişki görünümü Günlük'ten açılır. |
| T10 Doğrulama ve devir | Yayın doğrulayıcısı demoyu kabul etti. Yeni kişi, yeni düğüm ve yeni sahne yalnız JSON üzerinden eklenerek ayrı bir dalda çalıştırıldı. Ekip dışı senaryo yazarının rehberi bağımsız uygulaması için insan doğrulaması bekliyor. |

Android debug APK'sı imzalandı ve emülatörde dokunarak sinematik atlama, diyalog sırasında Günlük, kaydırma ve uygulama yeniden başlatıldıktan sonra aynı sonuç kaydına dönme doğrulandı. 360×640 ve 1000×760 grafik testleri, yükleme sonrası sonucun konuşan portresini ve mekânını da koruduğunu kontrol eder.
