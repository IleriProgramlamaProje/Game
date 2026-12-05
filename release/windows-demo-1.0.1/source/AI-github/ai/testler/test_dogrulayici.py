"""Ham model çıktısının sözleşmesi; sınırlar ve kaybolan etiketler."""
import pytest

from ai.kart_uretici.dogrulayici import dogrula


def kart(n=25):
    metin = ' '.join(['köyde'] * n)
    return (f'<yonetim:50> <halk:50> <para:50> <ordu:50> <konu:serbest> <konuşan:coban>\n'
            f'<kart> {metin}\n'
            '<sol> Kapıyı hemen aç <halk-> <para+>\n'
            '<sonuc> Halk sevindi ama hazine azaldı.\n'
            '<sag> Kapıyı kapalı tut <ordu-->\n'
            '<sonuc> Askerler yoruldu ve köy bekledi.\n'
            '</kart>')


@pytest.mark.parametrize('n,calisma,egitim,uyari', [
    (19, False, False, False), (20, True, True, False),
    (35, True, True, False), (36, True, False, True),
    (50, True, False, True), (51, False, False, False),
])
def test_uzunluk_sinirlari(n, calisma, egitim, uyari):
    c = dogrula(kart(n))
    assert c['gecerli'] == calisma
    assert ('metin_hedef_aralik' in c['uyarilar']) == uyari
    assert dogrula(kart(n), 'egitim')['gecerli'] == egitim


def test_gecerli_kart_ayristirilir():
    sonuc = dogrula(kart())
    assert sonuc['gecerli'] and not sonuc['hatalar']
    assert sonuc['kart']['sol']['etki'] == {'halk': -5, 'para': 5}
    assert sonuc['kart']['malzeme']['karakter'] == 'Çoban'


@pytest.mark.parametrize('eski,yeni,kod', [
    ('</kart>', '', 'etiket_eksik_veya_sira'),
    ('<sag>', '<sol>', 'etiket_eksik_veya_sira'),
    ('</kart>', '</kart> <kart>', 'etiket_eksik_veya_sira'),
    ('<kart> ', '<kart> <fazla> ', 'etiket_eksik_veya_sira'),
    ('<yonetim:50>', '<yonetim:50> <yonetim:60>', 'etiket_eksik_veya_sira'),
    ('<konuşan:coban>', '<konuşan:bilinmeyen>', 'etiket_eksik_veya_sira'),
    ('<sonuc> Halk sevindi ama hazine azaldı.', '<sonuc> ', 'bos_alan'),
    ('Kapıyı hemen aç', '', 'bos_alan'),
    ('Kapıyı hemen aç', 'Aç', 'karar_uzunluk_siniri'),
    ('Kapıyı hemen aç', 'Bir iki üç dört beş altı', 'karar_uzunluk_siniri'),
    ('Kapıyı kapalı tut', 'Kapıyı hemen aç', 'ayni_secenek'),
    ('Askerler yoruldu ve köy bekledi.', 'Halk sevindi ama hazine azaldı.', 'ayni_secenek'),
    ('<halk-> <para+>', '<halk-> <halk+>', 'etki_sayisi_ve_tekrar'),
    ('<halk-> <para+>', '<para+> <halk->', 'etiket_eksik_veya_sira'),
    ('<halk-> <para+>', '', 'etki_sayisi_ve_tekrar'),
    ('<halk-> <para+>', '<yonetim-> <halk+> <para+> <ordu+>', 'etki_sayisi_ve_tekrar'),
    ('<halk->', '<halk+10>', 'etki_isareti_gecersiz'),
    ('<halk->', '<nufus->', 'etki_isareti_gecersiz'),
    ('<halk-> <para+>', '<halk-> ve <para+>', 'etki_isareti_gecersiz'),
    ('<halk->', '<halk+>', 'etki_dusus_yok'),
    ('<kart> köyde', '<kart> Beyim köyde', 'hitap_kurali'),
    ('<kart> köyde', '<kart> {isim} köyde', 'hitap_kurali'),
    ('<kart> köyde', '<kart> bütçe köyde', 'modern_kelime'),
    ('<kart> köyde', '<kart> 战士 köyde', 'yabanci_ve_bozuk_kelime'),
    ('<kart> köyde', '<kart> taşleri köyde', 'yabanci_ve_bozuk_kelime'),
])
def test_ret_kurallari(eski, yeni, kod):
    sonuc = dogrula(kart().replace(eski, yeni, 1))
    assert not sonuc['gecerli']
    assert kod in sonuc['hatalar']
    assert 'kart' not in sonuc


def test_hitap_ve_sade_turkce_kabul():
    assert dogrula(kart().replace('<kart> köyde', '<kart> {hitap} güvenlik bakan köyde'))['gecerli']


def test_kip_hatasi():
    with pytest.raises(ValueError):
        dogrula(kart(), 'baska')
