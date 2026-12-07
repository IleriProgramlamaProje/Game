"""Ortam sesi üretimi için numpy tabanlı küçük DSP kitaplığı.

Döngüler dairesel üretilir. Gürültü frekans alanında tam döngü boyuyla sentezlenir, olaylar ve yankı
kuyrukları başa sarılır. Böylece döngü noktasında süreksizlik kalmaz. Süzgeçler minimum fazlıdır, yani
vuruşların önünde yankılanma (pre-ringing) oluşmaz.
"""
from __future__ import annotations

import numpy as np

SR = 32_000


# ---------------------------------------------------------------------------- temel yardımcılar

def db(deger: float) -> float:
    return 10 ** (deger / 20)


def zaman(n: int) -> np.ndarray:
    return np.arange(n) / SR


def ornek(sure: float) -> int:
    return max(1, int(round(sure * SR)))


def rms(x: np.ndarray) -> float:
    return float(np.sqrt(np.mean(np.square(x)) + 1e-20))


def birim(x: np.ndarray) -> np.ndarray:
    return x / rms(x)


def panla(x: np.ndarray, pan: float) -> np.ndarray:
    """Eşit güçlü yerleştirme: -1 sol, 0 orta, 1 sağ."""
    aci = (np.clip(pan, -1, 1) + 1) * np.pi / 4
    return np.stack([x * np.cos(aci), x * np.sin(aci)])


def stereo(x: np.ndarray, pan: float = 0.0) -> np.ndarray:
    return x if x.ndim == 2 else panla(x, pan)


def zarf(n: int, atak: float, sonum: float, tutma: float = 0.0) -> np.ndarray:
    """Atak (sn), tutma (sn) ve üstel sönüm (60 dB'ye düşme süresi, sn) ile zarf."""
    t = zaman(n)
    a = np.clip(t / max(atak, 1e-4), 0, 1)
    a = np.sin(a * np.pi / 2) ** 2
    s = np.where(t < atak + tutma, 1.0, np.exp(-6.91 * (t - atak - tutma) / max(sonum, 1e-4)))
    return a * s


def yumusak_pencere(n: int, giris: float, cikis: float) -> np.ndarray:
    w = np.ones(n)
    gi, ci = min(n, ornek(giris)), min(n, ornek(cikis))
    if gi > 1:
        w[:gi] = np.sin(np.linspace(0, np.pi / 2, gi)) ** 2
    if ci > 1:
        w[-ci:] *= np.cos(np.linspace(0, np.pi / 2, ci)) ** 2
    return w


def faz(f: np.ndarray | float, n: int | None = None, baslangic: float = 0.0) -> np.ndarray:
    """Zamanla değişen frekanstan faz birikimi."""
    if np.isscalar(f):
        return baslangic + 2 * np.pi * f * zaman(n)
    return baslangic + 2 * np.pi * np.cumsum(f) / SR


def periyodik_frekans(f, n: int | None = None):
    """Döngü boyunca tam sayıda devir yapacak şekilde frekansı (ya da eğrisini) çok az ölçekler."""
    if np.isscalar(f):
        devir = f * n / SR
        return f * max(1, round(devir)) / devir
    devir = np.sum(f) / SR
    return f * max(1, round(devir)) / devir


# ---------------------------------------------------------------------------- gürültü ve eğriler

def gurultu(n: int, rng: np.random.Generator, renk: float = 0.0) -> np.ndarray:
    """Periyodik gürültü. renk: 0 beyaz, 1 pembe, 2 kahverengi (güç ~ 1/f^renk)."""
    k = n // 2 + 1
    X = rng.normal(size=k) + 1j * rng.normal(size=k)
    f = np.fft.rfftfreq(n, 1 / SR)
    f[0] = f[1]
    X *= f ** (-renk / 2)
    X[0] = 0
    return birim(np.fft.irfft(X, n))


def yavas_egri(n: int, hiz: float, rng: np.random.Generator) -> np.ndarray:
    """Periyodik, yumuşak rastgele eğri. hiz: üst frekans (Hz). Çıktı yaklaşık [-1, 1]."""
    k = n // 2 + 1
    f = np.fft.rfftfreq(n, 1 / SR)
    X = (rng.normal(size=k) + 1j * rng.normal(size=k)) * np.exp(-(f / max(hiz, 1e-3)) ** 2)
    X[0] = 0
    x = np.fft.irfft(X, n)
    return x / (np.max(np.abs(x)) + 1e-12)


def esinti(n: int, rng: np.random.Generator, hiz: float = .12, sertlik: float = 1.0) -> np.ndarray:
    """0–1 arası esinti eğrisi: yavaş dalga ve daha hızlı titreşim."""
    g = .5 + .38 * yavas_egri(n, hiz, rng) + .12 * yavas_egri(n, hiz * 5, rng)
    return np.clip(g, 0, 1) ** sertlik


# ---------------------------------------------------------------------------- süzgeçler (genlik yanıtları)

def ag(f, fc, derece=2):
    return 1 / np.sqrt(1 + (f / fc) ** (2 * derece))


