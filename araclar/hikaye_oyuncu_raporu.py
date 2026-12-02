"""Anonim tam oynanış ölçümlerini bölüm ve oturum bazında özetler."""

import argparse
import csv
import json
from pathlib import Path
import re
from statistics import median


SURELER = ("s1_saniye", "s2_saniye", "s3_saniye")
SAYILAR = (*SURELER, "karar")
SUTUNLAR = {"kod", "tur", "bolum", *SAYILAR}


def ozet(degerler):
    return {"medyan": median(degerler), "en_az": min(degerler), "en_cok": max(degerler)}


def hesapla(dosya):
    satirlar = csv.DictReader(dosya)
    if set(satirlar.fieldnames or []) != SUTUNLAR or len(satirlar.fieldnames) != len(SUTUNLAR):
        raise ValueError("CSV sütunları kod,tur,bolum,s1_saniye,s2_saniye,s3_saniye,karar olmalı.")
    oyuncular = {}
    for n, satir in enumerate(satirlar, start=2):
        if None in satir or any(deger is None for deger in satir.values()):
            raise ValueError(f"Satır {n}: ölçüm sütunları eksik veya fazla.")
        kod, tur, bolum = satir["kod"], satir["tur"], satir["bolum"]
        if not re.fullmatch(r"P[0-9]{2,4}", kod) or tur not in {"ilk", "tekrar"} or bolum not in "123456" or len(bolum) != 1:
            raise ValueError(f"Satır {n}: anonim P kodu, ilk/tekrar türü ve 1–6 bölüm gerekli.")
        try:
            degerler = {alan: int(satir[alan]) for alan in SAYILAR}
        except ValueError as hata:
            raise ValueError(f"Satır {n}: bütün ölçümler tam sayı olmalı.") from hata
        if min(degerler.values()) < 0 or degerler["karar"] == 0 or sum(degerler[a] for a in SURELER) == 0:
            raise ValueError(f"Satır {n}: bölümün süresi veya karar sayısı geçersiz.")
        oyuncu = oyuncular.setdefault(kod, {"tur": tur, "bolumler": {}})
        if oyuncu["tur"] != tur or bolum in oyuncu["bolumler"]:
            raise ValueError(f"Satır {n}: yinelenen bölüm veya değişen oyuncu türü.")
        oyuncu["bolumler"][bolum] = degerler
    for kod, oyuncu in oyuncular.items():
        if len(oyuncu["bolumler"]) != 6:
            raise ValueError(f"{kod}: altı bölüm tamamlanmalı.")
        oyuncu["aktif_saniye"] = sum(v[a] for v in oyuncu["bolumler"].values() for a in SURELER)
        oyuncu["karar"] = sum(v["karar"] for v in oyuncu["bolumler"].values())
    sonuc = {"oturumlar": oyuncular}
    for tur in ("ilk", "tekrar"):
        grup = [p for p in oyuncular.values() if p["tur"] == tur]
        if not grup:
            sonuc[tur] = {"oyuncu": 0}
            continue
        sonuc[tur] = {
            "oyuncu": len(grup),
            "aktif_saniye": ozet([p["aktif_saniye"] for p in grup]),
            "karar": ozet([p["karar"] for p in grup]),
            "bolumler": {b: {a: ozet([p["bolumler"][b][a] for p in grup]) for a in SAYILAR} for b in "123456"},
        }
    ilk = sonuc["ilk"]
    sonuc["orneklem_tamam"] = ilk["oyuncu"] >= 3 and sonuc["tekrar"]["oyuncu"] > 0
    sonuc["ilk_oyun_medyan_hedefte"] = 18_000 <= ilk["aktif_saniye"]["medyan"] <= 25_200 if ilk["oyuncu"] else None
    sonuc["karar_hedefi_disinda"] = sorted(kod for kod, p in oyuncular.items() if not 180 <= p["karar"] <= 220)
    return sonuc


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("csv", type=Path)
    parser.add_argument("--apk-sha256", required=True)
    args = parser.parse_args()
    if not re.fullmatch(r"[0-9a-f]{64}", args.apk_sha256):
        parser.error("APK SHA-256 küçük onaltılık biçimde olmalı.")
    with args.csv.open(encoding="utf-8-sig", newline="") as dosya:
        try:
            sonuc = hesapla(dosya)
        except ValueError as hata:
            parser.error(str(hata))
    print(json.dumps({"apk_sha256": args.apk_sha256, **sonuc}, ensure_ascii=False, indent=2))


if __name__ == "__main__":
    main()
