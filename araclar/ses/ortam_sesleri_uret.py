"""BUYRUK sinematik ortam seslerini ve olay seslerini üretir.

Çıktı: game/Assets/hikaye/ses/katman/*.ogg (döngüler), game/Assets/hikaye/ses/olay/*_N.ogg (olay varyantları).
Rapor: araclar/ses/uretim_raporu.json. Dinleme karışımları: araclar/ses/onizleme/*.mp3 (--onizleme).

Kullanım (Game kökünden; numpy ve ffmpeg gerekir):
    ../AI/.venv/bin/python araclar/ses/ortam_sesleri_uret.py [--yalniz ad1,ad2] [--onizleme]

horoz, kisneme, koyun, dugun, carsi ve ordu, araclar/ses/kayitlar/ altındaki CC0 kayıtlardan kesilir (kayit.py).
O klasör depoya girmez. Kayıtlar yoksa bu sesler atlanır, depodaki dosyaları korunur.
"""
from __future__ import annotations

import argparse
import json
import subprocess
import sys
import time
import zlib
from pathlib import Path

import numpy as np

sys.path.insert(0, str(Path(__file__).parent))
from dsp import (SR, Tuval, ag, aralikli, bantlar, bg, bogukla, db, esinti, evrisim, faz, gurultu,  # noqa: E402
                 hava_emilimi, ornek, periyodik_frekans, poisson, rms, rms_ayarla, sessizligi_kirp, stereo, suz, tepe, tepe_ayarla,
                 yanki_ir, yankila, yavas_egri, yg, yumusak_sinir, zaman, zarf)
from kaynaklar import (_dizi, ari_vizilti, atmaca, bastankara, baykus, burun_solusu,  # noqa: E402
                       can, cekirge, circir, guguk, harmonik_ses, hayvan_sesi, ispinoz, ishakkusu, karatavuk,
                       karga, kipli, kirlangic, kizilgerdan, konusmaci, kopek, kopuz_govdesi, kumru, metal_kip,
                       fisildayan, serce, su_akisi, tahta, tanecik_dokusu, tarla_kusu, tavuk, tel, temas, tik_cekirdegi,
                       trill_bocek, ates, kabarcik, poisson_yogunluk)
import kayit  # noqa: E402

KOK = Path(__file__).resolve().parents[2]
HEDEF = KOK / "game/Assets/hikaye/ses"
RAPOR = Path(__file__).parent / "uretim_raporu.json"
ONIZLEME = Path(__file__).parent / "onizleme"
VERI = KOK / "game/Veri/ortam_sesleri.json"

KATMANLAR: dict[str, tuple[float, float, callable]] = {}
BOGUK_KATMANLAR = {"oda_tonu", "salon_tonu", "ruzgar_ic", "yagmur_ic", "uzak_kargasa", "pencere_gun",
                   "pencere_gece", "ordu"}  # tizi zaten kesik: 22,05 kHz yeterli
OLAYLAR: dict[str, tuple[int, callable]] = {}


def katman(ad: str, sure: float, hedef_rms: float = -20):
    def kayit(fn):
        KATMANLAR[ad] = (sure, hedef_rms, fn)
        return fn
    return kayit


def olay(ad: str, varyant: int = 3):
    def kayit(fn):
        OLAYLAR[ad] = (varyant, fn)
        return fn
    return kayit


def tohum(ad: str, ek: int = 0) -> np.random.Generator:
    return np.random.default_rng(zlib.crc32(ad.encode()) + ek * 7919)


_IR: dict[str, np.ndarray] = {}
IR_AYAR = {
    "oda": dict(rt60=.42, erken=10, oda=.012),
    "buyuk_oda": dict(rt60=.8, erken=10, oda=.02),
    "koridor": dict(rt60=1.5, erken=12, oda=.03),
    "salon": dict(rt60=2.6, erken=12, oda=.05, parlaklik=.9),
    "avlu": dict(rt60=1.0, erken=8, oda=.035, parlaklik=.9),
    "dis": dict(rt60=.7, erken=3, oda=.08, parlaklik=.7),
    "dag": dict(rt60=3.2, erken=3, oda=.2, parlaklik=.6, on_gecikme=.06),
}


def ir(ad: str) -> np.ndarray:
    if ad not in _IR:
        _IR[ad] = yanki_ir(tohum("ir_" + ad), **IR_AYAR[ad])
    return _IR[ad]


def pan_egri(x: np.ndarray, bas: float, son: float) -> np.ndarray:
    aci = (np.clip(np.linspace(bas, son, len(x)), -1, 1) + 1) * np.pi / 4
    return np.stack([x * np.cos(aci), x * np.sin(aci)])


def uzak(x: np.ndarray, uzaklik: float, ortam: str = "dis", islak: float | None = None, dairesel: bool = False) -> np.ndarray:
    """Uzaklık: tizleri kıs, yankıyı artır."""
    y = hava_emilimi(x, uzaklik, dairesel=dairesel)
    islak = (.15 + .6 * uzaklik) if islak is None else islak
    return yankila(y, ir(ortam), islak, kuru=1 - .6 * uzaklik, dairesel=dairesel)


# ============================================================================ küçük ortak sentezler

def adim(rng, sertlik: float = .5, zemin: str = "tas") -> np.ndarray:
    n = ornek(.28)
    t = zaman(n)
    f = rng.uniform(75, 115)
    vurus = np.sin(2 * np.pi * f * t) * np.exp(-t * 48) * 1.3
    topuk = suz(rng.normal(size=n) * np.exp(-t * 70), lambda fr: ag(fr, 900 + 900 * sertlik), dairesel=False, kuyruk=0)[:n]
    x = vurus + topuk * .8
    k = ornek(rng.uniform(.035, .06))
    if zemin == "tas":
        surtme = suz(rng.normal(size=n) * np.exp(-np.maximum(t - k / SR, 0) * 55) * (t > k / SR),
                     lambda fr: bg(fr, 2600, .7), dairesel=False, kuyruk=0)[:n]
        x += surtme * .35
    else:
        cekirdek = tik_cekirdegi(rng, .002, 3000, .8)
        x += tanecik_dokusu(rng, .28, 900, cekirdek) * np.exp(-t * 18) * .25
    return x * zarf(n, .0008, .25)


def gicirti(rng, sure: float, f_bas: float, f_son: float, rezonans=(260, 640, 1150)) -> np.ndarray:
    """Takılıp kayma (stick-slip) gıcırtısı: kapı, döşeme, tekerlek."""
    n = ornek(sure)
    u = np.linspace(0, 1, n)
    hiz = (f_bas + (f_son - f_bas) * np.sin(np.pi * u * .9)) * (1 + .15 * yavas_egri(n, 6, rng))
    ph = np.cumsum(hiz) / SR
    idx = np.nonzero(np.diff(np.floor(ph)) > 0)[0]
    x = np.zeros(n)
    x[idx] = rng.uniform(.5, 1, len(idx))
    m = ornek(.04)
    cekirdek = kipli(m, list(rezonans), [.025, .018, .012], [1, .6, .35], rng)
    y = evrisim(x, cekirdek, dairesel=False)[:n]
    return y * np.sin(np.pi * u) ** .4


def davul_tokmak(rng, guc: float = 1.0) -> np.ndarray:
    n = ornek(.7)
    t = zaman(n)
    f = rng.uniform(58, 66) * (1 + .5 * np.exp(-t * 22))
    x = np.sin(faz(f)) * np.exp(-t * 7.5) * 1.2
    x += suz(rng.normal(size=n) * np.exp(-t * 35), lambda fr: ag(fr, 500), dairesel=False, kuyruk=0)[:n] * .5
    x += temas(n, rng, .004, lambda fr: bg(fr, 1500, .8)) * .4
    return x * guc


def alkis_tek(rng) -> np.ndarray:
    n = ornek(.05)
    t = zaman(n)
    fc = rng.uniform(1000, 2400)
    return suz(rng.normal(size=n) * np.exp(-t * rng.uniform(120, 200)), lambda fr: bg(fr, fc, 1.1), dairesel=False, kuyruk=0)[:n]


def bagiris_sesi(rng, kadin: bool = False) -> np.ndarray:
    d = rng.uniform(.45, 1.1)
    n = ornek(d)
    u = np.linspace(0, 1, n)
    taban = rng.uniform(210, 300) * (1.5 if kadin else 1)
    f0 = taban * (1 + .25 * np.sin(np.pi * u ** .8)) * (1 + .01 * yavas_egri(n, 8, rng))
    A = np.sin(np.clip(u / .08, 0, 1) * np.pi / 2) * np.clip((1 - u) / .35, 0, 1)
    unlu = [(750, 1250, 2600), (520, 1800, 2550), (510, 880, 2500)][rng.integers(3)]
    F = [np.full(n, v * (1.15 if kadin else 1)) for v in unlu]
    x = harmonik_ses(f0, A, F, SR, egim=.6, ust_sinir=5000, B=(110, 130, 180))
    return x / (np.max(np.abs(x)) + 1e-9)


def kalabalik(rng, sure: float, adet: int, uzaklik=(.1, .6), bagirma=(0, .2), hiz=(4.5, 5.6),
              kadin_orani: float = .4, ust: float = 3800) -> np.ndarray:
    """Dairesel kalabalık uğultusu (stereo, normalize edilmemiş)."""
    tv = Tuval(sure)
    for i in range(adet):
        r = np.random.default_rng(rng.integers(1 << 31))
        v = konusmaci(r, sure, kadin=r.random() < kadin_orani, hiz=r.uniform(*hiz), bagirma=r.uniform(*bagirma))
        u = r.uniform(*uzaklik)
        v = hava_emilimi(v, u)
        tv.katman(v, kazanc=(1 - .7 * u) * r.uniform(.6, 1), pan=r.uniform(-.85, .85))
    return tv.x


