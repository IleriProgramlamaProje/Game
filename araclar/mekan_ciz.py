"""Gezilen mekânların iç sahnelerini (400×300) ve kart çekilince görünen zemin devamlarını (400×400) üretir.

Kullanım (repo kökünden): python3 araclar/mekan_ciz.py
Çıktı: game/Assets/mekanlar/<anahtar>.svg ve <anahtar>_alt.svg (taht salonu hariç; onun devamı taht_salonu_alt_ciz.py).
Sakinler çizim biriminde y≈272–278'de, x 112 / 204 / 296 noktalarında durur; ufuk ve zemin ona göre yerleşir.
Kod üst kenarın ortasındaki ve alt kenarın solundaki pikseli dolgu rengi olarak örnekler.
"""
import math, os, random
OUT = os.path.join(os.path.dirname(__file__), '..', 'game', 'Assets', 'mekanlar')
CR='#8E2328'; GOLD='#D8AC4C'; GOLD_D='#A47C30'; WOOD='#7A5432'; WOOD_D='#5E3F22'
def svg(body, title, vb='0 0 400 300', w=800, h=600):
    return f'<svg xmlns="http://www.w3.org/2000/svg" width="{w}" height="{h}" viewBox="{vb}"><title>{title}</title>{body}</svg>'
def grad(id, renkler, yatay=False):
    x2,y2=('1','0') if yatay else ('0','1')
    stops=''.join(f'<stop offset="{o}" stop-color="{c}"/>' for o,c in renkler)
    return f'<linearGradient id="{id}" x1="0" y1="0" x2="{x2}" y2="{y2}">{stops}</linearGradient>'
def tuglalar(x0,y0,x1,y1,h,w,renk,kalinlik=1.0):
    o=[]
    for i,y in enumerate(range(y0,y1,h)):
        o.append(f'<line x1="{x0}" y1="{y}" x2="{x1}" y2="{y}" stroke="{renk}" stroke-width="{kalinlik}"/>')
        off=0 if i%2 else w//2
        for x in range(x0+off,x1,w): o.append(f'<line x1="{x}" y1="{y}" x2="{x}" y2="{min(y+h,y1)}" stroke="{renk}" stroke-width="{kalinlik}"/>')
    return ''.join(o)
def perspektif(y0,y1,yataylar,renk,vx=200,vy=120,adim=48,ust=300):
    o=[f'<line x1="0" y1="{y}" x2="400" y2="{y}" stroke="{renk}" stroke-width="1"/>' for y in yataylar]
    for bx in range(-400,801,adim):
        xa=vx+(bx-vx)*(y0-vy)/(ust-vy); xb=vx+(bx-vx)*(y1-vy)/(ust-vy)
        o.append(f'<line x1="{xa:.1f}" y1="{y0}" x2="{xb:.1f}" y2="{y1}" stroke="{renk}" stroke-width="1"/>')
    return ''.join(o)
def mesale(x,y):
    return (f'<circle cx="{x}" cy="{y-6}" r="22" fill="#FFE3A0" opacity=".35"/><path d="M{x-5} {y} h10 l-2 12 h-6 z" fill="#5E4630"/>'
            f'<path d="M{x} {y-14} q7 9 4 14 h-8 q-3 -5 4 -14 z" fill="#F5A623"/><path d="M{x} {y-8} q3 4 2 8 h-4 q-1 -4 2 -8 z" fill="#FFF1A8"/>')
def bayrak(x,y,h=40,renk=CR):
    return f'<line x1="{x}" y1="{y}" x2="{x}" y2="{y-h}" stroke="{WOOD_D}" stroke-width="2"/><path d="M{x} {y-h} h22 l-6 7 l6 7 h-22 z" fill="{renk}"/><circle cx="{x+9}" cy="{y-h+7}" r="3" fill="{GOLD}"/>'
def agac(x,y,k=1.0):
    return (f'<rect x="{x-2.5*k}" y="{y-14*k}" width="{5*k}" height="{14*k}" fill="#6E4E2A"/><circle cx="{x}" cy="{y-24*k}" r="{14*k}" fill="#4F7A3A"/>'
            f'<circle cx="{x-6*k}" cy="{y-28*k}" r="{8*k}" fill="#6E9A4C"/><circle cx="{x+7*k}" cy="{y-20*k}" r="{7*k}" fill="#46703A"/>')
def bulut(x,y,k=1.0):
    return f'<g fill="#FFFFFF" opacity=".85"><ellipse cx="{x}" cy="{y}" rx="{22*k}" ry="{8*k}"/><ellipse cx="{x-10*k}" cy="{y-5*k}" rx="{11*k}" ry="{8*k}"/><ellipse cx="{x+8*k}" cy="{y-7*k}" rx="{13*k}" ry="{9*k}"/></g>'
def sandik(x,y,k=1.0,dolu=True):
    b=(f'<rect x="{x-14*k}" y="{y-16*k}" width="{28*k}" height="{16*k}" fill="{WOOD}"/><rect x="{x-14*k}" y="{y-16*k}" width="{28*k}" height="{3*k}" fill="{GOLD_D}"/>'
       f'<rect x="{x-14*k}" y="{y-5*k}" width="{28*k}" height="{2*k}" fill="{GOLD_D}"/><rect x="{x-2*k}" y="{y-13*k}" width="{4*k}" height="{5*k}" fill="{GOLD}"/>')
    if dolu: b+=f'<path d="M{x-12*k} {y-16*k} q{12*k} {-12*k} {24*k} 0 z" fill="{GOLD}"/>'+''.join(f'<circle cx="{x-9*k+i*4.5*k:.1f}" cy="{y-18*k-(i%2)*3*k:.1f}" r="{2*k:.1f}" fill="#F7DC8A"/>' for i in range(5))
    return b
def cuval(x,y,renk='#C9B07A',k=1.0):
    return f'<path d="M{x-9*k} {y} q-2 {-14*k} {4*k} {-18*k} l{-2*k} {-4*k} h{14*k} l{-2*k} {4*k} q{6*k} {4*k} {4*k} {18*k} z" fill="{renk}"/><path d="M{x-4*k} {y-21*k} h{8*k}" stroke="#8C6538" stroke-width="{1.5*k}"/>'
