"""Krallık haritasının zeminini ve mekânların beş durumlu çizimlerini üretir.

Kullanım (repo kökünden): python3 araclar/harita_ciz.py
Çıktı: game/Assets/harita/krallik_haritasi.svg ve game/Assets/harita/mekanlar/<anahtar>_<0-4>.svg
Durumlar mekanlar.json aralıklarıdır: 0 çöküş (0–15), 1 zayıf, 2 olağan, 3 güçlü, 4 taşkın (85–100).
"""
import math, os, random
OUT = os.path.join(os.path.dirname(__file__), '..', 'game', 'Assets', 'harita')
def svg(w,h,body,title,scale=2):
    return f'<svg xmlns="http://www.w3.org/2000/svg" width="{w*scale}" height="{h*scale}" viewBox="0 0 {w} {h}"><title>{title}</title>{body}</svg>'
STONE='#CFC3A8'; STONE_D='#A99C80'; STONE_L='#E4DAC3'; ROOF='#9E3B2C'; WOOD='#7A5432'
CR='#8E2328'; GOLD='#D8AC4C'; GOLD_D='#A47C30'
def golge(cx,cy,rx,ry=4): return f'<ellipse cx="{cx}" cy="{cy}" rx="{rx}" ry="{ry}" fill="#3B4A26" opacity=".22"/>'
def duman(x,y,k=1.0):
    return ''.join(f'<circle cx="{x+dx*k}" cy="{y-dy*k}" r="{r*k}" fill="#6E6A66" opacity="{op}"/>' for dx,dy,r,op in ((0,0,4,.55),(3,6,5,.45),(-1,13,6,.35),(4,21,7,.25)))
def ates(x,y,k=1.0):
    return f'<path d="M{x} {y} q{-4*k} {-6*k} 0 {-12*k} q{1*k} {5*k} {4*k} {6*k} q{1*k} {-3*k} 0 {-6*k} q{5*k} {5*k} 0 {12*k} z" fill="#E8742A"/><path d="M{x} {y} q{-2*k} {-3*k} 0 {-6*k} q{2*k} {3*k} 0 {6*k}z" fill="#FFD25A"/>'
def bayrak(x,y,renk=CR,yirtik=False,h=12):
    b=f'<line x1="{x}" y1="{y}" x2="{x}" y2="{y-h}" stroke="{WOOD}" stroke-width="1.2"/>'
    if yirtik: b+=f'<path d="M{x} {y-h} l7 1 l-3 2 l2 2 l-6 0 z" fill="{renk}" opacity=".7"/>'
    else: b+=f'<path d="M{x} {y-h} l10 2.5 l-10 2.5 z" fill="{renk}"/>'
    return b
def kisi(x,y,renk='#5B4A3A',bas='#E8B98C',h=1.0):
    return f'<rect x="{x-1.6*h}" y="{y-5*h}" width="{3.2*h}" height="{5*h}" rx="1" fill="{renk}"/><circle cx="{x}" cy="{y-6.4*h}" r="{1.6*h}" fill="{bas}"/>'
def deve(x,y,ters=False,yatik=False):
    s=-1 if ters else 1
    renk='#B98A55'; koyu='#8C6538'
    if yatik: return f'<ellipse cx="{x}" cy="{y-2.5}" rx="6.5" ry="2.8" fill="{renk}"/><ellipse cx="{x-1*s}" cy="{y-4.5}" rx="3" ry="2" fill="{renk}"/><path d="M{x+5*s} {y-3} q{3*s} -1 {4*s} -4" stroke="{renk}" stroke-width="1.8" fill="none"/>'
    bacak=''.join(f'<line x1="{x+dx*s}" y1="{y-5}" x2="{x+dx*s}" y2="{y}" stroke="{koyu}" stroke-width="1.1"/>' for dx in (-4,-2.5,2.5,4))
    return (bacak+f'<ellipse cx="{x}" cy="{y-6}" rx="6" ry="2.6" fill="{renk}"/><ellipse cx="{x-.5*s}" cy="{y-8.4}" rx="3.2" ry="2.4" fill="{renk}"/>'
            f'<path d="M{x+5*s} {y-6.5} q{2.5*s} -2 {2.5*s} -6" stroke="{renk}" stroke-width="2" fill="none" stroke-linecap="round"/><ellipse cx="{x+8.6*s}" cy="{y-12.6}" rx="2" ry="1.2" fill="{renk}"/>')