def _topla(a: np.ndarray, b: np.ndarray) -> np.ndarray:
    n = max(len(a), len(b))
    return np.pad(a, (0, n - len(a))) + np.pad(b, (0, n - len(b)))


def tik_olay(rng, sure, fc, q=.8):
    return tik_cekirdegi(rng, sure, fc, q)


# ============================================================================ ORTAM KATMANLARI

@katman("oda_tonu", 24, -24)
def k_oda_tonu(rng, sure):
    n = ornek(sure)
    x = np.stack([suz(gurultu(n, rng, 1.8), lambda f: ag(f, 230, 2) * yg(f, 30)) for _ in range(2)])
    x *= 1 + .15 * yavas_egri(n, .05, rng)
    hava = np.stack([suz(gurultu(n, rng, 1), lambda f: bg(f, 1800, .5)) for _ in range(2)]) * .06
    return yankila(x + hava, ir("oda"), .2)


@katman("salon_tonu", 26, -23)
def k_salon_tonu(rng, sure):
    n = ornek(sure)
    x = np.stack([suz(gurultu(n, rng, 1.9), lambda f: ag(f, 170, 2) * yg(f, 25)) for _ in range(2)])
    x *= 1 + .25 * yavas_egri(n, .04, rng)
    uzak_ses = Tuval(sure)
    for t in aralikli(rng, sure, 1.5, 4.5):
        secim = rng.integers(3)
        if secim == 0:
            for j in range(rng.integers(2, 5)):
                uzak_ses.ekle(adim(rng, .3), t + j * .55, pan=rng.uniform(-.8, .8), kazanc=.25)
        elif secim == 1:
            uzak_ses.ekle(kumas_sesi(rng), t, pan=rng.uniform(-.7, .7), kazanc=.2)
        else:
            uzak_ses.ekle(tahta(rng, rng.uniform(140, 220), .3, .2), t, pan=rng.uniform(-.8, .8), kazanc=.15)
    yanki = yankila(hava_emilimi(uzak_ses.x, .4), ir("salon"), 1.0, kuru=.05)
    return x + yanki * .9 / (rms(yanki) / rms(x) + 1e-9) * .35


@katman("ocak", 28, -20)
def k_ocak(rng, sure):
    x = ates(rng, sure, guc=1.0, citirti=11, patlama=.22)
    return yankila(x, ir("oda"), .18)


@katman("mesale", 22, -21)
def k_mesale(rng, sure):
    n = ornek(sure)
    out = np.zeros((2, n))
    for pan in (-.55, .55):
        alev = suz(gurultu(n, rng, 1.2), lambda f: bg(f, 420, .5) * ag(f, 1600))
        alev *= .55 + .45 * np.abs(yavas_egri(n, 11, rng)) + .2 * yavas_egri(n, .5, rng)
        cit = ates(rng, sure, guc=.6, citirti=5, patlama=.06)
        out += stereo(alev * .7, pan) + cit * .5
    return yankila(out, ir("avlu"), .22)


@katman("mum", 24, -26)
def k_mum(rng, sure):
    """Odadaki mumlar ve kandil: kıpırdayan alçak alev, tek tük fitil çıtırtısı, arada cereyanda titreyen alev.
    Sürekli gürültü yatağı bilerek ince tutulur; yoksa iç mekânda rüzgâr gibi duyulur."""
    n = ornek(sure)
    tuval = Tuval(sure)
    for pan in (-.4, .35):
        alev = suz(gurultu(n, rng, .5), lambda f: bg(f, 520, .7))
        alev *= .5 + .3 * np.abs(yavas_egri(n, 7, rng)) + .15 * yavas_egri(n, .3, rng)
        tuval.katman(alev, .1, pan)
    for t in aralikli(rng, sure, 3, 9):  # cereyan: alev bir an eğilip kıpırdar
        m = ornek(rng.uniform(.3, .7))
        zarfi = np.sin(np.linspace(0, np.pi, m)) ** 2 * (.6 + .4 * np.abs(yavas_egri(m, 9, rng)))
        alev = suz(gurultu(m, rng, .5), lambda f: bg(f, 600, .8), dairesel=False, kuyruk=0)[:m]
        tuval.ekle(alev * zarfi, t, pan=rng.uniform(-.5, .5), kazanc=.25)
    for t in poisson(rng, sure, 1.2):  # fitil ve eriyen mum: çoğu tek çıtırtı, arada küçük kümeler
        for j in range(1 if rng.random() < .75 else int(rng.integers(3, 7))):
            cit = tik_cekirdegi(rng, rng.uniform(.0015, .004), rng.uniform(2500, 5000))
            tuval.ekle(cit, t + j * rng.uniform(.02, .06), pan=rng.uniform(-.5, .5), kazanc=rng.uniform(.15, .45))
    return yankila(tuval.x, ir("oda"), .15)


def ruzgar_katmani(rng, sure, guc=1.0, ot=1.0, sertlik=1.0, hiz=.12):
    n = ornek(sure)
    g_ortak = esinti(n, rng, hiz, sertlik)
    out = np.zeros((2, n))
    for k in range(2):
        g = np.clip(.75 * g_ortak + .25 * esinti(n, rng, hiz * 1.4, sertlik), 0, 1)
        b = bantlar(gurultu(n, rng, 1.0), [180, 500, 1400, 4000])
        kaz = [.6 * g + .25, .55 * g ** 1.3, .4 * g ** 1.8, .22 * g ** 2.4, .1 * g ** 3]
        out[k] = sum(p * a for p, a in zip(b, kaz)) * guc
        if ot:
            cek = tik_cekirdegi(rng, .003, 5000, .6)
            hisirti = tanecik_dokusu(rng, sure, np.maximum(20, 3000 * g ** 2), cek)
            hisirti = hisirti / (rms(hisirti) + 1e-9)
            out[k] += ot * .18 * hisirti * g ** 1.5
    return out, g_ortak


@katman("ruzgar_hafif", 30, -22)
def k_ruzgar_hafif(rng, sure):
    x, _ = ruzgar_katmani(rng, sure, guc=1, ot=1, sertlik=1.1)
    return x


def ruzgar_sert_ham(rng, sure):
    n = ornek(sure)
    x, g = ruzgar_katmani(rng, sure, guc=1.4, ot=.6, sertlik=1.5, hiz=.09)
    for k in range(2):
        x[k] += .9 * suz(gurultu(n, rng, 2), lambda f: bg(f, 70, .7)) * (.4 + g)
    for f0, pan in ((rng.uniform(420, 520), -.5), (rng.uniform(640, 820), .45), (rng.uniform(300, 360), .1)):
        dar = suz(gurultu(n, rng, 0), lambda f: ag(f, 18, 2))
        f = periyodik_frekans(f0 * (1 + .18 * g + .04 * yavas_egri(n, .3, rng)))
        islik = dar * np.sin(faz(f)) * np.clip(g - .35, 0, 1) ** 2 * 2.2
        x += stereo(islik, pan)
    return x, g


@katman("ruzgar_sert", 30, -20)
def k_ruzgar_sert(rng, sure):
    x, _ = ruzgar_sert_ham(rng, sure)
    return x


@katman("ruzgar_ic", 28, -24)
def k_ruzgar_ic(rng, sure):
    x, g = ruzgar_sert_ham(rng, sure)
    x = bogukla(x, 520)
    n = x.shape[1]
    tv = Tuval(sure)
    for t in np.nonzero(np.diff((g > .72).astype(int)) > 0)[0] / SR:
        tv.ekle(kepenk_sesi(rng), t + rng.uniform(0, .3), pan=rng.uniform(-.7, .7), kazanc=.5)
    return x + yankila(tv.x, ir("oda"), .3) * (rms(x) / (rms(tv.x) + 1e-9)) * .35 * (rms(tv.x) > 0)


def yagmur_ham(rng, sure, yogunluk=1.0):
    n = ornek(sure)
    out = np.zeros((2, n))
    for k in range(2):
        yatak = suz(gurultu(n, rng, 1), lambda f: bg(f, 2400, .35) * yg(f, 250))
        tas_ = tanecik_dokusu(rng, sure, 1600 * yogunluk, tik_cekirdegi(rng, .004, 3600, .7))
        toprak = tanecik_dokusu(rng, sure, 900 * yogunluk, tik_cekirdegi(rng, .01, 900, .8))
        out[k] = .55 * yatak + .9 * tas_ / (rms(tas_) + 1e-9) + .5 * toprak / (rms(toprak) + 1e-9)
        out[k] *= 1 + .12 * yavas_egri(n, .08, rng)
    tv = Tuval(sure)
    for t in poisson(rng, sure, 28 * yogunluk):
        tv.ekle(kabarcik(rng, rng.uniform(900, 3200), rng.uniform(.3, 1)), t, pan=rng.uniform(-.9, .9))
    out += tv.x / (rms(tv.x) + 1e-9) * .35
    oluk = su_akisi(rng, sure, 50, 280, 900, .6)
    out += stereo(oluk.mean(axis=0), .75) * .35
    return out


@katman("yagmur", 24, -19)
def k_yagmur(rng, sure):
    return yankila(yagmur_ham(rng, sure), ir("avlu"), .16)


@katman("yagmur_ic", 24, -22)
def k_yagmur_ic(rng, sure):
    x = bogukla(yagmur_ham(rng, sure, .8), 650)
    tv = Tuval(sure)
    for t in poisson(rng, sure, 2.2):
        tv.ekle(tahta(rng, rng.uniform(500, 900), .08, .8), t, pan=rng.uniform(-.8, -.2), kazanc=rng.uniform(.2, .6))
    tv.x = yankila(tv.x, ir("oda"), .2)
    return x + tv.x * rms(x) / (rms(tv.x) + 1e-9) * .5