def kup(x,y,renk='#B5653A',k=1.0):
    return f'<path d="M{x-7*k} {y} q{-5*k} {-12*k} {2*k} {-20*k} h{10*k} q{7*k} {8*k} {2*k} {20*k} z" fill="{renk}"/><rect x="{x-4*k}" y="{y-24*k}" width="{8*k}" height="{4*k}" fill="{renk}"/><path d="M{x-6*k} {y-12*k} h{12*k}" stroke="#F1E2B0" stroke-width="{1.4*k}" opacity=".7"/>'

# ---------------- KALE SURLARI: kale avlusundan sur ----------------
def kale():
    o=[]; a=o.append
    a('<defs>'+grad('gok',[(0,'#9FCBE6'),(1,'#DCEEF5')])+grad('sur',[(0,'#C9BC9E'),(1,'#B3A585')])+grad('avlu',[(0,'#B9A17A'),(1,'#CDB892')])+'</defs>')
    a('<rect width="400" height="300" fill="url(#gok)"/>'+bulut(70,40)+bulut(320,28,.8))
    a('<path d="M0 150 Q80 120 160 140 T400 132 V180 H0 Z" fill="#8FAE6A" opacity=".7"/>')
    # sur duvarı
    a('<rect x="0" y="96" width="400" height="120" fill="url(#sur)"/>'+tuglalar(0,104,400,216,14,32,'#9E9073'))
    a(''.join(f'<rect x="{x}" y="84" width="18" height="14" fill="#C9BC9E"/>' for x in range(0,400,30)))
    a('<rect x="0" y="96" width="400" height="6" fill="#A99A7A"/>')
    # kuleler
    for x in (30,310):
        a(f'<rect x="{x}" y="50" width="60" height="166" fill="#C2B494"/><rect x="{x+44}" y="50" width="16" height="166" fill="#A99B7C"/>'+tuglalar(x,58,x+60,216,14,20,'#9E9073'))
        a(''.join(f'<rect x="{x-4+i*14}" y="38" width="10" height="14" fill="#C2B494"/>' for i in range(5)))
        a(f'<rect x="{x-4}" y="48" width="68" height="5" fill="#A99A7A"/><path d="M{x+24} 92 v-14 q6 -8 12 0 v14 z" fill="#3D332A"/><path d="M{x+24} 150 v-14 q6 -8 12 0 v14 z" fill="#3D332A"/>')
        a(bayrak(x+30,38,30))
    # kapı
    a('<path d="M160 216 V140 Q200 96 240 140 V216 Z" fill="#A99A7A"/><path d="M170 216 V144 Q200 110 230 144 V216 Z" fill="#5E3F22"/>')
    a(''.join(f'<line x1="{x}" y1="{216}" x2="{x}" y2="{144 if x in (176,224) else 124}" stroke="#4A3018" stroke-width="2"/>' for x in range(176,226,8)))
    a('<path d="M170 168 H230 M170 194 H230" stroke="#3A2A18" stroke-width="3"/>')
    a(''.join(f'<line x1="{x}" y1="140" x2="{x}" y2="152" stroke="#555" stroke-width="2"/>' for x in range(174,230,8))+'<rect x="168" y="138" width="64" height="4" fill="#666"/>')
    # avlu zemini
    a('<rect y="214" width="400" height="86" fill="url(#avlu)"/>')
    r=random.Random(5)
    for _ in range(40):
        x,y=r.uniform(0,400),r.uniform(222,298); a(f'<ellipse cx="{x:.0f}" cy="{y:.0f}" rx="{r.uniform(3,7):.1f}" ry="{r.uniform(1.5,3):.1f}" fill="#A68E66" opacity=".5"/>')
    a('<path d="M180 214 L220 214 L262 300 L138 300 Z" fill="#D2BE98" opacity=".7"/>')
    # silahlık, iskele, saman
    a('<rect x="20" y="176" width="54" height="40" fill="none" stroke="#6E4E2A" stroke-width="4"/>'+''.join(f'<line x1="{26+i*10}" y1="168" x2="{26+i*10}" y2="216" stroke="#8A8A8A" stroke-width="2"/><path d="M{24+i*10} 168 l2 -8 l2 8 z" fill="#B5B5B5"/>' for i in range(5)))
    a('<rect x="330" y="150" width="4" height="66" fill="#6E4E2A"/><rect x="384" y="150" width="4" height="66" fill="#6E4E2A"/><rect x="326" y="150" width="66" height="6" fill="#8A6438"/><path d="M332 156 L386 210 M386 156 L332 210" stroke="#6E4E2A" stroke-width="3"/>')
    a('<path d="M340 216 q22 -26 44 0 z" fill="#D9B85A"/><path d="M350 216 q12 -14 24 0" stroke="#B8963A" stroke-width="2" fill="none"/>')
    a(mesale(160,150)+mesale(240,150))
    return svg(''.join(o),'kale_surlari')

