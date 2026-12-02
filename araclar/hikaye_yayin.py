"""BUYRUK için kaynak ve dağıtım onaylarını içerik özetlerine bağlar."""

import hashlib
import json
from pathlib import Path
import re
import subprocess


KOK = Path(__file__).resolve().parent.parent
OYUN = KOK / "game"
SENARYO = OYUN / "Veri/Hikaye/Senaryo"
HEX_OZET = re.compile(r"[0-9a-f]{64}")
LISANS_BELGELERI = ("Assets/ui/fonts/LICENSE.txt", "Assets/ui/fonts/DejaVu-LICENSE.txt")


def ozet(yol):
    with yol.open("rb") as dosya:
        return hashlib.file_digest(dosya, "sha256").hexdigest()


def dagitim_envanteri():
    # Godot'un dışa aktardığı içe aktarılabilir kaynakları ve bütün oyun verisini kapsar.
    varliklar = [p.with_suffix("") for p in (OYUN / "Assets").rglob("*.import")]
    varliklar.extend((OYUN / "Assets").rglob("*.tres"))
    varliklar.extend((OYUN / "Assets").rglob("*.tscn"))
    varliklar.append(OYUN / "icon.svg")
    varliklar.extend(OYUN / ad for ad in LISANS_BELGELERI)
    senaryo_varliklari = json.loads((SENARYO / "varliklar.json").read_text(encoding="utf-8"))
    varliklar.extend(OYUN / yol.removeprefix("res://") for yol in senaryo_varliklari.values())
    gruplar = {
        "oyun_verisi": list((OYUN / "Veri").rglob("*.json")),
        "gorsel_ses_font": varliklar,
        "senaryo_kaynagi": list((KOK / "docs/senaryo").glob("Buyruk-*.pdf")),
    }
    rapor = {}
    for grup, dosyalar in gruplar.items():
        if not dosyalar:
            raise SystemExit(f"Yayın envanteri boş: {grup}")
        girdiler = {p.relative_to(KOK).as_posix(): ozet(p) for p in sorted(set(dosyalar))}
        ozetlenecek = "".join(f"{ad}\t{deger}\n" for ad, deger in girdiler.items())
        rapor[grup] = {"sha256": hashlib.sha256(ozetlenecek.encode()).hexdigest(), "dosyalar": girdiler}
    return rapor


def depo_kimligi():
    def git(*komut):
        return subprocess.check_output(["git", *komut], cwd=KOK, text=True).strip()

    if git("status", "--porcelain", "--untracked-files=normal"):
        raise SystemExit("Kamu ihracı için kaynak ağacı temiz olmalı.")
    return git("rev-parse", "HEAD")


def kamu_onayi(onay_yolu):
    if onay_yolu is None:
        raise SystemExit("Kamu ihracı için içerik lisansları, M4 kabulü ve ekip onayı kayıt dosyası gerekli (--onay).")
    onay = json.loads(onay_yolu.read_text(encoding="utf-8"))
    if onay.get("commit") != depo_kimligi():
        raise SystemExit("Ekip onayı mevcut Game commit'ini kapsamıyor.")
    hikaye_varliklari = json.loads((SENARYO / "varlik_envanteri.json").read_text(encoding="utf-8"))
    if any(varlik["yer_tutucu"] for varlik in hikaye_varliklari):
        raise SystemExit("Tam senaryonun yer tutucu varlıkları kamu ihracına giremez.")
    envanter = dagitim_envanteri()
    kayitlar = onay.get("lisans_kayitlari", {})
    if set(kayitlar) != set(envanter):
        raise SystemExit("Her dağıtım grubu için SHA-256 ve lisans belgesi referansı gerekli.")
    for grup, girdi in envanter.items():
        kayit = kayitlar[grup]
        if kayit.get("sha256") != girdi["sha256"] or not str(kayit.get("belge") or "").strip():
            raise SystemExit(f"Lisans kaydı güncel dosyaları kapsamıyor: {grup}")
    alanlar = ("m4_cihaz_raporu", "m4_oyuncu_raporu", "ekip_onayi")
    if any(not isinstance(onay.get(ad), str) or not onay[ad].strip() for ad in alanlar):
        raise SystemExit("M4 cihaz/oyuncu raporları ve ekip sürüm onayı için belge referansları gerekli.")
    parmak_izi = onay.get("imza_sha256") or ""
    if not HEX_OZET.fullmatch(parmak_izi):
        raise SystemExit("Onay belgesinde Android yayın sertifikasının SHA-256 parmak izi gerekli.")
    return parmak_izi


def imzayi_dogrula(apk, apksigner, beklenen):
    komut = [str(apksigner.resolve()), "verify", "--print-certs", str(apk)]
    imza = subprocess.check_output(komut, text=True)
    imzalar = re.findall(r"^Signer #\d+ certificate SHA-256 digest: ([0-9a-f]{64})$", imza, re.MULTILINE)
    if imzalar != [beklenen]:
        raise SystemExit("APK imzası onaylı yayın sertifikasıyla uyuşmuyor.")
