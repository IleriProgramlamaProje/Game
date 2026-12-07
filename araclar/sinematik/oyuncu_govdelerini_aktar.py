"""Build the cinematic bodies and the card portraits from the existing vector art."""

import json
import re
import xml.etree.ElementTree as ET
from pathlib import Path

GAME = Path(__file__).resolve().parents[2] / "game"
PORTRAITS = GAME / "Assets/karakterler"
CINEMATICS = GAME / "Assets/hikaye/acilis"
NS = "http://www.w3.org/2000/svg"
TILE_W, TILE_H, COLUMNS = 80, 112, 6

# These accessories are drawn at the hand or on the set when the scene uses them.
PORTRAIT_DETAILS = {
    "aras": ("hukumdar_bey", "#8E2433", "#E6B422", "#E8B98C", 35, 43.75),
    "selcen": ("senaryo_selcen", "#1E6B52", "#D9A94A", "#F0C9A4", 38, 45.7),
    "narin": ("senaryo_narin", "#2E2C3E", "#BFC4CB", "#CFA581", 38, 45.6),
    "togan": ("senaryo_togan", "#6A6B4C", "#55563C", "#D9A77C", 38, 45.8),
    "selim": ("vezir", "#2F4A7D", "#B6A884", "#E8B98C", 38, 45.7),
    "idris": ("kadi", "#6E4E36", "#4F3726", "#E8B98C", 38, 45.7),
    "elif": ("baskatip_kadin", "#3D5A80", "#A99064", "#E8B98C", 38, 45.7),
    "suna": ("elci_kadin", "#7FA7CC", "#C7CDD4", "#E8B98C", 38, 45.7),
    "timur": ("beylerbeyi", "#33363D", "#D4AF61", "#E0B088", 38, 45.7),
    "cemal": ("soytari", "#C0392B", "#DFB456", "#EBC09A", 38, 45.5),
    "alper": ("akinci_beyi", "#7A5232", "#A98357", "#E8B98C", 38, 45.7),
    "sungur": ("kale_kumandani", "#5B6770", "#8998AA", "#E0B088", 38, 45.7),
    "aylin": ("gozcu_basi_kadin", "#5A4636", "#3B2A1E", "#E0B088", 38, 45.7),
    "gokce": ("ciftci_kadin", "#9A7650", "#A9906A", "#D9A67A", 38, 45.7),
    "umay": ("bas_hekim_kadin", "#E3D3B0", "#B9A47E", "#E8B98C", 38, 45.7),
    "deniz": ("ozan", "#2E5E9E", "#B3392F", "#E0B088", 38, 45.7),
    "kaya": ("coban", "#8B6B4A", "#5A4A38", "#D9A67A", 38, 45.7),
    "kemal": ("defterdar", "#6E2236", "#CCA562", "#E8B98C", 38, 45.7),
    "savci": ("kervan_basi", "#8A5A34", "#5A3A22", "#C99068", 38, 45.7),
    "demir": ("demirci_usta", "#4A4A4A", "#A38270", "#D9A67A", 38, 45.7),
    "cicek": ("hanci_kadin", "#9C4A2F", "#EAC4A0", "#E8B98C", 38, 45.7),
    "orhan": ("senaryo_orhan", "#743132", "#C3A680", "#CA9870", 38, 45.8),
    "ahu": ("senaryo_ahu", "#9A2228", "#C3C9D0", "#DDA97E", 38, 45.7),
    "kutalmis": ("senaryo_kutalmis", "#415B77", "#C3A680", "#CF9C70", 38, 45.8),
    "eren": ("senaryo_eren", "#46566E", "#8C6A44", "#DBB389", 38, 45.7),
    "aras_cocuk": ("senaryo_aras_cocuk", "#963B43", "#D7AB44", "#E8B98C", 38, 45.7),
    "aras_genc": ("senaryo_aras_genc", "#8E2433", "#E6B422", "#E8B98C", 38, 45.7),
    "ahu_cocuk": ("senaryo_ahu_cocuk", "#B0353A", "#C3C9D0", "#DDA97E", 38, 45.7),
    "ahu_genc": ("senaryo_ahu_genc", "#9A2228", "#C3C9D0", "#DDA97E", 38, 45.7),
    "togan_cocuk": ("senaryo_togan_cocuk", "#586D50", "#C29353", "#D9A77C", 38, 45.7),
    "togan_genc": ("senaryo_togan_genc", "#6A6B4C", "#55563C", "#D9A77C", 38, 45.7),
    "selcen_genc": ("senaryo_selcen_genc", "#2A7D60", "#E6B422", "#F0C9A4", 38, 45.7),
    "turgut": ("sinir_beyi", "#2F5238", "#D9C9A3", "#C99068", 38, 45.7),
    "batur": ("senaryo_batur", "#79583A", "#D2A256", "#BD8D66", 38, 45.8),
    "mahmud": ("ahi_babasi", "#344F3A", "#8A9A7A", "#E8B98C", 38, 45.7),
    "leyla": ("tuccar_kadin", "#5E3A7E", "#D4AD63", "#D9A67A", 38, 45.7),
    "aras_yolcu": ("aras_yolcu", "#8A7460", "#AB927B", "#E8B98C", 35, 43.75),
    "deniz_yasli": ("senaryo_deniz_yasli", "#2E5E9E", "#B3392F", "#E0B088", 38, 45.7),
    "korkut": ("koy_yaslisi", "#B08D57", "#8E6B4D", "#E0B088", 38, 45.7),
    "yunus": ("dervis", "#8A6F55", "#5E4A38", "#E0B088", 38, 45.7),
    "selcen_kolyesiz": ("senaryo_selcen", "#1E6B52", "#D9A94A", "#F0C9A4", 38, 45.7),
    "eren_yoksul": ("senaryo_eren_yoksul", "#7C6A55", "#5E5040", "#DBB389", 38, 45.7),
    "selim_sanik": ("senaryo_selim_sanik", "#8C8476", "#6E675C", "#E8B98C", 38, 45.7),
}