@katman("damla", 26, -26)
def k_damla(rng, sure):
    tv = Tuval(sure)
    for pan, donem in ((-.6, rng.uniform(.9, 1.4)), (.35, rng.uniform(1.4, 2.1)), (.8, rng.uniform(2.2, 3.1))):
        f = rng.uniform(1100, 2200)
        t = rng.uniform(0, donem)
        while t < sure:
            tv.ekle(_topla(kabarcik(rng, f * rng.uniform(.93, 1.07)), tik_olay(rng, .002, 3500) * .3), t, pan=pan,
                    kazanc=rng.uniform(.6, 1))
            t += donem * rng.uniform(.9, 1.12)
    for t in poisson(rng, sure, 1.6):
        tv.ekle(kabarcik(rng, rng.uniform(700, 2800)), t, pan=rng.uniform(-1, 1), kazanc=rng.uniform(.2, .7))
    x = yankila(tv.x, ir("dis"), .35)
    hafif, _ = ruzgar_katmani(rng, sure, guc=.25, ot=.3, sertlik=1.2)
    akinti = su_akisi(rng, sure, 30, 300, 900, .5)
    return x + hafif * rms(x) / (rms(hafif) + 1e-9) * .35 + akinti * rms(x) / rms(akinti) * .25


@katman("yaprak", 28, -23)
def k_yaprak(rng, sure):
    n = ornek(sure)
    g = esinti(n, rng, .1, 1.2)
    out = np.zeros((2, n))
    for k in range(2):
        gk = np.clip(.8 * g + .2 * esinti(n, rng, .2), 0, 1)
        yap = tanecik_dokusu(rng, sure, np.maximum(80, 5000 * gk ** 1.6), tik_cekirdegi(rng, .003, 4300, .6))
        yap = yap / (rms(yap) + 1e-9)
        hisir = suz(gurultu(n, rng, .5), lambda f: bg(f, 3200, .5))
        alcak = suz(gurultu(n, rng, 1.5), lambda f: ag(f, 400))
        out[k] = yap * (.15 + gk ** 1.4) + .35 * hisir * gk ** 2 + .25 * alcak * (.3 + gk)
    return out


@katman("cesme", 20, -21)
def k_cesme(rng, sure):
    n = ornek(sure)
    x = su_akisi(rng, sure, 260, 450, 2700, .6)
    lule = suz(gurultu(n, rng, .3), lambda f: bg(f, 1300, .6)) * (1 + .4 * yavas_egri(n, 40, rng))
    x += stereo(lule, .1) * .2
    return yankila(x, ir("avlu"), .22)


@katman("dere", 24, -22)
def k_dere(rng, sure):
    n = ornek(sure)
    x = su_akisi(rng, sure, 170, 250, 1500, .8)
    x += np.stack([suz(gurultu(n, rng, 2), lambda f: ag(f, 220)) for _ in range(2)]) * .35
    return yankila(x, ir("dis"), .12)


def circir_korosu(rng, sure, adet=6):
    tv = Tuval(sure)
    for i in range(adet):
        u = rng.uniform(.1, .8)
        c = circir(rng, sure)
        tv.katman(hava_emilimi(c, u), kazanc=(1 - .75 * u), pan=rng.uniform(-.9, .9))
    tv.katman(hava_emilimi(trill_bocek(rng, sure), .5), kazanc=.25, pan=rng.uniform(-.5, .5))
    return yankila(tv.x, ir("dis"), .25)


@katman("cirlak", 24, -24)
def k_cirlak(rng, sure):
    x = circir_korosu(rng, sure)
    hafif, _ = ruzgar_katmani(rng, sure, guc=.2, ot=.2, sertlik=1.4)
    return x + hafif * rms(x) / (rms(hafif) + 1e-9) * .18


@katman("kurbaga", 26, -26)
def k_kurbaga(rng, sure):
    tv = Tuval(sure)
    for i in range(4):
        f = rng.uniform(650, 1300)
        hiz = rng.uniform(28, 55)
        u = rng.uniform(.3, .8)
        pan = rng.uniform(-.9, .9)
        t = rng.uniform(0, 3)
        while t < sure:
            darbe_sayi = rng.integers(6, 14)
            m = ornek(darbe_sayi / hiz + .05)
            x = np.zeros(m)
            cek = kipli(ornek(.03), [f, f * .45, f * 2.1], [.02, .03, .01], [1, .7, .3], rng)
            for j in range(darbe_sayi):
                i0 = ornek(j / hiz)
                x[i0:i0 + len(cek)] += cek[:m - i0]
            x *= np.sin(np.linspace(0, np.pi, m)) ** .5
            tv.ekle(hava_emilimi(x, u, dairesel=False), t, pan=pan, kazanc=1 - .6 * u)
            t += rng.uniform(.8, 3.5)
    return yankila(tv.x, ir("dis"), .4)


def kus_korosu(rng, sure, yogunluk=1.0, uzaklik=(.15, .7)):
    tv = Tuval(sure)
    turler = [(serce, 2.0, 5.0, 3), (karatavuk, 4.5, 9.0, 1), (ispinoz, 7.0, 12.0, 1), (bastankara, 9, 16, 1),
              (kizilgerdan, 10, 18, 1)]
    for fn, a, b, adet in turler:
        for _ in range(max(1, int(round(adet * yogunluk)))):
            u = rng.uniform(*uzaklik)
            pan = rng.uniform(-.9, .9)
            for t in aralikli(rng, sure, a / yogunluk, b / yogunluk):
                tv.ekle(hava_emilimi(fn(rng), u, dairesel=False), t, pan=pan + rng.uniform(-.1, .1),
                        kazanc=(1 - .7 * u) * rng.uniform(.6, 1))
    return tv.x


@katman("kus_gun", 32, -24)
def k_kus_gun(rng, sure):
    x = yankila(kus_korosu(rng, sure), ir("dis"), .25)
    hafif, _ = ruzgar_katmani(rng, sure, guc=.2, ot=.5, sertlik=1.2)
    return x + hafif * rms(x) / (rms(hafif) + 1e-9) * .25


@katman("kus_safak", 32, -24)
def k_kus_safak(rng, sure):
    yakin = kus_korosu(rng, sure, 1.8, (.2, .6))
    uzak_ = kus_korosu(rng, sure, 2.5, (.6, .9))
    return yankila(yakin + .7 * uzak_, ir("dis"), .4)


@katman("tarla", 30, -24)
def k_tarla(rng, sure):
    tv = Tuval(sure)
    for pan in (-.4, .5):
        tv.ekle(hava_emilimi(tarla_kusu(rng, sure - .5), .55, dairesel=False), 0, kazanc=.5, pan=pan)
    for _ in range(3):
        tv.katman(cekirge(rng, sure), kazanc=rng.uniform(.25, .5), pan=rng.uniform(-.9, .9))
    for t in aralikli(rng, sure, 4, 9):
        tv.ekle(pan_egri(ari_vizilti(rng, rng.uniform(1.5, 3)), rng.uniform(-1, 0), rng.uniform(0, 1)), t, kazanc=.35)
    for t in aralikli(rng, sure, 8, 16):
        tv.ekle(hava_emilimi(karatavuk(rng), .7, dairesel=False), t, pan=rng.uniform(-.8, .8), kazanc=.25)
    x = yankila(tv.x, ir("dis"), .2)
    hafif, _ = ruzgar_katmani(rng, sure, guc=.6, ot=1.2, sertlik=1.1)
    return x + hafif * rms(x) / (rms(hafif) + 1e-9) * .6


def sehir_ham(rng, sure, adet=16):
    x = kalabalik(rng, sure, adet, (.55, .9), ust=2600)
    tv = Tuval(sure)
    for t in aralikli(rng, sure, 1.5, 4):
        for j in range(rng.integers(2, 6)):
            tv.ekle(metal_kip(rng, rng.uniform(1100, 1500), .5, sonum=.6), t + j * .24, pan=rng.uniform(-.8, .8), kazanc=.25)
    for t in aralikli(rng, sure, 6, 12):
        tv.ekle(tekerlek_sesi(rng), t, kazanc=.4)
    for t in aralikli(rng, sure, 9, 18):
        tv.ekle(kopek(rng), t, pan=rng.uniform(-.9, .9), kazanc=.3)
    tv.x = hava_emilimi(tv.x, .75)
    return yankila(x / (rms(x) + 1e-9) + tv.x / (rms(tv.x) + 1e-9) * .35, ir("dis"), .5)


@katman("sehir_uzak", 30, -24)
def k_sehir_uzak(rng, sure):
    return sehir_ham(rng, sure)


@katman("pencere_gun", 30, -26)
def k_pencere_gun(rng, sure):
    kus = yankila(kus_korosu(rng, sure, .8, (.3, .8)), ir("dis"), .25)
    sehir = sehir_ham(rng, sure, 8)
    return bogukla(kus / (rms(kus) + 1e-9) + .6 * sehir / (rms(sehir) + 1e-9), 1900)


@katman("pencere_gece", 30, -27)
def k_pencere_gece(rng, sure):
    x = circir_korosu(rng, sure, 5)
    tv = Tuval(sure)
    for t in aralikli(rng, sure, 7, 15):
        tv.ekle(hava_emilimi(kopek(rng), .8, dairesel=False), t, pan=rng.uniform(-.9, .9))
    for t in aralikli(rng, sure, 2.4, 2.8):
        tv.ekle(ishakkusu(rng), t, pan=.6, kazanc=.25)
    y = yankila(tv.x, ir("dis"), .5)
    return bogukla(x / (rms(x) + 1e-9) + .5 * y / (rms(y) + 1e-9), 1600)


# ============================================================================ DIŞ KAYITLAR (CC0)
# Kodla inandırıcı olmayan beş ses Freesound'daki CC0 kayıtlardan kesilir (kaynaklar: kayit.py, docs/ses_tasarimi.md).
# Kesim anları sabittir. Döngü yerleri kayit.benzerlik_dongusu ile, dikişin iki yanı en çok benzeyecek biçimde seçildi.
GECIS = 2.5
DONGULER = {"dugun": (599.48, 35.14), "carsi": (158.27, 38.75)}  # kayıt içinde başlangıç ve döngü boyu (sn)
KAYIT_GEREKEN = {"dugun": ["dugun"], "carsi": ["carsi"], "horoz": ["horoz_koy"], "kisneme": ["kisneme_a", "kisneme_b"],
                 "koyun": ["koyun"], "ordu": ["kisneme_a", "kisneme_b"]}


