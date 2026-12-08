"""BUYRUK müziğinin kodla üretilen parçaları (K01–K08). Ayrıntı: docs/muzik_plani.md.

Çıktı: game/Assets/muzik/kod/*.ogg. Rapor: araclar/ses/muzik_raporu.json.
Dinleme dosyası: araclar/ses/onizleme/muzik_kod.mp3 (--onizleme). Döngüler önizlemede dikişi duyulsun diye
bir turdan uzun çalar.

Kullanım (Game kökünden; numpy ve ffmpeg gerekir):
    ../AI/.venv/bin/python araclar/ses/muzik_uret.py [--yalniz ad1,ad2] [--onizleme]

Telefon hoparlörü 100 Hz altını pek vermez. Bu yüzden vuruşların ve kalp atışının alt sesinin yanında 100–200 Hz
gövdesi ve hafif doyurma (harmonik) da var.
"""
from __future__ import annotations

import argparse
import json
import re
import subprocess
import sys
import zlib
from pathlib import Path

import numpy as np

sys.path.insert(0, str(Path(__file__).parent))
from dsp import (SR, Tuval, ag, bg, faz, gurultu, ornek, periyodik_frekans, rms_ayarla, sessizligi_kirp,  # noqa: E402
                 stereo, suz, tepe_ayarla, yanki_ir, yankila, yavas_egri, yg, yumusak_pencere, yumusak_sinir, zaman,
                 zarf)
from kaynaklar import kopuz_govdesi, metal_kip, tahta, tel, temas  # noqa: E402
from ortam_sesleri_uret import HUSEYNI, mp3_yaz, ogg_yaz, olcum  # noqa: E402

KOK = Path(__file__).resolve().parents[2]
HEDEF = KOK / "game/Assets/muzik/kod"
RAPOR = Path(__file__).parent / "muzik_raporu.json"
ONIZLEME = Path(__file__).parent / "onizleme"

# ad -> (döngü süresi ya da None, hedef dB, üretici). Döngüde hedef RMS, tek seferlik parçada tepe düzeyidir.
PARCALAR: dict[str, tuple[float | None, float, callable]] = {}


def parca(ad: str, dongu: float | None = None, hedef: float = -1.0):
    def kayit(fn):
        PARCALAR[ad] = (dongu, hedef, fn)
        return fn
    return kayit


def tohum(ad: str, ek: int = 0) -> np.random.Generator:
    return np.random.default_rng(zlib.crc32(("muzik_" + ad).encode()) + ek * 7919)


_IR: dict[str, np.ndarray] = {}
IR_AYAR = {
    "sinema": dict(rt60=4.2, erken=6, oda=.06, parlaklik=.75, on_gecikme=.025),
    "oda": dict(rt60=.5, erken=10, oda=.012),
    "avlu": dict(rt60=1.1, erken=8, oda=.035, parlaklik=.9),
}


def hol(ad: str) -> np.ndarray:
    if ad not in _IR:
        _IR[ad] = yanki_ir(tohum("ir_" + ad), **IR_AYAR[ad])
    return _IR[ad]


def midi(m: float) -> float:
    return 440 * 2 ** ((m - 69) / 12)


D1, D2, D3 = midi(26), midi(38), midi(50)


def derece(d: int, sapma: float = 0.0, tonik: float = D3) -> float:
    """Kopuzun Hüseyni perdeleri: 1 dügâh (Re), 5 hüseyni (La), 8 bir oktav üst."""
    return tonik * 2 ** ((HUSEYNI[d - 1] + sapma) / 1200)


def _koy(buf: np.ndarray, x: np.ndarray, t: float, k: float = 1.0):
    """Tek kanallı tamponun t saniyesine x'i ekler; taşan kısım kesilir."""
    i = int(round(t * SR))
    if i >= len(buf) or i < 0:
        return
    m = min(len(x), len(buf) - i)
    buf[i:i + m] += x[:m] * k


# ============================================================================ çalgılar