# Held props are marked class="aksesuar" (rol_portrelerini_ciz.py); the cinematic draws them at the hand.
# The older scenario drawings still identify theirs by coordinates.
ACCESSORIES = {
    "deniz_yasli": {"M-8 79", "-13"}, "ahu_cocuk": {"M18 74"}, "togan_cocuk": {"m14 74"},
}

BEARDED = {"aras", "aras_yolcu", "selim", "selim_sanik", "idris", "timur", "togan", "orhan", "kutalmis", "batur",
           "turgut", "korkut", "yunus", "kemal", "mahmud", "savci", "demir", "sungur"}
ARM_PATHS = ("M-19 52-28", "M-19 54 L-27", "M19 54 L27", "M-19 53l-9 23")
MOUTH_START = re.compile(r"^M-(?:4|6|7|8|9|10) (?:41|43|44|45)(?:[Qq ])")
ROUND_BEARD = re.compile(r"^M-9 44 Q0 (\d+) 9 44 Z$")
ANGULAR_BEARD = "M-12 41q12 5 24 0"


def plain_svg(path):
    root = ET.parse(path).getroot()
    for element in root.iter():
        element.tag = element.tag.removeprefix(f"{{{NS}}}")
    return root


def take_portrait(path, actor, eyes):
    root = plain_svg(path)
    translation, scale = 0., 1.
    if root.find("g[@transform]") is not None:
        transform = root.find("g[@transform]").get("transform")
        y, factor = re.fullmatch(r"translate\(0 ([-.\d]+)\) scale\(([-.\d]+)\)", transform).groups()
        translation, scale = float(y), float(factor)

    eyes_removed = 0
    for parent in root.iter():
        for item in list(parent):
            x = item.get("cx", "")
            y = item.get("cy", "")
            d = item.get("d", "")
            item_x = item.get("x", item.get("x1", x))
            accessory = item.get("class") == "aksesuar" or any(
                d.startswith(a) if a[0].lower() == "m" else item_x == a for a in ACCESSORIES.get(actor, ()))
            static_eye = item.tag == "circle" and x in ("-5", "5", "-4", "4") and y == str(eyes)
            static_hand = item.tag == "circle" and ((x in ("-22", "22") and y == "81")
                                                    or (actor == "aras_yolcu" and x in ("-23", "23") and y == "80"))
            eyes_removed += static_eye
            sabit_kolye = actor == "selcen_kolyesiz" and item.get("class") == "kolye"
            static_mouth = MOUTH_START.match(d) and (actor not in BEARDED or item.get("fill") == "none")
            if item.tag == "title" or accessory or static_eye or static_hand or static_mouth or sabit_kolye or d.startswith(ARM_PATHS):
                parent.remove(item)
    if eyes_removed != 2:
        # A missed eye stays in the atlas under the animated face: the cinematic shows two pairs of eyes.
        raise ValueError(f"{actor}: gövde atlasında y={eyes} üzerinde iki sabit göz bulunmalı, {eyes_removed} bulundu.")

    if actor in {"aras", "aras_yolcu"}:
        # The rehearsal's moustache and small mouth opening preserve Aras’s original silhouette.
        overlay = plain_svg(CINEMATICS / "aras_mimik_alt_yuz.svg")
        if actor == "aras_yolcu":
            # Keep the hood in front of the face overlay.
            baslik = next((i for i, item in enumerate(root) if item.get("d", "").startswith("M-18 33")))
            for i, item in enumerate(overlay):
                root.insert(baslik + i, item)
        else:
            root.extend(list(overlay))

    return root, translation, scale