def sandik(x,y,dolu=0,acik=True):
    b=f'<rect x="{x-7}" y="{y-7}" width="14" height="7" fill="{WOOD}"/><rect x="{x-7}" y="{y-7}" width="14" height="1.4" fill="{GOLD_D}"/>'
    if acik: b+=f'<path d="M{x-7} {y-7} l1 -5 h12 l1 5 z" fill="#5E3F22"/>'
    else: b+=f'<path d="M{x-7} {y-7} q7 -6 14 0 z" fill="#8A5E36"/><rect x="{x-1.2}" y="{y-6}" width="2.4" height="3" fill="{GOLD}"/>'
    if dolu>=1: b+=f'<path d="M{x-6} {y-7} q6 {-4-dolu*2} 12 0 z" fill="{GOLD}"/>'
    if dolu>=2: b+=''.join(f'<circle cx="{x-6+i*3}" cy="{y-8-(i%2)*2-dolu}" r="1.3" fill="#F5D57A"/>' for i in range(5))
    return b
def altin_yigini(x,y,k=1):
    return f'<path d="M{x-8*k} {y} q{8*k} {-14*k} {16*k} 0 z" fill="{GOLD}"/>'+''.join(f'<circle cx="{x-5*k+i*2.5*k}" cy="{y-2*k-(i%3)*2*k}" r="{1.2*k}" fill="#F7DC8A"/>' for i in range(5))

def kale(s):
    t,td={0:('#B2A890','#8C836C'),1:('#C4B99E','#9E9378')}.get(s,(STONE,STONE_D))
    b=golge(40,58,34)
    if s==3: b+='<path d="M0 58 l5 -8 l5 8 z M68 58 l5 -8 l5 8 z" fill="#E9DDC3"/>'
    if s==4: b+=''.join(f'<path d="M{x} 58 l6 -10 l6 10 z" fill="{c}"/>' for x,c in ((-2,'#E9DDC3'),(66,'#E9DDC3'),(4,'#D9C9A8'),(72,'#D9C9A8')))
    def kule(x,top,kirik=False):
        k=f'<rect x="{x}" y="{top}" width="13" height="{56-top}" fill="{t}"/><rect x="{x+9}" y="{top}" width="4" height="{56-top}" fill="{td}"/>'
        if kirik: k+=f'<path d="M{x} {top} l3 -4 l2 3 l3 -5 l2 4 l3 -2 v4 z" fill="{t}"/>'
        else: k+=''.join(f'<rect x="{x+i*4.5}" y="{top-3}" width="3" height="3" fill="{t}"/>' for i in range(3))
        return k+f'<rect x="{x+5}" y="{top+6}" width="3" height="5" fill="#4A3F33"/>'
    if s==0:
        b+=f'<path d="M12 56 V40 l5 -3 l4 4 l6 -6 l5 5 l6 -2 l5 4 l6 -5 l5 5 l6 -3 V56 Z" fill="{t}"/>'
        b+=kule(4,40,True)+kule(63,46,True)
        b+=f'<path d="M30 56 V38 l4 -6 l3 4 l4 -5 l3 5 V56 z" fill="{t}"/><path d="M34 56 v-8 q6 -6 12 0 v8 z" fill="#3D332A"/>'
        b+=''.join(f'<rect x="{x}" y="{y}" width="4" height="3" fill="{td}" transform="rotate({a} {x} {y})"/>' for x,y,a in ((20,57,15),(26,59,-10),(54,58,25),(60,60,0),(48,60,40)))
        b+='<path d="M22 44 l3 4 l-2 4 M50 42 l-2 5 l3 5" stroke="#5A5040" stroke-width="1" fill="none"/>'
        b+=duman(26,36,1.1)+duman(56,34,.9)+ates(46,56,.7)
        return svg(80,64,b,'kale_0')
    b+=f'<rect x="12" y="34" width="56" height="22" fill="{t}"/><rect x="12" y="34" width="56" height="3" fill="{STONE_L}" opacity=".6"/>'
    b+=''.join(f'<rect x="{12+i*6}" y="31" width="4" height="3" fill="{t}"/>' for i in range(10))
    kh = 10 if s<4 else 4
    b+=f'<rect x="30" y="{kh}" width="20" height="{56-kh}" fill="{t}"/><rect x="44" y="{kh}" width="6" height="{56-kh}" fill="{td}"/>'
    b+=''.join(f'<rect x="{30+i*5}" y="{kh-3}" width="3.5" height="3" fill="{t}"/>' for i in range(4))
    b+=kule(4,22,s==1)+kule(63,22)
    b+='<path d="M34 56 v-9 q6 -7 12 0 v9 z" fill="#4A3F33"/>'
    if s==1:
        b+='<path d="M20 38 l3 5 l-2 5 M56 40 l-2 4 l2 5" stroke="#6A5E4C" stroke-width="1" fill="none"/>'
        b+=''.join(f'<rect x="{x}" y="{y}" width="3.5" height="2.5" fill="{td}"/>' for x,y in ((22,58),(57,59)))
        b+=bayrak(40,kh-3,'#9A5A50',True)
    else:
        b+=bayrak(40,kh-3)+f'<rect x="38" y="{kh+8}" width="4" height="6" fill="#4A3F33"/>'
    if s>=3: b+=bayrak(10.5,19)+bayrak(69.5,19)
    if s==4:
        b+=bayrak(18,31,CR,False,8)+bayrak(62,31,CR,False,8)
        for x in (14,20,26,54,60,66): b+=kisi(x,63,'#6B2A22','#E8B98C',.8)+f'<line x1="{x+1.6}" y1="63" x2="{x+1.6}" y2="52" stroke="#555" stroke-width=".7"/>'
    return svg(80,64,b,f'kale_{s}')