# ---------------- HAZİNE ODASI: aydınlık taş mahzen ----------------
def hazine():
    o=[]; a=o.append
    a('<defs>'+grad('dv',[(0,'#B79E7A'),(1,'#D2BD97')])+grad('zm',[(0,'#A89070'),(1,'#C6B08C')])+'</defs>')
    a('<rect width="400" height="300" fill="url(#dv)"/>'+tuglalar(0,0,400,212,16,36,'#A08866'))
    # tonozlar
    for x in (0,140,280):
        a(f'<path d="M{x} 212 V70 Q{x+60} 10 {x+120} 70 V212 Z" fill="#9C8462" opacity=".55"/>')
        a(f'<path d="M{x+10} 212 V76 Q{x+60} 26 {x+110} 76 V212" fill="none" stroke="#C9B48E" stroke-width="6"/>')
    for x in (130,270): a(f'<rect x="{x}" y="40" width="20" height="172" fill="#CBB792"/><rect x="{x+14}" y="40" width="6" height="172" fill="#AE9874"/><rect x="{x-4}" y="36" width="28" height="8" fill="#AE9874"/>')
    # raflar
    for x,y in ((24,100),(24,140),(294,100),(294,140)):
        a(f'<rect x="{x}" y="{y}" width="82" height="5" fill="{WOOD}"/><rect x="{x+4}" y="{y+5}" width="4" height="8" fill="{WOOD_D}"/><rect x="{x+74}" y="{y+5}" width="4" height="8" fill="{WOOD_D}"/>')
        a(''.join(f'<circle cx="{x+12+i*14}" cy="{y-5}" r="5" fill="{GOLD}"/>' if i%2==0 else f'<rect x="{x+6+i*14}" y="{y-14}" width="12" height="14" rx="2" fill="{c}"/>' for i,c in enumerate(['','#7A3B6A','','#2E6B7A','','#8E2328'])))
    # ortada mühürlü kasa ve kantar
    a('<rect x="166" y="134" width="68" height="78" fill="#6E4A2A"/><rect x="172" y="140" width="56" height="66" fill="#86592F"/><circle cx="200" cy="172" r="10" fill="none" stroke="'+GOLD+'" stroke-width="3"/><circle cx="200" cy="172" r="3" fill="'+GOLD+'"/>')
    a(''.join(f'<rect x="{x}" y="138" width="4" height="70" fill="{GOLD_D}"/>' for x in (176,220)))
    a('<line x1="200" y1="96" x2="200" y2="128" stroke="#5E4630" stroke-width="2"/><line x1="176" y1="104" x2="224" y2="104" stroke="#5E4630" stroke-width="2"/><path d="M170 104 l6 14 h-12 z M230 104 l6 14 h-12 z" fill="'+GOLD_D+'"/>')
    a(mesale(130,70)+mesale(270,70)+mesale(30,70)+mesale(370,70))
    # zemin
    a('<rect y="212" width="400" height="88" fill="url(#zm)"/>'+perspektif(212,300,(226,244,268,300),'#957C5C'))
    a(sandik(70,250,1.3)+sandik(330,252,1.3)+sandik(36,226,.9,False)+sandik(366,228,.9,False))
    for x,k in ((130,1.0),(270,1.1),(200,0.8)):
        a(f'<path d="M{x-22*k} 238 q{22*k} {-30*k} {44*k} 0 z" fill="{GOLD}"/>'+''.join(f'<circle cx="{x-14*k+i*7*k:.1f}" cy="{234-(i%3)*5*k:.1f}" r="{2.6*k:.1f}" fill="#F7DC8A"/>' for i in range(5)))
    return svg(''.join(o),'hazine_odasi')

# ---------------- ÇARŞI: kemerli arasta ----------------
def carsi():
    o=[]; a=o.append
    a('<defs>'+grad('gok',[(0,'#A6D0E8'),(1,'#E3F0F2')])+grad('ta',[(0,'#C2AE8C'),(1,'#D5C4A2')])+'</defs>')
    a('<rect width="400" height="300" fill="url(#gok)"/>'+bulut(200,30,.9))
    # arkada kubbe
    a('<rect x="150" y="60" width="100" height="60" fill="#E2D2AE"/><path d="M146 62 Q200 0 254 62 Z" fill="#4E8AA0"/><rect x="144" y="58" width="112" height="6" fill="'+GOLD_D+'"/><circle cx="200" cy="8" r="3" fill="'+GOLD+'"/>')
    # iki yanda kemerli dükkânlar
    renkler=[CR,'#2E7D7A','#D9822B','#5A3A6A']
    for taraf in (0,1):
        x0=0 if taraf==0 else 260
        a(f'<rect x="{x0}" y="40" width="140" height="176" fill="#D9C7A2"/>'+tuglalar(x0,48,x0+140,216,14,28,'#BFAA82'))
        a(f'<rect x="{x0}" y="36" width="140" height="8" fill="#B49E77"/>'+''.join(f'<rect x="{x0+4+i*14}" y="28" width="9" height="9" fill="#D9C7A2"/>' for i in range(10)))
        for i in range(2):
            ax=x0+10+i*66
            a(f'<path d="M{ax} 216 V110 Q{ax+28} 74 {ax+56} 110 V216 Z" fill="#6E5034"/><path d="M{ax} 216 V110 Q{ax+28} 74 {ax+56} 110 V216" fill="none" stroke="#B49E77" stroke-width="5"/>')
            c=renkler[(i+taraf*2)%4]
            a(f'<path d="M{ax-6} 132 h68 l-6 18 h-56 z" fill="{c}"/>'+''.join(f'<rect x="{ax-2+j*12}" y="132" width="6" height="16" fill="#F6ECD6" opacity=".45"/>' for j in range(6)))
            a(f'<rect x="{ax+4}" y="186" width="48" height="30" fill="#A07A4A"/>')
            mal=['#D9A441','#7FA34A','#C0562F','#E9D8A6','#9C3A2A']
            a(''.join(f'<ellipse cx="{ax+10+j*9}" cy="186" rx="5" ry="4" fill="{mal[(j+i)%5]}"/>' for j in range(5)))
            a(f'<rect x="{ax+8}" y="156" width="40" height="24" fill="{["#8E2328","#2E5A7A","#7A5A2A","#5A6B3A"][(i+taraf)%4]}"/>'+''.join(f'<path d="M{ax+12+j*8} 160 l4 8 l4 -8" stroke="{GOLD}" stroke-width="1.5" fill="none"/>' for j in range(4)))
    # asma fenerler
    a('<path d="M140 70 Q200 96 260 70" stroke="#5E4630" stroke-width="1.5" fill="none"/>'+''.join(f'<line x1="{x}" y1="{80+abs(200-x)*-0.25+15:.0f}" x2="{x}" y2="{100+(-abs(200-x))*0.25+15:.0f}" stroke="#5E4630"/>' for x in ()))
    for x,y in ((165,86),(200,92),(235,86)): a(f'<line x1="{x}" y1="{y-6}" x2="{x}" y2="{y}" stroke="#5E4630"/><path d="M{x-5} {y} h10 l-2 12 h-6 z" fill="{GOLD}"/><rect x="{x-3}" y="{y+3}" width="6" height="6" fill="#FFF1A8"/>')
    # arnavut kaldırımı
    a('<rect y="214" width="400" height="86" fill="url(#ta)"/>')
    r=random.Random(9)
    for row,y in enumerate(range(218,300,9)):
        w=10+row*1.5; off=(row%2)*w/2
        x=-off
        while x<400:
            a(f'<rect x="{x+1:.1f}" y="{y+1}" width="{w-2:.1f}" height="7" rx="3" fill="{"#B9A47E" if r.random()<.5 else "#C8B48E"}"/>'); x+=w
    a(kup(30,236,'#B5653A',1.2)+kup(52,240,'#9C4E2A',.9)+cuval(370,240,'#C9B07A',1.2)+cuval(348,244,'#B89A5E',.9))
    return svg(''.join(o),'carsi')

