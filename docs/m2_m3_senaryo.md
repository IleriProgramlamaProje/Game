# BUYRUK M2 ve M3 senaryo entegrasyonu

Ana menüden **Hikâye → Hikâyeyi Oyna** ile altı bölümlük alfa hikâyesi başlatılır. Hikâye, I.04 kesiti ve iki bölümlük demo ayrı kayıt yuvaları kullanır. Keşfedilen siyasi sonuçlar oturumdan ayrı saklanır. Oyun bütün hikâye verisini yerel paketten okur.

## M2 rotalar ve oynanış

- Senaryonun 65 kaynak sahnesi, oyun düğümlerine ve gerektiğinde birden fazla sunum parçasına dönüştürüldü. C001–C126 hikâye ve C127–C134 kriz kartları kaynak kimlikleriyle ayrı dosyada.
- III.07 üç grubun ilişki toplamlarını karşılaştırır. İki grup eşit kalırsa yalnız o iki grubun temsilcileri konuşur. Üç grup eşitse Divan–Kılıç görüşmesinden sonra öne alınan grup Barış ile görüşür. Kayda puan anlığı, seçilen kararlar ve rota geçer. IV. bölümün özel kartları seçilen rotadan gelir.
- Normal kart bloklarında temaya uygun adaylar öncelik alır. Belirli tercih kotaları, canlı ve görevde olan konuşanlar, yinelenmeyen olay grupları ve kayıtlı rastgele sıra kullanılır. Krizler bir sonraki güvenli kart aralığında, normal kart yuvası içinde uygulanır. Bir blokta en çok iki kriz vardır. Siyasi finalden sonra normal ve kriz kartları kapanır.
- Günlük oyuncunun öğrendiklerini gösterir. Aras, Selcen ve kanıta erişen diğer karakterler ayrı bilgi kayıtları kullanır. Erken itiraflar V. bölümde ilk defa öğrenilmiş gibi gösterilmez.

## M3 sonuçlar ve sunum

- V.06’da Togan ve Timur’un tutumları ayrı ayrı kaydedilir. V.07’de Elif’in kaderi gerçekleşen kriz durumu üzerinden çözülür. VI.05’te Aras’ın Togan’ı koruduğu sahne her rotada oynar.
- VI.06’da imza, reform ve askerî rapor sahnesi tamamlandığında ilgili siyasi koşullar kayda geçer. VI.07 tek iktidar durumunu ve siyasi sonu kilitler. Altın Çağ’ın ideal ve mütevazı varyantları ayrı oynanır.
- Gönüllü devir için niyet ve açık kabul ayrı tutulur. G1–G6 kapanışları sırasında evlilik, rıza ve fiilî güvenlik kontrol edilir. G2’de gerekli ayrılık sahnesi önce gösterilir. Sonrasında Deniz’in finale uygun kapanışı, karakter albümü ve son hükümdarlık kaydı açılır.
- Mevcut portreler ve mekânlar kullanılıyor. Açılışlar ve geçişler alfa animasyonuyla oynuyor. Yeni karakterler ve yaş varyantları için envanter mevcut geçici görselleri tanımlar. Nihai çizimler, animasyon üretimi ve varlık lisanslarının ekipçe doğrulanması beta/yayın işine kalır.

## Alfa uygulama kararları

Geliştirici dokümanının açık bıraktığı sayısal eşikler, değiştirilebilir yerel senaryo denge dosyasında tutulur. Kriz etkileri rehberin prototip değerlerini kullanır. Son mecliste düzenli zorunlu devir için en az 15 Yönetim, reform için en az 25 Para ve daha önce hazırlanmış mülk süreci aranır. Kazanım, kabul ya da rıza sahnelerindeki kısa bağlayıcı metinler prototip uygulama metinleridir. Rota eşitliği görüşmelerinde ilişki puanı değiştirilmez. Aras C031 ve C058’de açıklığı seçtiyse karşılıklı yakınlaşmayı Selcen’e IV.05 öncesinde açıkça anlatır.

## Doğrulama

Game kökünden çalıştır.

~~~sh
python3 araclar/hikaye_kaynagini_dogrula.py
python3 araclar/hikaye_paketi_muhurle.py game/Veri/Hikaye/Senaryo --ortak game/Veri/Hikaye --check
dotnet build game/Game.csproj
"$GODOT" --headless --path game res://Araclar/HikayeDogrulama.tscn -- --yayin --paket=res://Veri/Hikaye/Senaryo
"$GODOT" --headless --path game res://Testler/HikayeTesti.tscn
~~~

Kaynak aracı 65 sahne referansını, her kartın A/B metnini, 31 karakterin epilog albümünü ve varlık özetlerini denetler. Hikâye testi 96 baştan sona oynanışta rota izolasyonunu, fiilî bölüm kotalarını, dokuz V.06 birleşimini, beş Elif durumunu, sekiz krizi, yedi siyasi final varyantını ve altı kişisel kapanışı çalıştırır. Sonları açan tohumlar test çıktısında yer alır. Ana menü, S1 atlama, kayıt dönüşü, keşif bilgilerinin ayrı saklanması ve M1 kesiti de aynı testte doğrulanır.