def hazine(s):
    b=golge(40,58,30)
    b+=f'<rect x="20" y="22" width="40" height="34" fill="{"#B8AA8C" if s==0 else STONE}"/><rect x="52" y="22" width="8" height="34" fill="{STONE_D}"/>'
    b+=f'<path d="M18 22 q22 -22 44 0 z" fill="{"#7E7466" if s==0 else "#3E6B7A"}"/><circle cx="40" cy="6" r="2" fill="{GOLD if s else "#8A8070"}"/>'
    b+=f'<rect x="18" y="21" width="44" height="3" fill="{GOLD_D if s else "#8A8070"}"/>'
    b+=f'<path d="M34 56 v-12 q6 -6 12 0 v12 z" fill="{"#2E2620" if s==0 else WOOD}"/>'
    if s==0: b+=sandik(64,62,0,True)+'<rect x="44" y="45" width="3" height="11" fill="#5E3F22" transform="rotate(30 44 45)"/><path d="M22 25 h7 l-7 7 z M58 25 h-7 l7 7 z" fill="none" stroke="#F4F1EA" stroke-width=".6" opacity=".8"/>'
    elif s==1: b+=sandik(64,62,1,True)
    elif s==2: b+=sandik(64,62,0,False)+sandik(16,62,0,False)
    elif s==3: b+=sandik(64,62,2,True)+sandik(15,62,2,True)+altin_yigini(40,63,.8)
    else:
        b+=''.join(f'<line x1="40" y1="20" x2="{40+28*math.cos(a):.1f}" y2="{20+28*math.sin(a):.1f}" stroke="#FFE7A0" stroke-width="2" opacity=".5"/>' for a in [math.pi*(1+k/8) for k in range(9)])
        b+=altin_yigini(12,63,1.2)+altin_yigini(68,63,1.2)+altin_yigini(40,64,.9)+sandik(24,64,2,True)+sandik(56,64,2,True)
    return svg(80,64,b,f'hazine_{s}')