def kayit_dongusu(ad: str) -> np.ndarray:
    bas, boy = DONGULER[ad]
    x = kayit.oku(ad, bas, boy + GECIS)
    x = suz(x, lambda f: yg(f, 45, 2), dairesel=False, kuyruk=0)[:, :x.shape[1]]  # yere ve rüzgâra değen uğultu
    return kayit.dongu(x, GECIS)


@katman("carsi", DONGULER["carsi"][1], -20)
def k_carsi(rng, sure):
    """Türkiye'de bir açık çarşıda yürüyüş kaydı: kalabalık, satıcı seslenmeleri (tomhannen, CC0)."""
    return kayit_dongusu("carsi")


@katman("bakirci", 24, -22)
def k_bakirci(rng, sure):
    tv = Tuval(sure)
    oran = [1, 1.47, 1.98, 2.56, 3.1, 3.73, 4.4, 5.2]
    f0 = rng.uniform(950, 1250)
    t = .1
    while t < sure:
        adet = rng.integers(6, 20)
        ara = rng.uniform(.19, .26)
        for j in range(adet):
            v = metal_kip(rng, f0 * rng.uniform(.94, 1.06), .7, oran=oran, parlaklik=.85, sonum=.5)
            tv.ekle(v, t + j * ara * rng.uniform(.96, 1.04), pan=-.35, kazanc=rng.uniform(.6, 1))
        t += adet * ara + rng.uniform(.5, 2.2)
    t = rng.uniform(0, 2)
    while t < sure:
        for j in range(rng.integers(2, 6)):
            v = metal_kip(rng, rng.uniform(1650, 1800), 1.5, oran=[1, 2.62, 4.18, 5.4, 6.9], parlaklik=.7, sonum=1)
            tv.ekle(v, t, pan=.5, kazanc=.55)
            tv.ekle(v * .35, t + .11, pan=.5)
            t += rng.uniform(.75, .9)
        t += rng.uniform(1.5, 4)
    return yankila(hava_emilimi(tv.x, .3), ir("dis"), .3)


@katman("han", 26, -21)
def k_han(rng, sure):
    x = kalabalik(rng, sure, 11, (.05, .45), hiz=(4.2, 5.2), ust=3800)
    x /= rms(x) + 1e-9
    tv = Tuval(sure)
    for t in aralikli(rng, sure, 1.8, 4.5):
        tv.ekle(fincan_sesi(rng), t, pan=rng.uniform(-.8, .8), kazanc=rng.uniform(.3, .7))
    for t in aralikli(rng, sure, 6, 14):
        tv.ekle(gulme(rng), t, pan=rng.uniform(-.7, .7), kazanc=.5)
    for t in aralikli(rng, sure, 5, 11):
        tv.ekle(gicirti(rng, rng.uniform(.3, .6), 60, 110), t, pan=rng.uniform(-.8, .8), kazanc=.25)
    ol = tv.x / (rms(tv.x) + 1e-9)
    return yankila(x + ol * .4, ir("buyuk_oda"), .3)


@katman("fisilti", 26, -24)
def k_fisilti(rng, sure):
    tv = Tuval(sure)
    for _ in range(5):
        tv.katman(fisildayan(rng, sure), kazanc=rng.uniform(.4, 1), pan=rng.uniform(-.8, .8))
    alcak = kalabalik(rng, sure, 4, (.35, .6), hiz=(3.8, 4.6), kadin_orani=.15, ust=2400)
    tv.x = tv.x / (rms(tv.x) + 1e-9) + .45 * alcak / (rms(alcak) + 1e-9)
    for t in aralikli(rng, sure, 2, 5):
        tv.ekle(kumas_sesi(rng) * .3, t, pan=rng.uniform(-.8, .8))
    return yankila(tv.x, ir("salon"), .55)


def gergin_ham(rng, sure):
    x = kalabalik(rng, sure, 26, (.15, .75), bagirma=(.35, .9), hiz=(5.4, 6.6), kadin_orani=.3, ust=4200)
    x /= rms(x) + 1e-9
    tv = Tuval(sure)
    for t in aralikli(rng, sure, .8, 2.5):
        tv.ekle(hava_emilimi(bagiris_sesi(rng, rng.random() < .25), rng.uniform(.1, .6), dairesel=False), t,
                pan=rng.uniform(-.9, .9), kazanc=rng.uniform(.4, .9))
    for t in aralikli(rng, sure, 3, 7):
        tv.ekle(kosu_sesi(rng), t, kazanc=.5)
    for t in aralikli(rng, sure, 5, 9):
        for j in range(rng.integers(4, 8)):
            tv.ekle(hava_emilimi(davul_tokmak(rng), .6, dairesel=False), t + j * .42, pan=-.6, kazanc=.6)
    for t in aralikli(rng, sure, 1, 3):
        tv.ekle(zirh_sesi(rng), t, pan=rng.uniform(-.8, .8), kazanc=.3)
    return x + tv.x / (rms(tv.x) + 1e-9) * .6


@katman("kalabalik_gergin", 24, -19)
def k_kalabalik_gergin(rng, sure):
    return yankila(gergin_ham(rng, sure), ir("avlu"), .3)


@katman("uzak_kargasa", 24, -25)
def k_uzak_kargasa(rng, sure):
    return yankila(bogukla(gergin_ham(rng, sure), 480), ir("koridor"), .35)


@katman("bayrak", 22, -23)
def k_bayrak(rng, sure):
    n = ornek(sure)
    g = esinti(n, rng, .15, 1.1)
    tv = Tuval(sure)
    for pan in (-.5, .45):
        t = 0.0
        while t < sure:
            gt = g[min(n - 1, ornek(t))]
            hiz = 2.5 + 9 * gt
            m = ornek(rng.uniform(.015, .04))
            v = suz(rng.normal(size=m) * np.hanning(m), lambda f: bg(f, rng.uniform(500, 1400), .6), dairesel=False, kuyruk=0)[:m]
            if gt > .65 and rng.random() < .25:
                v = _topla(v, tik_olay(rng, .004, 3500) * 2.5)
            tv.ekle(v, t, pan=pan + rng.uniform(-.1, .1), kazanc=gt ** 1.4 * rng.uniform(.6, 1))
            t += 1 / hiz * rng.uniform(.7, 1.3)
    for t in aralikli(rng, sure, 4, 9):
        tv.ekle(tahta(rng, rng.uniform(300, 420), .25, .6), t, pan=rng.uniform(-.6, .6), kazanc=.25)
    hafif, _ = ruzgar_katmani(rng, sure, guc=.5, ot=.3)
    return tv.x + hafif * rms(tv.x) / (rms(hafif) + 1e-9) * .3


@katman("kervan", 30, -22)
def k_kervan(rng, sure):
    tv = Tuval(sure)
    for i in range(4):
        f0 = rng.uniform(430, 780)
        pan = rng.uniform(-.8, .8)
        u = rng.uniform(.15, .6)
        adim_ = rng.uniform(.95, 1.25)
        t = rng.uniform(0, 1)
        while t < sure:
            v = can(rng, f0, 1.6, kucuk=False) * rng.uniform(.5, 1)
            tv.ekle(hava_emilimi(v, u, dairesel=False), t, pan=pan, kazanc=1 - .6 * u)
            if rng.random() < .5:
                tv.ekle(hava_emilimi(v * .4, u, dairesel=False), t + rng.uniform(.12, .2), pan=pan)
            t += adim_ * rng.uniform(.9, 1.1)
    for t in aralikli(rng, sure, .9, 2.5):
        for j in range(rng.integers(3, 9)):
            tv.ekle(can(rng, rng.uniform(2200, 3400), .35) * .25, t + j * rng.uniform(.04, .09), pan=rng.uniform(-.7, .7))
    for t in np.arange(0, sure, .55):
        tv.ekle(hava_emilimi(nal_sesi(rng) * .3, .5, dairesel=False), t + rng.uniform(0, .08), pan=rng.uniform(-.5, .5))
    for t in aralikli(rng, sure, 2.5, 5):
        tv.ekle(gicirti(rng, rng.uniform(.6, 1.1), 35, 80, (210, 520, 900)) * .5, t, pan=.3)
    return yankila(tv.x, ir("dis"), .3)


@katman("koyun_canlari", 28, -25)
def k_koyun_canlari(rng, sure):
    tv = Tuval(sure)
    for i in range(9):
        f0 = rng.uniform(1300, 2600)
        u = rng.uniform(.2, .75)
        pan = rng.uniform(-.9, .9)
        for t in aralikli(rng, sure, 2, 7):
            for j in range(rng.integers(2, 7)):
                tv.ekle(hava_emilimi(can(rng, f0, .5) * rng.uniform(.4, 1), u, dairesel=False), t + j * rng.uniform(.09, .17),
                        pan=pan, kazanc=1 - .6 * u)
    return yankila(tv.x, ir("dis"), .3)


HUSEYNI = [0, 160, 300, 500, 700, 860, 1000, 1200, 1360, 1500]


def derece(tonik: float, d: int) -> float:
    return tonik * 2 ** (HUSEYNI[d - 1] / 1200)


@katman("dugun", DONGULER["dugun"][1], -20)
def k_dugun(rng, sure):
    """Açık havada, yaklaşık 75 metreden kaydedilmiş bir Türk düğünü: davul ve zurna (Yuval, CC0)."""
    return kayit_dongusu("dugun")


