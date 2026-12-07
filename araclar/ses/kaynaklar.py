"""Ses kaynağı modelleri: kipli vuruşlar, teller, sesler (konuşma, hayvan), kuşlar, böcekler, su ve ateş."""
from __future__ import annotations

import numpy as np

from dsp import (SR, ag, bg, birim, darbe_katari, evrisim, faz, gurultu, ornek, periyodik_frekans, suz, yeniden_ornekle,
                 yg, yumusak_pencere, zaman, zarf, yavas_egri)


# ============================================================================ vuruşlu cisimler

def kipli(n: int, frekanslar, sonumler, genlikler, rng: np.random.Generator) -> np.ndarray:
    """Üstel sönen sinüslerin toplamı (kipli sentez). sonumler: 60 dB süresi (sn)."""
    t = zaman(n)
    x = np.zeros(n)
    for f, s, a in zip(frekanslar, sonumler, genlikler):
        if f >= SR * .47 or a == 0:
            continue
        x += a * np.sin(2 * np.pi * f * t + rng.uniform(0, .3)) * np.exp(-6.91 * t / s)
    return x


def temas(n: int, rng: np.random.Generator, sure: float, yanit) -> np.ndarray:
    """Çarpmanın ilk anındaki kısa gürültü patlaması."""
    m = ornek(sure)
    g = rng.normal(size=m) * np.exp(-np.linspace(0, 7, m))
    x = np.zeros(n)
    x[:m] = g
    return suz(x, yanit, dairesel=False, kuyruk=0)[:n]


def tahta(rng, f0=180.0, sure=.35, sertlik=.5, oran=None) -> np.ndarray:
    """Tahtaya vuruş: düşük kipler ve kısa çıtırtı."""
    n = ornek(sure)
    oran = oran or [1, 2.32, 4.1, 6.3]
    fr = [f0 * o * rng.uniform(.97, 1.03) for o in oran]
    son = [.09, .05, .03, .02]
    gen = [1, .55, .3, .15]
    x = kipli(n, fr, [s * (1.4 - sertlik) for s in son], gen, rng)
    x += temas(n, rng, .006, lambda f: bg(f, 1800 + 2000 * sertlik, .7)) * (.6 + sertlik)
    return x * zarf(n, .0007, sure * .9)


def metal_kip(rng, f0=820.0, sure=1.2, oran=None, parlaklik=1.0, sonum=1.0) -> np.ndarray:
    """Küçük metal cisim: uyumsuz kipler ve parlak çıtırtı."""
    n = ornek(sure)
    oran = oran or [1, 1.59, 2.14, 2.83, 3.61, 4.47, 5.38]
    fr = [f0 * o * rng.uniform(.985, 1.015) for o in oran]
    son = [sure * sonum * .9 / (1 + .45 * i) for i in range(len(oran))]
    gen = [rng.uniform(.4, 1) * parlaklik ** i for i in range(len(oran))]
    x = kipli(n, fr, son, gen, rng)
    x += temas(n, rng, .002, lambda f: yg(f, 3000)) * .5
    return x


def can(rng, f0=900.0, sure=1.6, kucuk=True) -> np.ndarray:
    """Çan/çıngırak: dökme çan kip oranları."""
    oran = [.5, 1, 1.19, 1.5, 2.0, 2.51, 2.66, 3.01] if not kucuk else [1, 2.76, 5.40, 8.93]
    n = ornek(sure)
    fr = [f0 * o * rng.uniform(.99, 1.01) for o in oran]
    son = [sure * (1.1 if i < 2 else .7 / (1 + .3 * i)) for i in range(len(oran))]
    gen = [.6, 1, .5, .4, .35, .25, .2, .15][:len(oran)] if not kucuk else [1, .55, .3, .15]
    x = kipli(n, fr, son, gen, rng)
    x += temas(n, rng, .0015, lambda f: yg(f, 2500)) * .3
    return x


# ============================================================================ telli çalgı