# ---------------- KERVANSARAY: revaklı avlu ----------------
def kervansaray():
    o=[]; a=o.append
    a('<defs>'+grad('gok',[(0,'#F2C48A'),(1,'#F8E2BC')])+grad('dv',[(0,'#D6B98A'),(1,'#C9A978')])+grad('av',[(0,'#C7AC80'),(1,'#D8C29C')])+'</defs>')
    a('<rect width="400" height="300" fill="url(#gok)"/><circle cx="330" cy="40" r="18" fill="#FFE9B0"/>')
    # yan revaklar (iki kat)
    for taraf in (0,1):
        x0=0 if taraf==0 else 280
        a(f'<rect x="{x0}" y="60" width="120" height="156" fill="url(#dv)"/>')
        for kat,(y,h) in enumerate(((70,56),(136,80))):
            for i in range(3):
                ax=x0+6+i*38
                a(f'<path d="M{ax} {y+h} V{y+h*0.45:.0f} Q{ax+15} {y} {ax+30} {y+h*0.45:.0f} V{y+h} Z" fill="#7A5A3A"/>')
                a(f'<path d="M{ax} {y+h} V{y+h*0.45:.0f} Q{ax+15} {y} {ax+30} {y+h*0.45:.0f} V{y+h}" fill="none" stroke="#E6CFA2" stroke-width="3"/>')
        a(f'<rect x="{x0}" y="126" width="120" height="6" fill="#B89566"/><rect x="{x0}" y="56" width="120" height="6" fill="#B89566"/>')
    # taç kapı
    a('<rect x="130" y="30" width="140" height="186" fill="#DCC196"/><rect x="130" y="26" width="140" height="8" fill="#B89566"/>')
    a('<rect x="142" y="42" width="116" height="174" fill="none" stroke="#B89566" stroke-width="3"/>')
    a('<path d="M156 216 V110 Q200 50 244 110 V216 Z" fill="#B89566"/><path d="M166 216 V116 Q200 70 234 116 V216 Z" fill="#5E4630"/>')
    a(''.join(f'<path d="M{150+i*12} 48 l6 8 l6 -8" stroke="#9C7A4A" stroke-width="1.5" fill="none"/>' for i in range(9)))
    a(f'<path d="M188 92 l12 -10 l12 10 l-12 10 z" fill="{CR}" stroke="{GOLD}" stroke-width="1.5"/>')
    a(bayrak(200,26,22))
    # avlu
    a('<rect y="214" width="400" height="86" fill="url(#av)"/>'+perspektif(214,300,(230,252,280),'#B0956C',adim=56))
    a('<ellipse cx="200" cy="244" rx="44" ry="10" fill="#9C8462"/><ellipse cx="200" cy="241" rx="40" ry="8" fill="#5E97B8"/><ellipse cx="200" cy="241" rx="40" ry="8" fill="none" stroke="#C9B48E" stroke-width="3"/>')
    a('<rect x="196" y="218" width="8" height="22" fill="#B89566"/><path d="M200 218 q-10 6 -14 18 M200 218 q10 6 14 18" stroke="#9FD0E8" stroke-width="2" fill="none"/>')
    a(cuval(40,240)+cuval(58,244,'#B89A5E')+cuval(24,246,'#D2BA86',.9))
    a(f'<rect x="330" y="222" width="34" height="22" fill="{WOOD}"/><path d="M330 222 l34 22 M364 222 l-34 22" stroke="{WOOD_D}" stroke-width="2"/><rect x="346" y="204" width="30" height="20" fill="#8A6438"/>')
    # dinlenen deve
    a('<ellipse cx="96" cy="230" rx="24" ry="9" fill="#B98A55"/><ellipse cx="92" cy="220" rx="11" ry="8" fill="#B98A55"/><path d="M116 228 q12 -4 14 -18" stroke="#B98A55" stroke-width="7" fill="none" stroke-linecap="round"/><ellipse cx="133" cy="208" rx="7" ry="4" fill="#B98A55"/><rect x="82" y="214" width="20" height="5" fill="'+CR+'"/>')
    return svg(''.join(o),'kervansaray')