KOPUZ_CUMLELERI = {
    1: [(5, 1), (5, 1), (4, 1), (5, 1), (6, 2), (5, 1), (4, 1), (3, 2), (4, 1), (3, 1), (2, 2), (1, 2)],
    2: [(1, 1), (2, 1), (3, 1), (4, 1), (5, 2), (4, 1), (5, 1), (6, 1), (5, 1), (4, 2), (3, 2), (4, 2)],
    3: [(8, 2), (7, 1), (6, 1), (5, 2), (6, 1), (5, 1), (4, 2), (3, 1), (4, 1), (5, 2), (5, 2)],
    4: [(4, 1), (3, 1), (2, 1), (3, 1), (4, 2), (3, 1), (2, 1), (1, 4), (2, 1), (3, 1), (1, 2)],
}


def kopuz_vurusu(rng, f: float, sure: float = 1.4, parlaklik: float = .6) -> np.ndarray:
    return tel(rng, f, sure, parlaklik=parlaklik, sonum=.9958)


@katman("kopuz_ezgi", 32, -21)
def k_kopuz_ezgi(rng, sure):
    tv = Tuval(sure)
    sekizlik = sure / 96
    tonik = 146.83
    t = 0.0
    for c in (1, 2, 3, 4, 1, 4):
        for d, uz in KOPUZ_CUMLELERI[c]:
            f = derece(tonik, d)
            tv.ekle(kopuz_vurusu(rng, f, 1.3), t + rng.uniform(0, .008), pan=-.05, kazanc=rng.uniform(.8, 1))
            if uz >= 2:
                tv.ekle(kopuz_vurusu(rng, f, .9, .45), t + uz * sekizlik / 2, pan=-.05, kazanc=.45)
            t += uz * sekizlik
    for i in range(0, 96, 2):
        tv.ekle(kopuz_vurusu(rng, tonik / 2, 1.6, .35), i * sekizlik + .01, pan=.15, kazanc=.32)
    govde = kopuz_govdesi(tv.x[0] + tv.x[1], dairesel=True)
    return yankila(stereo(govde, 0) + tv.x * .15, ir("oda"), .22)


@katman("ordu", 28, -24)
def k_ordu(rng, sure):
    tv = Tuval(sure)
    for t in aralikli(rng, sure, 2, 5):
        for j in range(rng.integers(2, 5)):
            tv.ekle(metal_kip(rng, rng.uniform(1600, 1850), 1.2, oran=[1, 2.62, 4.18, 5.4], sonum=.9), t + j * .8, pan=-.6, kazanc=.5)
    for t in aralikli(rng, sure, 1, 3):
        tv.ekle(zirh_sesi(rng), t, pan=rng.uniform(-.8, .8), kazanc=.5)
    for t in aralikli(rng, sure, 4, 9):
        tv.ekle(burun_solusu(rng, .6), t, pan=rng.uniform(-.8, .8), kazanc=.5)
    for t in aralikli(rng, sure, 7, 14):
        tv.ekle(bagiris_sesi(rng), t, pan=rng.uniform(-.8, .8), kazanc=.7)
    t = rng.uniform(0, 4)
    while t < sure:
        for j in range(rng.integers(8, 16)):
            tv.ekle(adim(rng, .4, "toprak") * .6, t + j * .5, pan=.4)
            tv.ekle(adim(rng, .4, "toprak") * .5, t + j * .5 + .03, pan=.55)
        t += rng.uniform(9, 14)
    for t in aralikli(rng, sure, 9, 18):
        tv.ekle(kisneme_kaydi(int(rng.integers(2))), t, pan=rng.uniform(-.9, .9), kazanc=.4)
    x = yankila(hava_emilimi(tv.x, .65), ir("avlu"), .5)
    return bogukla(x, 2600)


# ============================================================================ OLAY SESLERİ
# Her olay (rng, varyant) alır; mono ya da stereo döner. Mono olanlar PANLAR sırasına göre yerleştirilir.

PANLAR = [-.45, .35, .1, -.15]


def kumas_sesi(rng) -> np.ndarray:
    sure = rng.uniform(.35, .9)
    n = ornek(sure)
    yog = np.clip(np.sin(np.linspace(0, np.pi, n)) ** .8 + .3 * yavas_egri(n, 6, rng), 0, None)
    x = tanecik_dokusu(rng, sure, yog * 900 + 1, tik_cekirdegi(rng, .004, 2600, .5))
    return x / (np.max(np.abs(x)) + 1e-9) * np.sin(np.linspace(0, np.pi, n)) ** .5


def kepenk_sesi(rng) -> np.ndarray:
    adet = rng.integers(4, 10)
    hiz = rng.uniform(12, 20)
    p = [(j / hiz * rng.uniform(.9, 1.1), tahta(rng, rng.uniform(260, 340), .12, .7) * (1 - j / adet) ** .7) for j in range(adet)]
    return _dizi(p)


def fincan_sesi(rng, cift: bool = False) -> np.ndarray:
    f = rng.uniform(2300, 3300)
    x = kipli(ornek(.5), [f, f * 2.31, f * 3.86, f * 1.42], [.25, .15, .08, .2], [1, .5, .25, .3], rng)
    x += temas(len(x), rng, .002, lambda fr: yg(fr, 2500)) * .5
    if cift:
        x = _dizi([(0, x), (rng.uniform(.12, .25), x * .6)])
    return x


def nal_sesi(rng) -> np.ndarray:
    n = ornek(.3)
    t = zaman(n)
    x = np.sin(2 * np.pi * rng.uniform(90, 135) * t) * np.exp(-t * 38) * 1.3
    x += suz(rng.normal(size=n) * np.exp(-t * 45), lambda f: ag(f, 1600), dairesel=False, kuyruk=0)[:n] * .9
    x += tanecik_dokusu(rng, .3, 700, tik_cekirdegi(rng, .002, 2800, .8)) * np.exp(-t * 25) * .15
    return x * zarf(n, .0006, .28)


def zirh_sesi(rng) -> np.ndarray:
    sure = rng.uniform(.4, .8)
    p = []
    merkez = rng.uniform(.1, sure * .6)
    for _ in range(rng.integers(18, 45)):
        t = abs(rng.normal(merkez, sure / 4))
        f = rng.uniform(2800, 6200)
        p.append((t, metal_kip(rng, f, .1, oran=[1, 1.7, 2.6], parlaklik=.6, sonum=.5) * rng.uniform(.2, 1)))
    x = _dizi(p)
    x += np.pad(gicirti(rng, .3, 40, 70, (300, 800, 1500)) * .2, (0, max(0, len(x) - ornek(.3))))[:len(x)]
    return x


def kosu_sesi(rng) -> np.ndarray:
    adet = rng.integers(7, 12)
    p = [(j * rng.uniform(.15, .19), adim(rng, .7)) for j in range(adet)]
    x = _dizi(p)
    z = zirh_sesi(rng)
    x[:len(z)] += z[:len(x)] * .3
    return pan_egri(x, rng.choice([-1, 1]) * .8, rng.uniform(-.3, .3))


def tekerlek_sesi(rng) -> np.ndarray:
    sure = rng.uniform(3, 4.2)
    n = ornek(sure)
    t = zaman(n)
    gic = gicirti(rng, sure, 30, 60, (220, 540, 960)) * .6
    tur = np.maximum(0, np.sin(2 * np.pi * rng.uniform(1.1, 1.5) * t)) ** 8
    gur = suz(rng.normal(size=n), lambda f: ag(f, 220), dairesel=False, kuyruk=0)[:n] * (.4 + tur)
    tas_ = tanecik_dokusu(rng, sure, 25, tik_cekirdegi(rng, .006, 700, .8)) * .3
    x = (gic + gur / (np.max(np.abs(gur)) + 1e-9) + tas_ / (np.max(np.abs(tas_)) + 1e-9) * .4) * np.sin(np.pi * t / sure) ** 1.5
    return pan_egri(x, rng.choice([-1, 1]) * .9, rng.uniform(-.2, .4))


def gulme(rng) -> np.ndarray:
    adet = rng.integers(4, 8)
    p = []
    f = rng.uniform(140, 230)
    for j in range(adet):
        d = rng.uniform(.09, .14)
        m = ornek(d)
        u = np.linspace(0, 1, m)
        f0 = f * (1.15 - .25 * j / adet) * (1 + .1 * np.sin(np.pi * u))
        A = np.sin(np.pi * u) ** .8
        p.append((j * .19, hayvan_sesi(rng, f0, A, (780, 1250, 2600), B=(150, 200, 300), egim=.9, nefes=.9)))
    return _dizi(p)


@olay("nefes", 3)
def o_nefes(rng, i):
    al = [.8, 1.0, .6][i]
    ver = [1.0, .8, 1.2][i]
    n1, n2 = ornek(al), ornek(ver)
    yol = lambda f: (bg(f, 900, .8) + .7 * bg(f, 1800, 1) + .3 * bg(f, 3500, 1.2)) * yg(f, 250)
    a = suz(rng.normal(size=n1), yol, dairesel=False, kuyruk=0)[:n1] * np.sin(np.linspace(0, np.pi, n1)) ** 1.5 * .7
    v = suz(rng.normal(size=n2), lambda f: yol(f) * ag(f, 2500), dairesel=False, kuyruk=0)[:n2] * np.sin(np.linspace(0, np.pi, n2)) ** 1.2
    return yankila(np.concatenate([a, np.zeros(ornek(.15)), v]), ir("oda"), .08, dairesel=False)


@olay("nal", 3)
def o_nal(rng, i):
    return uzak(stereo(nal_sesi(rng), PANLAR[i] * .5), .1, "dis", .12)


@olay("vurus", 3)
def o_vurus(rng, i):
    x = tahta(rng, rng.uniform(135, 165), .3, .75, oran=[1, 2.1, 3.4, 5.2])
    x += kipli(len(x), [rng.uniform(95, 110)], [.12], [.5], rng)
    return yankila(stereo(x, PANLAR[i] * .3), ir("koridor"), .18, dairesel=False)