def tel(rng, f: float, sure: float, parlaklik: float = .6, sonum: float = .9965, vurus_yeri: float = .18) -> np.ndarray:
    """Karplus–Strong teli; blok blok, vektörlü hesap."""
    N = max(2, int(round(SR / f)))
    n = ornek(sure)
    blok = n // N + 2
    y = np.zeros(blok * N)
    ilk = rng.uniform(-1, 1, N)
    # Parlaklık: başlangıç gürültüsünü yumuşat ve vuruş yeri tarağı uygula.
    k = max(1, int((1 - parlaklik) * 6))
    ilk = np.convolve(np.concatenate([ilk, ilk[:k]]), np.ones(k) / k, mode="valid")[:N]
    gecik = max(1, int(N * vurus_yeri))
    ilk = ilk - np.roll(ilk, gecik) * .8
    y[:N] = ilk - ilk.mean()
    a = .5
    for b in range(1, blok):
        p = y[(b - 1) * N:b * N]
        once = y[(b - 1) * N - 1] if b > 1 else 0.0
        kay = np.concatenate([[once], p[:-1]])
        y[b * N:(b + 1) * N] = sonum * (a * p + (1 - a) * kay)
    return y[:n] * zarf(n, .0015, sure * 3)


def kopuz_govdesi(x: np.ndarray, dairesel: bool = False) -> np.ndarray:
    """Deri kapaklı gövde: 110 ve 260 Hz tahta, 1,1 kHz deri tınısı."""
    return suz(x, lambda f: (.5 + 1.5 * bg(f, 260, 1.6) + .9 * bg(f, 110, 2) + 1.2 * bg(f, 1100, 1.4)
                            + .4 * bg(f, 2600, 2)) * ag(f, 5200, 2) * yg(f, 70, 2),
               dairesel=dairesel, kuyruk=.05)


# ============================================================================ sesler (insan ve hayvan)

UNLULER = {  # F1, F2, F3 (erkek)
    "a": (750, 1250, 2600), "e": (520, 1800, 2550), "ı": (420, 1480, 2450), "i": (300, 2250, 3000),
    "o": (510, 880, 2500), "ö": (440, 1580, 2350), "u": (340, 780, 2380), "ü": (300, 1650, 2250),
}
_UNLU_LISTESI = list(UNLULER.values())


def _bicim_zarfi(fk: np.ndarray, F: list[np.ndarray], B=(90, 110, 160), kazanc=(1, .7, .35)) -> np.ndarray:
    z = np.full_like(fk, .02)
    for Fi, Bi, gi in zip(F, B, kazanc):
        z += gi / (1 + ((fk - Fi) / Bi) ** 2)
    return z


def harmonik_ses(f0: np.ndarray, genlik: np.ndarray, F: list[np.ndarray], sr: int, egim: float = 1.0,
                 ust_sinir: float = 3800, B=(90, 110, 160), kazanc=(1, .7, .35), titreme: np.ndarray | None = None) -> np.ndarray:
    """Zamanla değişen f0 ve biçimleyicilerle toplamsal ses kaynağı (sr örnekleme hızında)."""
    ph = 2 * np.pi * np.cumsum(f0) / sr
    canli = genlik > 1e-4
    if not canli.any():
        return np.zeros_like(f0)
    f0c, phc = f0[canli], ph[canli]
    Fc = [Fi[canli] for Fi in F]
    tc = titreme[canli] if titreme is not None else None
    K = int(min(ust_sinir, sr * .45) / max(np.min(f0c), 40))
    y = np.zeros_like(f0c)
    for k in range(1, K + 1):
        fk = k * f0c
        a = _bicim_zarfi(fk, Fc, B, kazanc) / k ** egim
        a *= fk < min(ust_sinir * 1.3, sr * .45)
        y += a * np.sin(k * phc + (tc * k if tc is not None else 0))
    x = np.zeros_like(f0)
    x[canli] = y
    return x * genlik


