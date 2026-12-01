"""Taht salonu çiziminin (400×300) altına gelen zemin devamını üretir: game/Assets/mekanlar/taht_salonu_alt.svg

Kart kaydırılıp çekilince sahnenin altında düz renk yerine taş döşeme görünür. Devam çizimi 400×400 birimdir ve
ana çizimle aynı perspektifi (kaçış noktası 200,120) sürdürür: halı saçaklı ucuyla biter, döşeme aşağı devam eder.
Kullanım (repo kökünden): python3 araclar/taht_salonu_alt_ciz.py
"""
import os
OUT = os.path.join(os.path.dirname(__file__), '..', 'game', 'Assets', 'mekanlar', 'taht_salonu_alt.svg')
VX, VY, UST = 200, 120, 300   # ana çizimin kaçış noktası ve alt kenarı
CIZGI = '#A8936F'
o = []; a = o.append
a(f'<svg xmlns="http://www.w3.org/2000/svg" width="800" height="800" viewBox="0 {UST} 400 400"><title>taht_salonu_alt</title>')
a('<defs><linearGradient id="z" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#D6C4A3"/><stop offset=".35" stop-color="#DACAA9"/><stop offset="1" stop-color="#BFAA86"/></linearGradient>'
  '<linearGradient id="h" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#A3302F"/><stop offset="1" stop-color="#AE3533"/></linearGradient></defs>')
a(f'<rect x="0" y="{UST}" width="400" height="400" fill="url(#z)"/>')
# döşeme: yatay derzler aralığı büyüyerek, ışınlar kaçış noktasından
for y in (340, 392, 460, 548, 660):
    a(f'<line x1="0" y1="{y}" x2="400" y2="{y}" stroke="{CIZGI}" stroke-width="1"/>')
for bx in range(-400, 801, 48):
    x0 = VX + (bx - VX) * (UST - VY) / (300 - VY)
    x1 = VX + (bx - VX) * (UST + 400 - VY) / (300 - VY)
    a(f'<line x1="{x0:.1f}" y1="{UST}" x2="{x1:.1f}" y2="{UST+400}" stroke="{CIZGI}" stroke-width="1"/>')
# halı: ana çizimdeki kenar eğimleriyle 340'a kadar sürer, saçakla biter
def kenar(x300, egim, y): return x300 - egim * (y - UST)
SON = 340
def yamuk(x300, egim):
    l0, l1 = x300, kenar(x300, egim, SON); r0, r1 = 400 - x300, 400 - l1
    return f'M{l0} {UST} L{r0} {UST} L{r1:.1f} {SON} L{l1:.1f} {SON} Z'
a(f'<path d="{yamuk(138, 38/56)}" fill="url(#h)"/>')
a(f'<path d="M148 {UST} L{kenar(148,33/56,SON-6):.1f} {SON-6} L{400-kenar(148,33/56,SON-6):.1f} {SON-6} L252 {UST}" fill="none" stroke="#D8AC4C" stroke-width="2"/>')
a(f'<path d="M155 {UST} L{kenar(155,30/56,SON-10):.1f} {SON-10} L{400-kenar(155,30/56,SON-10):.1f} {SON-10} L245 {UST}" fill="none" stroke="#5E1518" stroke-width="1"/>')
y, s = 316, 11
a(f'<path d="M200 {y-s} L{200+s*1.6:.1f} {y} L200 {y+s} L{200-s*1.6:.1f} {y} Z" fill="#D8AC4C"/><path d="M200 {y-s*.45:.1f} L{200+s*.7:.1f} {y} L200 {y+s*.45:.1f} L{200-s*.7:.1f} {y} Z" fill="#7E1F22"/>')
sol, sag = kenar(138, 38/56, SON), 400 - kenar(138, 38/56, SON)
x = sol + 3
while x < sag - 2:
    a(f'<line x1="{x:.1f}" y1="{SON}" x2="{x:.1f}" y2="{SON+7}" stroke="#D8AC4C" stroke-width="1.6" stroke-linecap="round"/>')
    x += 5
a(f'<rect x="{sol:.1f}" y="{SON-1}" width="{sag-sol:.1f}" height="2" fill="#5E1518"/>')
# döşemeye gömülü madalyon (perspektifte basık)
import math
cx, cy, rx, ry = 200, 470, 92, 24
a(f'<ellipse cx="{cx}" cy="{cy}" rx="{rx}" ry="{ry}" fill="#C9B48E"/><ellipse cx="{cx}" cy="{cy}" rx="{rx}" ry="{ry}" fill="none" stroke="#A47C30" stroke-width="2"/>')
a(f'<ellipse cx="{cx}" cy="{cy}" rx="{rx-8}" ry="{ry-2.2:.1f}" fill="none" stroke="#8E2328" stroke-width="1.5"/>')
nokta = []
for k in range(16):
    t = k * math.pi / 8; r = 1 if k % 2 == 0 else .55
    nokta.append(f'{cx + math.cos(t) * (rx - 16) * r:.1f} {cy + math.sin(t) * (ry - 4) * r:.1f}')
a(f'<path d="M{" L".join(nokta)} Z" fill="#8E2328"/>')
a(f'<ellipse cx="{cx}" cy="{cy}" rx="{(rx-16)*.32:.1f}" ry="{(ry-4)*.32:.1f}" fill="#D8AC4C"/>')
a('</svg>')
open(OUT, 'w').write(''.join(o))