def yg(f, fc, derece=2):
    f = np.maximum(f, 1e-3)
    return 1 / np.sqrt(1 + (fc / f) ** (2 * derece))


def bg(f, fc, q=1.0):
    """Tepe kazancı 1 olan bant geçiren genlik yanıtı."""
    r = np.maximum(f, 1e-3) / fc
    return (r / q) / np.sqrt((1 - r * r) ** 2 + (r / q) ** 2)


def tepe(f, fc, q, kazanc_db):
    return 1 + (db(kazanc_db) - 1) * bg(f, fc, q)


def _min_faz(H: np.ndarray, n: int) -> np.ndarray:
    """Genlik yanıtından minimum fazlı karmaşık yanıt (kepstrum yöntemi)."""
    logH = np.log(np.maximum(H, 1e-7))
    c = np.fft.irfft(logH, n)
    katla = np.zeros(n)
    katla[0] = c[0]
    katla[1:n // 2] = 2 * c[1:n // 2]
    katla[n // 2] = c[n // 2]
    return np.exp(np.fft.rfft(katla))


def suz(x: np.ndarray, yanit, dairesel: bool = True, nedensel: bool = True, kuyruk: float = .25) -> np.ndarray:
    """yanit(f) genlik yanıtını uygular. Dairesel değilse sona kuyruk eklenir ve kırpılmaz."""
    if x.ndim == 2:
        return np.stack([suz(k, yanit, dairesel, nedensel, kuyruk) for k in x])
    n0 = len(x)
    n = n0 if dairesel else int(2 ** np.ceil(np.log2(n0 + ornek(kuyruk))))
    f = np.fft.rfftfreq(n, 1 / SR)
    H = yanit(f)
    if nedensel:
        H = _min_faz(H, n)
    y = np.fft.irfft(np.fft.rfft(x, n) * H, n)
    return y if dairesel else y[:n0 + ornek(kuyruk)]


def bantlar(x: np.ndarray, kenarlar: list[float], genislik: float = .25) -> list[np.ndarray]:
    """Sıfır fazlı, toplamı girdiye eşit bant ayrıştırması (dairesel)."""
    n = x.shape[-1]
    f = np.maximum(np.fft.rfftfreq(n, 1 / SR), 1)
    X = np.fft.rfft(x)
    s = [1 / (1 + np.exp(-(np.log(f) - np.log(e)) / genislik)) for e in kenarlar]
    maskeler = [1 - s[0]] + [s[i] - s[i + 1] for i in range(len(s) - 1)] + [s[-1]]
    return [np.fft.irfft(X * m, n) for m in maskeler]


def hava_emilimi(x: np.ndarray, uzaklik: float, dairesel: bool = True) -> np.ndarray:
    """Uzaklığa göre tizlerin sönümü. uzaklik 0 yakın, 1 çok uzak."""
    if uzaklik <= 0:
        return x
    fc = 16000 * (1 - uzaklik) ** 2.2 + 900
    return suz(x, lambda f: ag(f, fc, 1.5), dairesel=dairesel)


def bogukla(x: np.ndarray, fc: float = 900, dairesel: bool = True) -> np.ndarray:
    """Duvar ya da pencerenin ardından duyulan ses."""
    return suz(x, lambda f: ag(f, fc, 2.5) * tepe(f, 180, .8, 2), dairesel=dairesel)


# ---------------------------------------------------------------------------- yankı

def yanki_ir(rng: np.random.Generator, rt60: float, erken: int = 8, oda: float = .03,
             parlaklik: float = 1.0, on_gecikme: float = .008) -> np.ndarray:
    """Stereo yapay yankı darbe yanıtı. Tizler daha hızlı söner. Enerjisi 1'e normalleşir."""
    sure = min(rt60 * 1.15, 6)
    n = ornek(sure)
    t = zaman(n)
    ir = np.zeros((2, n))
    kenarlar = [500, 2000, 6000]
    oranlar = [1.25, 1.0, .72 * parlaklik, .45 * parlaklik]
    for k in range(2):
        g = rng.normal(size=n)
        parcalar = bantlar(g, kenarlar, .35)
        kuyruk = sum(p * np.exp(-6.91 * t / (rt60 * o)) for p, o in zip(parcalar, oranlar))
        yogunlasma = np.clip((t - on_gecikme) / .02, 0, 1) ** 2
        ir[k] = kuyruk * yogunlasma
        for _ in range(erken):
            gec = on_gecikme + rng.uniform(.002, oda * 2)
            i = ornek(gec)
            if i < n:
                ir[k, i] += rng.choice([-1, 1]) * rng.uniform(.6, 1.4) * np.exp(-gec / (oda + .01)) * 6
    ir /= np.sqrt(np.sum(ir ** 2, axis=1, keepdims=True))
    return ir


def yankila(x: np.ndarray, ir: np.ndarray, islak: float, kuru: float = 1.0, dairesel: bool = True) -> np.ndarray:
    """Stereo ya da mono girdiyi stereo yankıyla karıştırır."""
    x = stereo(x)
    n0 = x.shape[1]
    if dairesel:
        n = n0
        if ir.shape[1] > n:
            ir = ir[:, :n]
    else:
        n = int(2 ** np.ceil(np.log2(n0 + ir.shape[1])))
    Y = np.fft.rfft(x, n) * np.fft.rfft(ir, n)
    wet = np.fft.irfft(Y, n)
    if not dairesel:
        wet = wet[:, :n0 + ir.shape[1]]
        x = np.pad(x, ((0, 0), (0, wet.shape[1] - n0)))
    return kuru * x + islak * wet


# ---------------------------------------------------------------------------- tuval

class Tuval:
    """Stereo yazma alanı. Dairesel tuvalde taşan olaylar başa sarılır."""

    def __init__(self, sure: float, dairesel: bool = True):
        self.n = ornek(sure)
        self.x = np.zeros((2, self.n))
        self.dairesel = dairesel

    @property
    def sure(self) -> float:
        return self.n / SR

    def ekle(self, ses: np.ndarray, t: float, pan: float = 0.0, kazanc: float = 1.0):
        s = stereo(ses, pan) * kazanc
        k = s.shape[1]
        i0 = int(round(t * SR))
        if self.dairesel:
            i0 %= self.n
            yazilan = 0
            while yazilan < k:
                bas = (i0 + yazilan) % self.n
                adim = min(k - yazilan, self.n - bas)
                self.x[:, bas:bas + adim] += s[:, yazilan:yazilan + adim]
                yazilan += adim
        else:
            if i0 >= self.n:
                return
            bas = max(0, i0)
            son = min(self.n, i0 + k)
            self.x[:, bas:son] += s[:, bas - i0:son - i0]

    def katman(self, ses: np.ndarray, kazanc: float = 1.0, pan: float = 0.0):
        s = stereo(ses, pan)[:, :self.n]
        self.x[:, :s.shape[1]] += s * kazanc


def poisson(rng: np.random.Generator, sure: float, hiz: float, bas: float = 0.0) -> np.ndarray:
    """Ortalama hiz (olay/sn) ile olay zamanları."""
    adet = rng.poisson(hiz * sure)
    return np.sort(rng.uniform(bas, bas + sure, adet))


def aralikli(rng: np.random.Generator, sure: float, enaz: float, encok: float, bas: float | None = None) -> list[float]:
    """Ardışık olaylar arasında enaz–encok saniye bırakan zamanlar."""
    t = rng.uniform(0, encok) if bas is None else bas
    zamanlar = []
    while t < sure:
        zamanlar.append(t)
        t += rng.uniform(enaz, encok)
    return zamanlar


def darbe_katari(n: int, zamanlar, genlikler) -> np.ndarray:
    x = np.zeros(n)
    idx = (np.asarray(zamanlar) * SR).astype(int) % n
    np.add.at(x, idx, genlikler)
    return x


def evrisim(x: np.ndarray, cekirdek: np.ndarray, dairesel: bool = True) -> np.ndarray:
    n0 = x.shape[-1]
    n = n0 if dairesel else int(2 ** np.ceil(np.log2(n0 + len(cekirdek))))
    y = np.fft.irfft(np.fft.rfft(x, n) * np.fft.rfft(cekirdek, n), n)
    return y if dairesel else y[..., :n0 + len(cekirdek)]


# ---------------------------------------------------------------------------- dönüşümler

def yeniden_ornekle(x: np.ndarray, n_yeni: int) -> np.ndarray:
    """Periyodik sinyali FFT ile yeniden örnekler."""
    n = x.shape[-1]
    X = np.fft.rfft(x)
    k = n_yeni // 2 + 1
    Y = np.zeros(x.shape[:-1] + (k,), complex)
    m = min(k, X.shape[-1])
    Y[..., :m] = X[..., :m]
    return np.fft.irfft(Y, n_yeni) * (n_yeni / n)


def perde_kaydir(x: np.ndarray, oran: float) -> np.ndarray:
    """Tek seslik olay için basit perde/hız değişimi (doğrusal ara değer)."""
    n = int(len(x) / oran)
    return np.interp(np.arange(n) * oran, np.arange(len(x)), x)


def yumusak_sinir(x: np.ndarray, esik: float = .89) -> np.ndarray:
    a = np.abs(x)
    fazla = np.maximum(a - esik, 0)
    return np.sign(x) * np.where(a > esik, esik + (1 - esik) * np.tanh(fazla / (1 - esik)), a)


def rms_ayarla(x: np.ndarray, hedef_db: float) -> np.ndarray:
    return x * db(hedef_db) / rms(x)


def tepe_ayarla(x: np.ndarray, hedef_db: float) -> np.ndarray:
    return x * db(hedef_db) / (np.max(np.abs(x)) + 1e-12)


def sessizligi_kirp(x: np.ndarray, esik_db: float = -66, cikis: float = .03) -> np.ndarray:
    a = np.max(np.abs(stereo(x)), axis=0)
    tepe_ = a.max() + 1e-12
    canli = np.nonzero(a > tepe_ * db(esik_db))[0]
    son = min(a.size, (canli[-1] if canli.size else a.size - 1) + ornek(cikis) + 1)
    y = x[..., :son].copy()
    y *= yumusak_pencere(son, 0, cikis)
    return y
