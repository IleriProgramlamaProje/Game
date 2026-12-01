"""Kadın ya da erkek olabilen ("Çift") rollerin kadın çizimlerini üretir: game/Assets/karakterler/<çizim>_kadin.svg

Erkek çiziminin gövdesi, kıyafeti ve eşyası aynen alınır; yalnız baş değişir. Kimi başörtülü (elçi, tüccar), kimi kukuleteli
(gözcü başı), çoğunun saçı açık: topuz, örgü ya da bantlı dalgalı saç.
Erkek çiziminde başın önündeki öğelerden y'si 50'den küçük olanlar (başlık, göz, ağız, bıyık) atılır, alttakiler (eşyalar) kalır.
Kullanım (repo kökünden): python3 araclar/kadin_portre_ciz.py   (önce karakter_yuz_duzelt.py çalışmış olmalı)
"""
import os, re
K = os.path.join(os.path.dirname(__file__), '..', 'game', 'Assets', 'karakterler')
TEN = '#EBC09A'
BAS = re.compile(r'<circle cx="0" cy="38" r="1[59]" fill="#[0-9A-Fa-f]{6}"/>')

def ogeler(svg):
    govde = svg[svg.index('</title>') + 8:svg.rindex('</svg>')]
    return re.findall(r'<[a-z]+ [^>]*/>', govde)

def ilk_y(oge):
    for desen in (r' cy="(-?[\d.]+)"', r' y1?="(-?[\d.]+)"', r' d="M\s*-?[\d.]+[ ,](-?[\d.]+)'):
        m = re.search(desen, oge)
        if m: return float(m.group(1))
    return 0

def yuz(ortu, on='', arka=None):
    arka = arka if arka is not None else f'<path d="M-20 68 Q-23 22 0 20 Q23 22 20 68 Z" fill="{ortu}"/>'
    return (arka + f'<circle cx="0" cy="38" r="15" fill="{TEN}"/>'
            '<circle cx="-7.5" cy="42.5" r="2.3" fill="#E07F6A" opacity=".3"/><circle cx="7.5" cy="42.5" r="2.3" fill="#E07F6A" opacity=".3"/>'
            '<circle cx="-5" cy="38" r="1.6" fill="#333"/><circle cx="5" cy="38" r="1.6" fill="#333"/>'
            '<path d="M-5 45 Q0 48.5 5 45" fill="none" stroke="#B0394F" stroke-width="1.8" stroke-linecap="round"/>'
            + (f'<path d="M-15 35 Q-16 21 0 20.5 Q16 21 15 35 Q12 25.5 0 25 Q-12 25.5 -15 35 Z" fill="{ortu}"/>' if ortu else '') + on)

def sac(renk, bant):
    arka = f'<path d="M-16 50 Q-18 22 0 21 Q18 22 16 50 Z" fill="{renk}"/>'
    on = (f'<path d="M-14.5 33 Q-14 22 0 22 Q14 22 14.5 33 Q8 27 0 28 Q-8 27 -14.5 33 Z" fill="{renk}"/>'
          f'<path d="M-14 29 Q0 22 14 29" stroke="{bant}" stroke-width="3" fill="none"/>'
          + ''.join(f'<path d="M{x} 46 Q{x * 1.1:.1f} 56 {x * .9:.1f} 66" stroke="{renk}" stroke-width="4.5" fill="none" stroke-linecap="round"/>' for x in (-13, 13))
          + f'<circle cx="-11.7" cy="66" r="2" fill="{bant}"/><circle cx="11.7" cy="66" r="2" fill="{bant}"/>')
    return arka, on

def topuz(renk, ek=''):
    arka = f'<circle cx="0" cy="19" r="7.5" fill="{renk}"/><path d="M-15.5 44 Q-17 22 0 21.5 Q17 22 15.5 44 Z" fill="{renk}"/>'
    on = f'<path d="M-15 36 Q-15 22 0 22 Q15 22 15 36 Q11 27 1 27.5 Q-9 27 -15 36 Z" fill="{renk}"/>' + ek
    return arka, on