def konusmaci(rng, sure: float, kadin: bool = False, hiz: float = 5.0, bagirma: float = 0.0,
              f0: float | None = None, dairesel: bool = True, sr: int = 16000, ses_payi: float = .65,
              ust: float = 3800) -> np.ndarray:
    """Anlaşılmaz ama konuşma gibi akan tek bir ses (walla). Sonuç SR hızında."""
    n = int(sure * sr)
    t = np.arange(n) / sr
    taban = f0 or (rng.uniform(185, 240) if kadin else rng.uniform(92, 135))
    taban *= 1 + .45 * bagirma
    olcek = 1.16 if kadin else 1.0
    A = np.zeros(n)
    f0e = np.full(n, taban)
    merkez, unlu = [], []
    unsuz = np.zeros(n)
    bas = rng.uniform(.1, 1.2)
    while bas < sure - .6:
        uzun = rng.uniform(.7, 2.8) * (1 - .4 * bagirma)
        son = min(bas + uzun, sure - .3)
        tt = bas
        while tt < son:
            d = rng.uniform(.10, .26) / (hiz / 5)
            vurgu = rng.uniform(.55, 1)
            i0, i1 = int(tt * sr), min(n, int((tt + d) * sr))
            if i1 - i0 > 4:
                A[i0:i1] = np.maximum(A[i0:i1], vurgu * np.sin(np.linspace(0, np.pi, i1 - i0)) ** .7)
                merkez.append(tt + d / 2)
                unlu.append(_UNLU_LISTESI[rng.integers(len(_UNLU_LISTESI))])
                if rng.random() < .35:
                    m0 = max(0, i0 - int(.05 * sr))
                    unsuz[m0:i0] += np.sin(np.linspace(0, np.pi, i0 - m0)) * rng.uniform(.2, .5)
            tt += d * rng.uniform(1.0, 1.35)
        i0, i1 = int(bas * sr), int(son * sr)
        egri = np.linspace(1.12, .9, max(1, i1 - i0)) + .06 * np.sin(np.linspace(0, rng.uniform(2, 6), max(1, i1 - i0)))
        f0e[i0:i1] = taban * egri
        bas = son + rng.uniform(.25, 1.6) * (1 - .5 * bagirma)
    if not merkez:
        return np.zeros(int(sure * SR))
    f0e *= 1 + .015 * np.interp(t, np.linspace(0, sure, 200), rng.normal(size=200))
    F = [np.interp(t, merkez, [u[i] * olcek for u in unlu]) for i in range(3)]
    sesli = harmonik_ses(f0e, A, F, sr, egim=1.15 - .5 * bagirma, ust_sinir=ust)
    sesli = sesli / (np.max(np.abs(sesli)) + 1e-9)
    g = np.random.default_rng(rng.integers(1 << 30)).normal(size=n)
    hisirti = np.fft.irfft(np.fft.rfft(g) * bg(np.fft.rfftfreq(n, 1 / sr), 4800, 1.2), n)
    x = ses_payi * sesli + (1 - ses_payi) * .25 * hisirti * unsuz / (np.std(hisirti) + 1e-9)
    hedef = int(sure * SR)
    return yeniden_ornekle(x, hedef) if dairesel else np.interp(np.arange(hedef) / SR, t, x)


def fisildayan(rng, sure: float, dairesel: bool = True) -> np.ndarray:
    """Fısıltı: sessiz (gürültü kaynaklı) konuşma, kısa pencereli biçimleme."""
    sr = 16000
    n = int(sure * sr)
    g = rng.normal(size=n)
    hop, pen = 256, 1024
    kare = n // hop
    w = np.hanning(pen)
    f = np.fft.rfftfreq(pen, 1 / sr)
    unlu_sira = [_UNLU_LISTESI[rng.integers(len(_UNLU_LISTESI))] for _ in range(int(sure * 6) + 2)]
    y = np.zeros(n + pen)
    gp = np.concatenate([g, g[:pen]])
    A = np.zeros(kare)
    bas = rng.uniform(.1, 1)
    while bas < sure - .5:
        son = min(sure - .3, bas + rng.uniform(.6, 2.2))
        tt = bas
        while tt < son:
            d = rng.uniform(.12, .25)
            k0, k1 = int(tt * sr / hop), int((tt + d) * sr / hop)
            A[k0:k1] = np.maximum(A[k0:k1], np.sin(np.linspace(0, np.pi, max(1, k1 - k0))))
            tt += d * 1.1
        bas = son + rng.uniform(.4, 2)
    for k in range(kare):
        if A[k] < 1e-3:
            continue
        u = unlu_sira[int(k * hop / sr * 6) % len(unlu_sira)]
        H = _bicim_zarfi(f, [np.full_like(f, u[0] * 1.1), np.full_like(f, u[1] * 1.1), np.full_like(f, u[2])],
                         B=(160, 200, 260), kazanc=(.6, 1, .7)) * yg(f, 600, 2)
        H += .5 * bg(f, 5200, 1.1) * (k % 7 == 0)
        parca = np.fft.irfft(np.fft.rfft(gp[k * hop:k * hop + pen] * w) * H, pen) * w
        y[k * hop:k * hop + pen] += parca * A[k]
    y[:pen] += y[n:n + pen]
    x = y[:n]
    x /= np.max(np.abs(x)) + 1e-9
    hedef = int(sure * SR)
    return yeniden_ornekle(x, hedef) if dairesel else np.interp(np.arange(hedef) / SR, np.arange(n) / sr, x)