@olay("kapi", 3)
def o_kapi(rng, i):
    mandal = metal_kip(rng, rng.uniform(1800, 2400), .25, oran=[1, 2.3, 3.7], sonum=.4) * .6
    gic = gicirti(rng, rng.uniform(.5, .9), rng.uniform(25, 40), rng.uniform(70, 110), (240, 560, 1020))
    vur = tahta(rng, rng.uniform(80, 100), .5, .3) * 1.2
    if i == 0:  # açılış
        p = [(0, mandal), (.12, gic)]
    elif i == 1:  # kapanış
        p = [(0, gic[:ornek(.35)]), (.35, vur), (.42, mandal * .7)]
    else:  # ağır kapı
        p = [(0, mandal), (.1, gicirti(rng, 1.1, 20, 60, (180, 420, 800))), (1.2, vur)]
    return yankila(stereo(_dizi(p), PANLAR[i] * .4), ir("koridor"), .28, dairesel=False)


@olay("metal", 3)
def o_metal(rng, i):
    if i == 0:  # yüzük tahtaya
        x = _topla(metal_kip(rng, rng.uniform(2200, 2600), .9, sonum=.6), tahta(rng, 420, .1, .8) * .3)
        x = _dizi([(0, x), (.09, x * .3)])
    elif i == 1:  # kılıç/kemer tokası
        x = metal_kip(rng, rng.uniform(900, 1100), 1.6, oran=[1, 2.76, 5.4, 8.93], sonum=1)
    else:  # kolye zinciri
        x = zirh_sesi(rng)[:ornek(.6)]
    return yankila(stereo(x, PANLAR[i] * .3), ir("oda"), .15, dairesel=False)


# (kayıt, başlangıç, süre, gürültü örneği başlangıcı, süresi); gürültü örneği tayf çıkarmada kullanılır
KISNEME_KESIMLERI = [("kisneme_b", 1.22, 2.8, 5.0, 4.5), ("kisneme_a", 3.34, 3.56, .3, 2.0)]
HOROZ_KESIMLERI = [("horoz_koy", 1.95, 2.2, 5.0, 4.0), ("horoz_koy", 31.95, 2.2, 36.0, 4.0)]
KOYUN_KESIMLERI = [("koyun", 1.0, 1.7), ("koyun", 5.8, 1.6), ("koyun", 27.1, 3.05)]


def _kayit_olayi(ad: str, bas: float, sure: float, g_bas: float | None = None, g_sure: float = 0, giris: float = .04,
                 cikis: float = .35, asiri: float = 1.3) -> np.ndarray:
    x = kayit.oku(ad, bas, sure)
    if g_bas is not None:
        x = kayit.temizle(x, kayit.oku(ad, g_bas, g_sure), asiri=asiri, taban=.18)
    x = suz(x, lambda f: yg(f, 90, 2), dairesel=False, kuyruk=0)[:, :x.shape[1]]
    return kayit.kenar(x, giris, cikis)


def kisneme_kaydi(i: int) -> np.ndarray:
    return _kayit_olayi(*KISNEME_KESIMLERI[i], giris=.03, cikis=.5)


@olay("kisneme", 2)
def o_kisneme(rng, i):
    return kisneme_kaydi(i)


@olay("kopuz", 3)
def o_kopuz(rng, i):
    tonik = 146.83
    akor = [[1, 5, 8], [1, 4, 8], [2, 5, 9]][i]
    p = [(j * .022, kopuz_vurusu(rng, derece(tonik, d), 1.6)) for j, d in enumerate(akor)]
    x = kopuz_govdesi(_dizi(p))
    return yankila(stereo(x, -.05), ir("oda"), .2, dairesel=False)


@olay("tas", 3)
def o_tas(rng, i):
    x = tahta(rng, rng.uniform(380, 520), .18, .85, oran=[1, 2.6, 4.3])
    x += kipli(len(x), [rng.uniform(2400, 3200), rng.uniform(4200, 5000)], [.04, .025], [.35, .2], rng)
    return yankila(stereo(x, PANLAR[i] * .3), ir("oda"), .12, dairesel=False)


@olay("kagit", 3)
def o_kagit(rng, i):
    sure = rng.uniform(.45, .8)
    n = ornek(sure)
    u = np.linspace(0, 1, n)
    yog = np.sin(np.pi * u ** .7) ** 1.5
    x = tanecik_dokusu(rng, sure, yog * 1600 + 1, tik_cekirdegi(rng, .003, 3800, .6))
    x = x / (np.max(np.abs(x)) + 1e-9)
    hav = suz(rng.normal(size=n), lambda f: bg(f, 1800, .5), dairesel=False, kuyruk=0)[:n] * yog * .25
    return yankila(stereo((x + hav) * np.sin(np.pi * u) ** .3, PANLAR[i] * .4), ir("oda"), .12, dairesel=False)


@olay("ayak", 3)
def o_ayak(rng, i):
    return yankila(stereo(adim(rng, .5 + .15 * i), PANLAR[i] * .4), ir("koridor"), .3, dairesel=False)


@olay("yazi", 1)
def o_yazi(rng, i):
    return stereo(tahta(rng, 470, .045, .9, oran=[1, 1.96, 3.1]) * .8)


def kus_olayi(fn, uzaklik=(.2, .5), ortam="dis", islak=.3):
    def uret(rng, i):
        u = rng.uniform(*uzaklik)
        return uzak(stereo(fn(rng), PANLAR[i] * 1.6), u, ortam, islak)
    return uret


for _ad, _fn, _v, _u, _o, _i in [
    ("kus_serce", serce, 3, (.2, .45), "dis", .25), ("kus_karatavuk", karatavuk, 3, (.25, .5), "dis", .3),
    ("guguk", guguk, 2, (.5, .7), "dis", .4), ("kumru", kumru, 2, (.3, .5), "dis", .3),
    ("karga", karga, 3, (.35, .6), "dis", .35), ("atmaca", atmaca, 2, (.45, .65), "dag", .55),
    ("ishakkusu", ishakkusu, 2, (.35, .55), "dis", .35), ("baykus", baykus, 2, (.45, .65), "dis", .45),
    ("kopek", kopek, 3, (.55, .8), "dis", .45), ("tavuk", tavuk, 2, (.25, .45), "dis", .2),
]:
    OLAYLAR[_ad] = (_v, kus_olayi(_fn, _u, _o, _i))


@olay("horoz", 2)
def o_horoz(rng, i):
    return hava_emilimi(_kayit_olayi(*HOROZ_KESIMLERI[i], giris=.15, cikis=.45), .15, dairesel=False)


@olay("koyun", 3)
def o_koyun(rng, i):
    x = _kayit_olayi(*KOYUN_KESIMLERI[i], giris=.05, cikis=.3)
    return uzak(x, .2, "dis", .15)


@olay("kirlangic", 3)
def o_kirlangic(rng, i):
    x = kirlangic(rng)
    a, b = (-.9, .7) if i % 2 == 0 else (.8, -.6)
    return uzak(pan_egri(x, a, b), .35, "avlu", .3)


@olay("ari", 2)
def o_ari(rng, i):
    x = ari_vizilti(rng, rng.uniform(1.6, 2.6))
    return pan_egri(x, -.9 if i == 0 else .9, .9 if i == 0 else -.9)


@olay("at_horlama", 3)
def o_at_horlama(rng, i):
    return uzak(stereo(burun_solusu(rng, rng.uniform(.5, .9)), PANLAR[i]), .15, "dis", .15)


@olay("at_eseleme", 2)
def o_at_eseleme(rng, i):
    p = []
    for j in range(rng.integers(2, 4)):
        sure = rng.uniform(.15, .25)
        n = ornek(sure)
        x = tanecik_dokusu(rng, sure, 1400, tik_cekirdegi(rng, .004, 1800, .7)) * np.sin(np.linspace(0, np.pi, n))
        p.append((j * .45, x / (np.max(np.abs(x)) + 1e-9) * .5 + np.pad(nal_sesi(rng), (0, max(0, n - ornek(.3))))[:n] * .6))
    return uzak(stereo(_dizi(p), PANLAR[i]), .15, "dis", .15)


@olay("adim_tas", 3)
def o_adim_tas(rng, i):
    adet = rng.integers(3, 7)
    ara = rng.uniform(.48, .62)
    x = _dizi([(j * ara * rng.uniform(.96, 1.04), adim(rng, .5)) for j in range(adet)])
    a = rng.choice([-1, 1]) * .8
    return yankila(pan_egri(x, a, -a * rng.uniform(.2, .8)), ir("koridor"), .4, dairesel=False)


@olay("kosu", 2)
def o_kosu(rng, i):
    return yankila(kosu_sesi(rng), ir("avlu"), .3, dairesel=False)


@olay("oksuruk", 3)
def o_oksuruk(rng, i):
    p = []
    for j in range(rng.integers(1, 4) if i < 2 else 1):
        d = rng.uniform(.14, .24)
        n = ornek(d)
        u = np.linspace(0, 1, n)
        A = np.exp(-u * 5) * np.clip(u / .05, 0, 1)
        x = suz(rng.normal(size=n), lambda f: bg(f, 700, .8) + .6 * bg(f, 1700, 1) + .3 * bg(f, 2800, 1.2),
                dairesel=False, kuyruk=0)[:n] * A
        x += .35 * hayvan_sesi(rng, np.full(n, rng.uniform(110, 150)) * (1 - .2 * u), A, (650, 1300, 2500), egim=.8, kaba=.8, nefes=0)
        p.append((j * rng.uniform(.28, .4), x))
    if i == 2:  # boğaz temizleme
        n = ornek(.45)
        u = np.linspace(0, 1, n)
        x = hayvan_sesi(rng, np.full(n, 105.0) * (1 + .1 * np.sin(np.pi * u)), np.sin(np.pi * u) ** .6, (500, 1200, 2400), egim=1, kaba=2, nefes=.8)
        p = [(0, x)]
    return uzak(stereo(_dizi(p), PANLAR[i]), .35, "salon", .4)