# ---------------- KÖY VE TARLALAR ----------------
def koy(durum=2):
    o=[]; a=o.append
    a('<defs>'+grad('gok',[(0,'#A6D0E8'),(1,'#E6F2EC')])+grad('cim',[(0,'#9DBB66'),(1,'#88A956')])+'</defs>')
    a('<rect width="400" height="300" fill="url(#gok)"/>'+bulut(90,40)+bulut(300,56,.8)+'<circle cx="340" cy="34" r="16" fill="#FFE9A0"/>')
    a('<path d="M0 140 Q100 96 200 128 T400 118 V200 H0 Z" fill="#A7C27A"/><path d="M0 160 Q120 130 240 156 T400 150 V210 H0 Z" fill="#96B568"/>')
    # tarlalar şeritleri ufka doğru
    tarla={0:('#B39A62','#A08A58','#B8A06A','#9C8656'),1:('#E2C25A','#A08A58','#EBC94E','#9C8656')}.get(durum,('#E2C25A','#9DBB5A','#EBC94E','#B7C960'))
    for i,(y,h,c) in enumerate(zip((160,174,186,200),(14,12,14,14),tarla)):
        a(f'<path d="M0 {y} Q200 {y-12} 400 {y} V{y+h} Q200 {y+h-12} 0 {y+h} Z" fill="{c}"/>')
    # evler
    def ev(x,y,k=1.0,cati='#9E3B2C'):
        return (f'<rect x="{x}" y="{y-34*k}" width="{50*k}" height="{34*k}" fill="#E4D2AE"/><rect x="{x+38*k}" y="{y-34*k}" width="{12*k}" height="{34*k}" fill="#CDB98F"/>'
                f'<path d="M{x-6*k} {y-34*k} L{x+25*k} {y-58*k} L{x+56*k} {y-34*k} Z" fill="{cati}"/><rect x="{x+18*k}" y="{y-20*k}" width="{12*k}" height="{20*k}" fill="{WOOD}"/>'
                f'<rect x="{x+5*k}" y="{y-28*k}" width="{8*k}" height="{8*k}" fill="#5E7F92"/><rect x="{x+34*k}" y="{y-50*k}" width="{6*k}" height="{12*k}" fill="#8A7A66"/>')
    if durum==0: a(yanik_ev(20,212,1.2)+yanik_ev(300,206,1.1)+yanik_ev(110,190,.8))
    elif durum==1: a(ev(20,212,1.2)+ev(300,206,1.1,'#8E4A2C')+yanik_ev(110,190,.8))
    else: a(ev(20,212,1.2)+ev(300,206,1.1,'#8E4A2C')+ev(110,190,.8,'#A5452E'))
    a(agac(250,206,1.3)+agac(372,200,1.0)+agac(96,214,.9))
    # çit
    a('<path d="M0 222 H400" stroke="#8A6438" stroke-width="3"/>'+''.join(f'<rect x="{x}" y="210" width="4" height="18" fill="#8A6438"/>' for x in range(4,400,22)))
    # kuyu, saman
    a('<ellipse cx="200" cy="216" rx="18" ry="6" fill="#8C8273"/><rect x="182" y="196" width="36" height="20" fill="#A99C80"/><rect x="184" y="170" width="4" height="28" fill="#6E4E2A"/><rect x="212" y="170" width="4" height="28" fill="#6E4E2A"/><path d="M178 172 L200 160 L222 172 Z" fill="#9E3B2C"/>')
    a('<path d="M330 222 q20 -30 40 0 z" fill="#D9B85A"/><path d="M60 222 q14 -22 28 0 z" fill="#D9B85A"/>')
    # zemin: çimen ve toprak yol
    a('<rect y="220" width="400" height="80" fill="url(#cim)"/>')
    a('<path d="M176 220 L224 220 L270 300 L130 300 Z" fill="#C9AD7C"/><path d="M176 220 L130 300 M224 220 L270 300" stroke="#B0935F" stroke-width="2"/>')
    r=random.Random(4)
    for _ in range(60):
        x,y=r.uniform(0,400),r.uniform(228,298)
        if 130<x<270: continue
        a(f'<path d="M{x:.0f} {y:.0f} l2 -6 l2 6" stroke="#6F9142" stroke-width="1.2" fill="none"/>')
    return svg(''.join(o),'koy_tarla')

# ---------------- zemin devamları (400×400, y 300→700) ----------------
def devam(ad, ust, alt, desen):
    o=[f'<defs>{grad("z",[(0,ust),(1,alt)])}</defs><rect x="0" y="300" width="400" height="400" fill="url(#z)"/>', desen]
    return svg(''.join(o), ad+'_alt', vb='0 300 400 400', w=800, h=800)
def tas_devam(renk):
    o=[f'<line x1="0" y1="{y}" x2="400" y2="{y}" stroke="{renk}" stroke-width="1"/>' for y in (340,392,460,548,660)]
    for bx in range(-400,801,48):
        x0=200+(bx-200)*(300-120)/180; x1=200+(bx-200)*(700-120)/180
        o.append(f'<line x1="{x0:.1f}" y1="300" x2="{x1:.1f}" y2="700" stroke="{renk}" stroke-width="1"/>')
    return ''.join(o)
def toprak_devam(renk, seed):
    r=random.Random(seed)
    return ''.join(f'<ellipse cx="{r.uniform(0,400):.0f}" cy="{r.uniform(305,700):.0f}" rx="{r.uniform(4,10):.1f}" ry="{r.uniform(2,4):.1f}" fill="{renk}" opacity=".45"/>' for _ in range(70))
def kaldirim_devam():
    r=random.Random(11); o=[]
    for row,y in enumerate(range(300,700,12)):
        w=22+row*1.6; x=-(row%2)*w/2
        while x<400:
            o.append(f'<rect x="{x+1:.1f}" y="{y+1}" width="{w-2:.1f}" height="10" rx="4" fill="{"#B9A47E" if r.random()<.5 else "#C8B48E"}"/>'); x+=w
    return ''.join(o)
def koy_devam():
    r=random.Random(6)
    o=['<path d="M130 300 L270 300 L380 700 L20 700 Z" fill="#C9AD7C"/><path d="M130 300 L20 700 M270 300 L380 700" stroke="#B0935F" stroke-width="2"/>']
    for _ in range(120):
        x,y=r.uniform(0,400),r.uniform(305,700)
        sol=130-(y-300)*110/400; sag=270+(y-300)*110/400
        if sol<x<sag: continue
        o.append(f'<path d="M{x:.0f} {y:.0f} l2.5 -8 l2.5 8" stroke="#6F9142" stroke-width="1.4" fill="none"/>')
    return ''.join(o)

if __name__ == '__main__':
    sahneler={'kale_surlari':kale,'hazine_odasi':hazine,'carsi':carsi,'kervansaray':kervansaray,'koy_tarla':koy}
    for ad,f in sahneler.items(): open(os.path.join(OUT,ad+'.svg'),'w').write(f())
    devamlar={
        'kale_surlari':devam('kale_surlari','#CDB892','#B49C74','<path d="M138 300 L262 300 L457 700 L-57 700 Z" fill="#D2BE98" opacity=".7"/>'+toprak_devam('#A68E66',1)),
        'hazine_odasi':devam('hazine_odasi','#C6B08C','#A8906C',tas_devam('#957C5C')),
        'carsi':devam('carsi','#D5C4A2','#C2AE8C',kaldirim_devam()),
        'kervansaray':devam('kervansaray','#D8C29C','#C2A67C',tas_devam('#B0956C')),
        'koy_tarla':devam('koy_tarla','#88A956','#7A9A4C',koy_devam()),
    }
    for ad,s in devamlar.items(): open(os.path.join(OUT,ad+'_alt.svg'),'w').write(s)


