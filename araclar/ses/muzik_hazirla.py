"""Suno parçalarını oyuna hazırlar (K09).

`muzik_ham/` altındaki ham MP3'leri okur ve `game/Assets/muzik/suno/` altına OGG yazar:

- Baştaki ve sondaki sessizliği kırpar.
- Döngü parçalarında (muzik.json'da "dongu": true) birbirine en çok benzeyen iki anı bulur. Aradaki bölümü keser,
  sonunu başının hemen öncesiyle çapraz geçirerek dikişsiz döngü yapar. Giriş ve çıkış (outro) döngüye girmez.
- Sonlu parçaların sonunu kısa bir sönmeyle kapatır.
- M01'in ilk 40 saniyesini VI.10 için `M01_donus` adıyla ayrıca keser.
- Hepsini aynı algı düzeyine (HEDEF_LUFS) getirir, tepeleri yumuşak sınırlar.

Kullanım (Game kökünden):
    ../AI/.venv/bin/python araclar/ses/muzik_hazirla.py [--yalniz M03_divan,M04_saray_gunleri] [--onizleme]

--onizleme her döngünün dikişini (son 6 sn + baştan 6 sn) `araclar/ses/onizleme/dikisler.mp3` içine dizer.
"""
from __future__ import annotations

import argparse
import json
import re
import subprocess
from pathlib import Path

import numpy as np

KOK = Path(__file__).resolve().parents[2]
HAM = KOK / "muzik_ham"
HEDEF = KOK / "game/Assets/muzik/suno"
VERI = KOK / "game/Veri/muzik.json"
RAPOR = Path(__file__).parent / "muzik_hazirlik_raporu.json"
ONIZLEME = Path(__file__).parent / "onizleme"

SR = 44100
HEDEF_LUFS = -16.0
TEPE = 10 ** (-1.0 / 20)  # −1 dBFS
KALITE = 2  # libvorbis -q:a 2 ≈ 96 kbps
CAPRAZ = 1.5  # döngü dikişinin çapraz geçiş süresi (sn)
DONUS_SURESI = 40.0


def oku(yol: Path) -> np.ndarray:
    r = subprocess.run(["ffmpeg", "-loglevel", "error", "-i", str(yol), "-f", "f32le", "-ac", "2", "-ar", str(SR), "-"],
                       capture_output=True, check=True)
    return np.frombuffer(r.stdout, dtype="<f4").reshape(-1, 2).T.copy()


def ogg_yaz(x: np.ndarray, yol: Path):
    yol.parent.mkdir(parents=True, exist_ok=True)
    subprocess.run(["ffmpeg", "-loglevel", "error", "-y", "-f", "f32le", "-ar", str(SR), "-ac", "2", "-i", "-",
                    "-c:a", "libvorbis", "-q:a", str(KALITE), str(yol)],
                   input=np.ascontiguousarray(x.T.astype("<f4")).tobytes(), check=True)


def mp3_yaz(x: np.ndarray, yol: Path):
    yol.parent.mkdir(parents=True, exist_ok=True)
    subprocess.run(["ffmpeg", "-loglevel", "error", "-y", "-f", "f32le", "-ar", str(SR), "-ac", "2", "-i", "-",
                    "-c:a", "libmp3lame", "-b:a", "160k", str(yol)],
                   input=np.ascontiguousarray(x.T.astype("<f4")).tobytes(), check=True)


def lufs(x: np.ndarray) -> float:
    r = subprocess.run(["ffmpeg", "-hide_banner", "-nostats", "-f", "f32le", "-ar", str(SR), "-ac", "2", "-i", "-",
                        "-af", "ebur128", "-f", "null", "-"],
                       input=np.ascontiguousarray(x.T.astype("<f4")).tobytes(), capture_output=True)
    return float(re.findall(rb"I:\s+(-?[\d.]+) LUFS", r.stderr)[-1])


