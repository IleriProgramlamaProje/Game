from dataclasses import replace
from pathlib import Path
import time

import pytest
import torch
from tokenizers import Tokenizer

from ai.kart_uretici.kisitli_uretim import KartDilbilgisi, KisitCikmazi, TokenSozlugu
from ai.kart_uretici.model_uretici import UretimHatasi
from ai.testler.test_model_sunucu import body, hazir_uretici, istek


@pytest.fixture(scope='module')
def sozluk():
    tok = Tokenizer.from_file(str(Path(__file__).resolve().parents[2] / 'data/uretilen/egitim/duz/tokenizer.json'))
    return tok, TokenSozlugu(tok)


def ekle(d, tok, text):
    for idx in tok.encode(text).ids:
        assert d.sozluk.maske(d, torch)[idx], (d, text, tok.id_to_token(idx))
        d.ilerle(idx)


def test_gercek_decoder_parcalari_ve_bolunmus_etiket_kacisi(sozluk):
    tok, s = sozluk
    assert tok.get_vocab_size() == 8000
    ids = [tok.token_to_id('<|son|>'), tok.token_to_id('<kart>')]
    for word in (' Halk sevindi.\n', '\nCan', '{hitap}', 'Türkçe köyde iyidir.'):
        tail = tok.encode(word).ids
        assert tok.decode(ids + tail, skip_special_tokens=False) == tok.decode(ids, skip_special_tokens=False) + ''.join(s.parcalar[i] for i in tail)
    assert all('<' not in s.parcalar[i] and '>' not in s.parcalar[i] for i in s.metin)
    assert s.yapi['{hitap}'] not in s.metin  # Özel olarak yalnız serbest alanlarda açılır.
    d = KartDilbilgisi(s)
    for idx in range(tok.get_vocab_size()):
        if '<' in s.parcalar[idx] or '>' in s.parcalar[idx]:
            assert not s.maske(d, torch)[idx]


def test_sira_satir_sonu_bos_alan_ve_serbest_metin(sozluk):
    tok, s = sozluk; d = KartDilbilgisi(s)
    assert not s.maske(d, torch)[s.yapi['<sol>']]
    ekle(d, tok, 'Bir köyden haber var.')
    assert not s.maske(d, torch)[s.yapi['<sol>']]
    ekle(d, tok, '\n')
    assert s.maske(d, torch)[s.yapi['<sol>']]
    assert not s.maske(d, torch)[s.yapi['<sag>']]
    # Satır sonu ve kelime aynı gerçek token içinde: artık satır boş değildir.
    mixed = next(i for i, p in enumerate(s.parcalar) if p == '\nCan')
    d.ilerle(mixed)
    assert not s.maske(d, torch)[s.yapi['<sol>']]
    ekle(d, tok, '\n<sol> Kapıyı aç<halk->\n<sonuc> Kısa sonuç.\n<sag> Kapıyı kapat<ordu-->\n<sonuc> Diğer sonuç.\n</kart>')
    assert d.asama == 'bitti' and not s.maske(d, torch).any()
    with pytest.raises(KisitCikmazi): d.ilerle(mixed)


def test_tum_izinli_etki_dizileri_sirali_tekrarsiz_ve_negatif(sozluk):
    _, s = sozluk
    tamam = []
    def gez(d, ids):
        if d.negatif:
            kapanis = replace(d, satir_bos=True)
            assert s.yapi['<sonuc>'] in set(kapanis.yapisal_izinler())
            tamam.append(ids)
        for idx in d.yapisal_izinler():
            if idx not in s.etki: continue
            yeni = replace(d); yeni.ilerle(idx)
            gez(yeni, ids+[idx])
    gez(KartDilbilgisi(s, asama='sol', dolu=True), [])
    assert len(tamam) == 930
    for ids in tamam:
        etkiler = [s.etki[i] for i in ids]
        gostergeler = [g for g, neg in etkiler]
        assert 1 <= len(ids) <= 3 and len(set(gostergeler)) == len(ids)
        assert gostergeler == sorted(gostergeler) and any(neg for g, neg in etkiler)


