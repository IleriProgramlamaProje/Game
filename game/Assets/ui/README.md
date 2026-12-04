# BUYRUK arayüzü

Oyunun etkin teması `res://Assets/ui/krallik_tema.tres`. Tema, `tema-yenileme` dalındaki `5ef626b` commit’inden alınan bordo ve parşömen stillerini kullanır. Düğmeler `Button` ve `StyleBoxFlat` ile çizilir. Üzerine gelme, basılı, pasif ve klavye odağı durumları tema içinde tanımlıdır.

- Ana menü ve diğer menüler `Assets/zeminler/sato_duvari.svg` zeminini kullanır.
- Arma, ayraç ve gösterge simgeleri `Assets/simgeler/` altındadır.
- Başlık ve menülerde Alegreya SC ile EB Garamond, kart metninde Noto Serif kullanılır. Font lisansları `fonts/` altındadır.
- Konuşma kutuları, kayıt listesi ve oyun duraklatma paneli ortak düğme stillerini kullanır.

Eski PNG atlasları, `buttons/` içindeki düğme görselleri ve bunların kaynakları arşiv olarak korunur. Yeni ekranlarda ortak temadan bir düğme stili ve metin etiketi kullan. Tam ekran sinematiklerde menü ve Devam Et düğmeleri, sahneye uygun renklerle yine `StyleBoxFlat` üzerinden çizilir.
