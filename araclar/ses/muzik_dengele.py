"""
Her sinematiğin müziğini o sahnenin ortam sesine göre dengeler ve sonucu `game/Veri/muzik.json` içindeki sahnenin
"db" alanına yazar.

Ölçü yükseklik farkıdır: müzik yatağının LUFS'u eksi sahnenin ortam katmanlarının ortalama LUFS'u. Hedef 5,5 dB:
müzik önde, ortam altında açıkça duyulur. Kalabalık avlu ya da çarşı gibi gürültülü sahnede müzik en çok 3 dB
yükselir, sessiz odada en çok 3 dB alçalır. Sahne efektleri ayrıca korunur: efekt çalarken müzik kanalı kısa süre
kısılır (MuzikYonetmeni).

Önce Godot'tan sahne sahne ortam dökümü alınır:
    Godot --headless --path game res://Testler/HikayeTesti.tscn -- --ortam-dokumu
sonra:
    python araclar/ses/muzik_dengele.py
"""
import json
import sys
from pathlib import Path

import numpy as np

sys.path.insert(0, str(Path(__file__).parent))
from muzik_hazirla import SR, lufs, oku  # noqa: E402

KOK = Path(__file__).resolve().parents[2]
VERI = KOK / "game/Veri/muzik.json"
DOKUM = Path(__file__).parent / "ortam_dokumu.json"
RAPOR = Path(__file__).parent / "muzik_denge_raporu.json"
KATMAN = KOK / "game/Assets/hikaye/ses/katman"
MUZIK = KOK / "game/Assets/muzik"

HEDEF_FARK = 5.5
SINIR = 3.0


def guc_toplami(duzeyler) -> float:
    duzeyler = [d for d in duzeyler if d == d]
    return 10 * np.log10(sum(10 ** (d / 10) for d in duzeyler)) if duzeyler else -90.0


def dongu_lufs(yol: Path, sure: float = 30) -> float:
    x = oku(yol)
    n = int(sure * SR)
    return lufs(np.tile(x, (1, n // x.shape[1] + 1))[:, :n])


def main():
    veri = json.loads(VERI.read_text(encoding="utf-8"))
    dokum = json.loads(DOKUM.read_text(encoding="utf-8"))
    katman_lufs, parca_lufs = {}, {}

    def katman(ad):
        if ad not in katman_lufs:
            katman_lufs[ad] = dongu_lufs(KATMAN / f"{ad}.ogg")
        return katman_lufs[ad]

    def parca(ad):
        if ad not in parca_lufs:
            klasor = "suno" if ad[0] == "M" and ad[1].isdigit() else "kod"
            parca_lufs[ad] = lufs(oku(MUZIK / klasor / f"{ad}.ogg")) + veri["parcalar"][ad]["db"]
        return parca_lufs[ad]

    rapor = {}
    for sahne_id, tarif in veri["sahneler"].items():
        tarif.pop("db", None)
        parcalar = tarif.get("parca") or []
        ornekler = dokum.get(sahne_id, {}).get("ornekler", [])
        if not parcalar or not ornekler:
            continue
        muzik = guc_toplami([parca(p) for p in parcalar])
        ortam = 10 * np.log10(np.mean([10 ** (guc_toplami([katman(k) + d for k, d in o.items()]) / 10) for o in ornekler]))
        fark = muzik - ortam
        ayar = float(np.clip(np.round((HEDEF_FARK - fark) * 2) / 2, -SINIR, SINIR))
        if ayar:
            tarif["db"] = ayar
        rapor[sahne_id] = {"muzik": round(muzik, 1), "ortam": round(float(ortam), 1), "fark": round(float(fark), 1),
                           "ayar": ayar, "sonraki_fark": round(float(fark + ayar), 1)}
    VERI.write_text(json.dumps(veri, ensure_ascii=False, indent=2), encoding="utf-8")
    RAPOR.write_text(json.dumps(rapor, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    farklar = [r["sonraki_fark"] for r in rapor.values()]
    print(f"{len(rapor)} sahne dengelendi; fark {min(farklar):.1f}–{max(farklar):.1f} dB, "
          f"ortanca {np.median(farklar):.1f} dB (önce {np.median([r['fark'] for r in rapor.values()]):.1f})")
    for sahne_id, r in sorted(rapor.items(), key=lambda t: t[1]["fark"]):
        if r["ayar"]:
            print(f"  {sahne_id:40s} fark {r['fark']:5.1f} → {r['sonraki_fark']:5.1f}  ({r['ayar']:+.1f} dB)")


if __name__ == "__main__":
    main()