# ---------------- durum katmanları: haritadaki gibi 0 (yıkık/boş) … 4 (aşırı) ----------------
# Çıktı <anahtar>_<aralik>.svg; 2 temel çizimin aynısıdır. Katman temel çizimin </svg>'sinden hemen önce eklenir.
def duman(x, y, k=1.0):
    return ''.join(f'<circle cx="{x + dx * k:.0f}" cy="{y - dy * k:.0f}" r="{r * k:.1f}" fill="#7C7468" opacity="{op}"/>'
                   for dx, dy, r, op in ((0, 0, 9, .55), (6, 14, 11, .45), (-2, 30, 13, .35), (8, 48, 15, .25)))
def ates(x, y, k=1.0):
    return (f'<path d="M{x - 8 * k} {y} Q{x - 9 * k} {y - 12 * k} {x - 2 * k} {y - 20 * k} Q{x} {y - 10 * k} {x + 4 * k} {y - 16 * k} Q{x + 10 * k} {y - 8 * k} {x + 8 * k} {y} Z" fill="#E8742A"/>'
            f'<path d="M{x - 4 * k} {y} Q{x - 4 * k} {y - 8 * k} {x} {y - 12 * k} Q{x + 5 * k} {y - 6 * k} {x + 4 * k} {y} Z" fill="#FFD25A"/>')
def moloz(x, y, k=1.0, renk='#A99A7A'):
    r = random.Random(int(x * 7 + y))
    return ''.join(f'<path d="M{x + r.uniform(-18, 18) * k:.0f} {y} l{r.uniform(3, 7) * k:.1f} {-r.uniform(4, 9) * k:.1f} l{r.uniform(4, 8) * k:.1f} {r.uniform(1, 4) * k:.1f} l{r.uniform(1, 3) * k:.1f} {r.uniform(3, 6) * k:.1f} Z" '
                   f'fill="{renk if i % 2 else koyu_hex(renk)}"/>' for i in range(9))
def koyu_hex(renk, k=.78):
    r, g, b = (int(renk[i:i + 2], 16) for i in (1, 3, 5)); return '#%02X%02X%02X' % (int(r * k), int(g * k), int(b * k))
def catlak(x, y, k=1.0):
    return f'<path d="M{x} {y} l{4 * k} {8 * k} l{-3 * k} {6 * k} l{5 * k} {9 * k} M{x + 4 * k} {y + 8 * k} l{6 * k} {2 * k}" stroke="#4A3F33" stroke-width="1.4" fill="none"/>'
def gedik(x, y, w, h, gok='#BFDDEB'):
    return f'<path d="M{x} {y} l{w * .2:.0f} {-h * .2:.0f} l{w * .2:.0f} {h * .15:.0f} l{w * .25:.0f} {-h * .25:.0f} l{w * .35:.0f} {h * .3:.0f} L{x + w} {y + h} L{x} {y + h} Z" fill="{gok}"/>'
def yirtik_bayrak(x, y, h=30):
    return f'<line x1="{x}" y1="{y}" x2="{x}" y2="{y - h}" stroke="{WOOD_D}" stroke-width="2"/><path d="M{x} {y - h} h14 l-4 4 l5 3 l-7 2 l3 4 h-11 z" fill="#6E2A2A"/>'
def cadir(x, y, renk=CR, k=1.0):
    return (f'<path d="M{x - 22 * k} {y} L{x} {y - 30 * k} L{x + 22 * k} {y} Z" fill="{renk}"/><path d="M{x} {y - 30 * k} L{x + 22 * k} {y} L{x + 6 * k} {y} Z" fill="#000" opacity=".15"/>'
            f'<path d="M{x - 5 * k} {y} L{x} {y - 12 * k} L{x + 5 * k} {y} Z" fill="#3B2A1A"/><line x1="{x}" y1="{y - 30 * k}" x2="{x}" y2="{y - 38 * k}" stroke="{WOOD_D}" stroke-width="1.5"/>'
            f'<path d="M{x} {y - 38 * k} h8 l-3 3 l3 3 h-8 z" fill="{GOLD}"/>')
def mizrak_sirasi(x0, x1, y):
    return ''.join(f'<line x1="{x}" y1="{y}" x2="{x}" y2="{y - 44}" stroke="{WOOD}" stroke-width="2"/><path d="M{x - 2.5} {y - 44} L{x} {y - 52} L{x + 2.5} {y - 44} Z" fill="#C8D0D6"/>' for x in range(x0, x1, 9))
def flama_ipi(x0, y0, x1, y1, renkler=(CR, GOLD, '#2E7D7A', '#D9822B')):
    o = [f'<path d="M{x0} {y0} Q{(x0 + x1) / 2} {max(y0, y1) + 18} {x1} {y1}" stroke="#5E4630" stroke-width="1.2" fill="none"/>']
    n = 9
    for i in range(1, n):
        t = i / n; x = (1 - t) ** 2 * x0 + 2 * (1 - t) * t * (x0 + x1) / 2 + t * t * x1
        y = (1 - t) ** 2 * y0 + 2 * (1 - t) * t * (max(y0, y1) + 18) + t * t * y1
        o.append(f'<path d="M{x - 4:.1f} {y:.1f} h8 l-4 9 Z" fill="{renkler[i % len(renkler)]}"/>')
    return ''.join(o)
def tahta_cakili(x, y, w, h):
    return (f'<rect x="{x}" y="{y}" width="{w}" height="{h}" fill="#4A3424" opacity=".55"/>'
            f'<path d="M{x - 3} {y + h * .3:.0f} L{x + w + 3} {y + h * .45:.0f} M{x - 3} {y + h * .7:.0f} L{x + w + 3} {y + h * .6:.0f}" stroke="#8A6438" stroke-width="7"/>'
            f'<path d="M{x - 3} {y + h * .3:.0f} L{x + w + 3} {y + h * .45:.0f} M{x - 3} {y + h * .7:.0f} L{x + w + 3} {y + h * .6:.0f}" stroke="#6E4E2A" stroke-width="1" stroke-dasharray="2 9"/>')