@olay("kumas", 3)
def o_kumas(rng, i):
    return yankila(stereo(kumas_sesi(rng), PANLAR[i] * .6), ir("oda"), .1, dairesel=False)


@olay("kapi_uzak", 2)
def o_kapi_uzak(rng, i):
    x = _dizi([(0, metal_kip(rng, 2000, .2, sonum=.4) * .4), (.3, tahta(rng, 85, .5, .3))])
    return uzak(stereo(x, PANLAR[i] * 1.5), .5, "koridor", .6)


@olay("tahta_gicirti", 3)
def o_tahta_gicirti(rng, i):
    x = gicirti(rng, rng.uniform(.4, 1.1), rng.uniform(30, 60), rng.uniform(80, 160), (rng.uniform(200, 300), rng.uniform(500, 700), rng.uniform(1000, 1300)))
    return yankila(stereo(x, PANLAR[i] * 1.2), ir("oda"), .2, dairesel=False)


@olay("kepenk", 2)
def o_kepenk(rng, i):
    return yankila(stereo(kepenk_sesi(rng), PANLAR[i] * 1.5), ir("oda"), .2, dairesel=False)


@olay("kalem", 3)
def o_kalem(rng, i):
    p, t = [], 0.0
    for _ in range(rng.integers(3, 7)):
        d = rng.uniform(.1, .35)
        n = ornek(d)
        yog = np.sin(np.linspace(0, np.pi, n)) ** .6
        x = tanecik_dokusu(rng, d, yog * rng.uniform(600, 1300) + 1, tik_cekirdegi(rng, .002, 4600, .7))
        p.append((t, x / (np.max(np.abs(x)) + 1e-9) * rng.uniform(.6, 1)))
        t += d + rng.uniform(.04, .2)
    return yankila(stereo(_dizi(p), PANLAR[i] * .3), ir("oda"), .1, dairesel=False)


@olay("kandil_cit", 2)
def o_kandil_cit(rng, i):
    p = [(rng.uniform(0, .2), np.diff(rng.normal(size=ornek(.003)) * np.exp(-np.linspace(0, 6, ornek(.003))), prepend=0))
         for _ in range(rng.integers(2, 6))]
    n = ornek(.35)
    alev = suz(rng.normal(size=n), lambda f: bg(f, 500, .6), dairesel=False, kuyruk=0)[:n] * np.sin(np.linspace(0, np.pi, n)) * .15
    p.append((0, alev))
    return yankila(stereo(_dizi(p), PANLAR[i] * .4), ir("oda"), .1, dairesel=False)


@olay("odun_cat", 3)
def o_odun_cat(rng, i):
    m = ornek(.06)
    govde = kipli(m, [rng.uniform(500, 1200), rng.uniform(1800, 3000)], [.04, .025], [1, .5], rng)
    p = [(0, govde + rng.normal(size=m) * np.exp(-np.linspace(0, 12, m)) * 1.5)]
    for _ in range(rng.integers(4, 12)):
        mm = ornek(rng.uniform(.001, .004))
        p.append((rng.uniform(.02, .5), np.diff(rng.normal(size=mm) * np.exp(-np.linspace(0, 6, mm)), prepend=0) * rng.uniform(.2, .7)))
    if i == 2:  # odunun oturması
        n = ornek(.4)
        p.append((.15, suz(rng.normal(size=n) * np.exp(-np.linspace(0, 5, n)), lambda f: ag(f, 500), dairesel=False, kuyruk=0)[:n] * .8))
    return yankila(stereo(_dizi(p), PANLAR[i] * .4), ir("oda"), .15, dairesel=False)


@olay("fincan", 3)
def o_fincan(rng, i):
    return yankila(stereo(fincan_sesi(rng, i == 1), PANLAR[i] * .5), ir("oda"), .15, dairesel=False)


@olay("kase", 2)
def o_kase(rng, i):
    x = tahta(rng, rng.uniform(180, 230), .3, .5) + kipli(ornek(.3), [rng.uniform(1100, 1500), rng.uniform(2600, 3100)], [.12, .08], [.4, .2], rng)
    return yankila(stereo(x, PANLAR[i] * .4), ir("oda"), .15, dairesel=False)


@olay("su_dok", 2)
def o_su_dok(rng, i):
    sure = rng.uniform(1.2, 1.8)
    n = ornek(sure)
    x = np.zeros(n)
    for t in poisson(rng, sure * .9, 220):
        u = t / sure
        b = kabarcik(rng, rng.uniform(500, 900) * (1 + 1.6 * u), rng.uniform(.3, 1))
        i0 = ornek(t)
        x[i0:i0 + len(b)] += b[:n - i0]
    akis = suz(rng.normal(size=n), lambda f: bg(f, 1500, .7), dairesel=False, kuyruk=0)[:n] * .25
    x = (x / (np.max(np.abs(x)) + 1e-9) + akis) * yumusak_pencere_(n, .08, .2)
    return yankila(stereo(x, PANLAR[i] * .3), ir("oda"), .15, dairesel=False)


def yumusak_pencere_(n, a, b):
    from dsp import yumusak_pencere
    return yumusak_pencere(n, a, b)


@olay("muhur", 2)
def o_muhur(rng, i):
    x = tahta(rng, rng.uniform(110, 140), .35, .4) * 1.2
    n = ornek(.12)
    kagit = suz(rng.normal(size=n) * np.exp(-np.linspace(0, 8, n)), lambda f: bg(f, 2500, .6), dairesel=False, kuyruk=0)[:n]
    x[:n] += kagit * .4
    return yankila(stereo(x, PANLAR[i] * .3), ir("oda"), .15, dairesel=False)


@olay("zirh", 3)
def o_zirh(rng, i):
    return yankila(stereo(zirh_sesi(rng), PANLAR[i] * 1.4), ir("avlu"), .15, dairesel=False)


@olay("kilic_kin", 2)
def o_kilic_kin(rng, i):
    sure = rng.uniform(.5, .7)
    n = ornek(sure)
    u = np.linspace(0, 1, n)
    surtme = rng.normal(size=n) * np.sin(np.pi * u) ** .5
    ir_ = metal_kip(rng, rng.uniform(1300, 1700), .3, oran=[1, 2.1, 3.3, 4.7, 6.2], sonum=.3)
    x = evrisim(surtme, ir_, dairesel=False)[:n]
    x = x / (np.max(np.abs(x)) + 1e-9) * .6
    son = metal_kip(rng, rng.uniform(1300, 1700), 1.2, oran=[1, 2.1, 3.3, 4.7, 6.2], sonum=.8)
    return yankila(stereo(_dizi([(0, x), (sure * .95, son * .7)]), PANLAR[i]), ir("avlu"), .2, dairesel=False)


@olay("zincir", 2)
def o_zincir(rng, i):
    p = [(abs(rng.normal(.4, .25)), metal_kip(rng, rng.uniform(1300, 2600), .2, oran=[1, 1.8, 2.9], sonum=.4) * rng.uniform(.3, 1))
         for _ in range(rng.integers(15, 30))]
    p.append((1.0, tahta(rng, 70, .6, .3) * 1.3))
    return uzak(stereo(_dizi(p), PANLAR[i]), .25, "avlu", .3)


@olay("tekerlek", 2)
def o_tekerlek(rng, i):
    return uzak(tekerlek_sesi(rng), .2, "dis", .2)


@olay("can_tek", 3)
def o_can_tek(rng, i):
    f0 = rng.uniform(560, 820)
    x = _dizi([(0, can(rng, f0, 1.8, kucuk=False)), (rng.uniform(.25, .4), can(rng, f0, 1.6, kucuk=False) * .55)])
    return uzak(stereo(x, PANLAR[i] * 1.5), .35, "dis", .3)


@olay("cekic", 3)
def o_cekic(rng, i):
    p = []
    t = 0.0
    for _ in range(rng.integers(2, 5)):
        v = metal_kip(rng, rng.uniform(1600, 1900), 1.4, oran=[1, 2.62, 4.18, 5.4, 6.9], parlaklik=.7, sonum=1)
        p += [(t, v), (t + .1, v * .3)]
        t += rng.uniform(.6, .85)
    return uzak(stereo(_dizi(p), PANLAR[i] * 1.5), .35, "dis", .3)


@olay("koruk", 2)
def o_koruk(rng, i):
    p = []
    for j in range(rng.integers(2, 4)):
        n = ornek(.55)
        x = suz(rng.normal(size=n), lambda f: ag(f, 900) * yg(f, 80), dairesel=False, kuyruk=0)[:n] * np.sin(np.linspace(0, np.pi, n)) ** 1.5
        p.append((j * .8, x))
        p.append((j * .8 + .5, gicirti(rng, .25, 30, 50, (200, 450, 900)) * .3))
    return uzak(stereo(_dizi(p), PANLAR[i] * 1.5), .35, "dis", .25)


@olay("terazi", 2)
def o_terazi(rng, i):
    p = [(0, metal_kip(rng, rng.uniform(1700, 2100), .8, sonum=.7))]
    for j in range(rng.integers(3, 7)):
        p.append((.2 + j * rng.uniform(.05, .12), metal_kip(rng, rng.uniform(3500, 5200), .25, oran=[1, 2.4, 3.9], sonum=.4) * rng.uniform(.3, .7)))
    return uzak(stereo(_dizi(p), PANLAR[i] * 1.5), .25, "dis", .2)