def carsi(s):
    b=golge(40,58,36)
    renkler=[GOLD,CR,GOLD,CR,GOLD,CR] if s==4 else [CR,'#2E7D7A','#D9822B','#2E7D7A',CR,'#D9822B']
    yer=[(6,22),(30,22),(54,22),(6,42),(30,42),(54,42)]
    secili = yer if s>1 else [yer[0],yer[4],yer[2]][:{0:2,1:3}[s]]
    for i,(x,y) in enumerate(secili):
        b+=f'<rect x="{x+1}" y="{y+4}" width="18" height="10" fill="{"#C7A87A" if s else "#9C8A6E"}"/><rect x="{x+2}" y="{y+5}" width="16" height="3" fill="#6E5034" opacity=".5"/>'
        if s==0:
            b+=f'<path d="M{x} {y+4} l4 -6 l3 4 l5 -5 l2 3 l6 -2 v6 z" fill="#8E8274"/><path d="M{x+2} {y+6} l14 7 M{x+16} {y+6} l-14 7" stroke="#6E5034" stroke-width="1.6"/>'
        else:
            c=renkler[i] if s>1 else '#A78C7A'
            b+=f'<path d="M{x-1} {y+4} l3 -6 h16 l3 6 z" fill="{c}"/>'+''.join(f'<rect x="{x+1+j*5}" y="{y-2}" width="2.5" height="6" fill="#F6ECD6" opacity=".55"/>' for j in range(4))
            mal=('#D9A441','#7FA34A','#C0562F','#F1E2B0') if s>1 else ('#B49A6A',)
            b+=''.join(f'<circle cx="{x+4+j*4}" cy="{y+5}" r="1.6" fill="{mal[j%len(mal)]}"/>' for j in range(4 if s>1 else 2))
    insanlar=((26,40,'#3E6B7A'),(50,40,'#7A3B3B'),(28,60,'#5A6B3A'),(52,61,'#4A4A6A'),(4,61,'#7A5A3A'),(16,61,'#3E6B7A'),(64,61,'#7A3B3B'),(40,61,'#5A3A6A'))
    n={0:1,1:1,2:0,3:3,4:8}[s]
    if s<2: insanlar=((42,60,'#5B4A3A'),)
    b+=''.join(kisi(x,y,c,'#E8B98C',.8) for x,y,c in insanlar[:n])
    if s==4: b+='<path d="M2 16 Q40 6 78 16" stroke="#7A5432" stroke-width=".8" fill="none"/>'+''.join(f'<path d="M{6+i*9} {14-math.sin(i/8*math.pi)*6:.1f} l3 5 l3 -5 z" fill="{GOLD if i%2 else CR}"/>' for i in range(8))
    return svg(80,64,b,f'carsi_{s}')

