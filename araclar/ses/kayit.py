"""Dış kayıtlar: Freesound'dan CC0 lisanslı alan kayıtları. Okuma, gürültü temizleme, olay ve döngü kesimi.

Kodla inandırıcı taklit edilemeyen beş ses (horoz, kişneme, koyun, düğün, çarşı) gerçek kayıttan alınır.
Ham dosyalar araclar/ses/kayitlar/ altında durur ve depoya girmez. Yeniden üretmek için her kaydın "onizleme"
adresindeki dosya bu klasöre indirilir. Kesim anları burada sabittir, böylece çıktı aynı kalır.
"""
from __future__ import annotations

import subprocess
from pathlib import Path

import numpy as np

from dsp import SR, ornek

KLASOR = Path(__file__).parent / "kayitlar"
LISANS = "CC0 1.0 (Creative Commons Zero)"
_ONIZLEME = "https://cdn.freesound.org/previews/{kume}/{dosya}"

KAYITLAR = {
    "horoz_koy": dict(dosya="627335_2061858-hq.mp3", yazar="Garuda1982", baslik="rooster crows in the village",
                      sayfa="https://freesound.org/people/Garuda1982/sounds/627335/"),
    "kisneme_a": dict(dosya="149024_2581089-hq.mp3", yazar="foxen10", baslik="Horse_Whinny.wav",
                      sayfa="https://freesound.org/people/foxen10/sounds/149024/"),
    "kisneme_b": dict(dosya="347036_1708499-hq.mp3", yazar="Kubuzz", baslik="horse's whinny",
                      sayfa="https://freesound.org/people/Kubuzz/sounds/347036/"),
    "koyun": dict(dosya="210511_770707-hq.mp3", yazar="Yuval", baslik="sheep bleat outdoors",
                  sayfa="https://freesound.org/people/Yuval/sounds/210511/"),
    "dugun": dict(dosya="209982_770707-hq.mp3", yazar="Yuval", baslik="distant Turkish wedding",
                  sayfa="https://freesound.org/people/Yuval/sounds/209982/"),
    "carsi": dict(dosya="698089_1121623-hq.mp3", yazar="tomhannen", baslik="Turkish Bazaar market ambient sounds",
                  sayfa="https://freesound.org/people/tomhannen/sounds/698089/"),
}
for _k in KAYITLAR.values():
    _k["onizleme"] = _ONIZLEME.format(kume=_k["dosya"].split("_")[0][:3], dosya=_k["dosya"])


def yol(ad: str) -> Path:
    return KLASOR / KAYITLAR[ad]["dosya"]


def var_mi(ad: str) -> bool:
    return yol(ad).exists()


def oku(ad: str, bas: float = 0.0, sure: float | None = None) -> np.ndarray:
    """Kaydı SR hızında stereo float olarak okur (ffmpeg)."""
    komut = ["ffmpeg", "-loglevel", "error", "-ss", f"{bas:.3f}"]
    if sure is not None:
        komut += ["-t", f"{sure:.3f}"]
    komut += ["-i", str(yol(ad)), "-f", "f32le", "-ac", "2", "-ar", str(SR), "-"]
    veri = subprocess.run(komut, capture_output=True, check=True).stdout
    return np.frombuffer(veri, "<f4").reshape(-1, 2).T.astype(float)


def _stft(x: np.ndarray, n: int = 1024, adim: int = 256):
    w = np.sqrt(np.hanning(n + 1)[:-1])
    xp = np.pad(x, (n, n + adim))
    bas = np.arange(0, len(x) + n, adim)
    return np.fft.rfft(xp[bas[:, None] + np.arange(n)] * w, axis=1), bas, w


def _istft(X, bas, w, uzunluk: int, n: int = 1024) -> np.ndarray:
    Y = np.fft.irfft(X, n, axis=1) * w
    cikis = np.zeros(uzunluk + 3 * n)
    olcek = np.zeros_like(cikis)
    for i, b in enumerate(bas):
        cikis[b:b + n] += Y[i]
        olcek[b:b + n] += w ** 2
    return cikis[n:n + uzunluk] / np.maximum(olcek[n:n + uzunluk], 1e-6)


def temizle(x: np.ndarray, gurultu: np.ndarray, asiri: float = 1.6, taban: float = .12) -> np.ndarray:
    """Tayf çıkarma: gürültü örneğinin ortalama genlik tayfını sinyalden düşer (arka plan uğultusunu kısar).
    taban: hiçbir bölmenin inemeyeceği oran; müzikal cıvıltıyı önler."""
    sonuc = []
    for k in range(x.shape[0]):
        G, _, _ = _stft(gurultu[k])
        profil = np.mean(np.abs(G), axis=0)
        X, bas, w = _stft(x[k])
        genlik = np.abs(X)
        kazanc = np.maximum(1 - asiri * profil / np.maximum(genlik, 1e-9), taban)
        kazanc = np.apply_along_axis(lambda s: np.convolve(s, np.ones(3) / 3, "same"), 0, kazanc)  # zamanda yumuşat
        sonuc.append(_istft(X * kazanc, bas, w, x.shape[1]))
    return np.stack(sonuc)


def kenar(x: np.ndarray, giris: float = .02, cikis: float = .25) -> np.ndarray:
    n = x.shape[-1]
    z = np.ones(n)
    gi, ci = min(n, ornek(giris)), min(n, ornek(cikis))
    z[:gi] = np.sin(np.linspace(0, np.pi / 2, gi)) ** 2
    z[n - ci:] *= np.cos(np.linspace(0, np.pi / 2, ci)) ** 2
    return x * z


def dongu(x: np.ndarray, gecis: float) -> np.ndarray:
    """Sonu başına eş güçlü çapraz geçişle eklenmiş döngü. Girdi, döngü boyu + geçiş kadar uzun olmalı."""
    g = ornek(gecis)
    L = x.shape[1] - g
    y = x[:, :L].copy()
    u = np.linspace(0, np.pi / 2, g)
    y[:, :g] = x[:, :g] * np.sin(u) + x[:, L:L + g] * np.cos(u)
    return y


def benzerlik_dongusu(x: np.ndarray, en_kisa: float, en_uzun: float, pencere: float = 1.5) -> tuple[int, int]:
    """Döngü dikişinin en az duyulacağı (başlangıç, boy) çifti: dikişin iki yanındaki kısa süreli tayflar
    birbirine en çok benzeyen yer. x içinde aranır; dönen boy geçişi içermez."""
    m = x.mean(axis=0)
    n, adim = 2048, 1024
    X, bas, _ = _stft(m, n, adim)
    bantlar = np.geomspace(60, 12000, 25)
    f = np.fft.rfftfreq(n, 1 / SR)
    P = np.abs(X) ** 2
    E = np.stack([P[:, (f >= a) & (f < b)].sum(axis=1) for a, b in zip(bantlar[:-1], bantlar[1:])], axis=1)
    E = np.log10(E + 1e-12)
    kare = SR / adim
    w = int(pencere * kare)
    en_iyi = (np.inf, 0, 0)
    for L in range(int(en_kisa * kare), int(en_uzun * kare) + 1, 2):
        for s in range(0, len(E) - L - w - int(4 * kare), 4):
            d = np.mean((E[s:s + w] - E[s + L:s + L + w]) ** 2)
            if d < en_iyi[0]:
                en_iyi = (d, s, L)
    _, s, L = en_iyi
    return int(s * adim - n), int(L * adim)
