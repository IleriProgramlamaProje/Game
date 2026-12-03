"""Godot'ta kullanılacak SVG katmanlarını HTML çiziminden çıkarır."""
import re
from pathlib import Path

SOURCE = Path(__file__).with_name("ortamlar.html")
DESTINATION = SOURCE.parents[2] / "game/Assets/hikaye/acilis"


def main():
    layers = re.findall(r'<svg\b[^>]*\bdata-layer="([a-z_]+)"[^>]*>.*?</svg>',
                        SOURCE.read_text(encoding="utf-8"), re.DOTALL)
    if not layers or len(layers) != len(set(layers)):
        raise ValueError("Katman adları boş olamaz ve benzersiz olmalı.")
    DESTINATION.mkdir(parents=True, exist_ok=True)
    for match in re.finditer(r'(<svg\b[^>]*?) data-layer="([a-z_]+)"([^>]*>.*?</svg>)',
                             SOURCE.read_text(encoding="utf-8"), re.DOTALL):
        prefix, name, body = match.groups()
        (DESTINATION / f"{name}.svg").write_text(prefix + body + "\n", encoding="utf-8")


if __name__ == "__main__":
    main()