def kervansaray(s):
    b=golge(40,58,34)
    t,td=(('#B9A688','#94826A') if s<2 else ('#D8BF90','#B49C70'))
    if s==0:
        b+=f'<path d="M12 56 V30 l5 -4 l4 3 l6 -5 l4 4 V56 z M48 56 V28 l4 3 l5 -4 l4 5 l7 -3 V56 z" fill="{t}"/>'
        b+=f'<rect x="12" y="50" width="56" height="6" fill="{td}"/><path d="M31 56 v-10 q4 -5 9 -2 l-2 12z" fill="#3D332A"/>'
        b+=duman(24,24)+ates(56,50,.8)+ates(20,52,.6)
        for x in (6,72,40): b+=kisi(x,63,'#2B2B2B','#C99E78',.85)+f'<line x1="{x+1.6}" y1="63" x2="{x+5}" y2="54" stroke="#888" stroke-width=".8"/>'
        return svg(80,64,b,'kervansaray_0')
    b+=f'<rect x="10" y="20" width="60" height="36" fill="{t}"/><rect x="10" y="20" width="60" height="3" fill="#EBD9B0" opacity=".7"/>'
    b+=f'<rect x="18" y="27" width="44" height="20" fill="#C8B080"/><circle cx="40" cy="37" r="4" fill="#5E97B8" stroke="{td}" stroke-width="1.5"/>'
    b+=f'<rect x="10" y="47" width="60" height="9" fill="{td}"/><path d="M34 56 v-9 q6 -6 12 0 v9 z" fill="#5E4630"/>'
    b+=''.join(f'<rect x="{x}" y="15" width="7" height="8" fill="{t}"/><rect x="{x}" y="13" width="7" height="2" fill="{td}"/>' for x in (8,65))
    if s==1: b+='<path d="M16 22 l4 6 l-3 5 M60 24 l-3 5 l3 4" stroke="#6A5E4C" stroke-width="1" fill="none"/>'+deve(66,63,False,True)
    if s>=2: b+=deve(66,63)
    if s>=3: b+=deve(56,64,True)+bayrak(40,20)
    if s==3: b+=deve(76,64)
    if s==4:
        b+='<rect x="2" y="54" width="2" height="9" fill="#5E4630"/><rect x="2" y="55" width="26" height="2.4" fill="#E9DDC3"/>'+''.join(f'<rect x="{4+i*6}" y="55" width="3" height="2.4" fill="{CR}"/>' for i in range(4))
        b+=f'<rect x="0" y="44" width="9" height="10" fill="#C7A87A"/><path d="M-1 44 l5 -4 l6 4 z" fill="{CR}"/>'+kisi(5,53,'#26304F','#E8B98C',.7)
        b+=deve(18,64,True)+deve(30,64,True)+deve(76,64)
        b+=f'<rect x="47" y="2" width="9" height="11" fill="#F6ECD6" stroke="#B49C70" stroke-width=".6"/><path d="M49 5 h5 M49 7 h5 M49 9 h3" stroke="#888" stroke-width=".5"/><rect x="58" y="4" width="9" height="11" fill="#F6ECD6" stroke="#B49C70" stroke-width=".6"/><circle cx="62.5" cy="11" r="2" fill="{CR}"/>'
    return svg(80,64,b,f'kervansaray_{s}')

def koy(s):
    b=golge(40,58,36)
    tarla={0:['#8C7350','#7E6646','#8C7350'],1:['#C9B062','#8C7350','#9DB35C'],2:['#E2C25A','#9DBB5A','#E2C25A'],3:['#EBC94E','#A9C95C','#EBC94E'],4:['#E2C25A','#9DBB5A','#E2C25A']}[s]
    for i,(x,y,w) in enumerate(((2,44,24),(28,48,22),(52,46,26))):
        b+=f'<rect x="{x}" y="{y}" width="{w}" height="12" fill="{tarla[i]}"/>'+''.join(f'<line x1="{x}" y1="{y+2+j*3}" x2="{x+w}" y2="{y+2+j*3}" stroke="#000" stroke-opacity=".1" stroke-width=".8"/>' for j in range(4))
    if s==3: b+=''.join(f'<path d="M{x} 50 q3 -7 6 0 z" fill="#D4A63A"/>' for x in (8,58,66))
    def ev(x,y,yanik=False):
        if yanik: return f'<rect x="{x}" y="{y-8}" width="12" height="8" fill="#5A4A3E"/><path d="M{x-1} {y-8} l4 -4 l3 3 l5 -2 v3 z" fill="#2E2620"/>'
        return f'<rect x="{x}" y="{y-8}" width="12" height="8" fill="#E4D2AE"/><path d="M{x-1.5} {y-8} l7.5 -6 l7.5 6 z" fill="{ROOF}"/><rect x="{x+4.5}" y="{y-4.5}" width="3" height="4.5" fill="{WOOD}"/>'
    yer=[(14,40),(34,36),(54,40),(24,30),(46,28),(4,34),(64,32)]
    for x,y in sorted(yer[:{0:3,1:2,2:3,3:4,4:7}[s]],key=lambda p:p[1]): b+=ev(x,y,s==0)
    if s==0: b+=duman(20,30)+duman(52,28,.8)+ates(40,36,.7)
    if s==1: b+='<rect x="54" y="32" width="12" height="8" fill="#9C8A6E"/><path d="M53 32 l3 -3 l3 2 l4 -3 l3 4 z" fill="#6E5E4C"/>'
    if s==4:
        b+=''.join(kisi(x,63,c,'#E8B98C',.85) for x,c in ((10,'#7A3B3B'),(18,'#5A6B3A'),(26,'#3E6B7A'),(34,'#7A3B3B'),(42,'#5A3A6A'),(50,'#5A6B3A'),(58,'#7A3B3B'),(66,'#3E6B7A')))
        b+=bayrak(22,56,CR,False,9)+bayrak(46,56,CR,False,9)+ates(62,54,.5)+ates(14,54,.5)
    return svg(80,64,b,f'koy_tarla_{s}')

