"""Sade karakter çizimlerinde (game/Assets/karakterler/) yalnızca yüzü düzeltir; gövde, kıyafet ve eşyalar aynen kalır.

- Aşağı kıvrık (somurtkan görünen) bıyıklar → uçları yukarı kıvrık bıyık.
- Ağız gibi duran üçgen sakallar → çene hattını izleyen sakal (+ bıyık).
- Casusbaşının hayalete benzeyen yüzü → kukuletenin gölgesinde, alt yüzü örtülü bir adam.
Betik eski kalıpları arar; bir kez çalıştıktan sonra tekrar çalıştırmak bir şey değiştirmez.
Kullanım (repo kökünden): python3 araclar/karakter_yuz_duzelt.py
"""
import os
KLASOR = os.path.join(os.path.dirname(__file__), '..', 'game', 'Assets', 'karakterler')

def koyu(renk, k=.75):
    r, g, b = (int(renk[i:i + 2], 16) for i in (1, 3, 5)); return '#%02X%02X%02X' % (int(r * k), int(g * k), int(b * k))

def biyik(renk, agiz=True):
    lob = lambda s: (f'<path d="M0 42.6 C{-2*s} 41.4 {-6*s} 41.4 {-8.6*s} 43.2 C{-9.8*s} 44 {-11*s} 43.2 {-11.2*s} 41.8 '
                     f'C{-10.6*s} 46 {-5*s} 46.6 {-1*s} 44.8 Z" fill="{renk}"/>')
    a = '<path d="M-2.5 47.6 Q0 48.8 2.5 47.6" fill="none" stroke="#7A3A2A" stroke-width="1.3" stroke-linecap="round"/>' if agiz else ''
    return a + lob(-1) + lob(1)

def sakal(renk, uzun):
    uc, alt = (66, 60) if uzun else (57, 54)
    return (f'<path d="M-14.6 40 C-15 50 -9 {alt} 0 {uc} C9 {alt} 15 50 14.6 40 C12.5 46.5 7 49 0 49 C-7 49 -12.5 46.5 -14.6 40 Z" fill="{renk}"/>'
            + biyik(koyu(renk, .85) if renk != '#3B2A1A' else '#2B1B10', agiz=False))

DEGISIM = {
    'akinci_beyi.svg': [('<path d="M-9 44 Q0 39 9 44" fill="none" stroke="#2B1B10" stroke-width="2.5" stroke-linecap="round"/>', biyik('#2B1B10'))],
    'kale_kumandani.svg': [('<path d="M-9 44 Q0 39 9 44" fill="none" stroke="#2B1B10" stroke-width="2.5" stroke-linecap="round"/>', biyik('#2B1B10'))],
    'demirci_usta.svg': [('<path d="M-10 44 Q0 38 10 44" fill="none" stroke="#2B1B10" stroke-width="3.5" stroke-linecap="round"/>', biyik('#2B1B10'))],
    'beylerbeyi.svg': [('<path d="M-9 44 Q0 58 9 44 Z" fill="#3B2A1A"/>', sakal('#3B2A1A', False))],
    'sinir_beyi.svg': [('<path d="M-9 44 Q0 56 9 44 Z" fill="#4A3322"/>', sakal('#4A3322', False))],
    'kadi.svg': [('<path d="M-9 44 Q0 60 9 44 Z" fill="#B5B5B5"/>', sakal('#B5B5B5', True))],
    'koy_yaslisi.svg': [('<path d="M-9 44 Q0 60 9 44 Z" fill="#EDEDED"/>', sakal('#EDEDED', True))],
    'vezir.svg': [('<path d="M-9 44 Q0 64 9 44 Z" fill="#A8A8A8"/>', sakal('#A8A8A8', True))],
    # hükümdarın başı 2 birim yukarıda (cy 36) ve biraz küçük
    'hukumdar_bey.svg': [('<path d="M-9 41 Q0 56 9 41 Z" fill="#3B2A1A"/>', f'<g transform="translate(0 -2) scale(.95)">{sakal("#3B2A1A", False)}</g>'),
                         ('<path d="M-8 41 Q0 37 8 41" fill="none" stroke="#2B1B10" stroke-width="2.2" stroke-linecap="round"/>', '')],
    'casusbasi.svg': [('<ellipse cx="0" cy="40" rx="10" ry="11" fill="#1E2128"/><circle cx="-4" cy="38" r="2" fill="#F0F0F0"/><circle cx="4" cy="38" r="2" fill="#F0F0F0"/>',
                       '<circle cx="0" cy="39" r="12" fill="#B98C66"/>'
                       '<ellipse cx="-4.5" cy="37.5" rx="1.5" ry="1.8" fill="#2B1E16"/><ellipse cx="4.5" cy="37.5" rx="1.5" ry="1.8" fill="#2B1E16"/>'
                       '<path d="M-7 34.6 L-2.4 35.6 M7 34.6 L2.4 35.6" stroke="#1E2128" stroke-width="1.4" stroke-linecap="round"/>'
                       '<path d="M-12 40.5 Q0 43.5 12 40.5 Q11.5 50 0 52 Q-11.5 50 -12 40.5 Z" fill="#1E2128"/>'
                       '<path d="M-16 46 Q-17.5 21 0 20 Q17.5 21 16 46 Q13.5 28 0 27 Q-13.5 28 -16 46 Z" fill="#2B2F38"/>')],
}

for dosya, degisimler in DEGISIM.items():
    yol = os.path.join(KLASOR, dosya)
    s = open(yol).read()
    for eski, yeni in degisimler:
        s = s.replace(eski, yeni)
    open(yol, 'w').write(s)
print('yüzler düzeltildi')
