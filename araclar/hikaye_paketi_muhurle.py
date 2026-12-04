"""Hikâye manifestindeki içerik özetini hesaplar ve doğrular."""

import argparse
import hashlib
import json
import re
from pathlib import Path


HASH_ALANI = re.compile(rb'("content_hash"\s*:\s*")([0-9a-f]{64})(")')
SABIT_DOSYALAR = (
    "karakterler.json", "denge.json", "chapterlar.json", "sahneler.json",
    "gunluk.json", "kart_havuzlari.json", "devletler.json", "varliklar.json",
)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("paket", type=Path)
    parser.add_argument("--ortak", type=Path, help="Paylaşılan oyun verisi dizini")
    parser.add_argument("--check", action="store_true")
    args = parser.parse_args()

    manifest_yolu = args.paket / "manifest.json"
    manifest_bytes = manifest_yolu.read_bytes()
    manifest = json.loads(manifest_bytes)
    eslesmeler = list(HASH_ALANI.finditer(manifest_bytes))
    if len(eslesmeler) != 1 or eslesmeler[0][2].decode("ascii") != manifest["content_hash"]:
        parser.error("Manifestte tek bir geçerli content_hash alanı gerekli.")

    dosyalar = [*SABIT_DOSYALAR, *manifest["dugum_dosyalari"], manifest["deste"]]
    if not manifest.get("kesit"):
        dosyalar.append("finaller.json")
    ortak_dosyalar = manifest.get("ortak_dosyalar")
    if ortak_dosyalar is not None and (args.ortak is None or not set(ortak_dosyalar) <= set(dosyalar)):
        parser.error("Manifestteki ortak dosyalar için geçerli --ortak dizini gerekli.")
    for secimli in ("ozel_kartlar", "epilog_albumu", "varlik_envanteri", "onceki_denge"):
        if manifest.get(secimli) is not None:
            dosyalar.append(manifest[secimli])
    ozetler = {"manifest.json": hashlib.sha256(HASH_ALANI.sub(rb'\g<1>' + b"0" * 64 + rb'\g<3>', manifest_bytes)).hexdigest()}
    for ad in dosyalar:
        if not re.fullmatch(r"[A-Za-z0-9_.-]+(?:/[A-Za-z0-9_.-]+)*", ad) or any(
            parca in (".", "..") for parca in ad.split("/")
        ) or not ad.endswith(".json") or ad in ozetler:
            parser.error(f"Geçersiz veya yinelenen paket dosyası: {ad!r}")
        yol = args.paket / ad
        if ortak_dosyalar is not None and ad in ortak_dosyalar:
            yol = args.ortak / ad
        elif ortak_dosyalar is None and not yol.is_file() and args.ortak is not None:
            yol = args.ortak / ad
        ozetler[ad] = hashlib.sha256(yol.read_bytes()).hexdigest()

    girdi = "".join(f"{ad}\t{ozetler[ad]}\n" for ad in sorted(ozetler))
    ozet = hashlib.sha256(girdi.encode("utf-8")).hexdigest()
    if args.check:
        if ozet != manifest["content_hash"]:
            parser.error(f"Manifest içerik özeti uyuşmuyor. Hesaplanan: {ozet}")
    else:
        manifest_yolu.write_bytes(HASH_ALANI.sub(rb'\g<1>' + ozet.encode("ascii") + rb'\g<3>', manifest_bytes))
    print(f'{manifest["content_version"]} {ozet}')


if __name__ == "__main__":
    main()