def saray():
    b=golge(40,58,36)
    b+=f'<rect x="10" y="28" width="60" height="28" fill="{STONE_L}"/><rect x="58" y="28" width="12" height="28" fill="{STONE}"/>'
    b+=''.join(f'<rect x="{14+i*10}" y="34" width="4" height="9" rx="2" fill="#5E7F92"/>' for i in range(6))
    b+=f'<rect x="26" y="16" width="28" height="40" fill="{STONE_L}"/><rect x="46" y="16" width="8" height="40" fill="{STONE}"/>'
    b+=f'<path d="M24 16 q16 -18 32 0 z" fill="{CR}"/><rect x="22" y="15" width="36" height="3" fill="{GOLD}"/><circle cx="40" cy="2" r="1.8" fill="{GOLD}"/>'
    b+=f'<path d="M34 56 v-11 q6 -7 12 0 v11 z" fill="{WOOD}"/><rect x="36" y="24" width="8" height="10" rx="4" fill="#5E7F92"/>'
    b+=''.join(f'<rect x="{x}" y="12" width="7" height="44" fill="{STONE_L}"/><path d="M{x-1} 12 l4.5 -8 l4.5 8 z" fill="{CR}"/>' for x in (4,69))
    b+=f'<path d="M32 62 h16 l-2 -6 h-12 z" fill="{CR}"/>'
    return svg(80,64,b,'taht_salonu')

