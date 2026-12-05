"""Modelin etiketli ham kartını doğrular; anlamsal uygunluğu garanti etmez.

dogrula(metin, kip='calisma') -> gecerli, hatalar, uyarilar ve geçerliyse kart.
Hata ve uyarılar sabit kodların listesidir. Kart, ayrıştırıcının kart ve malzeme
alanlarını içerir. Eğitim kipi 20–35, çalışma kipi 20–50 kelime kabul eder.
"""
import re

from ai.ortak.ayarlar import ETKI_KADEMELERI
from ai.ortak.kart_bicimi import KartBicimHatasi, SIRA, _durum_oku, metinden_karta
from ai.filtre import filtre, duzenle

_YAPI = ('<kart>', '<sol>', '<sonuc>', '<sag>', '<sonuc>', '</kart>')
_ETIKET = re.compile(r'<[^<>]*>')
_DURUM = re.compile(r'<([^:<>\s]+):([^<>]*)>')
_ETKI = re.compile(r'<([a-z]+)([^<>]*)>')


def dogrula(metin, kip='calisma'):
    """Tam durum satırı ve tek kart içeren ham çıktıyı denetler.

    Yalnız `egitim` ve `calisma` kipleri desteklenir. Etiket sonrası fazlalık
    da reddedilir; ayrıştırıcının kırptığı alanlar sessizce kabul edilmez.
    """
    if kip not in ('egitim', 'calisma'):
        raise ValueError("kip 'egitim' veya 'calisma' olmalı")
    hatalar, uyarilar = set(), set()

    def sonuc(kart=None):
        r = {'gecerli': not hatalar, 'hatalar': sorted(hatalar), 'uyarilar': sorted(uyarilar)}
        if not hatalar and kart is not None:
            r['kart'] = kart
        return r

    if not isinstance(metin, str) or not metin.strip():
        hatalar.add('etiket_eksik_veya_sira')
        return sonuc()
    metin = metin.strip()
    if '\n' not in metin:
        hatalar.add('etiket_eksik_veya_sira')
        return sonuc()
    baslik, govde = metin.split('\n', 1)
    # Durum ayrıştırıcısı sözlüğe dönüştürürken tekrarları kaybetmesin.
    baslik_etiketleri = list(_DURUM.finditer(baslik))
    adlar = [m.group(1) for m in baslik_etiketleri]
    beklenen = list(SIRA) + ['konu']
    if (len(adlar) not in (6, 7) or adlar[:5] != beklenen
            or (len(adlar) >= 6 and adlar[5] not in ('konuşan', 'konusan'))
            or (len(adlar) == 7 and adlar[6] != 'istiyor')
            or _DURUM.sub('', baslik).strip()):
        hatalar.add('etiket_eksik_veya_sira')
    try:
        _durum_oku(baslik)
    except (KartBicimHatasi, ValueError):
        hatalar.add('etiket_eksik_veya_sira')

    etiketler = list(_ETIKET.finditer(govde))
    yapilar = [m for m in etiketler if m.group() in _YAPI]
    if [m.group() for m in yapilar] != list(_YAPI):
        hatalar.add('etiket_eksik_veya_sira')
        return sonuc()
    if govde[:yapilar[0].start()].strip() or govde[yapilar[-1].end():].strip():
        hatalar.add('etiket_eksik_veya_sira')
    # Her yapı etiketi yeni satırda; tokenizer etki etiketleri boşluksuz gelebilir.
    for m in yapilar:
        if govde[govde.rfind('\n', 0, m.start()) + 1:m.start()].strip():
            hatalar.add('etiket_eksik_veya_sira')
    alan = [govde[yapilar[i].end():yapilar[i + 1].start()].strip() for i in range(5)]
    if not alan[0] or not alan[2] or not alan[4]:
        hatalar.add('bos_alan')
    # Yapı dışındaki tüm etiketler yalnız seçeneklerin sonunda geçerli etkilerdir.
    for i in (0, 2, 4):
        if '<' in alan[i] or '>' in alan[i]:
            hatalar.add('etiket_eksik_veya_sira')
    kararlar = []
    for i in (1, 3):
        parca = alan[i]
        ilk = parca.find('<')
        karar = (parca if ilk < 0 else parca[:ilk]).strip()
        etki_yazi = '' if ilk < 0 else parca[ilk:]
        kararlar.append(karar)
        if not karar:
            hatalar.add('bos_alan')
        etkiler = list(_ETKI.finditer(etki_yazi))
        if _ETKI.sub('', etki_yazi).strip():
            hatalar.add('etki_isareti_gecersiz')
        gostergeler = [m.group(1) for m in etkiler]
        if not 1 <= len(etkiler) <= 3 or len(set(gostergeler)) != len(gostergeler):
            hatalar.add('etki_sayisi_ve_tekrar')
        if any(m.group(1) not in SIRA or m.group(2) not in ETKI_KADEMELERI for m in etkiler):
            hatalar.add('etki_isareti_gecersiz')
        elif len(set(gostergeler)) == len(gostergeler) and gostergeler != sorted(gostergeler, key=SIRA.index):
            hatalar.add('etiket_eksik_veya_sira')
        if etkiler and not any(m.group(2) in ('-', '--', '---') for m in etkiler):
            hatalar.add('etki_dusus_yok')
        if karar and not 2 <= len(karar.split()) <= 5:
            hatalar.add('karar_uzunluk_siniri')
    n = len(alan[0].split())
    if n and (n < 20 or n > (35 if kip == 'egitim' else 50)):
        hatalar.add('metin_uzunluk_siniri')
    elif kip == 'calisma' and 36 <= n <= 50:
        uyarilar.add('metin_hedef_aralik')
    if (kararlar[0] and duzenle._kucuk(kararlar[0]) == duzenle._kucuk(kararlar[1])) or (alan[2] and duzenle._kucuk(alan[2]) == duzenle._kucuk(alan[4])):
        hatalar.add('ayni_secenek')
    yazi = ' '.join((alan[0], kararlar[0], alan[2], kararlar[1], alan[4]))
    if re.search(r'\{(?!hitap\})|(?<!\{hitap)\}', yazi) or duzenle.HITAP_YASAK.intersection(filtre.kelimeler(yazi)):
        hatalar.add('hitap_kurali')
    if filtre.modern_kelimeler(yazi):
        hatalar.add('modern_kelime')
    if duzenle.yabanci_harf(yazi) or filtre.bozuk_kelimeler(yazi):
        hatalar.add('yabanci_ve_bozuk_kelime')
    if duzenle.yabanci_harf(yazi) or filtre.bozuk_kelimeler(yazi):
        hatalar.add('yabanci_ve_bozuk_kelime')
    if not hatalar:
        try:
            kart, malzeme = metinden_karta(metin)
        except KartBicimHatasi:
            hatalar.add('etiket_eksik_veya_sira')
        else:
            return sonuc({'metin': kart['metin'], 'sol': kart['sol'], 'sag': kart['sag'], 'malzeme': malzeme})
    return sonuc()