def altin_yigini(x, y, k=1.0):
    r = random.Random(int(x + y * 3))
    o = [f'<path d="M{x - 26 * k} {y} Q{x} {y - 34 * k} {x + 26 * k} {y} Z" fill="{GOLD}"/>']
    o += [f'<circle cx="{x + r.uniform(-18, 18) * k:.1f}" cy="{y - r.uniform(2, 20) * k:.1f}" r="{2.8 * k:.1f}" fill="#F7DC8A"/>' for _ in range(10)]
    return ''.join(o)
def sacilmis_para(x0, x1, y0, y1, n, seed):
    r = random.Random(seed)
    return ''.join(f'<ellipse cx="{r.uniform(x0, x1):.0f}" cy="{r.uniform(y0, y1):.0f}" rx="3.2" ry="1.8" fill="{GOLD}" stroke="{GOLD_D}" stroke-width=".6"/>' for _ in range(n))
def orumcek_agi(x, y, k=1.0):
    return (f'<g stroke="#F2EEE4" stroke-width=".8" fill="none" opacity=".8"><path d="M{x} {y} l{30 * k} 0 M{x} {y} l0 {30 * k} M{x} {y} l{24 * k} {24 * k} M{x} {y} l{28 * k} {12 * k} M{x} {y} l{12 * k} {28 * k}"/>'
            + ''.join(f'<path d="M{x + r * k} {y} Q{x + r * .8 * k} {y + r * .3 * k} {x + r * .72 * k} {y + r * .72 * k} Q{x + r * .3 * k} {y + r * .8 * k} {x} {y + r * k}"/>' for r in (8, 15, 22)) + '</g>')
def kuru_tarla():
    return ''.join(f'<path d="M0 {y} Q200 {y - 12} 400 {y} V{y + h} Q200 {y + h - 12} 0 {y + h} Z" fill="{c}"/>' for y, h, c in ((160, 14, '#B39A62'), (174, 12, '#A08A58'), (186, 14, '#B8A06A'), (200, 14, '#9C8656')))
def yanik_ev(x, y, k=1.0):
    return (f'<path d="M{x - 6 * k} {y - 34 * k} L{x + 10 * k} {y - 44 * k} L{x + 18 * k} {y - 38 * k} L{x + 30 * k} {y - 50 * k} L{x + 56 * k} {y - 34 * k} Z" fill="#2E2620"/>'
            f'<rect x="{x}" y="{y - 34 * k}" width="{50 * k}" height="{34 * k}" fill="#6E6256" opacity=".75"/><rect x="{x + 18 * k}" y="{y - 20 * k}" width="{12 * k}" height="{20 * k}" fill="#1E1A16"/>')
def kalabalik(x0, x1, y, seed, mesale_var=False):
    r = random.Random(seed); o = []
    for i, x in enumerate(range(x0, x1, 11)):
        c = ['#8E2328', '#3D5A80', '#7A5A3A', '#2E7D7A', '#B08D57'][r.randrange(5)]
        o.append(f'<path d="M{x - 5} {y} L{x - 4} {y - 14} Q{x} {y - 16} {x + 4} {y - 14} L{x + 5} {y} Z" fill="{c}"/><circle cx="{x}" cy="{y - 19}" r="4.2" fill="#D9A67A"/>')
        if mesale_var and i % 3 == 0:
            o.append(f'<line x1="{x + 4}" y1="{y - 10}" x2="{x + 6}" y2="{y - 34}" stroke="{WOOD_D}" stroke-width="1.6"/>' + ates(x + 6, y - 33, .45))
        elif i % 4 == 1:
            o.append(bayrak(x + 4, y - 8, 30))
    return ''.join(o)