def harita():
    r=random.Random(3); o=[]; a=o.append
    a('<defs><linearGradient id="cim" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#B9CF86"/><stop offset="1" stop-color="#93B363"/></linearGradient>'
      '<linearGradient id="su" x1="0" y1="0" x2="1" y2="0"><stop offset="0" stop-color="#5E97B8"/><stop offset="1" stop-color="#7DB3CF"/></linearGradient></defs>')
    a('<rect width="300" height="400" fill="#E9D8B0"/><rect x="8" y="8" width="284" height="384" rx="6" fill="url(#cim)"/>')
    for _ in range(14):
        x,y=r.uniform(20,280),r.uniform(60,380); a(f'<ellipse cx="{x:.0f}" cy="{y:.0f}" rx="{r.uniform(18,34):.0f}" ry="{r.uniform(8,14):.0f}" fill="#C6D896" opacity=".45"/>')
    for i in range(9):
        x=8+i*34+r.uniform(-4,4); h=r.uniform(26,40); w=r.uniform(40,52)
        a(f'<path d="M{x-w/2:.1f} 52 L{x:.1f} {52-h:.1f} L{x+w/2:.1f} 52 Z" fill="#9A8E7C"/><path d="M{x:.1f} {52-h:.1f} L{x+w/2:.1f} 52 L{x+w/6:.1f} 52 Z" fill="#7F7464"/>')
        a(f'<path d="M{x-w*.16:.1f} {52-h*.68:.1f} L{x:.1f} {52-h:.1f} L{x+w*.16:.1f} {52-h*.68:.1f} L{x+w*.05:.1f} {52-h*.6:.1f} L{x-w*.05:.1f} {52-h*.72:.1f} Z" fill="#F4F1EA"/>')
    a('<rect x="8" y="50" width="284" height="6" fill="#93B363" opacity=".5"/>')
    nehir='M292 116 C250 132 214 162 168 158 S86 198 8 228'
    a(f'<path d="{nehir}" fill="none" stroke="#4D7F9C" stroke-width="20" stroke-linecap="round"/><path d="{nehir}" fill="none" stroke="url(#su)" stroke-width="16"/>')
    a(f'<path d="{nehir}" fill="none" stroke="#BFE0EE" stroke-width="2" stroke-dasharray="6 14" opacity=".8"/>')
    yollar=['M150 120 L150 190','M130 104 Q100 92 78 90','M170 100 Q200 96 214 96','M138 236 Q100 270 84 296','M164 236 Q200 262 222 282','M258 306 Q280 316 292 318','M70 340 Q74 370 78 392','M150 8 L150 70']
    for p in yollar: a(f'<path d="{p}" fill="none" stroke="#BFA36E" stroke-width="8" stroke-linecap="round"/>')
    for p in yollar: a(f'<path d="{p}" fill="none" stroke="#DCC28C" stroke-width="5.5" stroke-linecap="round"/>')
    a('<rect x="140" y="149" width="20" height="20" fill="#8C6538"/>'+''.join(f'<line x1="140" y1="{151+i*4}" x2="160" y2="{151+i*4}" stroke="#6E4E2A" stroke-width="1"/>' for i in range(5))+'<rect x="138" y="148" width="2.5" height="22" fill="#5E3F22"/><rect x="159.5" y="148" width="2.5" height="22" fill="#5E3F22"/>')
    def agac(x,y,k=1):
        return f'<rect x="{x-.8*k:.1f}" y="{y:.1f}" width="{1.6*k:.1f}" height="{3*k:.1f}" fill="#6E4E2A"/><circle cx="{x:.1f}" cy="{y-2*k:.1f}" r="{4.5*k:.1f}" fill="#4F7A3A"/><circle cx="{x-1.4*k:.1f}" cy="{y-3.4*k:.1f}" r="{2.2*k:.1f}" fill="#6E9A4C"/>'
    for cx,cy,n in [(112,60,6),(270,64,5),(24,150,7),(110,190,5),(270,190,7),(200,330,4),(130,330,5),(250,372,4),(22,250,5),(196,120,3)]:
        for _ in range(n): a(agac(cx+r.uniform(-14,14),cy+r.uniform(-8,8),r.uniform(.8,1.2)))
    a('<rect x="8" y="8" width="284" height="384" rx="6" fill="none" stroke="#8E2328" stroke-width="3"/><rect x="3" y="3" width="294" height="394" rx="8" fill="none" stroke="#C49A45" stroke-width="2"/>')
    for x,y in ((8,8),(292,8),(8,392),(292,392)): a(f'<path d="M{x} {y-6} L{x+6} {y} L{x} {y+6} L{x-6} {y} Z" fill="#C49A45" stroke="#8E2328" stroke-width="1"/>')
    cx,cy=152,366
    a(f'<circle cx="{cx}" cy="{cy}" r="13" fill="#F6ECD6" stroke="#C49A45" stroke-width="1.5"/><path d="M{cx} {cy-11} L{cx+3} {cy} L{cx} {cy+11} L{cx-3} {cy} Z" fill="#8E2328"/><path d="M{cx-11} {cy} L{cx} {cy-3} L{cx+11} {cy} L{cx} {cy+3} Z" fill="#33210F"/>')
    return svg(300,400,''.join(o),'krallik_haritasi')

if __name__ == '__main__':
    os.makedirs(os.path.join(OUT,'mekanlar'), exist_ok=True)
    open(os.path.join(OUT,'krallik_haritasi.svg'),'w').write(harita())
    open(os.path.join(OUT,'mekanlar','taht_salonu.svg'),'w').write(saray())
    for ad,f in (('kale_surlari',kale),('hazine_odasi',hazine),('carsi',carsi),('kervansaray',kervansaray),('koy_tarla',koy)):
        for s in range(5): open(os.path.join(OUT,'mekanlar',f'{ad}_{s}.svg'),'w').write(f(s))
