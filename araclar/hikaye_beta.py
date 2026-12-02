"""BUYRUK beta doğrulamasını boş bir kayıt dizininde çalıştırır."""

import argparse
import os
from pathlib import Path
import subprocess
import sys
import tempfile


KOK = Path(__file__).resolve().parent.parent
ARACLAR = KOK / "araclar"


def calistir(*komut, cwd=KOK, env=None):
    subprocess.run(komut, cwd=cwd, env=env, check=True)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--godot", required=True, type=Path)
    parser.add_argument("--rapor", required=True, type=Path)
    parser.add_argument("--ai-python", type=Path, help="Kardeş AI deposunun Python çalıştırıcısı")
    parser.add_argument("--apk", type=Path, help="Android beta APK dosyası")
    parser.add_argument("--mobil-kayit", type=Path, help="Sentetik Android test kayıtları için çıktı dizini")
    args = parser.parse_args()
    godot = str(args.godot.resolve())
    rapor = args.rapor.resolve()
    if args.ai_python:
        ai_python = args.ai_python.absolute()
        ai = KOK.parent / "AI"
        fixture = "Testler/Veri/kart_sozlesmesi_v2.json"
        if (KOK / "game" / fixture).read_bytes() != (ai / "ai/testler/veri/kart_sozlesmesi_v2.json").read_bytes():
            raise SystemExit("Game ve AI ortak kart örnekleri farklı.")
        calistir(str(ai_python), "-m", "pytest", "ai/testler", "-q", cwd=ai)
    calistir(sys.executable, str(ARACLAR / "hikaye_kaynagini_dogrula.py"))
    for paket, ortak in (("game/Veri/Hikaye", []),
                         ("game/Veri/Hikaye/IlkBuyruk", ["--ortak", "game/Veri/Hikaye"]),
                         ("game/Veri/Hikaye/Senaryo", ["--ortak", "game/Veri/Hikaye"]),
                         ("game/Testler/Veri/Hikaye", ["--ortak", "game/Veri/Hikaye"])):
        calistir(sys.executable, str(ARACLAR / "hikaye_paketi_muhurle.py"), paket, *ortak, "--check")
    if args.apk:
        calistir(sys.executable, str(ARACLAR / "hikaye_android.py"), "--apk", str(args.apk.resolve()))
    calistir("dotnet", "build", "game/Game.csproj")
    with tempfile.TemporaryDirectory(prefix="buyruk-beta-") as temp:
        env = os.environ | {f"XDG_{ad}_HOME": str(Path(temp) / ad.lower()) for ad in ("DATA", "CONFIG", "CACHE")}
        calistir(godot, "--headless", "--editor", "--path", "game", "--import", env=env)
        komut = (godot, "--headless", "--path", "game")
        for paket in ("", "IlkBuyruk", "Senaryo"):
            calistir(*komut, "res://Araclar/HikayeDogrulama.tscn", "--", "--yayin",
                     f"--paket=res://Veri/Hikaye/{paket}", env=env)
        hikaye_argumanlari = ["--", f"--beta-raporu={rapor}"]
        if args.mobil_kayit:
            hikaye_argumanlari.append(f"--beta-mobil-kayit={args.mobil_kayit.resolve()}")
        for test in sorted((KOK / "game/Testler").glob("*.tscn")):
            argumanlar = hikaye_argumanlari if test.stem == "HikayeTesti" else []
            calistir(*komut, f"res://Testler/{test.name}", *argumanlar, env=env)
    print(f"Beta raporu: {rapor}")


if __name__ == "__main__":
    main()