KATMAN = {
    'kale_surlari': {
        0: lambda: (gedik(100, 96, 46, 50) + gedik(262, 110, 36, 40) + moloz(122, 216, 1.4) + moloz(282, 216, 1.2) + moloz(60, 250, 1.1)
                    + '<path d="M170 216 V170 L184 160 L196 176 L210 150 L230 168 V216 Z" fill="#2E2218"/>' + duman(122, 92, 1.3) + duman(300, 46)
                    + yirtik_bayrak(60, 38) + yirtik_bayrak(340, 38) + ates(282, 214, .9)),
        1: lambda: (catlak(110, 120) + catlak(250, 150, .8) + catlak(56, 70, .7) + moloz(120, 216, .9) + moloz(290, 246, .8) + yirtik_bayrak(340, 38)),
        3: lambda: (''.join(f'<path d="M{x} 102 h20 v34 l-10 -7 l-10 7 Z" fill="{CR}"/><circle cx="{x + 10}" cy="114" r="4" fill="{GOLD}"/>' for x in (110, 270)) + mizrak_sirasi(96, 136, 216)),
        4: lambda: (''.join(f'<path d="M{x} 102 h20 v34 l-10 -7 l-10 7 Z" fill="{CR}"/><circle cx="{x + 10}" cy="114" r="4" fill="{GOLD}"/>' for x in (100, 130, 250, 280))
                    + cadir(70, 262, CR, 1.1) + cadir(330, 262, '#3D5A80', 1.1) + cadir(120, 238, '#B08D57', .8) + cadir(286, 238, CR, .8) + mizrak_sirasi(150, 250, 214)),
    },
    'hazine_odasi': {
        0: lambda: ('<rect x="20" y="80" width="90" height="70" fill="#B79E7A"/><rect x="290" y="80" width="90" height="70" fill="#B79E7A"/>'
                    + ''.join(f'<rect x="{x}" y="{y}" width="82" height="5" fill="#7A5432"/>' for x in (24, 294) for y in (100, 140))
                    + '<rect x="0" y="222" width="400" height="34" fill="#BDA682"/>' + perspektif(222, 256, (226, 244), '#957C5C')
                    + '<path d="M56 250 h28 v-14 h-28 Z" fill="#7A5432"/><path d="M56 236 l-6 -14 h28 l6 14 Z" fill="#5E3F22"/><path d="M316 252 h28 v-14 h-28 Z" fill="#7A5432"/>'
                    + '<path d="M180 210 L176 140 L190 150 Z" fill="#3A2A18"/>' + orumcek_agi(0, 0, 1.4) + orumcek_agi(400, 0, -1.4)),
        1: lambda: ('<rect x="100" y="216" width="200" height="30" fill="#BDA682"/>' + perspektif(216, 246, (226, 244), '#957C5C')
                    + sacilmis_para(110, 290, 230, 244, 5, 3) + orumcek_agi(0, 0)),
        3: lambda: altin_yigini(160, 262, .8) + altin_yigini(244, 266, .9) + sacilmis_para(90, 310, 250, 290, 14, 4),
        4: lambda: (altin_yigini(110, 270, 1.4) + altin_yigini(290, 272, 1.5) + altin_yigini(200, 290, 1.8) + altin_yigini(40, 214, .9) + altin_yigini(360, 214, .9)
                    + sacilmis_para(0, 400, 228, 300, 45, 5) + sandik(150, 230, 1.1) + sandik(252, 232, 1.1)),
    },
    'carsi': {
        0: lambda: (''.join(tahta_cakili(x, 104, 56, 112) for x in (10, 76, 270, 336))
                    + '<rect x="0" y="126" width="140" height="30" fill="#D9C7A2"/><rect x="260" y="126" width="140" height="30" fill="#D9C7A2"/>'
                    + ''.join(tahta_cakili(x, 104, 56, 112) for x in (10, 76, 270, 336))
                    + '<path d="M150 60 L170 30 L184 46" stroke="#5E3F22" stroke-width="2" fill="none"/>' + moloz(90, 240, .8, '#B9A47E') + moloz(320, 260, .8, '#B9A47E')
                    + '<path d="M60 262 l18 -4 l6 6 l-14 5 Z M300 236 l14 2 l-2 7 l-12 -3 Z" fill="#E9D8A6" opacity=".8"/>'),
        1: lambda: tahta_cakili(10, 104, 56, 112) + tahta_cakili(336, 104, 56, 112),
        3: lambda: flama_ipi(140, 60, 260, 60) + kup(100, 250, '#B5653A', 1.1) + cuval(300, 254),
        4: lambda: (flama_ipi(0, 30, 140, 40) + flama_ipi(140, 60, 260, 60) + flama_ipi(260, 40, 400, 30) + kalabalik(70, 140, 236, 8) + kalabalik(262, 334, 236, 9)
                    + kup(90, 270, '#B5653A', 1.2) + cuval(310, 272, '#C9B07A', 1.2) + cuval(330, 276, '#B89A5E')),
    },
    'kervansaray': {
        0: lambda: ('<ellipse cx="200" cy="241" rx="40" ry="8" fill="#9C8462"/>' + gedik(6, 70, 38, 46, '#F4CC94') + moloz(26, 214, 1.3, '#C9A978') + moloz(320, 214, 1.2, '#C9A978')
                    + '<path d="M166 216 V140 L180 130 L190 150 L206 122 L222 146 L234 132 V216 Z" fill="#2E2218"/>' + duman(330, 150, 1.2) + ates(330, 214, 1.1) + duman(60, 120)
                    + '<path d="M140 60 q20 30 0 60 M260 70 q-14 30 6 70" stroke="#2E2620" stroke-width="10" opacity=".35" fill="none"/>'),
        1: lambda: '<ellipse cx="200" cy="241" rx="40" ry="8" fill="#9C8462"/>' + catlak(60, 150) + catlak(300, 80, .8) + moloz(330, 226, .7, '#C9A978'),
        3: lambda: flama_ipi(0, 60, 130, 50) + flama_ipi(270, 50, 400, 60) + cuval(80, 250) + cuval(98, 254, '#B89A5E'),
        4: lambda: ('<rect x="140" y="238" width="120" height="6" fill="#8A6438"/>' + ''.join(f'<rect x="{x}" y="226" width="5" height="22" fill="#6E4E2A"/>' for x in (144, 196, 252))
                    + ''.join(f'<path d="M{150 + i * 9} 238 l12 -12" stroke="{CR if i % 2 else "#F5F1E6"}" stroke-width="5"/>' for i in range(11))
                    + '<rect x="40" y="222" width="54" height="28" fill="#7A5432"/>' + ''.join(f'<rect x="{46 + i * 3}" y="{218 - i * 3}" width="22" height="3" fill="#F5EBD3" stroke="#B8934A" stroke-width=".5"/>' for i in range(5))
                    + f'<circle cx="84" cy="216" r="5" fill="{CR}"/>' + kalabalik(280, 400, 262, 12) + ''.join(cuval(x, 290, '#C9B07A') for x in (300, 324, 348, 372))),
    },
    'koy_tarla': {
        0: lambda: (duman(50, 160, 1.3) + duman(330, 150, 1.1) + duman(130, 150, .8)
                    + ates(70, 210) + '<path d="M0 222 H140 M260 222 H400" stroke="#5E4630" stroke-width="3" stroke-dasharray="18 12"/>'),
        1: lambda: '<path d="M300 222 l30 -6 M340 222 l24 4" stroke="#8A6438" stroke-width="3"/>' + duman(130, 150, .6),
        3: lambda: ''.join(f'<circle cx="{x}" cy="{y}" r="2" fill="{c}"/>' for x, y, c in ((40, 250, '#F5F1E6'), (60, 270, GOLD), (86, 244, '#E07F6A'), (320, 252, GOLD), (350, 272, '#F5F1E6'), (370, 246, '#E07F6A'), (300, 284, GOLD)))
                   + '<path d="M240 222 q12 -20 24 0 z M150 222 q10 -16 20 0 z" fill="#D9B85A"/>',
        4: lambda: kalabalik(40, 140, 286, 21, True) + kalabalik(262, 370, 286, 22, True) + duman(80, 200, .6) + flama_ipi(0, 150, 140, 170),
    },
}

if __name__ == '__main__':
    for ad, f in sahneler.items():
        for aralik in range(5):
            temel = f(aralik) if ad == 'koy_tarla' else f()
            katman = KATMAN[ad][aralik]() if aralik in KATMAN[ad] else ''
            open(os.path.join(OUT, f'{ad}_{aralik}.svg'), 'w').write(temel.replace('</svg>', katman + '</svg>'))