def take_card_portrait(path, actor):
    root = plain_svg(path)
    eyes_removed = 0
    for parent in root.iter():
        for item in list(parent):
            path_start = item.get("d", "")
            eye = (item.tag == "circle" and item.get("cx") in ("-5", "5", "-4", "4")
                   and item.get("cy") in ("35", "36", "37", "38"))
            eyes_removed += eye
            mouth = MOUTH_START.match(path_start) and (
                actor not in BEARDED or item.get("fill") == "none")
            aras_face = actor == "aras" and path_start.startswith(("M-9 41", "M-8 41"))
            if item.tag == "title" or eye or mouth or aras_face:
                parent.remove(item)
            elif actor in BEARDED and (beard := ROUND_BEARD.fullmatch(path_start)):
                item.set("d", f"M-9 44 Q-6 48.7 0 48.9 Q6 48.7 9 44 Q0 {beard[1]} -9 44 Z")
            elif actor in BEARDED and path_start.startswith(ANGULAR_BEARD):
                item.set("d", "M-12 41 Q-9 45-5.2 46 Q-3.4 49 0 49.2 Q3.4 49 5.2 46 Q9 45 12 41"
                         + path_start[len(ANGULAR_BEARD):])
    if eyes_removed != 2:
        raise ValueError(f"{actor} portresinde kaldırılacak iki sabit göz bulunmalı.")
    if actor == "aras":
        root.extend(list(plain_svg(CINEMATICS / "aras_mimik_alt_yuz.svg")))
    return root


def main():
    count = len(PORTRAIT_DETAILS) + 1
    height = ((count + COLUMNS - 1) // COLUMNS) * TILE_H
    sheet = ET.Element("svg", xmlns=NS, width=str(TILE_W * COLUMNS * 3), height=str(height * 3),
                       viewBox=f"0 0 {TILE_W * COLUMNS} {height}")
    cards = ET.Element("svg", sheet.attrib)
    card_actors = {person["id"] for person in json.loads(
        (GAME / "Veri/Hikaye/Senaryo/karakterler.json").read_text(encoding="utf-8"))}
    if missing := card_actors - PORTRAIT_DETAILS.keys():
        raise ValueError(f"Kart portresi eksik: {sorted(missing)}")
    records = {}

    for actor, (source, sleeve, cuff, skin, eyes, mouth) in PORTRAIT_DETAILS.items():
        dizin = CINEMATICS if actor == "aras_yolcu" else PORTRAITS
        svg, translation, scale = take_portrait(dizin / f"{source}.svg", actor, eyes)
        index = len(records)
        group = tile(sheet, index, actor)
        group.extend(list(svg))
        if actor in card_actors:
            portrait = take_card_portrait(PORTRAITS / f"{source}.svg", actor)
            tile(cards, index, actor).extend(list(portrait))
        records[actor] = {"Index": index, "Kumas": sleeve, "Manset": cuff, "Ten": skin,
                          "GozY": eyes, "AgizY": mouth, "PortreY": translation, "PortreOlcegi": scale}

    # The founders share one profile and retain their original individual costume tints in Godot.
    profile = plain_svg(CINEMATICS / "kardes.svg")
    arm = ("M73 65", "M102 108", "M22 79", "M72 29")
    index = len(records)
    group = ET.SubElement(tile(sheet, index, "kardes"), "g", transform="translate(-40 0) scale(.701754 .516129)")
    group.extend(part for part in profile if not part.get("d", "").startswith(arm))
    records["kardes"] = {"Index": index, "Kumas": "#CFBEA4", "Manset": "#AB936E", "Ten": "#D3A581",
                        "GozY": 15.5, "AgizY": 21., "PortreY": 0., "PortreOlcegi": 1.}

    ET.indent(sheet, "  ")
    ET.indent(cards, "  ")
    (CINEMATICS / "oyuncu_govdeleri.svg").write_text(ET.tostring(sheet, encoding="unicode") + "\n")
    (CINEMATICS / "kart_portreleri.svg").write_text(ET.tostring(cards, encoding="unicode") + "\n")
    (GAME / "Veri/Hikaye/oyuncu_govdeleri.json").write_text(json.dumps(records, indent=2) + "\n")


def tile(sheet, index, label):
    x = index % COLUMNS * TILE_W + TILE_W / 2
    y = index // COLUMNS * TILE_H
    return ET.SubElement(sheet, "g", id=label, transform=f"translate({x:g} {y})")


if __name__ == "__main__":
    main()