def hayvan_sesi(rng, f0: np.ndarray, genlik: np.ndarray, bicim, B=(120, 160, 240), egim=.8,
                kaba: float = 0.0, nefes: float = .1, ust: float = 7000) -> np.ndarray:
    """SR hızında; f0 ve genlik dizileri SR örnekleme hızında verilir."""
    n = len(f0)
    titreme = None
    if kaba:
        titreme = kaba * np.interp(np.arange(n), np.linspace(0, n, n // 40 + 2), rng.normal(size=n // 40 + 2))
    F = [np.full(n, float(b)) if np.isscalar(b) else b for b in bicim]
    x = harmonik_ses(f0, genlik, F, SR, egim=egim, ust_sinir=ust, B=B, kazanc=(1, .8, .5), titreme=titreme)
    x /= np.max(np.abs(x)) + 1e-9
    if nefes:
        g = suz(rng.normal(size=n), lambda f: bg(f, F[1].mean(), .8), dairesel=False, kuyruk=0)[:n]
        x += nefes * g / (np.std(g) + 1e-9) * genlik * .3
    return x


# ============================================================================ kuşlar

def hece(rng, sure: float, f_bas: float, f_son: float, egri: float = 1.0, tepe_: float = 0.0,
         harmonik=(1, .12, .03), atak: float = .15, titreme_hz: float = 0, titreme_derin: float = 0,
         am_hz: float = 0, am_derin: float = 0) -> np.ndarray:
    n = ornek(sure)
    u = np.linspace(0, 1, n)
    f = f_bas + (f_son - f_bas) * u ** egri + tepe_ * np.sin(np.pi * u)
    if titreme_hz:
        f = f + titreme_derin * np.sin(2 * np.pi * titreme_hz * zaman(n))
    ph = faz(f)
    x = sum(a * np.sin((i + 1) * ph) for i, a in enumerate(harmonik))
    z = np.sin(np.clip(u / atak, 0, 1) * np.pi / 2) ** 2 * np.sin(np.clip((1 - u) / .35, 0, 1) * np.pi / 2) ** 1.5
    if am_hz:
        z = z * (1 - am_derin + am_derin * (.5 + .5 * np.sin(2 * np.pi * am_hz * zaman(n))))
    return x * z


def _dizi(parcalar: list[tuple[float, np.ndarray]]) -> np.ndarray:
    son = max(b + len(p) / SR for b, p in parcalar)
    x = np.zeros(ornek(son) + 1)
    for b, p in parcalar:
        i = ornek(b)
        x[i:i + len(p)] += p[:len(x) - i]
    return x


def serce(rng) -> np.ndarray:
    p, t = [], 0.0
    for _ in range(rng.integers(2, 6)):
        d = rng.uniform(.05, .1)
        f = rng.uniform(3000, 3600)
        p.append((t, hece(rng, d, f, f * rng.uniform(.95, 1.15), tepe_=rng.uniform(900, 1700),
                          harmonik=(1, .25, .08), atak=.12, am_hz=rng.uniform(260, 420), am_derin=.35)))
        t += d + rng.uniform(.05, .16)
    return _dizi(p)


def karatavuk(rng) -> np.ndarray:
    p, t = [], 0.0
    taban = rng.uniform(1500, 2100)
    for _ in range(rng.integers(4, 8)):
        d = rng.uniform(.1, .28)
        a = taban * rng.uniform(.9, 1.45)
        b = a * rng.uniform(.8, 1.25)
        p.append((t, hece(rng, d, a, b, egri=rng.uniform(.5, 2), tepe_=rng.uniform(-200, 300),
                          harmonik=(1, .08, .02), atak=.2, titreme_hz=rng.uniform(0, 30), titreme_derin=rng.uniform(0, 60))))
        t += d + rng.uniform(.02, .09)
    for _ in range(rng.integers(2, 6)):  # sondaki cıvıltı
        d = rng.uniform(.025, .05)
        f = rng.uniform(4200, 6800)
        p.append((t, .5 * hece(rng, d, f, f * rng.uniform(.7, 1.1), harmonik=(1, .1), atak=.1)))
        t += d + rng.uniform(.015, .04)
    return _dizi(p)


def ispinoz(rng) -> np.ndarray:
    p, t = [], 0.0
    f = rng.uniform(5200, 6000)
    ara = .07
    for i in range(rng.integers(9, 14)):
        d = .038
        p.append((t, hece(rng, d, f, f * .82, harmonik=(1, .15), atak=.15)))
        t += ara
        ara = max(.048, ara * .97)
        if i % 4 == 3:
            f *= .86
    p.append((t + .02, hece(rng, .14, 2600, 4800, egri=.6, tepe_=600, harmonik=(1, .2), atak=.2)))
    return _dizi(p)


def bastankara(rng) -> np.ndarray:
    p, t = [], 0.0
    a, b = rng.uniform(6000, 7000), rng.uniform(3600, 4200)
    for _ in range(rng.integers(3, 6)):
        p.append((t, hece(rng, .07, a, a * .97, harmonik=(1, .05), atak=.2)))
        p.append((t + .1, hece(rng, .1, b, b * .98, harmonik=(1, .05), atak=.2)))
        t += .26
    return _dizi(p)


def kizilgerdan(rng) -> np.ndarray:
    p, t = [], 0.0
    for _ in range(rng.integers(6, 12)):
        d = rng.uniform(.03, .12)
        f = rng.uniform(2800, 7500)
        p.append((t, hece(rng, d, f, f * rng.uniform(.6, 1.5), egri=rng.uniform(.4, 2), harmonik=(1, .06),
                          atak=.2, titreme_hz=rng.uniform(0, 80), titreme_derin=rng.uniform(0, 300)) * rng.uniform(.4, 1)))
        t += d + rng.uniform(.005, .06)
    return _dizi(p)


def guguk(rng) -> np.ndarray:
    p = []
    a = rng.uniform(640, 720)
    for i in range(rng.integers(3, 6)):
        t = i * rng.uniform(.78, .88)
        p.append((t, hece(rng, .2, a * 1.02, a, harmonik=(1, .06, .02), atak=.3)))
        p.append((t + .27, hece(rng, .3, a * .82, a * .8, harmonik=(1, .06, .02), atak=.25)))
    return _dizi(p)


def kumru(rng) -> np.ndarray:
    p = []
    f = rng.uniform(470, 540)
    for i in range(3):
        d = .55 if i < 2 else .7
        p.append((i * .85, hece(rng, d, f * 1.05, f * .93, harmonik=(1, .3, .08), atak=.3, am_hz=rng.uniform(24, 30), am_derin=.85)))
    return _dizi(p)


def ishakkusu(rng) -> np.ndarray:
    f = rng.uniform(1150, 1300)
    return hece(rng, .2, f * .97, f, harmonik=(1, .05, .02), atak=.3)


def baykus(rng) -> np.ndarray:
    f = rng.uniform(390, 450)
    p = [(0, hece(rng, .55, f * 1.04, f * 1.0, egri=.6, harmonik=(1, .3, .12, .05), atak=.25))]
    t = 1.6
    p.append((t, .7 * hece(rng, .14, f * .97, f * .96, harmonik=(1, .3, .1), atak=.3)))
    p.append((t + .3, hece(rng, 1.1, f * 1.04, f * .9, egri=1.5, harmonik=(1, .3, .1, .04), atak=.15,
                          am_hz=6.5, am_derin=.45)))
    x = _dizi(p)
    g = suz(np.random.default_rng(rng.integers(1 << 30)).normal(size=len(x)), lambda fr: bg(fr, f * 2, 1.5), dairesel=False, kuyruk=0)[:len(x)]
    return x + .08 * g * np.abs(x)


def karga(rng) -> np.ndarray:
    p, t = [], 0.0
    for _ in range(rng.integers(2, 5)):
        d = rng.uniform(.26, .4)
        n = ornek(d)
        u = np.linspace(0, 1, n)
        f0 = rng.uniform(520, 640) * (1 + .12 * np.sin(np.pi * u) - .08 * u)
        A = np.sin(np.clip(u / .1, 0, 1) * np.pi / 2) * np.clip((1 - u) / .3, 0, 1) ** .8
        x = hayvan_sesi(rng, f0, A, (1250, 1900, 3100), B=(260, 320, 400), egim=.35, kaba=.9, nefes=.5, ust=7000)
        p.append((t, x))
        t += d + rng.uniform(.18, .35)
    return _dizi(p)


def atmaca(rng) -> np.ndarray:
    d = rng.uniform(.8, 1.2)
    n = ornek(d)
    u = np.linspace(0, 1, n)
    f0 = rng.uniform(2700, 3100) * (1 - .3 * u ** 1.4) * (1 + .02 * np.sin(2 * np.pi * 34 * zaman(n)))
    A = np.sin(np.clip(u / .08, 0, 1) * np.pi / 2) * np.clip((1 - u) / .5, 0, 1)
    return hayvan_sesi(rng, f0, A, (3000, 6000, 8500), B=(900, 1200, 1500), egim=.9, kaba=.25, nefes=.15, ust=12000)


def kirlangic(rng) -> np.ndarray:
    p = []
    for _ in range(rng.integers(3, 6)):
        d = rng.uniform(.35, .8)
        n = ornek(d)
        u = np.linspace(0, 1, n)
        f0 = rng.uniform(5200, 6800) * (1 - .12 * u) + 700 * np.sin(2 * np.pi * rng.uniform(150, 230) * zaman(n))
        A = np.sin(np.pi * u) ** .6
        x = np.sin(faz(f0)) + .25 * np.sin(2 * faz(f0))
        p.append((rng.uniform(0, 1.2), x * A * rng.uniform(.4, 1)))
    return _dizi(p)


def tarla_kusu(rng, sure: float) -> np.ndarray:
    """Tarla kuşunun kesintisiz, titrek ötüşü."""
    p, t = [], 0.0
    while t < sure:
        d = rng.uniform(.025, .09)
        f = rng.uniform(2400, 5200)
        p.append((t, hece(rng, d, f, f * rng.uniform(.75, 1.35), egri=rng.uniform(.5, 2), harmonik=(1, .1),
                          atak=.2, titreme_hz=rng.uniform(0, 60), titreme_derin=rng.uniform(0, 400)) * rng.uniform(.3, 1)))
        t += d + rng.uniform(.004, .03)
        if rng.random() < .03:
            t += rng.uniform(.3, 1.2)
    return _dizi(p)


def kopek(rng) -> np.ndarray:
    p, t = [], 0.0
    for _ in range(rng.integers(1, 4)):
        d = rng.uniform(.12, .2)
        n = ornek(d)
        u = np.linspace(0, 1, n)
        f0 = rng.uniform(330, 470) * (1 + .3 * np.sin(np.pi * u ** .7))
        A = np.sin(np.clip(u / .05, 0, 1) * np.pi / 2) * (1 - u) ** 1.5
        p.append((t, hayvan_sesi(rng, f0, A, (800, 1700, 2800), B=(250, 350, 450), egim=.5, kaba=1.2, nefes=.6)))
        t += d + rng.uniform(.2, .45)
    return _dizi(p)


def tavuk(rng) -> np.ndarray:
    p, t = [], 0.0
    for i in range(rng.integers(3, 8)):
        uzun = i >= 4 and rng.random() < .5
        d = rng.uniform(.06, .09) if not uzun else rng.uniform(.25, .35)
        n = ornek(d)
        u = np.linspace(0, 1, n)
        f0 = rng.uniform(380, 520) * (1 + (.4 * np.sin(np.pi * u) if uzun else .1 * u))
        A = np.sin(np.pi * u) ** .5
        p.append((t, hayvan_sesi(rng, f0, A, (1100, 2300, 3400), B=(300, 400, 500), egim=.5, kaba=.8, nefes=.4)))
        t += d + rng.uniform(.08, .22)
    return _dizi(p)


def burun_solusu(rng, sure: float = .7) -> np.ndarray:
    n = ornek(sure)
    u = np.linspace(0, 1, n)
    g = rng.normal(size=n)
    dudak = 1 - .65 * (.5 + .5 * np.sin(2 * np.pi * rng.uniform(28, 45) * zaman(n) + rng.uniform(0, 6)))
    z = np.sin(np.clip(u / .08, 0, 1) * np.pi / 2) * np.clip((1 - u) / .6, 0, 1) ** 1.3
    x = suz(g * dudak * z, lambda f: (bg(f, 700, .9) + .6 * bg(f, 2200, 1.2)) * ag(f, 6000), dairesel=False, kuyruk=0)[:n]
    return x


# ============================================================================ böcekler

def circir(rng, sure: float, fc: float | None = None, dairesel: bool = True) -> np.ndarray:
    """Tek cırcırböceği: 3–4 darbelik cırlamalar."""
    n = ornek(sure)
    fc = fc or rng.uniform(4100, 5000)
    zarfx = np.zeros(n)
    donem = rng.uniform(.32, .6)
    darbe = ornek(.012)
    darbe_z = np.sin(np.linspace(0, np.pi, darbe)) ** 2
    t = rng.uniform(0, donem)
    while t < sure:
        g = rng.uniform(.75, 1)
        for k in range(rng.choice([3, 3, 4])):
            i = ornek(t + k * .026) % n
            m = min(darbe, n - i)
            zarfx[i:i + m] += darbe_z[:m] * g
            if m < darbe and dairesel:
                zarfx[:darbe - m] += darbe_z[m:] * g
        t += donem * rng.uniform(.9, 1.1)
    tt = zaman(n)
    fc = periyodik_frekans(fc, n) if dairesel else fc
    tasiyici = np.sin(2 * np.pi * fc * tt) + .18 * np.sin(4 * np.pi * fc * tt)
    return tasiyici * zarfx


def trill_bocek(rng, sure: float, fc: float | None = None) -> np.ndarray:
    n = ornek(sure)
    fc = periyodik_frekans(fc or rng.uniform(2800, 3400), n)
    tt = zaman(n)
    hiz = periyodik_frekans(rng.uniform(38, 55), n)
    darbe = np.maximum(0, np.sin(2 * np.pi * hiz * tt)) ** 3
    acik = (yavas_egri(n, .25, rng) > -.1).astype(float)
    acik = np.convolve(np.concatenate([acik, acik[:800]]), np.ones(800) / 800, "valid")[:n]
    return np.sin(2 * np.pi * fc * tt) * darbe * acik


def cekirge(rng, sure: float) -> np.ndarray:
    n = ornek(sure)
    g = rng.normal(size=n)
    tt = zaman(n)
    darbe = np.maximum(0, np.sin(2 * np.pi * periyodik_frekans(rng.uniform(14, 22), n) * tt)) ** 2
    acik = np.zeros(n)
    t = rng.uniform(0, 2)
    while t < sure - 2.3:
        d = rng.uniform(.8, 2.2)
        i0, i1 = ornek(t), min(n, ornek(t + d))
        acik[i0:i1] = np.sin(np.linspace(0, np.pi, i1 - i0)) ** .3
        t += d + rng.uniform(1.5, 5)
    return suz(g * darbe * acik, lambda f: bg(f, 6500, 1.1))


def ari_vizilti(rng, sure: float = 2.5) -> np.ndarray:
    n = ornek(sure)
    u = np.linspace(0, 1, n)
    f0 = rng.uniform(190, 240) * (1 + .06 * yavas_egri(n, 3, rng)) * (1.06 - .12 * u)
    ph = faz(f0)
    x = sum(np.sin(k * ph) / k ** .9 for k in range(1, 18))
    x = suz(x, lambda f: bg(f, 600, .7) + .5 * bg(f, 2200, 1), dairesel=False, kuyruk=0)[:n]
    return x * np.sin(np.pi * u) ** 2


# ============================================================================ su

def kabarcik(rng, f0: float, genlik: float = 1.0) -> np.ndarray:
    """Minnaert kabarcığı: yükselen perde, hızlı sönüm."""
    sonum = .13 * f0 + .0072 * f0 ** 1.5
    sure = min(.12, 7 / sonum)
    n = ornek(sure)
    tt = zaman(n)
    f = f0 * (1 + rng.uniform(.6, 1.6) * tt * sonum * .1)
    return genlik * np.sin(faz(f)) * np.exp(-sonum * tt) * (1 - np.exp(-tt * 3000))


def su_akisi(rng, sure: float, hiz: float, f_alt: float, f_ust: float, yuzey: float = .5) -> np.ndarray:
    """Kabarcık yoğunluklu su sesi (stereo, dairesel)."""
    n = ornek(sure)
    out = np.zeros((2, n))
    t_lar = rng.uniform(0, sure, rng.poisson(hiz * sure))
    for t in t_lar:
        f0 = np.exp(rng.uniform(np.log(f_alt), np.log(f_ust)))
        b = kabarcik(rng, f0, rng.uniform(.2, 1) * (f_alt / f0) ** .35)
        i = ornek(t) % n
        m = min(len(b), n - i)
        pan = rng.uniform(-.6, .6)
        aci = (pan + 1) * np.pi / 4
        out[0, i:i + m] += b[:m] * np.cos(aci)
        out[1, i:i + m] += b[:m] * np.sin(aci)
        if m < len(b):
            out[0, :len(b) - m] += b[m:] * np.cos(aci)
            out[1, :len(b) - m] += b[m:] * np.sin(aci)
    out /= np.max(np.abs(out)) + 1e-9
    for k in range(2):
        g = gurultu(n, rng, .5)
        kiv = 1 + .5 * yavas_egri(n, 30, rng)
        out[k] += yuzey * .35 * suz(g * kiv, lambda f: bg(f, (f_alt * f_ust) ** .5 * 1.4, .5))
    return out


# ============================================================================ ateş

def ates(rng, sure: float, guc: float = 1.0, citirti: float = 12.0, patlama: float = .2) -> np.ndarray:
    """Ocak ya da meşale ateşi (stereo, dairesel)."""
    n = ornek(sure)
    out = np.zeros((2, n))
    for k in range(2):
        alev = suz(gurultu(n, rng, 1.6), lambda f: ag(f, 320 * guc, 2) * yg(f, 40))
        alev *= .6 + .4 * yavas_egri(n, .7, rng)
        hisir = suz(gurultu(n, rng, 0), lambda f: bg(f, 2600, .6)) * (.5 + .5 * yavas_egri(n, 7, rng))
        out[k] = alev * .9 + hisir * .07
    yogunluk = np.clip(.6 + .6 * yavas_egri(n, .4, rng), .1, 1.2)
    t_lar = poisson_yogunluk(rng, sure, citirti, yogunluk)
    for t in t_lar:
        m = ornek(rng.uniform(.0008, .006))
        c = rng.normal(size=m) * np.exp(-np.linspace(0, 6, m))
        c = np.diff(c, prepend=0) * (rng.pareto(2.2) * .25 + .15)
        pan = rng.uniform(-.5, .5)
        _ekle(out, c, t, pan)
    for t in poisson_yogunluk(rng, sure, patlama, yogunluk):
        m = ornek(.05)
        govde = kipli(m, [rng.uniform(500, 1400), rng.uniform(1800, 3200)], [.03, .02], [1, .5], rng)
        p = (govde + rng.normal(size=m) * np.exp(-np.linspace(0, 12, m)) * 1.5) * rng.uniform(.6, 1.4)
        _ekle(out, p, t, rng.uniform(-.4, .4))
        for j in range(rng.integers(3, 9)):
            mm = ornek(rng.uniform(.001, .004))
            c = np.diff(rng.normal(size=mm) * np.exp(-np.linspace(0, 6, mm)), prepend=0) * rng.uniform(.2, .6)
            _ekle(out, c, t + rng.uniform(.01, .25), rng.uniform(-.4, .4))
    return out


def poisson_yogunluk(rng, sure: float, hiz: float, yogunluk: np.ndarray) -> np.ndarray:
    """Zamanla değişen yoğunlukta olay zamanları (inceltme yöntemi)."""
    enbuyuk = float(np.max(yogunluk))
    adaylar = rng.uniform(0, sure, rng.poisson(hiz * enbuyuk * sure))
    idx = (adaylar / sure * (len(yogunluk) - 1)).astype(int)
    return np.sort(adaylar[rng.uniform(0, enbuyuk, len(adaylar)) < yogunluk[idx]])


def _ekle(out: np.ndarray, x: np.ndarray, t: float, pan: float):
    n = out.shape[1]
    i = ornek(t) % n
    m = min(len(x), n - i)
    aci = (pan + 1) * np.pi / 4
    out[0, i:i + m] += x[:m] * np.cos(aci)
    out[1, i:i + m] += x[:m] * np.sin(aci)
    if m < len(x):
        kalan = len(x) - m
        out[0, :kalan] += x[m:] * np.cos(aci)
        out[1, :kalan] += x[m:] * np.sin(aci)


# ============================================================================ tanecikli dokular

def tanecik_dokusu(rng, sure: float, hiz: np.ndarray | float, cekirdek: np.ndarray, pareto: float = 2.5) -> np.ndarray:
    """Yoğun küçük darbelerin (yağmur, yaprak, çakıl) bir çekirdekle evrişimi (dairesel, mono)."""
    n = ornek(sure)
    if np.isscalar(hiz):
        t_lar = rng.uniform(0, sure, rng.poisson(hiz * sure))
    else:
        t_lar = poisson_yogunluk(rng, sure, 1.0, hiz)
    gen = (rng.pareto(pareto, len(t_lar)) + .2) * rng.choice([-1, 1], len(t_lar))
    return evrisim(darbe_katari(n, t_lar, gen), cekirdek)


def tik_cekirdegi(rng, sure: float, fc: float, q: float = .8) -> np.ndarray:
    m = ornek(sure)
    c = rng.normal(size=m) * np.exp(-np.linspace(0, 7, m))
    return suz(c, lambda f: bg(f, fc, q), dairesel=False, kuyruk=0)[:m]


def birim_stereo(x: np.ndarray) -> np.ndarray:
    return x / (np.sqrt(np.mean(x ** 2)) + 1e-12)


__all__ = [k for k in dir() if not k.startswith("__")]
_ = (birim, yumusak_pencere)