def sessizligi_kirp(x: np.ndarray, esik_db: float = -50) -> tuple[np.ndarray, float]:
    """Baştaki ve sondaki esik altı bölümü atar; baştan atılan saniyeyi de döndürür."""
    zarf = np.abs(x).max(axis=0)
    pencere = int(.02 * SR)
    duzgun = np.convolve(zarf, np.ones(pencere) / pencere, mode="same")
    ustu = np.flatnonzero(duzgun > 10 ** (esik_db / 20))
    if len(ustu) == 0:
        return x, 0.0
    bas = max(0, ustu[0] - int(.01 * SR))
    son = min(x.shape[1], ustu[-1] + int(.25 * SR))
    return x[:, bas:son], bas / SR


def ozellikler(x: np.ndarray, sr_analiz: int = 11025, adim: int = 512) -> tuple[np.ndarray, float]:
    """Kare kare tını ve armoni özelliği: 24 logaritmik bant enerjisi ve 12 perdelik kroma, birim uzunlukta."""
    mono = x.mean(axis=0)
    oran = SR // sr_analiz
    mono = mono[: len(mono) // oran * oran].reshape(-1, oran).mean(axis=1)
    pencere = 2048
    kare_sayisi = 1 + (len(mono) - pencere) // adim
    idx = np.arange(pencere)[None, :] + adim * np.arange(kare_sayisi)[:, None]
    spektrum = np.abs(np.fft.rfft(mono[idx] * np.hanning(pencere), axis=1)) ** 2
    frek = np.fft.rfftfreq(pencere, 1 / sr_analiz)
    sinirlar = np.geomspace(40, 5000, 25)
    bantlar = np.stack([spektrum[:, (frek >= a) & (frek < b)].sum(axis=1) for a, b in zip(sinirlar[:-1], sinirlar[1:])], 1)
    bantlar = np.log1p(bantlar / (bantlar.mean() + 1e-12))
    gecerli = (frek > 55) & (frek < 2000)
    perde = np.round(12 * np.log2(frek[gecerli] / 440)).astype(int) % 12
    kroma = np.zeros((kare_sayisi, 12))
    for p in range(12):
        kroma[:, p] = spektrum[:, gecerli][:, perde == p].sum(axis=1)
    kroma = kroma / (kroma.sum(axis=1, keepdims=True) + 1e-12)
    f = np.hstack([bantlar - bantlar.mean(axis=0), 2 * (kroma - kroma.mean(axis=0))])
    f /= np.linalg.norm(f, axis=1, keepdims=True) + 1e-9
    return f.astype(np.float32), adim * oran / SR


def onset_zarfi(mono: np.ndarray, adim: int = 220) -> np.ndarray:
    """5 ms karelerde vuruş zarfı: logaritmik enerjinin artışları. Ritmin dikişte oturup oturmadığını ölçer."""
    n = len(mono) // adim * adim
    e = np.sqrt((mono[:n].reshape(-1, adim) ** 2).mean(axis=1))
    on = np.maximum(0, np.diff(np.log1p(200 * e), prepend=0))
    # 15 ms'lik yumuşatma: tek tek örnek gürültüsü yerine vuruşların kendisi örtüşsün.
    g = np.exp(-.5 * (np.arange(-8, 9) / 3) ** 2)
    on = np.convolve(on, g / g.sum(), mode="same")
    return on - on.mean()


def ritim_hizala(on: np.ndarray, bas: float, son: float, pencere: float = 4, oyna: float = .4) -> tuple[float, float]:
    """Son anını ±oyna sn içinde, çevresindeki vuruşlar bas anınınkilerle örtüşecek biçimde kaydırır."""
    k = SR / 220
    w, o = int(pencere * k), int(oyna * k)
    b, s = int(bas * k), int(son * k)
    ref = on[b - w:b + w]
    ref = ref / (np.linalg.norm(ref) + 1e-9)
    en_iyi = (-1.0, 0)
    for d in range(-o, o + 1):
        seg = on[s + d - w:s + d + w]
        if len(seg) != len(ref):
            continue
        r = float(np.dot(ref, seg) / (np.linalg.norm(seg) + 1e-9))
        if r > en_iyi[0]:
            en_iyi = (r, d)
    return son + en_iyi[1] / k, en_iyi[0]


def dongu_bul(x: np.ndarray, en_kisa: float, bas_payi: float, son_payi: float) -> dict:
    """
    Döngünün bas ve son anlarını seçer. Önce tını ve armonisi ±3 sn boyunca birbirine en çok benzeyen aday çiftler
    bulunur; sonra her adayın son anı vuruşlar örtüşecek biçimde kaydırılır. Tını ve ritim puanı en yüksek aday kazanır.
    """
    f, kare = ozellikler(x)
    n = len(f)
    yari = int(3 / kare)
    ilk = int(bas_payi / kare)
    son_sinir = n - int(son_payi / kare) - int(1 / kare)
    en_kisa_k = int(en_kisa / kare)
    adaylar = []
    for gecikme in range(en_kisa_k, son_sinir - ilk):
        a = np.arange(ilk, son_sinir - gecikme)
        if len(a) < 2 * yari + 1:
            break
        kosegen = np.einsum("ij,ij->i", f[a], f[a + gecikme])
        ort = np.convolve(kosegen, np.ones(2 * yari + 1) / (2 * yari + 1), mode="valid")
        # Uzun döngü az tekrar demek: benzerlik eşitken uzun olan seçilsin.
        puan = ort + .02 * gecikme / n
        for i in np.argsort(puan)[-3:]:
            adaylar.append((float(puan[i]), int(a[i + yari]), int(a[i + yari] + gecikme)))
    adaylar.sort(reverse=True)
    secilen = []
    for aday in adaylar:
        if all(abs(aday[1] - s[1]) > 2 / kare or abs(aday[2] - s[2]) > 2 / kare for s in secilen):
            secilen.append(aday)
        if len(secilen) == 80:
            break
    mono = x.mean(axis=0)
    on = onset_zarfi(mono)
    en_iyi = None
    for puan, bas_k, son_k in secilen:
        bas = bas_k * kare
        son, ritim = ritim_hizala(on, bas, son_k * kare)
        toplam = puan + .8 * ritim
        if en_iyi is None or toplam > en_iyi[0]:
            en_iyi = (toplam, bas, son, puan, ritim)
    _, bas, son, puan, ritim = en_iyi
    # Örnek düzeyinde ince ayar: son anı ±6 ms içinde, bas anının dalga biçimine en çok benzediği yere kaydırılır.
    a0, b0 = int(bas * SR), int(son * SR)
    w = int(.1 * SR)
    oyna = int(.006 * SR)
    ref = mono[a0 - w:a0 + w]
    puanlar = [float(np.dot(ref, mono[b0 + d - w:b0 + d + w])) for d in range(-oyna, oyna + 1)]
    b0 += int(np.argmax(puanlar)) - oyna
    return {"bas": a0, "son": b0, "benzerlik": round(puan, 3), "ritim": round(ritim, 3)}


def dongu_yap(x: np.ndarray, bas: int, son: int) -> np.ndarray:
    """[bas, son) bölümü; sonu, bas anının öncesiyle eş güçlü çapraz geçer. Döngü 0'dan dikişsiz başa döner."""
    c = int(CAPRAZ * SR)
    y = x[:, bas:son].copy()
    t = np.linspace(0, np.pi / 2, c)
    y[:, -c:] = x[:, son - c:son] * np.cos(t) + x[:, bas - c:bas] * np.sin(t)
    return y


def son_sonmesi(x: np.ndarray, sure: float = 2.0) -> np.ndarray:
    n = min(int(sure * SR), x.shape[1])
    y = x.copy()
    y[:, -n:] *= np.cos(np.linspace(0, np.pi / 2, n)) ** 2
    return y


def duzeyle(x: np.ndarray) -> tuple[np.ndarray, float]:
    kazanc = 10 ** ((HEDEF_LUFS - lufs(x)) / 20)
    y = x * kazanc
    tepe = np.abs(y).max()
    if tepe > TEPE:
        # Yalnız eşik üstü bölgede yumuşak sınırlama: tanh dizi, eşiğin altını değiştirmez.
        esik = TEPE * .8
        a = np.abs(y)
        asan = a > esik
        y[asan] = np.sign(y[asan]) * (esik + (TEPE - esik) * np.tanh((a[asan] - esik) / (TEPE - esik)))
    return y, 20 * np.log10(kazanc)


def dikis(x: np.ndarray) -> float:
    fark = np.abs(np.diff(x, axis=1))
    return round(float(np.max(np.abs(x[:, 0] - x[:, -1])) / (np.percentile(fark, 99.5) + 1e-9)), 3)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--yalniz")
    ap.add_argument("--onizleme", action="store_true")
    args = ap.parse_args()
    veri = json.loads(VERI.read_text(encoding="utf-8"))
    yalniz = set(args.yalniz.split(",")) if args.yalniz else None
    rapor = json.loads(RAPOR.read_text(encoding="utf-8")) if RAPOR.exists() else {}
    dikisler = []
    for ham in sorted(HAM.glob("M*.mp3")):
        ad = ham.stem
        if ad not in veri["parcalar"]:
            print(f"atlandı (muzik.json'da yok): {ad}")
            continue
        if yalniz and ad not in yalniz:
            continue
        x, kirpilan = sessizligi_kirp(oku(ham))
        bilgi = {"ham": ham.name, "ham_sure": round(x.shape[1] / SR + kirpilan, 2), "bastan_kirpilan": round(kirpilan, 2)}
        if veri["parcalar"][ad]["dongu"]:
            sure = x.shape[1] / SR
            secim = dongu_bul(x, en_kisa=max(60, .45 * sure), bas_payi=8, son_payi=min(30, .15 * sure))
            y = dongu_yap(x, secim["bas"], secim["son"])
            bilgi.update(dongu_bas=round(secim["bas"] / SR, 2), dongu_son=round(secim["son"] / SR, 2),
                         benzerlik=secim["benzerlik"], ritim=secim["ritim"])
        else:
            y = son_sonmesi(x)
        y, kazanc = duzeyle(y)
        if veri["parcalar"][ad]["dongu"]:
            bilgi["dikis"] = dikis(y)
            dikisler.append(np.hstack([y[:, -6 * SR:], y[:, :6 * SR], np.zeros((2, SR), np.float32)]))
        ogg_yaz(y, HEDEF / f"{ad}.ogg")
        bilgi.update(sure=round(y.shape[1] / SR, 2), kazanc_db=round(kazanc, 2), lufs=round(lufs(y), 1),
                     tepe_db=round(float(20 * np.log10(np.abs(y).max())), 2), boyut=(HEDEF / f"{ad}.ogg").stat().st_size)
        rapor[ad] = bilgi
        print(ad, bilgi)
        if ad == "M01_cinarin_yemini":
            donus = son_sonmesi(y[:, :int(DONUS_SURESI * SR)], 5)
            ogg_yaz(donus, HEDEF / "M01_donus.ogg")
            rapor["M01_donus"] = {"kaynak": ad, "sure": DONUS_SURESI, "boyut": (HEDEF / "M01_donus.ogg").stat().st_size}
    RAPOR.write_text(json.dumps(rapor, ensure_ascii=False, indent=1), encoding="utf-8")
    if args.onizleme and dikisler:
        mp3_yaz(np.hstack(dikisler), ONIZLEME / "dikisler.mp3")


if __name__ == "__main__":
    main()