@olay("alkis", 2)
def o_alkis(rng, i):
    sure = rng.uniform(2.2, 3.2)
    tv = Tuval(sure + .5, dairesel=False)
    for k in range(24):
        pan = rng.uniform(-.9, .9)
        hiz = rng.uniform(4.5, 7)
        bas = rng.uniform(0, .4)
        t = bas
        son = sure * rng.uniform(.6, 1)
        while t < son:
            tv.ekle(alkis_tek(rng), t, pan=pan, kazanc=rng.uniform(.4, 1) * np.sin(np.pi * min(1, t / son)) ** .3)
            t += 1 / hiz * rng.uniform(.9, 1.1)
    return yankila(tv.x, ir("dis"), .25, dairesel=False)


@olay("davul_tek", 2)
def o_davul_tek(rng, i):
    p = [(j * rng.uniform(.38, .46), davul_tokmak(rng)) for j in range(rng.integers(3, 7))]
    return uzak(stereo(_dizi(p), PANLAR[i] * 1.5), .55, "avlu", .5)


@olay("bagiris", 3)
def o_bagiris(rng, i):
    return uzak(stereo(bagiris_sesi(rng, i == 2), PANLAR[i] * 1.6), rng.uniform(.4, .6), "avlu", .5)


@olay("kilic_carpisma", 3)
def o_kilic_carpisma(rng, i):
    p, t = [], 0.0
    for _ in range(rng.integers(2, 5)):
        v = metal_kip(rng, rng.uniform(1100, 1600), .9, oran=[1, 2.1, 3.3, 4.7, 6.2, 7.9], parlaklik=.9, sonum=.7)
        p.append((t, v + temas(len(v), rng, .004, lambda f: yg(f, 1500)) * .8))
        t += rng.uniform(.2, .55)
    return uzak(stereo(_dizi(p), PANLAR[i] * 1.5), .5, "avlu", .5)


# ============================================================================ üretim, kodlama, rapor

def ogg_yaz(x: np.ndarray, yol: Path, kalite: float, cikis_sr: int = SR):
    yol.parent.mkdir(parents=True, exist_ok=True)
    veri = np.ascontiguousarray(stereo(x).T.astype("<f4")).tobytes()
    subprocess.run(["ffmpeg", "-loglevel", "error", "-y", "-f", "f32le", "-ar", str(SR), "-ac", "2", "-i", "-",
                    "-ar", str(cikis_sr), "-c:a", "libvorbis", "-q:a", str(kalite), str(yol)], input=veri, check=True)


def mp3_yaz(x: np.ndarray, yol: Path):
    yol.parent.mkdir(parents=True, exist_ok=True)
    veri = np.ascontiguousarray(stereo(x).T.astype("<f4")).tobytes()
    subprocess.run(["ffmpeg", "-loglevel", "error", "-y", "-f", "f32le", "-ar", str(SR), "-ac", "2", "-i", "-",
                    "-c:a", "libmp3lame", "-b:a", "128k", str(yol)], input=veri, check=True)


def olcum(x: np.ndarray, dongu: bool) -> dict:
    x = stereo(x)
    sonuc = {"sure": round(x.shape[1] / SR, 3), "tepe_db": round(20 * np.log10(np.max(np.abs(x)) + 1e-12), 2),
             "rms_db": round(20 * np.log10(rms(x)), 2)}
    if dongu:
        fark = np.abs(np.diff(x, axis=1))
        sonuc["dikis"] = round(float(np.max(np.abs(x[:, 0] - x[:, -1])) / (np.percentile(fark, 99.5) + 1e-9)), 3)
    return sonuc


def katman_uret(ad: str) -> tuple[np.ndarray, dict]:
    sure, hedef, fn = KATMANLAR[ad]
    x = stereo(fn(tohum(ad), sure))
    n = ornek(sure)
    x = x[:, :n]
    x = x - x.mean(axis=1, keepdims=True)
    x = yumusak_sinir(rms_ayarla(x, hedef), .85)
    return x, olcum(x, True)


def olay_uret(ad: str, i: int) -> tuple[np.ndarray, dict]:
    _, fn = OLAYLAR[ad]
    x = stereo(fn(tohum(ad, i + 1), i))
    x = sessizligi_kirp(tepe_ayarla(x - x.mean(axis=1, keepdims=True), -1.5), -60)
    return x, olcum(x, False)


def onizleme_uret(tarifler: dict, katmanlar: dict[str, np.ndarray], olay_sesleri: dict[str, list[np.ndarray]]):
    """Her dekor için 20 saniyelik dinleme karışımı (gün ve gerekiyorsa gece)."""
    sure = 20.0
    n = ornek(sure)
    for dekor, tarif in tarifler["ortamlar"].items():
        vakitler = sorted({v for k in tarif.get("katmanlar", []) + tarif.get("olaylar", []) for v in k.get("vakit", [])})
        for vakit in (["gun", "gece"] if vakitler else [tarif.get("varsayilan_vakit", "gun")]):
            rng = tohum(f"onizleme_{dekor}_{vakit}")
            out = np.zeros((2, n))
            for k in tarif.get("katmanlar", []):
                if k.get("vakit") and vakit not in k["vakit"]:
                    continue
                kat = katmanlar[k["ad"]]
                bas = rng.integers(kat.shape[1])
                idx = (bas + np.arange(n)) % kat.shape[1]
                out += kat[:, idx] * db(k["db"])
            for o in tarif.get("olaylar", []):
                if o.get("vakit") and vakit not in o["vakit"]:
                    continue
                a, b = o["aralik"]
                t = rng.uniform(.3 * a, b)
                while t < sure - .5:
                    v = olay_sesleri[o["ad"]][rng.integers(len(olay_sesleri[o["ad"]]))]
                    i0 = ornek(t)
                    m = min(v.shape[1], n - i0)
                    out[:, i0:i0 + m] += v[:, :m] * db(o["db"] + rng.uniform(-3, 1))
                    t += rng.uniform(a, b)
            out *= np.minimum(1, np.minimum(np.arange(n) / ornek(.8), (n - np.arange(n)) / ornek(1.2)))
            ad = f"{dekor}_{vakit}" if vakitler else dekor
            mp3_yaz(yumusak_sinir(out * db(8), .9), ONIZLEME / f"{ad}.mp3")


def mevcut_oku(yol: Path) -> np.ndarray:
    veri = subprocess.run(["ffmpeg", "-loglevel", "error", "-i", str(yol), "-f", "f32le", "-ac", "2", "-ar", str(SR), "-"],
                          capture_output=True, check=True).stdout
    return np.frombuffer(veri, "<f4").reshape(-1, 2).T.astype(float)


def kayit_eksik(ad: str) -> list[str]:
    return [k for k in KAYIT_GEREKEN.get(ad, []) if not kayit.var_mi(k)]


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--yalniz", default="")
    ap.add_argument("--onizleme", action="store_true")
    ap.add_argument("--kalite", type=float, default=1.5)
    ap.add_argument("--olay-kalite", type=float, default=3)
    a = ap.parse_args()
    secili = set(filter(None, a.yalniz.split(",")))
    rapor = json.loads(RAPOR.read_text()) if RAPOR.exists() else {"katmanlar": {}, "olaylar": {}}
    rapor["ornekleme"] = SR
    katman_veri: dict[str, np.ndarray] = {}
    olay_veri: dict[str, list[np.ndarray]] = {}
    for ad in KATMANLAR:
        if secili and ad not in secili and not a.onizleme:
            continue
        if eksik := kayit_eksik(ad):  # ham kayıt indirilmemişse depodaki dosya korunur
            print(f"katman {ad:18s} atlandı: {', '.join(eksik)} kaydı {kayit.KLASOR} içinde yok", flush=True)
            katman_veri[ad] = mevcut_oku(HEDEF / "katman" / f"{ad}.ogg")
            continue
        bas = time.time()
        x, olc = katman_uret(ad)
        katman_veri[ad] = x
        if not secili or ad in secili:
            ogg_yaz(x, HEDEF / "katman" / f"{ad}.ogg", a.kalite, 22050 if ad in BOGUK_KATMANLAR else SR)
            olc["boyut_kb"] = round((HEDEF / "katman" / f"{ad}.ogg").stat().st_size / 1024, 1)
            rapor["katmanlar"][ad] = olc
            print(f"katman {ad:18s} {olc['sure']:5.1f} sn  tepe {olc['tepe_db']:6.1f}  rms {olc['rms_db']:6.1f}  "
                  f"dikiş {olc['dikis']:5.2f}  {olc['boyut_kb']:6.0f} KB  ({time.time() - bas:.1f} sn)", flush=True)
    for ad, (adet, _) in OLAYLAR.items():
        if secili and ad not in secili and not a.onizleme:
            continue
        if eksik := kayit_eksik(ad):
            print(f"olay   {ad:18s} atlandı: {', '.join(eksik)} kaydı {kayit.KLASOR} içinde yok", flush=True)
            olay_veri[ad] = [mevcut_oku(HEDEF / "olay" / f"{ad}_{i + 1}.ogg") for i in range(adet)]
            continue
        olay_veri[ad] = []
        for i in range(adet):
            x, olc = olay_uret(ad, i)
            olay_veri[ad].append(x)
            if not secili or ad in secili:
                ogg_yaz(x, HEDEF / "olay" / f"{ad}_{i + 1}.ogg", a.olay_kalite)
                rapor["olaylar"][f"{ad}_{i + 1}"] = olc
        if not secili or ad in secili:
            print(f"olay   {ad:18s} x{adet}  {rapor['olaylar'][f'{ad}_1']['sure']:.2f} sn", flush=True)
    rapor["katmanlar"] = dict(sorted(rapor["katmanlar"].items()))
    rapor["olaylar"] = dict(sorted(rapor["olaylar"].items()))
    RAPOR.write_text(json.dumps(rapor, indent=2, ensure_ascii=False) + "\n")
    if a.onizleme:
        onizleme_uret(json.loads(VERI.read_text()), katman_veri, olay_veri)
        print("önizlemeler:", ONIZLEME)


if __name__ == "__main__":
    main()

_ = (tepe, fisildayan, faz, poisson_yogunluk, evrisim, bantlar)