def dalgali(renk, bant):
    arka = f'<path d="M-17 62 Q-20 22 0 21 Q20 22 17 62 Q12 58 8 62 Q4 56 0 60 Q-4 56 -8 62 Q-12 58 -17 62 Z" fill="{renk}"/>'
    on = (f'<path d="M-15 37 Q-15 22 0 22 Q15 22 15 37 Q13 28 4 27 Q-2 31 -8 28 Q-13 30 -15 37 Z" fill="{renk}"/>'
          f'<path d="M-14 30 Q0 21 14 30" stroke="{bant}" stroke-width="2.6" fill="none"/>')
    return arka, on

# Saçı açık olanlar: (saç çizimi, eklenecek eşya/başlık)
SACLI = {
    'baskatip': topuz('#3B2A1A', '<rect x="-2" y="12" width="1.6" height="12" fill="#C9A66B" transform="rotate(25 0 18)"/>'),
    'bas_hekim': topuz('#6B4A2A', '<path d="M-6 17 Q0 12 6 17" stroke="#FFFFFF" stroke-width="3" fill="none"/>'),
    'coban': sac('#5A3E28', '#C9A66B'),
    'hanci': dalgali('#8A4A2A', '#5A7D9A'),
    'ciftci': (sac('#4A2E1C', '#E3C16F')[0], sac('#4A2E1C', '#E3C16F')[1]
               + '<ellipse cx="0" cy="24" rx="25" ry="5" fill="#E3C16F" stroke="#B89A4A" stroke-width="1"/><path d="M-11 24 Q-10 9 0 9 Q10 9 11 24 Z" fill="#E3C16F" stroke="#B89A4A" stroke-width="1"/><rect x="-11" y="18" width="22" height="3" fill="#B3392F"/>'),
    'ozan': sac('#4A2E1C', '#B3392F'),
}

ROLLER = {  # çizim: (başörtüsü rengi, başın önüne ek)
    'elci': ('#5A2E82', '<path d="M-15 32 Q0 26 15 32" stroke="#E6B422" stroke-width="2.5" fill="none"/><circle cx="0" cy="27.6" r="2" fill="#E6B422"/>'),
    'tuccar': ('#E9D8A6', '<circle cx="0" cy="24" r="2.5" fill="#B3392F"/>'),
}

for ad, (ortu, ek) in ROLLER.items():
    svg = open(os.path.join(K, ad + '.svg')).read()
    o = ogeler(svg)
    bas = next(i for i, x in enumerate(o) if BAS.fullmatch(x))
    once, sonra = o[:bas], [x for x in o[bas + 1:] if ilk_y(x) >= 50]
    govde = ''.join(once) + yuz(ortu, ek) + ''.join(sonra)
    open(os.path.join(K, ad + '_kadin.svg'), 'w').write(svg[:svg.index('<title>')] + f'<title>{ad}_kadin</title>{govde}</svg>')

# saçı açık olanlar
for ad, (arka, on) in SACLI.items():
    svg = open(os.path.join(K, ad + '.svg')).read(); o = ogeler(svg)
    bas = next(i for i, x in enumerate(o) if BAS.fullmatch(x))
    open(os.path.join(K, ad + '_kadin.svg'), 'w').write(svg[:svg.index('<title>')] + f'<title>{ad}_kadin</title>'
        + ''.join(o[:bas]) + yuz(None, on, arka) + ''.join(x for x in o[bas + 1:] if ilk_y(x) >= 50) + '</svg>')

# gözcü başı: aynı kukulete, örtüsüz yüz
svg = open(os.path.join(K, 'casusbasi.svg')).read()
govde = svg[svg.index('</title>') + 8:svg.rindex('</svg>')]
govde = re.sub(r'<path d="M-12 40.5 [^>]*/>', '', govde)
govde = govde.replace('<path d="M-7 34.6 L-2.4 35.6 M7 34.6 L2.4 35.6" stroke="#1E2128" stroke-width="1.4" stroke-linecap="round"/>',
                      '<path d="M-3.6 44.6 Q0 46.6 3.6 44.6" fill="none" stroke="#9A3446" stroke-width="1.6" stroke-linecap="round"/>')
open(os.path.join(K, 'casusbasi_kadin.svg'), 'w').write(svg[:svg.index('<title>')] + f'<title>casusbasi_kadin</title>{govde}</svg>')
print('kadın çizimleri yazıldı')
