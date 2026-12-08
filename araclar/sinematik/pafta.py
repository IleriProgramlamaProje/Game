"""Sahne karelerini yan yana dizip tek bir pafta görseli yapar (görsel doğrulama için).

Kullanım: python araclar/sinematik/pafta.py cikti.png ch01_s03-2.png ch01_s03-22.png ...
Göreli adlar game/.godot/testler/kareler/ altında aranır.
"""
import sys
from pathlib import Path

from PIL import Image, ImageDraw

KARELER = Path(__file__).resolve().parents[2] / "game/.godot/testler/kareler"


def main():
    cikti, adlar = sys.argv[1], sys.argv[2:]
    resimler = [Image.open(a if Path(a).is_absolute() else KARELER / a).convert("RGB") for a in adlar]
    sutun, en = min(4, len(resimler)), 300
    boy = int(resimler[0].height * en / resimler[0].width)
    satir = (len(resimler) + sutun - 1) // sutun
    pafta = Image.new("RGB", (sutun * en, satir * (boy + 18)), "white")
    ciz = ImageDraw.Draw(pafta)
    for i, (ad, resim) in enumerate(zip(adlar, resimler)):
        x, y = (i % sutun) * en, (i // sutun) * (boy + 18)
        pafta.paste(resim.resize((en, boy), Image.LANCZOS), (x, y + 18))
        ciz.text((x + 4, y + 3), Path(ad).stem, fill="black")
    pafta.save(cikti)


if __name__ == "__main__":
    main()
