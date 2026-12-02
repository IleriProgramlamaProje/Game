"""Android beta ihracını ve kamuya açık paket politikasını doğrular."""

import argparse
from collections import Counter
import json
from pathlib import Path
import re
import subprocess
import tempfile
from zipfile import ZipFile


KOK = Path(__file__).resolve().parent.parent
OYUN = KOK / "game"
VERI = OYUN / "Veri"
SENARYO = VERI / "Hikaye/Senaryo"
REMAP = re.compile(r'^path(?:\.[^\s=]+)?\s*=\s*"res://([^"]+)"', re.MULTILINE)


def kart_lisanslari(dosyalar):
    sayaclar = {}
    for yol, icerik in sorted(dosyalar):
        veri = json.loads(icerik)
        kartlar = veri.get("kartlar", []) if isinstance(veri, dict) else veri
        if isinstance(kartlar, list):
            sayac = Counter(k.get("lisans") for k in kartlar if isinstance(k, dict) and "lisans" in k)
            if sayac:
                sayaclar[yol] = sayac
    return sayaclar


def kamu_kontrolu(dosyalar):
    yasak = [(yol, sayac["sadece_ders"]) for yol, sayac in kart_lisanslari(dosyalar).items()
             if sayac["sadece_ders"]]
    if yasak:
        ayrinti = ", ".join(f"{yol} ({sayi})" for yol, sayi in yasak)
        raise SystemExit(f"Kamu ihracı engellendi. Sadece ders lisanslı kartlar: {ayrinti}")


def paket_kontrolu(apk_yolu, kamu=False):
    with ZipFile(apk_yolu) as apk:
        isimler = set(apk.namelist())
        # Bütün JSON kaynakları dışa aktarım filtresine girmeli ve aynı baytları taşımalı.
        for yol in sorted(VERI.rglob("*.json")):
            giris = "assets/" + yol.relative_to(OYUN).as_posix()
            if giris not in isimler or apk.read(giris) != yol.read_bytes():
                raise SystemExit(f"APK verisi eksik veya farklı: {giris}")
        varliklar = json.loads((SENARYO / "varliklar.json").read_text(encoding="utf-8"))
        for id, res in varliklar.items():
            varlik = "assets/" + res.removeprefix("res://")
            esleme = next((p for p in (varlik + ".import", varlik + ".remap") if p in isimler), None)
            if esleme:
                yollar = REMAP.findall(apk.read(esleme).decode("utf-8"))
                if not yollar or any("assets/" + yol not in isimler for yol in yollar):
                    raise SystemExit(f"APK yeniden eşleme hedefi eksik: {id} ({esleme})")
            elif varlik not in isimler:
                raise SystemExit(f"APK varlığı eksik: {id} ({res})")
        if kamu:
            kamu_kontrolu((n, apk.read(n)) for n in isimler if n.startswith("assets/") and n.endswith(".json"))
        print(f"APK içindeki tüm oyun JSON dosyaları ve {len(varliklar)} varlık eşlemesi doğrulandı.")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--kamu", action="store_true", help="Kamuya açık release lisans politikasını uygula")
    parser.add_argument("--apk", type=Path, help="Hazır APK dosyasını doğrula")
    parser.add_argument("--godot", type=Path, help="Android ihracı için Godot .NET yolu")
    parser.add_argument("--cikti", type=Path, help="Yeni APK dosyası")
    args = parser.parse_args()
    if args.apk and args.godot or bool(args.godot) != bool(args.cikti) or not (args.apk or args.godot or args.kamu):
        parser.error("--apk veya --godot ile --cikti verin. Tek başına --kamu ön kontrolü çalıştırır.")
    if args.kamu and not args.apk:
        kamu_kontrolu((p.relative_to(OYUN).as_posix(), p.read_bytes()) for p in VERI.rglob("*.json"))
    if args.apk:
        paket_kontrolu(args.apk, args.kamu)
    if args.godot:
        cikti = args.cikti.resolve()
        if cikti.suffix != ".apk" or cikti.exists():
            parser.error("--cikti henüz var olmayan bir .apk dosyası olmalı.")
        cikti.parent.mkdir(parents=True, exist_ok=True)
        with tempfile.TemporaryDirectory(prefix="buyruk-android-", dir=cikti.parent) as tmp:
            aday = Path(tmp) / "buyruk.apk"
            mod = "--export-release" if args.kamu else "--export-debug"
            subprocess.run([str(args.godot.resolve()), "--headless", "--path", str(OYUN), mod, "Android", str(aday)],
                           check=True)
            paket_kontrolu(aday, args.kamu)
            aday.rename(cikti)


if __name__ == "__main__":
    main()