_TABLO: dict[tuple[str, int], np.ndarray] = {}


def _tablo(bicim: str, kmax: int) -> np.ndarray:
    anahtar = (bicim, kmax)
    if anahtar not in _TABLO:
        m = 2048
        th = np.arange(m) / m * 2 * np.pi
        k = np.arange(1, kmax + 1)
        if bicim == "kare":
            a = np.where(k % 2 == 1, 1 / k, 0)
        elif bicim == "ucgen":
            a = np.where(k % 2 == 1, (-1.0) ** ((k - 1) // 2) / k ** 2, 0)
        else:
            a = 1 / k
        t = np.sin(np.outer(th, k)) @ a
        t /= np.max(np.abs(t))
        _TABLO[anahtar] = np.append(t, t[0])
    return _TABLO[anahtar]


def osilator(f, n: int, bicim: str = "testere", ust: float = 7000, baslangic: float = 0.0) -> np.ndarray:
    """Bant sınırlı tablo osilatörü. f sabit ya da örnek başına frekans eğrisi."""
    fmax = f if np.isscalar(f) else float(np.max(f))
    tablo = _tablo(bicim, max(1, int(min(ust, SR * .45) / fmax)))
    m = len(tablo) - 1
    p = (baslangic + (f * np.arange(n) / SR if np.isscalar(f) else np.cumsum(f) / SR)) % 1
    i = p * m
    i0 = i.astype(int)
    fr = i - i0
    return tablo[i0] * (1 - fr) + tablo[i0 + 1] * fr


def pad(rng, notalar, sure: float, kesim: float = 1400, ses: int = 5, ayrilik: float = 9, bicim: str = "testere",
        dongu: bool = False, sinus: float = .35, hareket: float = 0.0, hiz: float = .05) -> np.ndarray:
    """Ayrık akortlu testere sesleri ve altlarında sinüs: synth pad. hareket: kesimin yavaşça açılıp kapanması."""
    n = ornek(sure)
    ham = np.zeros((2, n))
    for f in notalar:
        for v in range(ses):
            oran = (v - (ses - 1) / 2) / max(1, (ses - 1) / 2)
            fv = f * 2 ** ((ayrilik * oran + rng.normal(0, .8)) / 1200)
            if dongu:
                fv = periyodik_frekans(fv, n)
            ham += stereo(osilator(fv, n, bicim, baslangic=rng.uniform()), oran * .75) / ses
        fs = periyodik_frekans(f, n) if dongu else f
        ham += stereo(np.sin(faz(fs, n) + rng.uniform(0, 2 * np.pi))) * sinus
    koyu = suz(ham, lambda fr: ag(fr, kesim * .6, 3) * yg(fr, 35, 2), dairesel=dongu, kuyruk=0)[:, :n]
    if hareket <= 0:
        return koyu
    acik = suz(ham, lambda fr: ag(fr, kesim * 1.6, 3) * yg(fr, 35, 2), dairesel=dongu, kuyruk=0)[:, :n]
    w = (.5 + .5 * yavas_egri(n, hiz, rng)) * hareket
    return koyu + (acik - koyu) * w


def boom(rng, sure: float = 4.0, f0: float = 62, f1: float = 34, guc: float = 1.0) -> np.ndarray:
    """Sinematik vuruş: inen alt ses, 110 Hz gövde, boğuk darbe. Doyurma telefonda duyulsun diye harmonik ekler."""
    n = ornek(sure)
    t = zaman(n)
    x = np.sin(faz(f1 + (f0 - f1) * np.exp(-t * 6))) * np.exp(-t * 1.5)
    x += np.sin(faz(105 * (1 + .9 * np.exp(-t * 35)))) * np.exp(-t * 9) * .6
    x += suz(rng.normal(size=n) * np.exp(-t * 28), lambda fr: ag(fr, 1100), dairesel=False, kuyruk=0)[:n] * .55
    return np.tanh(x * 1.8) / np.tanh(1.8) * guc * zarf(n, .003, 1e3)


def braam(rng, notalar, sure: float, parlaklik: float = 2000, surus: float = 1.6) -> np.ndarray:
    """Bakır benzeri kalın synth vuruşu: süzgeç hızla açılır, yavaşça kapanır."""
    n = ornek(sure)
    t = zaman(n)
    ham = np.zeros((2, n))
    for f in notalar:
        for v, c in enumerate((-11, 0, 11)):
            ham += stereo(osilator(f * 2 ** ((c + rng.normal(0, 1.5)) / 1200), n, baslangic=rng.uniform()),
                          (v - 1) * .5) / 3
    koyu = suz(ham, lambda fr: ag(fr, 220, 2) * yg(fr, 30, 2), dairesel=False, kuyruk=0)[:, :n]
    acik = suz(ham, lambda fr: ag(fr, parlaklik, 2) * yg(fr, 30, 2), dairesel=False, kuyruk=0)[:, :n]
    e = np.clip(t / .07, 0, 1) * np.exp(-t * 1.4)
    y = (koyu + (acik - koyu) * e) * zarf(n, .02, sure * .85)
    return np.tanh(y * surus) / np.tanh(surus)


def yukselis(rng, sure: float, f0: float = 300, f1: float = 3000) -> np.ndarray:
    """Gürültüden süzgeci yukarı kayan, sesi giderek artan yükseliş."""
    n = ornek(sure)
    t = zaman(n)
    g = rng.normal(size=n)
    merkez = np.geomspace(f0, f1, 7)
    bant = np.stack([suz(g, lambda fr, c=c: bg(fr, c, 2.5), dairesel=False, kuyruk=0)[:n] for c in merkez])
    yer = (t / sure) ** 1.4 * (len(merkez) - 1)
    i0 = np.minimum(yer.astype(int), len(merkez) - 2)
    fr = yer - i0
    y = bant[i0, np.arange(n)] * (1 - fr) + bant[i0 + 1, np.arange(n)] * fr
    y += np.sin(faz(f0 * .5 * (f1 / f0) ** (t / sure))) * .15
    return y * (t / sure) ** 2.2


def kopuz_notasi(rng, f: float, uzunluk: float, guc: float = 1.0, tremolo: float = 0.0, parlaklik: float = .6) -> np.ndarray:
    """Tek tezene ya da uzun notada tremolo (aşağı-yukarı tezene)."""
    if tremolo <= 0:
        return tel(rng, f, max(uzunluk, 1.0) + .9, parlaklik, sonum=.9958) * guc
    buf = np.zeros(ornek(uzunluk + 1.6))
    adet = max(2, int(uzunluk * tremolo))
    for j in range(adet):
        k = (1 if j % 2 == 0 else .72) * (1 - .45 * j / adet) * rng.uniform(.9, 1.05)
        _koy(buf, tel(rng, f, 1.0, parlaklik * (1 if j % 2 == 0 else .85), sonum=.9958), j / tremolo
             + rng.uniform(0, .006), k * guc)
    return buf


def kopuz_cumlesi(rng, notalar, sekizlik: float = .22, sapma: float = 0.0, dem: bool = True,
                  yavaslama: float = .25) -> np.ndarray:
    """notalar: (derece, sekizlik sayısı[, "t"]). "t" uzun notayı tremoloyla çalar. Tek kanallı, gövdesiz."""
    toplam = sum(n[1] for n in notalar) * sekizlik * (1 + yavaslama) + 3
    buf = np.zeros(ornek(toplam))
    t = 0.0
    for i, (d, uz, *ek) in enumerate(notalar):
        f = derece(d, rng.normal(0, sapma) if sapma else 0.0)
        son_kisim = i / max(1, len(notalar) - 1)
        adim = uz * sekizlik * (1 + yavaslama * son_kisim ** 2) * rng.uniform(.96, 1.05)
        if ek and ek[0] == "t":
            _koy(buf, kopuz_notasi(rng, f, adim + .3, 1.0, rng.uniform(12, 14)), t)
        else:
            _koy(buf, kopuz_notasi(rng, f, adim, rng.uniform(.85, 1.0)), t + rng.uniform(0, .008))
        if dem and (i == 0 or uz >= 2):
            _koy(buf, kopuz_notasi(rng, D3 / 2, 1.4, .3, parlaklik=.35), t + .01)
        t += adim
    return buf


def kopuzla(x: np.ndarray, pan: float = -.05, yer: str = "oda", islak: float = .25, sinema: float = .12) -> np.ndarray:
    """Kopuz gövdesi, yerleştirme ve yankı."""
    g = stereo(kopuz_govdesi(x), pan)
    y = yankila(g, hol(yer), islak, dairesel=False)
    if sinema:
        s = yankila(g, hol("sinema"), sinema, kuru=0, dairesel=False)
        y = np.pad(y, ((0, 0), (0, max(0, s.shape[1] - y.shape[1]))))
        y[:, :s.shape[1]] += s
    return y


def kalp(rng, guc: float = 1.0) -> np.ndarray:
    """Tek kalp vuruşu: alt ses, 95 Hz gövde ve boğuk tokmak."""
    n = ornek(.6)
    t = zaman(n)
    x = np.sin(faz(40 + 32 * np.exp(-t * 26))) * np.exp(-t * 9)
    x += np.sin(faz(95 * (1 + .5 * np.exp(-t * 40)))) * np.exp(-t * 16) * .55
    x += suz(rng.normal(size=n) * np.exp(-t * 70), lambda fr: ag(fr, 320), dairesel=False, kuyruk=0)[:n] * .8
    return np.tanh(x * 1.7) / np.tanh(1.7) * guc * zarf(n, .003, 1e3)


def savas_davulu(rng, guc: float = 1.0) -> np.ndarray:
    """Büyük davul: derin gövde, deri ve tokmak çıtırtısı, uzun alt ses."""
    n = ornek(2.2)
    t = zaman(n)
    f = rng.uniform(52, 58) * (1 + .7 * np.exp(-t * 18))
    x = np.sin(faz(f)) * np.exp(-t * 2.8)
    x += np.sin(faz(f * 2.3)) * np.exp(-t * 9) * .35
    x += suz(rng.normal(size=n) * np.exp(-t * 30), lambda fr: ag(fr, 700), dairesel=False, kuyruk=0)[:n] * .6
    x += temas(n, rng, .004, lambda fr: bg(fr, 1800, .8)) * .35
    return np.tanh(x * 1.5) / np.tanh(1.5) * guc * zarf(n, .002, 1e3)


# ============================================================================ motifler

IMZA = {
    "soran": [(1, 1), (5, 1), (4, 1), (5, 2), (7, 4, "t")],
    "gecen": [(8, 1), (7, 1), (6, 1), (5, 2), (4, 1), (3, 1), (5, 4, "t")],
    "cozulen": [(1, 1), (5, 1), (4, 1), (5, 2), (3, 1), (2, 1), (1, 5, "t")],
}


def imza(rng, ad: str, sapma: float = 0.0) -> np.ndarray:
    return kopuz_cumlesi(rng, IMZA[ad], sapma=sapma)


# ============================================================================ K01 ozanın imzası

for _ad in IMZA:
    def _uret(rng, sure, _ad=_ad):
        return kopuzla(imza(rng, _ad))
    PARCALAR[f"ozan_{_ad}"] = (None, -3.0, _uret)


# ============================================================================ K02 bölüm kartları

BOLUMLER = {
    1: dict(akor=[D2, midi(45), midi(52), midi(54)], motif="soran", boom=.6, parlak=2400),
    2: dict(akor=[D2, midi(45), midi(52), midi(53)], motif="soran", boom=.7, parlak=2000),
    3: dict(akor=[D2, midi(45), midi(53), midi(60)], motif="gecen", boom=.8, parlak=1700),
    4: dict(akor=[D2, midi(45), midi(53), midi(58)], motif="gecen", boom=.85, parlak=1500, uc_yol=True),
    5: dict(akor=[D2, midi(45), midi(51), midi(56)], motif="soran", boom=1.0, parlak=1300, sapma=22),
    6: dict(akor=[D1, D2, midi(45), D3, midi(57)], motif="cozulen", boom=1.0, parlak=1900),
}
VURUS = 1.4  # yükselişten sonra vuruşun anı (sn)


def bolum_karti(rng, no: int) -> np.ndarray:
    a = BOLUMLER[no]
    sure = 9.5
    tv = Tuval(sure + 5, dairesel=False)
    tv.ekle(yukselis(rng, VURUS, 250, 2600) * .22, 0)
    tv.ekle(pad(rng, a["akor"], VURUS, kesim=900) * np.linspace(0, .5, ornek(VURUS)) ** 2, 0)
    tv.ekle(boom(rng, 5, guc=a["boom"]) * .9, VURUS)
    tv.ekle(braam(rng, a["akor"], 4.5, a["parlak"]) * .45 * a["boom"], VURUS)
    govde = pad(rng, a["akor"], sure - VURUS, kesim=a["parlak"] * .6, sinus=.5)
    tv.ekle(govde * zarf(govde.shape[1], .4, 6.5) * .35, VURUS)
    motif = kopuzla(imza(rng, a["motif"], a.get("sapma", 0.0)), islak=.2, sinema=.25)
    tv.ekle(motif * .75, VURUS + .5)
    if a.get("uc_yol"):
        tek = motif.mean(axis=0)  # üç yol: motif iki yana yankılanır
        tv.ekle(tek * .3, VURUS + .5 + .37, pan=-.7)
        tv.ekle(tek * .18, VURUS + .5 + .74, pan=.7)
    return yankila(tv.x, hol("sinema"), .3, dairesel=False)


for _no in BOLUMLER:
    PARCALAR[f"bolum_{_no}"] = (None, -1.0, lambda rng, sure, _no=_no: bolum_karti(rng, _no))


# ============================================================================ K03 atmosfer (döngü)

@parca("atmosfer_sakin", dongu=30, hedef=-24)
def p_atmosfer_sakin(rng, sure):
    n = ornek(sure)
    x = pad(rng, [D2, midi(45), midi(54), midi(64), midi(69)], sure, kesim=1100, ses=5, ayrilik=7, dongu=True,
            sinus=.5, hareket=.8, hiz=.04)
    for m, pan in ((76, -.5), (81, .45), (86, 0)):
        parilti = np.sin(faz(periyodik_frekans(midi(m), n), n) + rng.uniform(0, 6)) * (.5 + .5 * yavas_egri(n, .05, rng)) ** 2
        x += stereo(parilti * .05, pan)
    return yankila(x, hol("sinema"), .45)


@parca("atmosfer_gergin", dongu=30, hedef=-24)
def p_atmosfer_gergin(rng, sure):
    n = ornek(sure)
    t = zaman(n)
    x = pad(rng, [D2, midi(45), midi(51), midi(57)], sure, kesim=900, ses=5, ayrilik=14, dongu=True, sinus=.4,
            hareket=.6, hiz=.06)
    titres = periyodik_frekans(.4, n)
    x *= 1 - .22 * (.5 + .5 * np.sin(2 * np.pi * titres * t))
    for m, pan in ((86, -.4), (87, .4)):
        cam = np.sin(faz(periyodik_frekans(midi(m), n), n)) * (.5 + .5 * yavas_egri(n, .08, rng)) ** 3
        x += stereo(cam * .035, pan)
    return yankila(x, hol("sinema"), .4)


@parca("atmosfer_karanlik", dongu=30, hedef=-24)
def p_atmosfer_karanlik(rng, sure):
    n = ornek(sure)
    x = pad(rng, [D2, midi(41), midi(44)], sure, kesim=520, ses=5, ayrilik=10, dongu=True, sinus=.45,
            hareket=.7, hiz=.05)
    x += stereo(np.sin(faz(periyodik_frekans(D1, n), n)) * .45)
    gumbur = suz(gurultu(n, rng, 2), lambda f: ag(f, 140, 3) * yg(f, 30, 2))
    x += stereo(gumbur * .12 * (.6 + .4 * yavas_egri(n, .07, rng)))
    x = np.tanh(x * 1.3) / np.tanh(1.3)
    return yankila(x, hol("sinema"), .35)


# ============================================================================ K04 nabız (döngü)

for _bpm in (56, 72):
    def _nabiz(rng, sure, _bpm=_bpm):
        vurus = 60 / _bpm
        tv = Tuval(sure)
        for i in range(16):  # döngü bir vuruşun ortasında değil, iki vuruş arasındaki sessizlikte başa sarar
            tv.ekle(kalp(rng, rng.uniform(.92, 1)), i * vurus + .3)
            tv.ekle(kalp(rng, rng.uniform(.5, .58)), i * vurus + .57)
        return yankila(tv.x, hol("oda"), .12)
    PARCALAR[f"nabiz_{_bpm}"] = (60 / _bpm * 16, -24.0, _nabiz)


# ============================================================================ K05 mühür, K06 kriz

@parca("muhur", hedef=-1.0)
def p_muhur(rng, sure):
    tv = Tuval(7, dairesel=False)
    tv.ekle(tahta(rng, 150, .4, .9) * .9, 0)
    tv.ekle(boom(rng, 5, 60, 30, 1.0), .01)
    tv.ekle(braam(rng, [D1, D2, midi(45), D3], 4.5, 1800) * .5, .02)
    return yankila(tv.x, hol("sinema"), .4, dairesel=False)


@parca("kriz", hedef=-1.0)
def p_kriz(rng, sure):
    tv = Tuval(2.6, dairesel=False)
    tv.ekle(yukselis(rng, .9, 400, 3500) * .5, 0)
    tv.ekle(boom(rng, 1.6, 85, 44, .9) * zarf(ornek(1.6), .001, 1.2), .9)
    y = yankila(tv.x, hol("oda"), .25, dairesel=False)
    return y[:, :ornek(2.6)] * yumusak_pencere(ornek(2.6), 0, .5)


# ============================================================================ K07 hikâyesiz mod sonları

@parca("son_halk", hedef=-1.0)
def p_son_halk(rng, sure):
    tv = Tuval(8, dairesel=False)
    akor = pad(rng, [D2, midi(53), midi(57)], 6.5, kesim=900, sinus=.5)
    tv.ekle(akor * zarf(akor.shape[1], 1.2, 4.5) * .3, 0)
    tv.ekle(kopuzla(kopuz_cumlesi(rng, [(5, 2), (4, 2), (3, 2), (2, 2), (1, 6, "t")], sekizlik=.3)), .4)
    return yankila(tv.x, hol("sinema"), .25, dairesel=False)


@parca("son_ordu", hedef=-1.0)
def p_son_ordu(rng, sure):
    tv = Tuval(7.5, dairesel=False)
    for i, t in enumerate((0, .55, 1.1)):
        tv.ekle(savas_davulu(rng, .7 + .15 * i), t, pan=(-.2, .2, 0)[i])
    tv.ekle(boom(rng, 5, 58, 30, .8), 1.1)
    tv.ekle(braam(rng, [D2, midi(41), midi(45)], 5, 1600) * .55, 1.12)
    return yankila(tv.x, hol("sinema"), .35, dairesel=False)


@parca("son_para", hedef=-1.0)
def p_son_para(rng, sure):
    tv = Tuval(7, dairesel=False)
    t = 0.0
    adet = 34
    for i in range(adet):
        oran = i / adet
        f = 3600 * (1 - .45 * oran) * rng.uniform(.9, 1.1)
        tv.ekle(metal_kip(rng, f, .7, oran=[1, 2.4, 3.9, 5.2], parlaklik=.55, sonum=.6) * (1 - .6 * oran) * .5, t,
                pan=rng.uniform(-.6, .6))
        t += .03 + .11 * oran ** 1.5 * rng.uniform(.6, 1.4)
    n = ornek(5)
    tt = zaman(n)
    inis = np.sin(faz(D3 * 2 ** (-5 / 12 * np.clip(tt / 3, 0, 1)))) * zarf(n, .3, 4)
    inis += osilator(D2 * 2 ** (-5 / 12 * np.clip(tt / 3, 0, 1)), n, "ucgen") * zarf(n, .3, 4) * .6
    tv.ekle(inis * .45, .2)
    return yankila(tv.x, hol("sinema"), .3, dairesel=False)


@parca("son_yonetim", hedef=-1.0)
def p_son_yonetim(rng, sure):
    tv = Tuval(8, dairesel=False)
    for t, f, k in ((0, 120, 1.0), (.42, 210, .55), (.84, 120, .9), (1.6, 95, 1.0)):
        tv.ekle(tahta(rng, f, .5, .6) * k, t, pan=rng.uniform(-.25, .25))
    akor = pad(rng, [D1, D2, midi(41), midi(44)], 5.5, kesim=700, sinus=.6)
    n = akor.shape[1]
    tv.ekle(akor * zarf(n, 1.4, 1.2, tutma=.4) * .5, .2)
    tv.ekle(boom(rng, 4, 55, 30, .6), 1.6)
    return yankila(tv.x, hol("sinema"), .35, dairesel=False)


# ============================================================================ K08 Deniz'in kopuzu

@parca("deniz_calisma", hedef=-3.0)
def p_deniz_calisma(rng, sure):
    """Deniz yeni türküsünü çalışır: akort, yarıda kalan cümleler, bir yanlış nota, sonu hiç gelmeyen ezgi."""
    buf = np.zeros(ornek(46))
    t = .3
    for sapma, ara in ((0, 1.1), (-28, .9), (-9, .8), (0, 1.6)):  # akort: tel gevşek, sonra yerine oturur
        _koy(buf, kopuz_notasi(rng, D3 * 2 ** (sapma / 1200), 1.2, .8), t)
        t += ara
    cumle = [(1, 1), (5, 1), (4, 1), (5, 2), (3, 1), (2, 1), (3, 2), (4, 1), (5, 2), (4, 1), (3, 1), (2, 2), (1, 4)]
    for kes, ara in ((4, 1.6), (4, .9), (8, 2.2)):  # baştan alır, yarıda bırakır
        x = kopuz_cumlesi(rng, cumle[:kes] + [(cumle[kes - 1][0], 2)], sekizlik=.26, yavaslama=.4)
        _koy(buf, sessizligi_kirp(x, -50, .2), t)
        t += kes * .26 + .6 + ara
    yanlis = [(1, 1), (5, 1), (4, 1), (5, 2), (3, 1), (2, 1), (3, 2), (4, 1)]
    x = kopuz_cumlesi(rng, yanlis + [(6, 1)], sekizlik=.24)  # yanlış perde: hüseyni yerine eviç
    _koy(buf, sessizligi_kirp(x, -50, .15), t)
    t += 10 * .24 + 1.4
    _koy(buf, kopuz_notasi(rng, derece(5), .6, .9), t)  # doğrusu
    t += 1.2
    x = kopuz_cumlesi(rng, cumle[:-1] + [(2, 4, "t")], sekizlik=.24, yavaslama=.3)  # son nota yerine askıda kalır
    _koy(buf, x, t)
    t += 20 * .24 + 2.5
    for j, d in enumerate((1, 5, 8)):  # kısa bir akor tezenesi
        _koy(buf, kopuz_notasi(rng, derece(d), 1.5, .7), t + j * .018)
    son = min(len(buf), ornek(t + 3))
    return kopuzla(buf[:son], pan=-.2, yer="avlu", islak=.3, sinema=0)


@parca("deniz_tek_tel", hedef=-3.0)
def p_deniz_tek_tel(rng, sure):
    """Deniz tellere bir kez vurur, sonra avucuyla susturur."""
    n = ornek(3.2)
    buf = np.zeros(n)
    for j, d in enumerate((1, 5, 8)):
        _koy(buf, kopuz_notasi(rng, derece(d), 2.5, .8), j * .02)
    susma = ornek(.75)
    zarf_ = np.ones(n)
    zarf_[susma:] = np.exp(-zaman(n - susma) * 28)
    buf *= zarf_
    _koy(buf, tahta(rng, 210, .2, .3) * .25, .75)
    return kopuzla(buf, pan=-.1, yer="oda", islak=.22, sinema=.1)


# ============================================================================ üretim

def lufs(yol: Path) -> float | None:
    r = subprocess.run(["ffmpeg", "-hide_banner", "-nostats", "-i", str(yol), "-af", "ebur128", "-f", "null", "-"],
                       capture_output=True, text=True)
    m = re.findall(r"I:\s+(-?[\d.]+) LUFS", r.stderr)
    return float(m[-1]) if m else None


def uret(ad: str) -> tuple[np.ndarray, dict]:
    dongu, hedef, fn = PARCALAR[ad]
    x = stereo(fn(tohum(ad), dongu or 0))
    x = x - x.mean(axis=1, keepdims=True)
    if dongu:
        x = yumusak_sinir(rms_ayarla(x[:, :ornek(dongu)], hedef), .85)
    else:
        x = sessizligi_kirp(tepe_ayarla(x, hedef), -62, .25)
        # Tek seferlik parça sıfırdan açılsın: vuruşla başlayan vurgu bile tık sesi çıkarmasın.
        n = ornek(.008)
        x[:, :n] *= .5 - .5 * np.cos(np.linspace(0, np.pi, n))
    return x, olcum(x, bool(dongu))


def onizleme(veriler: dict[str, np.ndarray]) -> list[tuple[str, float]]:
    """Bütün parçaları arka arkaya dizer; döngüleri dikiş duyulsun diye bir buçuk tur çalar."""
    bosluk = np.zeros((2, ornek(1.5)))
    parcalar, zamanlar, t = [], [], 0.0
    for ad, x in veriler.items():
        dongu = PARCALAR[ad][0]
        if dongu:
            tur = x.shape[1]
            x = np.concatenate([x, x[:, :tur // 2]], axis=1) * yumusak_pencere(int(tur * 1.5), .5, 2)
        zamanlar.append((ad, t))
        parcalar += [x, bosluk]
        t += (x.shape[1] + bosluk.shape[1]) / SR
    mp3_yaz(np.concatenate(parcalar, axis=1), ONIZLEME / "muzik_kod.mp3")
    return zamanlar


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--yalniz", default="")
    ap.add_argument("--onizleme", action="store_true")
    ap.add_argument("--kalite", type=float, default=4)
    a = ap.parse_args()
    secili = [s for s in a.yalniz.split(",") if s] or list(PARCALAR)
    rapor = json.loads(RAPOR.read_text()) if RAPOR.exists() else {}
    veriler = {}
    for ad in secili:
        x, olc = uret(ad)
        yol = HEDEF / f"{ad}.ogg"
        ogg_yaz(x, yol, a.kalite)
        olc["lufs"] = lufs(yol)
        olc["boyut_kb"] = round(yol.stat().st_size / 1024, 1)
        olc["dongu"] = bool(PARCALAR[ad][0])
        rapor[ad] = olc
        veriler[ad] = x
        print(f"{ad:20s} {olc}", flush=True)
    rapor = {k: rapor[k] for k in PARCALAR if k in rapor}
    RAPOR.write_text(json.dumps(rapor, indent=1, ensure_ascii=False) + "\n")
    if a.onizleme:
        for ad, t in onizleme(veriler):
            print(f"{int(t // 60)}:{t % 60:04.1f}  {ad}")


if __name__ == "__main__":
    main()
