"""Tam hikâye paketinin PDF envanterini ve varlık dosyalarını doğrular."""

import hashlib
import json
import re
import subprocess
from pathlib import Path


KOK = Path(__file__).resolve().parent.parent
PAKET = KOK / "game/Veri/Hikaye/Senaryo"
SAHNE = re.compile(r"^\s*(I|II|III|IV|V|VI)\.(\d+\w*)\s+—\s+")
KART = re.compile(
    r"^C(\d{3}) / [^\n]+? • ([^•\n]+) • [^\n]+\n(.*?)\n"
    r"A · (.*?) — (.*?)\nB · (.*?) — (.*?)\nEtki / koşul:",
    re.MULTILINE | re.DOTALL,
)


def pdf(ad, ilk, son):
    metin = subprocess.check_output(
        ["pdftotext", "-f", str(ilk), "-l", str(son), "-layout", KOK / "docs/senaryo" / ad, "-"],
        encoding="utf-8",
    )
    return [l.strip() for l in metin.splitlines() if l.strip() and
            not l.startswith(("BUYRUK /", "Anlatı metni /", "Ekip içi"))]


def oku(ad):
    return json.loads((PAKET / ad).read_text(encoding="utf-8"))


def duz(metin):
    return " ".join(metin.split())


def gerekli(durum, mesaj):
    if not durum:
        raise SystemExit(mesaj)


def main():
    beklenen_sahneler = {
        f"{eslesme[1]}.{eslesme[2]}" for satir in pdf("Buyruk-Senaryo.pdf", 6, 70)
        if (eslesme := SAHNE.match(satir))
    }
    sahneler = {s["source_ref"] for s in oku("sahneler.json")}
    gerekli(sahneler == beklenen_sahneler and len(sahneler) == 65,
             f"Sahne farkı: {sahneler ^ beklenen_sahneler}")

    kartlar = oku("ozel_kartlar.json")
    kaynak_kartlar = list(KART.finditer("\n".join(pdf("Buyruk-Gelistirici-Dokumani.pdf", 33, 55))))
    gerekli(len(kartlar) == len(kaynak_kartlar) == 134, "134 kaynak kart bulunamadı.")
    for kart, kaynak in zip(kartlar, kaynak_kartlar, strict=True):
        id, referans, metin, a, sonuc_a, b, sonuc_b = kaynak.groups()
        gerekli(
            (kart["id"], kart["source_ref"], kart["text"]) == (f"C{id}", duz(referans), duz(metin)) and
            [(s["id"], s["label"], s["result"]) for s in kart["options"]] ==
            [("A", duz(a), duz(sonuc_a)), ("B", duz(b), duz(sonuc_b))],
            f"{kart['id']} kaynak metninden veya A/B sonucundan farklı.",
        )
    dugum_kartlari = [d["kart_id"] for f in oku("manifest.json")["dugum_dosyalari"] for d in oku(f) if "kart_id" in d]
    gerekli(sorted(dugum_kartlari) == [f"C{n:03}" for n in range(1, 127)], "Özel kartların düğüm eşleşmesi eksik.")

    epiloglar = oku("epiloglar.json")
    kaynak_epilog = duz(" ".join(pdf("Buyruk-Senaryo.pdf", 71, 74)))
    gerekli(len(epiloglar) == len({e["karakter_id"] for e in epiloglar}) == 31, "31 tekil karakter epilogu gerekli.")
    gerekli(all(y in {v["metin"] for e in epiloglar for v in e["varyantlar"]}
                 for y in re.findall("“([^”]+)”", kaynak_epilog)), "Bir kaynak epilogu eksik.")

    varliklar = oku("varliklar.json")
    varlik_envanteri = oku("varlik_envanteri.json")
    gerekli(set(varliklar) == {e["id"] for e in varlik_envanteri}, "Varlık envanterinde yol eksik.")
    for varlik in varlik_envanteri:
        gerekli(varlik["kaynak"] == varliklar[varlik["id"]], f"{varlik['id']} varlık yolu farklı.")
        yol = KOK / "game" / varliklar[varlik["id"]].removeprefix("res://")
        gerekli(hashlib.sha256(yol.read_bytes()).hexdigest() == varlik["sha256"],
                 f"{varlik['id']} varlık özeti farklı.")
    print(f"65 kaynak sahne, 134 kart, 31 karakter epilogu ve {len(varlik_envanteri)} varlık özeti doğrulandı.")


if __name__ == "__main__":
    main()