def test_etki_sonrasinda_kelime_yasak_ve_iki_secenek_sifirlanir(sozluk):
    tok, s = sozluk; d = KartDilbilgisi(s)
    ekle(d, tok, 'Bir haber var.\n<sol> Yardım ver<yonetim+><halk-><ordu+>')
    assert not any(i in s.etki for i in d.yapisal_izinler())
    assert not s.maske(d, torch)[tok.encode('kelime').ids[-1]]
    ekle(d, tok, '\n<sonuc> Haber geldi.\n<sag> Yardımı reddet')
    assert d.adet == 0 and d.son_gosterge == -1 and not d.negatif
    assert not s.maske(d, torch)[s.yapi['<sonuc>']]
    assert tok.token_to_id('<yonetim->') in set(d.yapisal_izinler())
    assert tok.token_to_id('<ordu+>') not in set(d.yapisal_izinler())


def test_model_maskesi_topk_oncesi_son_dogrulayici_kalir(sozluk):
    _, s = sozluk
    u = hazir_uretici(body())
    u.kisit_sozlugu = s; u.ayar = replace(u.ayar, kisitli=True)
    original = u.model
    class YanlisEtiketYuksek:
        ayar = original.ayar
        def __call__(self, x):
            scores, _ = original(x)
            scores[0, 0, u.tok.token_to_id('<kart>')] = 999
            return scores, None
    u.model = YanlisEtiketYuksek()
    assert u.uret(istek(), time.monotonic()+5)['kart']['kaynak'] == 'model'
    # Yalnız pozitif son gösterge: tüm olasılık kütlesi maskelenir, sessiz serbest üretim yok.
    u = hazir_uretici(body().replace('<ordu-->', '<ordu++>'))
    u.kisit_sozlugu = s; u.ayar = replace(u.ayar, kisitli=True)
    with pytest.raises(UretimHatasi) as e: u.uret(istek(), time.monotonic()+5)
    assert e.value.kod == 'kisit_cikmazi'
    # Dilbilgisi geçse de kısa metin son doğrulayıcıda reddedilir.
    u = hazir_uretici(body().replace(' '.join(['köyde']*25), 'köyde'))
    u.kisit_sozlugu = s; u.ayar = replace(u.ayar, kisitli=True)
    with pytest.raises(UretimHatasi) as e: u.uret(istek(), time.monotonic()+5)
    assert e.value.kod == 'gecersiz_kart' and 'metin_uzunluk_siniri' in str(e.value)


def test_sonlu_izinli_token_yoksa_cikmaz(sozluk):
    tok, s = sozluk
    scores = torch.full((1, tok.get_vocab_size()), -float('inf'))
    scores[0, s.yapi['</kart>']] = 100
    with pytest.raises(KisitCikmazi): s.maskele(scores, KartDilbilgisi(s), torch)
    scores[:] = float('nan')
    with pytest.raises(KisitCikmazi): s.maskele(scores, KartDilbilgisi(s), torch)


def test_bekci_acikken_token_sure_ve_iptal_sinirlari(sozluk):
    import threading
    _, s = sozluk
    u = hazir_uretici(body()); u.kisit_sozlugu = s
    u.ayar = replace(u.ayar, kisitli=True, max_token=1)
    with pytest.raises(UretimHatasi) as e: u.uret(istek(), time.monotonic()+5)
    assert e.value.kod == 'token_siniri' and u.model.n == 1
    with pytest.raises(UretimHatasi) as e: u.uret(istek(), time.monotonic()-1)
    assert e.value.kod == 'sure_asimi' and u.model.n == 1
    event = threading.Event(); event.set()
    with pytest.raises(UretimHatasi) as e: u.uret(istek(), time.monotonic()+5, event)
    assert e.value.kod == 'iptal' and u.model.n == 1
