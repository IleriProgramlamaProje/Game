"""Rol ve senaryo portrelerini tek tam boy kalıptan çizer.

Bütün çizimler senaryo_* portreleriyle aynı iskeleti paylaşır: ayaklar y=104'te, gövde, kollar
(``M-19 52-28 …``), eller (±22, 81), boyun, baş (cy=38, r=15), gözler (±5, 38) ve ağız (``M-4 45q…``).
oyuncu_govdelerini_aktar.py bu ortak parçaları tanıyarak sinematik gövde atlasını ve kart portrelerini
çıkarır. Elde taşınan eşyalar ``class="aksesuar"``, Selcen'in kolyesi ``class="kolye"`` ile işaretlenir.

Renk, saç ve kıyafetler BUYRUK_Karakterler_v0.1 rehberindeki tariflere göredir. Rehber ile senaryo
ayrıştığında senaryo esas alınır: Selcen'in kolyesi rehberde ince, senaryoda ise hikâyenin ana nesnesi
olan ağır kolyedir; çizim senaryoyu izler. Rolün kadın ve erkek çizimleri aynı renkleri paylaşır.
"""

from pathlib import Path

PORTRAITS = Path(__file__).resolve().parents[2] / "game/Assets/karakterler"

GOZ = '<g fill="#332821"><circle cx="-5" cy="38" r="1.6"/><circle cx="5" cy="38" r="1.6"/></g>'
SAKAL_KISA = "M-12 41q12 5 24 0Q10 53 0 55q-10-2-12-14Z"
SAKAL_UZUN = "M-12 41q12 5 24 0Q10 60 0 62q-10-2-12-21Z"
BIYIK = "M-8.5 42.6q4.5-2.6 8.5-.6 4-2 8.5.6-3 2.4-8.5.9-5.5 1.5-8.5-.9Z"
GUR_BIYIK = "M-10.5 41q5.5-4 10.5-1.6 5-2.4 10.5 1.6-3.4 3.4-10.5 1.8-7.1 1.6-10.5-1.8Z"
KOLLAR = "M-19 52-28 77l8 4 9-23m30-6 9 25-8 4-9-23"
PERCEM = "M-12 31q12-6 24 0l-1-3q-11-6-22 0Z"
ORTU_ARKA = "M-17 50Q-21 22 0 20q21 2 17 30L0 46Z"
ORTU_ON = "M-16 32Q-15 18 0 18q15 0 16 14-6-5-16-5t-16 5Z"


def agiz(renk="#783F34", d="M-4 45q4 3 8 0"):
    return f'<path d="{d}" stroke="{renk}" stroke-width="1.35" fill="none" stroke-linecap="round"/>'


def ayak(renk="#3B2A24"):
    return f'<g fill="{renk}"><ellipse cx="-12" cy="104" rx="8" ry="3"/><ellipse cx="12" cy="104" rx="8" ry="3"/></g>'


def cizme(renk="#3B2A24"):
    return ayak(renk) + f'<path d="M-18 90h11v14h-12ZM7 90h11l1 14H7Z" fill="{renk}"/>'


def kaftan(kumas, manset, uzun=False, cizgi=""):
    if uzun:
        return (f'<path d="M-27 100-21 53Q0 43 21 53L27 100Z" fill="{kumas}"{cizgi}/>'
                f'<path d="M-26.3 95H26.3L26.8 99H-26.8Z" fill="{manset}"/>')
    return (f'<path d="M-26 94-21 53Q0 43 21 53L26 94 19 102H-19Z" fill="{kumas}"{cizgi}/>'
            f'<path d="M-24 87H24L25 91H-25Z" fill="{manset}"/>')


def elbise(kumas, manset):
    return (f'<path d="M-28 104-21 49Q0 44 21 49L28 104Z" fill="{kumas}"/>'
            f'<path d="M-26 97H26L27 101H-27Z" fill="{manset}"/>')


def kisa(kumas, salvar, etek=86):
    """Diz boyu üstlük ve altında şalvar; çalışan ve yolcu kıyafeti."""
    return (f'<path d="M-20 82H20L18 101H3L0 92-3 101H-18Z" fill="{salvar}"/>'
            f'<path d="M-24 {etek}-21 53Q0 43 21 53L24 {etek}Z" fill="{kumas}"/>')


# Gövde kenarı: omuz altı (21, y0) ile etek ucu (x1, y1) arasındaki doğru; kuşak bu kenarı izler.
KAFTAN_KENARI, UZUN_KENARI, ELBISE_KENARI = (53, 26, 94), (53, 27, 100), (49, 28, 104)


def kisa_kenari(etek=86):
    return 53, 24, etek


def kusak(renk, y=68, kalinlik=5, kenar=UZUN_KENARI):
    y0, x1, y1 = kenar
    def yari(yy):
        return round(21 + (yy - y0) * (x1 - 21) / (y1 - y0), 2)
    alt = y + kalinlik
    return f'<path d="M{-yari(y):g} {y}H{yari(y):g}L{yari(alt):g} {alt}H{-yari(alt):g}Z" fill="{renk}"/>'


def eller(ten):
    return (f'<g fill="{ten}"><circle cx="-22" cy="81" r="4"/><circle cx="22" cy="81" r="4"/>'
            f'<rect x="-5" y="45" width="10" height="9" rx="3"/></g>')


def bas(ten):
    return f'<circle cy="38" r="15" fill="{ten}"/>'


def aksesuar(icerik):
    return f'<g class="aksesuar">{icerik}</g>'


def iz(d, renk="#C48A70", kalinlik=.9):
    """Yüzdeki eski yara izi; ağız ve göz kalıplarına benzemediği için atlasta yerinde kalır."""
    return f'<path d="{d}" stroke="{renk}" stroke-width="{kalinlik}" fill="none" stroke-linecap="round"/>'


def orgu(renk, x=12):
    """Omuzdan öne düşen örgü."""
    yon = 1 if x > 0 else -1
    return (f'<path d="M{x} 41q{4 * yon} 6 {yon} 12 {4 * yon} 6 {yon} 12 {3 * yon} 5 {yon} 9" stroke="{renk}" '
            'stroke-width="4.2" fill="none" stroke-linecap="round"/>'
            f'<path d="M{x - .6 * yon:g} 46l{3.4 * yon:g} 1.5M{x + .6 * yon:g} 52l{3.4 * yon:g} 1.5M{x - .4 * yon:g} 58l{3.4 * yon:g} 1.5'
            f'M{x + .6 * yon:g} 64l{3.4 * yon:g} 1.5" stroke="#000" stroke-opacity=".25" stroke-width="1"/>')


def figur(govde, kumas, ten, yuz, arka="", kafa_arka="", on="", elde="", elden_once=""):
    """Katman sırası: arka eşya, gövde, kollar, elde tutulan (elden önce), eller, baş, yüz, ön ayrıntı."""
    return [arka, govde, f'<path d="{KOLLAR}" fill="{kumas}"/>', elden_once, eller(ten), kafa_arka,
            bas(ten), *yuz, on, elde]


# --- Rol portreleri -----------------------------------------------------------------------------

def vezir():
    k, m, ten = "#2F4A7D", "#B6A884", "#E8B98C"
    return figur(
        ayak() + kaftan(k, m, uzun=True) + '<path d="M-4 49h8l3 50h-14Z" fill="#E9DFC8"/>'
        f'<path d="M-4 49-7 99M4 49l3 50" stroke="{m}" stroke-width="1.6" fill="none"/>' + kusak(m, 66, kenar=UZUN_KENARI),
        k, ten,
        [f'<path d="{SAKAL_UZUN}" fill="#A8A8A8"/>', GOZ, agiz(),
         '<rect x="-10" y="6" width="20" height="17" rx="6" fill="#F5F1E6"/>'
         '<ellipse cy="25" rx="18" ry="8.5" fill="#F5F1E6"/>'
         '<path d="M-15 23q15 6 30 0" stroke="#D8D0BD" stroke-width="1.2" fill="none"/>'],
        elde=aksesuar('<rect x="22.6" y="77.6" width="3.2" height="2.6" rx=".6" fill="#C9A24A" stroke="#7A5A20" stroke-width=".5"/>'))


def selim_sanik():
    k, m, ten = "#8C8476", "#6E675C", "#E8B98C"
    return figur(
        ayak("#4A3A2E") + kaftan(k, m, uzun=True)
        + f'<path d="M-23 68H23" stroke="{m}" stroke-width="3"/><path d="M3 68l-1 9m3-9 2 8" stroke="{m}" stroke-width="1.5"/>'
        f'<path d="M-5 50 0 58l5-8" stroke="{m}" stroke-width="1.4" fill="none"/>',
        k, ten,
        ['<path d="M-15 36q-1-8 3-12M15 36q1-8-3-12" stroke="#B9B6B0" stroke-width="3" fill="none" stroke-linecap="round"/>',
         f'<path d="{SAKAL_UZUN}" fill="#A8A8A8"/>', GOZ, agiz(),
         '<path d="M-13 29Q-12 19 0 19q12 0 13 10Q0 25-13 29Z" fill="#E9E3D6"/>'])


def kadi():
    k, m, ten = "#6E4E36", "#4F3726", "#E8B98C"
    return figur(
        ayak() + kaftan(k, m, uzun=True) + f'<path d="M0 48v51" stroke="{m}" stroke-width="2"/>' + kusak(m, kenar=UZUN_KENARI),
        k, ten,
        [f'<path d="{SAKAL_KISA}" fill="#B5B5B5"/>', GOZ, agiz(),
         '<ellipse cy="24" rx="21" ry="11" fill="#FFFFFF" stroke="#BBBBBB" stroke-width="1"/>'
         '<path d="M-16 21q16 7 32 0M-18 26q18 6 36 0" stroke="#DDD8CC" stroke-width="1.2" fill="none"/>'
         '<path d="M-7 15q7-9 14 0Z" fill="#F1ECE0" stroke="#BBBBBB" stroke-width=".8"/>'],
        elde=aksesuar('<rect x="15" y="74" width="17" height="12" rx="2" fill="#6B3E26"/>'
                      '<rect x="16.5" y="75.5" width="14" height="9" rx="1" fill="#F2D9A0"/>'))


def katip_defteri(x):
    return aksesuar(f'<rect x="{x}" y="70" width="18" height="22" rx="2" fill="#F5EBD3" stroke="#B8934A" stroke-width="1"/>'
                    f'<path d="M{x + 3} 76h12M{x + 3} 80h12M{x + 3} 84h8" stroke="#8A7A5A" stroke-width="1"/>')


DIVIT = '<path d="M-14 63-18 77" stroke="#7A5A30" stroke-width="2.6" stroke-linecap="round"/><circle cx="-14" cy="63" r="1.4" fill="#D4AD63"/>'


def baskatip():
    k, m, ten = "#3D5A80", "#A99064", "#E8B98C"
    return figur(
        ayak() + kaftan(k, m, uzun=True) + '<path d="M-3 50 0 99 3 50Z" fill="#2C4360"/>' + kusak(m, kenar=UZUN_KENARI) + DIVIT,
        k, ten,
        [GOZ, agiz(),
         '<rect x="-11" y="6" width="22" height="20" rx="5" fill="#F0E6D2" stroke="#C9B994" stroke-width="1"/>'
         '<rect x="-13" y="22" width="26" height="6" rx="2" fill="#8A6A3A"/>'],
        elde=katip_defteri(14) + aksesuar('<path d="M33 58 28 74" stroke="#FFFFFF" stroke-width="2.4" stroke-linecap="round"/>'))


def baskatip_kadin():
    k, m, ten = "#3D5A80", "#A99064", "#E8B98C"
    return figur(
        ayak() + elbise(k, m) + '<path d="M0 50v53" stroke="#2C4360" stroke-width="2"/>' + kusak(m, 66, kenar=ELBISE_KENARI) + DIVIT,
        k, ten,
        [f'<path d="{PERCEM}" fill="#4A3426"/>', GOZ, agiz(),
         '<path d="M-15 29q1-10 15-11 14 1 15 11-15-4-30 0Z" fill="#3D5A80"/>'
         f'<path d="M-15 29q15-4 30 0v2.6q-15-4-30 0Z" fill="{m}"/>'],
        kafa_arka='<path d="M-19 58Q-22 22 0 20q22 2 19 38L0 53Z" fill="#E9DDC6"/>',
        elde=katip_defteri(-33) + aksesuar('<g fill="#22303F"><circle cx="20.4" cy="83.4" r=".9"/><circle cx="23.2" cy="84.2" r=".7"/>'
                                           '<circle cx="24.6" cy="80.6" r=".6"/></g>'))


ELCI_RULOSU = aksesuar('<rect x="-34" y="76" width="22" height="9" rx="4.5" fill="#F2D9A0" stroke="#B8934A" stroke-width="1"/>'
                       '<circle cx="-14" cy="80.5" r="1.8" fill="#B3392F"/>')


ELCI = "#7FA7CC", "#C7CDD4", "#E8B98C"
ELCI_BASLIGI, GUMUS = "#3F6E99", "#D5DAE0"


def elci():
    k, m, ten = ELCI
    return figur(
        ayak() + kaftan(k, m, uzun=True) + f'<rect x="-3" y="52" width="6" height="47" fill="{GUMUS}"/>',
        k, ten,
        [GOZ, agiz(), f'<path d="M-13 28 L-9 4 L9 4 L13 28 Z" fill="{ELCI_BASLIGI}"/>'
         f'<rect x="-13" y="24" width="26" height="4" fill="{GUMUS}"/>'],
        elde=ELCI_RULOSU)


def elci_kadin():
    k, m, ten = ELCI
    return figur(
        ayak() + elbise(k, m) + f'<path d="M-3 51h6l1.5 52h-9Z" fill="{GUMUS}"/>',
        k, ten,
        [f'<path d="{PERCEM}" fill="#1E1A1A"/>', GOZ, agiz(),
         f'<path d="M-12 28L-9 10Q0 7 9 10L12 28Q0 25-12 28Z" fill="{ELCI_BASLIGI}"/>'
         f'<path d="M-12 28Q0 25 12 28v-3.6Q0 21.4-12 24.4Z" fill="{m}"/><circle cy="16" r="2" fill="{m}"/>'],
        kafa_arka='<path d="M-20 60Q-23 24 0 16q23 8 20 44L0 54Z" fill="#E6EEF5"/>',
        on=orgu("#1E1A1A"),
        elde=ELCI_RULOSU)


def beylerbeyi():
    k, m, ten = "#33363D", "#D4AF61", "#E0B088"
    return figur(
        cizme() + kaftan(k, m) + '<rect x="-2.5" y="56" width="5" height="40" fill="#E6B422"/>'
        + kusak("#5A3E26", 70, kenar=KAFTAN_KENARI) + f'<rect x="-3" y="69.5" width="6" height="6" rx="1" fill="{m}"/>'
        '<path d="M-12 74-27 99" stroke="#3B2A1A" stroke-width="3.2" stroke-linecap="round"/>'
        f'<path d="M-13 72-9 78" stroke="{m}" stroke-width="2.4"/>',
        k, ten,
        ['<ellipse cy="53" rx="21" ry="6" fill="#8B6B4A"/>', f'<path d="{SAKAL_KISA}" fill="#3B2A1A"/>', GOZ, agiz(),
         '<ellipse cy="21" rx="21" ry="12" fill="#F5F1E6" stroke="#C9C2B0" stroke-width="1"/>'
         '<ellipse cy="13" rx="7" ry="6" fill="#B3392F"/>'
         '<path d="M0 9 Q6 2 3 12" fill="none" stroke="#E6B422" stroke-width="2.5" stroke-linecap="round"/>'])


def soytari():
    k, m, ten = "#C0392B", "#DFB456", "#EBC09A"
    return figur(
        ayak("#6A4C93") + '<path d="M-20 104q-4-1-5-4M20 104q4-1 5-4" stroke="#6A4C93" stroke-width="2" fill="none" stroke-linecap="round"/>'
        + kaftan(k, m) + '<path d="M0 48 21 53 26 94 19 102H0Z" fill="#E6B422"/><path d="M-24 87H0V91H-25Z" fill="#6A4C93"/>'
        '<path d="M-12 66l3-4 3 4-3 4Z" fill="#E6B422"/><path d="M10 78l3-4 3 4-3 4Z" fill="#C0392B"/>',
        k, ten,
        ['<path d="M-15 30l-3.4 5.4 3.2-1.2-1 4.4 3-3.4M15 30l3.4 5.4-3.2-1.2 1 4.4-3-3.4" stroke="#6B4426" stroke-width="2.2" '
         'fill="none" stroke-linejoin="round" stroke-linecap="round"/>',
         GOZ, agiz("#7A2A1A", "M-6 44q6 4.5 12 0"),
         '<g class="sapka"><path d="M-15 30Q-14 12 2 4q9-4 15 3-6-1-9 2 3 9 7 21Z" fill="#6A4C93"/>'
         '<path d="M-16 27H16v4H-16Z" fill="#E6B422"/><path d="M1 8q3 9 2 19" stroke="#E6B422" stroke-width="1.3" fill="none"/>'
         '<circle cx="17" cy="7.5" r="2.6" fill="#E6B422"/><circle cx="17" cy="8.4" r=".8" fill="#6A4C93"/></g>'])


def akinci_beyi():
    k, m, ten = "#7A5232", "#A98357", "#E8B98C"
    return figur(
        cizme("#2E1F14") + kisa(k, "#4A3424", 88) + f'<path d="M0 48v40" stroke="{m}" stroke-width="2"/>'
        + '<path d="M-13 55H13L11.5 67H-11.5Z" fill="#9AA5AE"/><path d="M-13 59h26M-12.5 63h25M0 55v12" stroke="#6E7B7D" stroke-width=".9"/>'
        + kusak("#2E1F14", 68, kenar=kisa_kenari(88)) + '<path d="M-13 72-30 100" stroke="#6B4A2A" stroke-width="3.2" stroke-linecap="round"/>'
        '<path d="M-14 69-10 76" stroke="#9AA5AE" stroke-width="2.2"/>',
        k, ten,
        [f'<path d="{GUR_BIYIK}" fill="#2B1B10"/>', GOZ, agiz(), iz("M2.6 49.4l3.2 2.8"),
         '<ellipse cy="24" rx="17" ry="10" fill="#4A3322"/><rect x="-17" y="22" width="34" height="5" rx="2" fill="#2E1F14"/>'])


def kale_kumandani():
    k, m, ten = "#5B6770", "#8998AA", "#E0B088"
    return figur(
        cizme() + kisa(k, "#4A4F55", 88) + '<path d="M-14 57H14L12 84H-12Z" fill="#9AA5AE"/>'
        '<path d="M-13 64h26M-12.5 71h25M-12 78h24" stroke="#7F8C8D" stroke-width="1"/>'
        '<rect x="-23.5" y="83" width="47" height="4" fill="#3B2A18"/>',
        k, ten,
        [f'<path d="{SAKAL_KISA}" fill="#8C8C8C"/>', GOZ, agiz(), iz("M7.6 40.2l3.8 4.4", kalinlik=1),
         '<path d="M-16 32q-2 9 2 15l3-1q-3-6-1-14ZM16 32q2 9-2 15l-3-1q3-6 1-14Z" fill="#6E7B7D"/>'
         '<path d="M-16 32 Q-16 13 0 12 Q16 13 16 32 Z" fill="#7F8C8D"/>'
         '<rect x="-17" y="29" width="34" height="4" rx="2" fill="#5F6B6D"/><path d="M-2 12 L0 3 L2 12 Z" fill="#7F8C8D"/>'],
        arka='<path d="M-23 51Q-31 78-28 105H28Q31 78 23 51Q0 45-23 51Z" fill="#262A31"/>'
             '<circle cx="-25" cy="72" r="12" fill="#B3392F" stroke="#E6B422" stroke-width="2"/>'
             '<circle cx="-25" cy="72" r="3" fill="#E6B422"/>')


KUKULETA_ARKA = '<path d="M-20 54Q-24 15 0 14q24 1 20 40L0 50Z" fill="#2B2F38"/>'
KUKULETA_ON = '<path d="M-17 37Q-17 19 0 19q17 0 17 18-4-10-17-10t-17 10Z" fill="#2B2F38"/>'


GOZCU = "#5A4636", "#3B2A1E", "#E0B088"
DERI_DIKIS = '<path d="M-12 56v14M12 56v14" stroke="#3B2A1E" stroke-width=".8" stroke-dasharray="1.4 1"/>'


def gozcu_basi():
    k, m, ten = GOZCU
    return figur(
        cizme("#23262D") + kisa(k, "#2B2F38", 88) + DERI_DIKIS + kusak(m, 68, kenar=kisa_kenari(88))
        + '<path d="M9 72l5 10" stroke="#9AA5AE" stroke-width="2.4" stroke-linecap="round"/>',
        k, ten,
        [f'<path d="{BIYIK}" fill="#3B2A24"/>', GOZ, agiz(), KUKULETA_ON],
        kafa_arka=KUKULETA_ARKA)


def gozcu_basi_kadin():
    k, m, ten = GOZCU
    return figur(
        cizme("#23262D") + kisa(k, "#2B2F38", 92) + DERI_DIKIS + kusak(m, 66, kenar=kisa_kenari(92))
        + '<path d="M9 72l5 10" stroke="#9AA5AE" stroke-width="2.4" stroke-linecap="round"/>',
        k, ten,
        # Kapüşonun altından yanaklara düşen kısa saç.
        ['<path d="M-14.6 30q-2.4 7 .2 13l2.2-1.2q-1.6-5.4 0-10.6ZM14.6 30q2.4 7-.2 13l-2.2-1.2q1.6-5.4 0-10.6Z" fill="#2A2220"/>',
         GOZ, agiz(), KUKULETA_ON, '<circle cx="-14.4" cy="44" r="1.3" fill="#C9A661"/>'],
        kafa_arka=KUKULETA_ARKA)


def sinir_beyi():
    k, m, ten = "#2F5238", "#D9C9A3", "#C99068"
    return figur(
        cizme() + kaftan(k, m) + '<rect x="-23.6" y="74" width="47.2" height="4" fill="#3B2A18"/>'
        '<rect x="-4" y="73" width="8" height="6" fill="#E6B422"/>',
        k, ten,
        [f'<path d="{SAKAL_KISA}" fill="#6A4026"/>', GOZ, agiz(),
         '<path d="M-13 28 L-10 6 Q0 2 10 6 L13 28 Z" fill="#8B5A2B"/>'
         f'<rect x="-16" y="23" width="32" height="8" rx="4" fill="{m}"/>'],
        arka='<path d="M22 40Q42 72 24 106" stroke="#8B5A2B" stroke-width="3.5" fill="none" stroke-linecap="round"/>'
             '<path d="M22 40 24 106" stroke="#E8E8E8" stroke-width=".8"/>')


def koy_yaslisi():
    k, m, ten = "#B08D57", "#8E6B4D", "#E0B088"
    return figur(
        ayak() + kaftan(k, m, uzun=True)
        + '<path d="M-21 53-24 88H-8L-5 50Q-14 50-21 53ZM21 53 24 88H8L5 50Q14 50 21 53Z" fill="#7A5E3A"/>' + kusak(m, kenar=UZUN_KENARI),
        k, ten,
        ['<path d="M-15 32Q-16 20 0 20q16 0 15 12-3-6-15-6t-15 6Z" fill="#EDEDED"/>'
         '<path d="M-15 32q-2 6 0 10M15 32q2 6 0 10" stroke="#EDEDED" stroke-width="3" fill="none" stroke-linecap="round"/>',
         f'<path d="{SAKAL_UZUN}" fill="#EDEDED"/>', GOZ, agiz(),
         '<path d="M-6 28.6q6-1.4 12 0M-5 30.8q5-1.2 10 0" stroke="#B98C6A" stroke-width=".6" fill="none"/>'],
        elden_once=aksesuar('<path d="M25 76V107" stroke="#7A5A3A" stroke-width="3" stroke-linecap="round"/>'
                            '<path d="M25 76q0-6-6-5.4" stroke="#7A5A3A" stroke-width="3" fill="none" stroke-linecap="round"/>'))


def dervis():
    k, m, ten = "#8A6F55", "#5E4A38", "#E0B088"
    return figur(
        ayak("#5A4632") + kaftan(k, m, uzun=True) + '<path d="M-6 50h12l4 49H-10Z" fill="#D8CBB0"/>'
        '<path d="M-7 66h14" stroke="#5E4A38" stroke-width="3"/>'
        '<path d="M-21 84h6v6h-6Z" fill="#6F5843"/><path d="M12 86h6v5h-6Z" fill="#A08566"/>'
        '<path d="M-21 84h6v6h-6ZM12 86h6v5h-6Z" fill="none" stroke="#4A3828" stroke-width=".6" stroke-dasharray="1 1"/>',
        k, ten,
        [f'<path d="{SAKAL_UZUN}" fill="#9A9A9A"/>', GOZ, agiz(),
         '<path d="M-9 28 L-7.5 5 Q0 2 7.5 5 L9 28 Q0 26-9 28Z" fill="#C9B08A"/>'
         '<path d="M-10.5 28Q0 24.5 10.5 28v-4Q0 20.5-10.5 24Z" fill="#4F7A4A"/>'],
        elden_once=aksesuar('<path d="M25 44V107" stroke="#7A5A3A" stroke-width="3.2" stroke-linecap="round"/>'
                            '<circle cx="25" cy="43" r="2.8" fill="#6A4C30"/>'),
        elde=aksesuar('<path d="M-22 84v5" stroke="#4A3828" stroke-width="1"/><path d="M-32 89q10 9 20 0l-2-1.5h-16Z" fill="#4A3828"/>'))


ORAK = aksesuar('<path d="M24 72Q38 64 31 48" fill="none" stroke="#C8D0D6" stroke-width="4" stroke-linecap="round"/>'
                '<path d="M23 72v16" stroke="#7A5A3A" stroke-width="3.5" stroke-linecap="round"/>')


CIFTCI = "#9A7650", "#A9906A", "#D9A67A"


def ciftci():
    k, m, ten = CIFTCI
    return figur(
        ayak("#5A3E2A") + kisa(k, "#6B4F34") + kusak("#6B4A2A", 68, kenar=kisa_kenari())
        + '<path d="M-4 49 0 56l4-7" stroke="#6B5036" stroke-width="1.4" fill="none"/>',
        k, ten,
        [GOZ, agiz(),
         '<ellipse cy="26" rx="25" ry="5" fill="#E3C16F" stroke="#B89A4A" stroke-width="1"/>'
         '<path d="M-11 26 Q-10 11 0 11 Q10 11 11 26 Z" fill="#E3C16F" stroke="#B89A4A" stroke-width="1"/>'
         '<rect x="-11" y="20" width="22" height="3" fill="#6B4A2A"/>'],
        elden_once=ORAK)


def yemeni(renk, kenar, benek=None):
    noktalar = "" if benek is None else (
        f'<g fill="{benek}"><circle cx="-8" cy="23" r="1"/><circle cx="0" cy="21" r="1"/><circle cx="8" cy="23" r="1"/>'
        '<circle cx="-12" cy="28" r=".9"/><circle cx="12" cy="28" r=".9"/></g>')
    return (f'<path d="{ORTU_ON}" fill="{renk}"/>' + noktalar
            + f'<path d="M-15.6 30q15.6-5.5 31.2 0" stroke="{kenar}" stroke-width="1.4" fill="none"/>'
            f'<path d="M14 30l6 3-4 3Z" fill="{renk}"/>')


def ciftci_kadin():
    k, m, ten = CIFTCI
    return figur(
        ayak("#5A3E2A") + kisa(k, "#6B4F34", 92) + '<path d="M-12 62H12L14 92H-14Z" fill="#E9DFC8"/>'
        '<path d="M-13.6 87H13.6" stroke="#8A6A44" stroke-width="2"/>' + kusak("#6B4A2A", 60, 4, kenar=kisa_kenari(92)),
        k, ten,
        [f'<path d="{PERCEM}" fill="#6B4426"/>', GOZ, agiz(), yemeni("#B5793A", "#8A5A2A", "#F4E3C3")],
        kafa_arka=f'<path d="{ORTU_ARKA}" fill="#B5793A"/>',
        on=orgu("#6B4426", -12),
        elden_once=ORAK)


HEKIM = "#E3D3B0", "#B9A47E", "#E8B98C"
BITKI_KESELERI = ('<path d="M-9 {y}q-3 7 1.5 8.5 4.5-1 2.5-8.5Z" fill="#6E7F4A"/>'
                  '<path d="M9 {y}q-3 7 1.5 8.5 4.5-1 2.5-8.5Z" fill="#8B7A4A"/>'
                  '<path d="M-8.6 {y}h3.4M9.4 {y}h3.4" stroke="#4A3A28" stroke-width=".8"/>')


def bas_hekim():
    k, m, ten = HEKIM
    return figur(
        ayak() + kaftan(k, m, uzun=True) + f'<path d="M-6 50 0 60l6-10" stroke="{m}" stroke-width="1.6" fill="none"/>'
        + kusak("#7A6A4A", kenar=UZUN_KENARI) + '<path d="M-16 73q-4 9 2 11 6-1 3-11Z" fill="#8B5A2B"/>'
        + BITKI_KESELERI.format(y=73),
        k, ten,
        [f'<path d="{BIYIK}" fill="#4A3322"/>', GOZ, agiz(),
         '<path d="M-14 30 Q0 8 14 30 Z" fill="#FFFFFF" stroke="#CCCCCC" stroke-width="1"/>'],
        elde=aksesuar('<rect x="19" y="68" width="5" height="6" fill="#9FD8A8"/><rect x="15" y="74" width="13" height="16" rx="3" fill="#6BCB77"/>'))


def bas_hekim_kadin():
    k, m, ten = HEKIM
    return figur(
        ayak() + elbise(k, m) + kusak("#7A6A4A", 64, kenar=ELBISE_KENARI) + '<path d="M-16 69q-4 9 2 11 6-1 3-11Z" fill="#8B5A2B"/>'
        + BITKI_KESELERI.format(y=69),
        k, ten,
        [f'<path d="{PERCEM}" fill="#3B2A24"/>', GOZ, agiz(),
         '<path d="M-15 31Q-14 19 0 19q14 0 15 12-7-5-15-5t-15 5Z" fill="#F7F4EE"/>'
         '<path d="M-15 31q15-7 30 0v-3q-15-7-30 0Z" fill="#6E7F4A"/>'],
        kafa_arka='<path d="M-20 60Q-23 22 0 19q23 3 20 41L0 54Z" fill="#F7F4EE" stroke="#D9D4C8" stroke-width=".8"/>',
        elde=aksesuar('<path d="M15 80h14l-2 10h-10Z" fill="#9C8B73"/><path d="M14 80h16" stroke="#7A6A55" stroke-width="2"/>'
                      '<path d="M24 79l6-9" stroke="#7A6A55" stroke-width="2.4" stroke-linecap="round"/>'))


KOPUZ = aksesuar('<path d="M-8 79 20 46" stroke="#5A3A1E" stroke-width="3"/>'
                 '<ellipse cx="-13" cy="85" rx="10" ry="13" fill="#A0652F" stroke="#5A3A1E" stroke-width="1.5"/>'
                 '<circle cx="-13" cy="84" r="2.5" fill="#3B2A18"/>')


OZAN = "#2E5E9E", "#B3392F", "#E0B088"


def ozan():
    k, m, ten = OZAN
    return figur(
        ayak() + kaftan(k, m),
        k, ten,
        [GOZ, agiz(), '<path d="M-16 29Q-4 7 16 29Z" fill="#B3392F"/>'
         '<path d="M10 20q12-6 14 3" fill="none" stroke="#B3392F" stroke-width="3" stroke-linecap="round"/>'],
        kafa_arka='<path d="M-14.5 29q-4.5 5-2 11t-1.5 12M14.5 29q4.5 5 2 11t1.5 12" stroke="#1E1A1A" stroke-width="5" '
                  'fill="none" stroke-linecap="round"/>',
        elde=KOPUZ)


def ozan_kadin():
    k, m, ten = OZAN
    return figur(
        ayak() + elbise(k, m),
        k, ten,
        [f'<path d="{PERCEM}" fill="#3B2A24"/>', GOZ, agiz(),
         '<path d="M-15 30Q-4 10 15 30Q0 26-15 30Z" fill="#B3392F"/>'
         '<path d="M9 19q11-5 13 4" fill="none" stroke="#B3392F" stroke-width="3" stroke-linecap="round"/>'
         '<g fill="#E6B422"><circle cx="-9" cy="29" r="1"/><circle cx="-3" cy="28" r="1"/><circle cx="3" cy="28" r="1"/><circle cx="9" cy="29" r="1"/></g>'],
        kafa_arka='<path d="M-13 36q-3 10-1 22M13 36q3 10 1 22" stroke="#3B2A24" stroke-width="3.6" fill="none" stroke-linecap="round"/>',
        elde=KOPUZ)


COBAN_DEGNEGI = aksesuar('<path d="M27 108V50q0-9-7-6" fill="none" stroke="#7A5A3A" stroke-width="3" stroke-linecap="round"/>')
# Koyun postundan yelek: önü açık, kenarları kabarık yün.
POST_YELEK = ('<path d="M-23 53Q-12 48-6 49L-8 86H-23ZM23 53Q12 48 6 49L8 86H23Z" fill="#E6DCC6"/>'
              '<path d="M-6 49-8 86H-23M6 49l2 37h15" stroke="#CDBF9F" stroke-width="2.4" stroke-dasharray="1.6 1.2" fill="none"/>')


def coban():
    k, m, ten = "#8B6B4A", "#5A4A38", "#D9A67A"
    return figur(
        ayak("#4A3826") + kisa(k, "#6B5A44") + kusak("#7A5A3A", 68, kenar=kisa_kenari()) + POST_YELEK,
        k, ten,
        ['<path d="M-15 36Q-18 19 0 19q18 0 15 17l-2-6-2 3-2-5-3 4-2-5-3 4-2-5-3 4-2-4-2 4-2-3Z" fill="#1E1A1A"/>',
         GOZ, agiz()],
        elden_once=COBAN_DEGNEGI)


def coban_kadin():
    k, m, ten = "#8B6B4A", "#C9A66B", "#D9A67A"
    return figur(
        ayak("#4A3826") + elbise("#C9A66B", "#7A5A3A") + POST_YELEK,
        k, ten,
        [f'<path d="{PERCEM}" fill="#3B2A24"/>', GOZ, agiz(), yemeni("#5E7A4A", "#3F5A32")],
        kafa_arka=f'<path d="{ORTU_ARKA}" fill="#5E7A4A"/>',
        elden_once=COBAN_DEGNEGI)


def kervan_basi():
    k, m, ten = "#8A5A34", "#5A3A22", "#C99068"
    return figur(
        cizme() + kaftan(k, m) + '<path d="M0 48v46" stroke="#6B4426" stroke-width="2"/>' + kusak("#4A3020", 70, kenar=KAFTAN_KENARI)
        + '<rect x="-18" y="73" width="6" height="4" fill="#8A6A3A"/><circle cx="-15" cy="80" r="5" fill="#8A6A3A"/>'
          '<circle cx="-15" cy="80" r="2" fill="#E6B422"/>',
        k, ten,
        [f'<path d="{SAKAL_KISA}" fill="#2E2018"/>', GOZ, agiz(),
         '<ellipse cx="0" cy="25" rx="17" ry="9" fill="#2A9D8F"/><path d="M10 30 L20 48 L12 45 Z" fill="#2A9D8F"/>'])


def demirci_usta():
    k, m, ten = "#4A4A4A", "#A38270", "#D9A67A"
    return figur(
        cizme() + kisa(k, "#3A3330") + '<path d="M-14 58H14L18 100H-18Z" fill="#8B5A2B"/>'
        '<path d="M-14 58-9 50M14 58l-5-8" stroke="#8B5A2B" stroke-width="2"/>',
        k, ten,
        [f'<path d="{SAKAL_KISA}" fill="#1E1A1A"/>', GOZ, agiz(),
         '<path d="M-15 31Q-15 15 0 15q15 0 15 16Z" fill="#7A3B2A"/>'
         '<path d="M-16.5 31q16.5-6 33 0v-4q-16.5-6-33 0Z" fill="#4A2E20"/>'],
        elden_once=aksesuar('<rect x="21" y="62" width="3.6" height="24" rx="1" fill="#7A5A3A"/>'
                            '<rect x="16" y="56" width="14" height="8" rx="1.5" fill="#6C7A89"/>'),
        elde=aksesuar('<g fill="#C0705C" opacity=".85"><ellipse cx="-23.6" cy="79.6" rx="1.5" ry="1"/>'
                      '<ellipse cx="-20.6" cy="83" rx="1" ry=".7"/><ellipse cx="20.4" cy="83.2" rx="1.2" ry=".8"/></g>'))


TESTI = aksesuar('<path d="M18 72Q15 93 25 95Q35 93 32 72Z" fill="#C46A3A"/><rect x="21" y="65" width="8" height="8" fill="#C46A3A"/>'
                 '<path d="M32 75q7 4 0 11" fill="none" stroke="#8A4A2A" stroke-width="2"/>')


def hanci():
    k, m, ten = "#9C4A2F", "#EAC4A0", "#E8B98C"
    return figur(
        ayak() + kaftan(k, m) + '<path d="M-13 62H13L16 96H-16Z" fill="#F2EAD8"/>'
        f'<path d="M-22.5 62H22.5" stroke="{m}" stroke-width="2"/>',
        k, ten,
        [f'<path d="{BIYIK}" fill="#4A3322"/>', GOZ, agiz(),
         '<path d="M-13 29Q-13 16 0 16Q13 16 13 29Z" fill="#5A7D9A"/><rect x="-14" y="26" width="28" height="4" rx="2" fill="#3F5A72"/>'],
        elde=TESTI)


def hanci_kadin():
    k, m, ten = "#9C4A2F", "#EAC4A0", "#E8B98C"
    return figur(
        ayak() + elbise(k, m) + '<path d="M-13 60H13L17 100H-17Z" fill="#F2EAD8"/>'
        '<path d="M-16.5 95h33" stroke="#C46A3A" stroke-width="1.6"/>'
        f'<path d="M-23 60H23" stroke="{m}" stroke-width="2"/>',
        k, ten,
        [f'<path d="{PERCEM}" fill="#7B4A2C"/>', GOZ, agiz(), yemeni("#5A7D9A", "#3F5A72")],
        kafa_arka=f'<path d="{ORTU_ARKA}" fill="#5A7D9A"/>',
        elde=TESTI)


TUCCAR_KESESI = aksesuar('<path d="M-31 80Q-33 97-21 97Q-9 97-11 80Z" fill="#8E2F4E"/><rect x="-25" y="76" width="8" height="5" fill="#E6B422"/>')


TUCCAR = "#5E3A7E", "#D4AD63", "#D9A67A"
TUCCAR_KUSAGI = "#3E2456"


def tuccar():
    k, m, ten = TUCCAR
    return figur(
        cizme() + kaftan(k, m, uzun=True)
        + '<path d="M-9 50-12 99M0 48v51M9 50l3 49" stroke="#E6B422" stroke-width="2" fill="none"/>' + kusak(TUCCAR_KUSAGI, kenar=UZUN_KENARI),
        k, ten,
        [f'<path d="{BIYIK}" fill="#3B2A1A"/>', GOZ, agiz(),
         '<ellipse cx="0" cy="24" rx="18" ry="10" fill="#E9D8A6" stroke="#C9B47E" stroke-width="1"/>'
         '<circle cx="0" cy="21" r="2.5" fill="#B3392F"/>'],
        elde=TUCCAR_KESESI)


def tuccar_kadin():
    k, m, ten = TUCCAR
    return figur(
        ayak() + elbise(k, m)
        + '<path d="M-9 50-13 103M0 47v56M9 50l4 53" stroke="#E6B422" stroke-width="2" fill="none"/>' + kusak(TUCCAR_KUSAGI, 64, kenar=ELBISE_KENARI),
        k, ten,
        [f'<path d="{PERCEM}" fill="#1E1A1A"/>', GOZ, agiz(),
         f'<path d="M-12 28Q-12 16 0 15q12 1 12 13Q0 25-12 28Z" fill="{TUCCAR_KUSAGI}"/>'
         f'<path d="M-12 28Q0 25 12 28v-3Q0 22-12 25Z" fill="{m}"/><circle cy="19" r="2" fill="#E6B422"/>',
         '<circle cx="-14.4" cy="44" r="1.3" fill="#E6B422"/><circle cx="14.4" cy="44" r="1.3" fill="#E6B422"/>',
         '<path d="M-9 51.5q9 8 18 0" stroke="#E6B422" stroke-width="1.3" fill="none"/>'
         '<g fill="#B3392F" stroke="#E6B422" stroke-width=".6"><circle cy="57.6" r="1.9"/><circle cx="-5" cy="55.6" r="1.1"/>'
         '<circle cx="5" cy="55.6" r="1.1"/></g>'],
        kafa_arka='<path d="M-19 58Q-22 22 0 19q22 3 19 39L0 53Z" fill="#E9D8A6"/>',
        elde=TUCCAR_KESESI + aksesuar('<path d="M16 68l9-2 6 22-9 2Z" fill="#B3392F"/>'
                                      '<path d="M18.2 72.4 27 70.5M20 79.5l9-2M21.8 86.4l8.8-1.9" stroke="#E6B422" stroke-width="1.2"/>'))


SELCEN = "#1E6B52", "#D9A94A", "#F0C9A4"
KESTANE = "#7A4A2C"


def valide_hatun():
    k, m, ten = SELCEN
    return figur(
        ayak("#164A39") + elbise(k, m) + f'<path d="M-3 50h6l2 53h-10Z" fill="{m}"/>',
        k, ten,
        [f'<path d="{PERCEM}" fill="{KESTANE}"/>', GOZ, agiz("#B0394F"),
         f'<path d="M-11 28L-8 7Q0 4 8 7L11 28Q0 25-11 28Z" fill="{k}"/>'
         '<path d="M-11 28Q0 25 11 28v-3.4Q0 21.6-11 24.6ZM-8.4 10Q0 7 8.4 10v2.4Q0 9.4-8.4 12.4Z" fill="#E6B422"/>'
         '<circle cy="17" r="2.2" fill="#E6B422"/><circle cy="17" r="1" fill="#B3392F"/>',
         '<circle cx="0" cy="58" r="3" fill="#E6B422"/>'],
        kafa_arka='<path d="M-21 66Q-25 14 0 8q25 6 21 58L0 58Z" fill="#EFE4D5"/>' + UZUN_SAC.format(renk=KESTANE))


def defterdar():
    k, m, ten = "#6E2236", "#CCA562", "#E8B98C"
    return figur(
        ayak() + kaftan(k, m, uzun=True) + f'<path d="M0 48v51" stroke="{m}" stroke-width="2"/>' + kusak("#4E1826", kenar=UZUN_KENARI),
        k, ten,
        [f'<path d="{SAKAL_KISA}" fill="#4A3322"/>', GOZ, agiz(), '<path d="M-14 30 Q0 8 14 30 Z" fill="#7A4B2A"/>'
         '<path d="M-14.5 30q14.5-4 29 0v-2.5q-14.5-4-29 0Z" fill="#5A361E"/>'],
        elde=aksesuar('<rect x="13" y="71" width="15" height="19" rx="2" fill="#8B5A2B"/>'
                      '<path d="M16 77h8M16 82h8" stroke="#F2D9A0" stroke-width="1.5"/>')
        + aksesuar('<circle cx="-20" cy="82" r="6" fill="#E6B422" stroke="#B8902A" stroke-width="1"/>'
                   '<circle cx="-20" cy="82" r="2" fill="none" stroke="#B8902A" stroke-width="1"/>'))


def ahi_babasi():
    k, m, ten = "#344F3A", "#8A9A7A", "#E8B98C"
    return figur(
        ayak() + kaftan(k, m) + '<path d="M-15 64H15L17 96H-17Z" fill="#2A4030"/>'
        '<rect x="-24" y="62" width="48" height="4" fill="#3B2A18"/><path d="M-6 66-8 80M6 66l2 14" stroke="#3B2A18" stroke-width="2.2"/>',
        k, ten,
        [f'<path d="{SAKAL_UZUN}" fill="#EDEDED"/>', GOZ, agiz(), '<path d="M-11 28V13Q-11 6 0 6t11 7v15Z" fill="#EDE4D0"/>'
         '<ellipse cy="27" rx="15" ry="5" fill="#D9CFB8"/><path d="M-13 26q13 4 26 0" stroke="#BDB298" stroke-width="1" fill="none"/>'])


# --- Senaryo portreleri -------------------------------------------------------------------------

def senaryo_selcen():
    k, m, ten = SELCEN
    return figur(
        ayak() + elbise(k, m) + f'<path d="M-3 50h6l2 53h-10Z" fill="{m}"/>',
        k, ten,
        [f'<path d="{PERCEM}" fill="{KESTANE}"/>', GOZ, agiz("#A03747"),
         f'<path d="M-17 31q2-9 8-11l9-3 9 3q6 2 8 11l-17-4Z" fill="{m}"/>'
         '<circle cy="21" r="2.4" fill="#2E8B66"/><circle cx="-8" cy="24" r="1.2" fill="#2E8B66"/>'
         '<circle cx="8" cy="24" r="1.2" fill="#2E8B66"/>',
         '<g class="kolye"><path d="M-11 52Q0 63 11 52" stroke="#CDAA71" stroke-width="1.8" fill="none"/>'
         '<circle cx="-6" cy="57.6" r="1.1" fill="#CDAA71"/><circle cx="6" cy="57.6" r="1.1" fill="#CDAA71"/>'
         '<circle cy="63" r="3.8" fill="#A06C62" stroke="#CDAA71" stroke-width="1.2"/></g>'],
        kafa_arka=f'<path d="M-24 64Q-25 19 0 20q25-1 24 44L0 58Z" fill="{m}"/>'
                  '<path d="M-21 63Q-22 20 0 17q22 3 21 46L0 56Z" fill="#EFE4D5"/>' + UZUN_SAC.format(renk=KESTANE))


UZUN_SAC = ('<path d="M-13.6 31Q-19 44-15.4 60l3.6-1q-2.6-14 1.4-27ZM13.6 31Q19 44 15.4 60l-3.6-1q2.6-14-1.4-27Z" '
            'fill="{renk}"/>')


EREN_SACI = "M-15 35Q-17 20 0 20q17 0 15 15-2-6-6-8-4 3-9 1-5 2-9-1-4 2-6 8Z"


def senaryo_eren():
    k, m, ten = "#46566E", "#8C6A44", "#DBB389"
    return figur(
        cizme("#4A3426") + kisa(k, "#5B4B3E") + kusak(m, 68, kenar=kisa_kenari())
        + '<path d="M-5 49 0 57l5-8" stroke="#33415A" stroke-width="1.4" fill="none"/>',
        k, ten,
        [f'<path d="{EREN_SACI}" fill="#3B2A24"/>', GOZ, agiz(),
         f'<path d="M-3.5 51 0 59l3.5-8" stroke="{m}" stroke-width="1" fill="none"/><circle cy="61" r="2.6" fill="#B08D57"/>'
         '<path d="M-1.2 59.8v2.4M1.2 59.8v2.4M-1.2 61h2.4" stroke="#5A4632" stroke-width=".7"/>'])


def senaryo_eren_yoksul():
    k, m, ten = "#7C6A55", "#5E5040", "#DBB389"
    dis = " ".join(f"{24 - 4 * (i + 1)} {86 if i % 2 else 83.5}" for i in range(11))
    return figur(
        f'<g fill="{ten}"><ellipse cx="-12" cy="104" rx="7" ry="2.6"/><ellipse cx="12" cy="104" rx="7" ry="2.6"/>'
        '<path d="M-15 94h6v10h-6ZM9 94h6v10H9Z"/></g>'
        '<path d="M9 103.4l4 .5" stroke="#9E3B32" stroke-width="1.3" stroke-linecap="round"/>'
        '<g fill="#B9A486" opacity=".55"><ellipse cx="-12" cy="105" rx="6" ry="1.6"/><ellipse cx="12" cy="105" rx="6" ry="1.6"/></g>'
        '<path d="M-20 80H20L18 95l-2-1.5-2 1.5-2-1.5L10 95H3L0 89-3 95h-7l-2-1.5-2 1.5-2-1.5-2 1.5Z" fill="#6A5A48"/>'
        f'<path d="M-24 86-21 53Q0 43 21 53L24 86L{dis}Z" fill="{k}"/>'
        '<path d="M-16 62h7v7h-7Z" fill="#9A8566"/><path d="M8 72h7v6h-7Z" fill="#5E5040"/>'
        '<path d="M-16 62h7v7h-7ZM8 72h7v6h-7Z" fill="none" stroke="#4A3D30" stroke-width=".6" stroke-dasharray="1 1"/>'
        '<g fill="#C2AE8C" opacity=".45"><ellipse cx="-10" cy="80" rx="6" ry="3"/><ellipse cx="12" cy="60" rx="4" ry="2.4"/>'
        '<ellipse cx="-14" cy="93" rx="3" ry="2"/></g>'
        f'<path d="M-22.5 70H22.5" stroke="{m}" stroke-width="2.2"/>',
        k, ten,
        ['<path d="M-15 35Q-18 19 0 19q18 0 15 16l-2-7-3 2-2-3-3 2-3-3-3 3-3-3-3 3-2-3-3 4Z'
         'M-7 20l-4-3 6 1ZM4 19.4l3-4 0 4.6Z" fill="#3B2A24"/>',
         '<ellipse cx="9" cy="42" rx="2.6" ry="1.4" fill="#A88B6A" opacity=".5"/>', GOZ, agiz()],
        on=aksesuar('<ellipse cx="-22.5" cy="76.5" rx="3.4" ry="2.1" fill="#6E5A8A" opacity=".75"/>'),
        elde=aksesuar('<path d="M16 81a6 4.6 0 0 1 12 0Z" fill="#C8924A"/><path d="M16 81h12" stroke="#E8C48E" stroke-width="1.2"/>'))


TOGAN_SACI = "M-15 35Q-17 20 0 20q17 0 15 15-3-5-7-7-3 3-8 1.4-5 1.6-8-1.4-4 2-7 7Z"


def senaryo_togan(sakal=True):
    """Togan: açık kahverengi saç, ela göz, sade asker kıyafeti. Sargı sinematikte ayrıca çizilir."""
    k, m, ten = "#6A6B4C", "#55563C", "#D9A77C"
    yuz = [f'<path d="{TOGAN_SACI}" fill="#9A6B43"/>', GOZ, agiz()]
    if sakal:
        yuz.insert(0, '<path d="M-12 41q12 5 24 0Q9 49 0 50q-9-1-12-9Z" fill="#8A6040"/>')
    return figur(
        cizme() + kisa(k, "#4E4A3C") + '<path d="M-18 54 17 84" stroke="#5A3E26" stroke-width="3"/>'
        + kusak("#5A3E26", 68, kenar=kisa_kenari()) + f'<path d="M-5 49 0 57l5-8" stroke="{m}" stroke-width="1.4" fill="none"/>'
        + '<path d="M-13 72-28 99" stroke="#3B2A1A" stroke-width="3.2" stroke-linecap="round"/>'
          '<path d="M-14 69-10 76" stroke="#9AA5AE" stroke-width="2.2"/>',
        k, ten, yuz)


CIZIMLER = {
    "vezir": ("Vezir", 1, vezir), "kadi": ("Kadı", 1, kadi),
    "baskatip": ("Başkâtip", 1, baskatip), "baskatip_kadin": ("Başkâtip · kadın", 1, baskatip_kadin),
    "elci": ("Elçi", 1, elci), "elci_kadin": ("Elçi · kadın", 1, elci_kadin),
    "beylerbeyi": ("Beylerbeyi", 1, beylerbeyi), "soytari": ("Soytarı", 1, soytari),
    "akinci_beyi": ("Akıncı Beyi", 1, akinci_beyi), "kale_kumandani": ("Kale Kumandanı", 1, kale_kumandani),
    "gozcu_basi": ("Gözcü Başı", 1, gozcu_basi), "gozcu_basi_kadin": ("Gözcü Başı · kadın", 1, gozcu_basi_kadin),
    "sinir_beyi": ("Sınır Beyi", 1, sinir_beyi), "koy_yaslisi": ("Köy Kethüdası", 1, koy_yaslisi),
    "dervis": ("Derviş", 1, dervis), "ciftci": ("Çiftçi", 1, ciftci), "ciftci_kadin": ("Çiftçi · kadın", 1, ciftci_kadin),
    "bas_hekim": ("Hekim", 1, bas_hekim), "bas_hekim_kadin": ("Hekim · kadın", 1, bas_hekim_kadin),
    "ozan": ("Ozan", 1, ozan), "ozan_kadin": ("Ozan · kadın", 1, ozan_kadin),
    "coban": ("Çoban", 1, coban), "coban_kadin": ("Çoban · kadın", 1, coban_kadin),
    "kervan_basi": ("Kervan Başı", 1, kervan_basi), "demirci_usta": ("Demirci Usta", 1, demirci_usta),
    "hanci": ("Hancı", 1, hanci), "hanci_kadin": ("Hancı · kadın", 1, hanci_kadin),
    "tuccar": ("Tüccar", 1, tuccar), "tuccar_kadin": ("Tüccar · kadın", 1, tuccar_kadin),
    "valide_hatun": ("Saray Hatun", 1, valide_hatun), "defterdar": ("Hazinedar", 1, defterdar),
    "ahi_babasi": ("Ahi Ustası", 1, ahi_babasi),
    "senaryo_selcen": ("Selcen", 1, senaryo_selcen), "senaryo_selim_sanik": ("Selim · sanık", 1, selim_sanik),
    "senaryo_togan": ("Togan", 1, senaryo_togan), "senaryo_togan_genc": ("Togan · genç", .88, lambda: senaryo_togan(False)),
    "senaryo_eren": ("Eren", .87, senaryo_eren), "senaryo_eren_yoksul": ("Eren · I.08", .87, senaryo_eren_yoksul),
}


def svg(baslik, olcek, katmanlar):
    # Ölçek ayak tabanının (y=107) çevresinde uygulanır; boy kısalır, ayaklar yerde kalır.
    govde = "\n".join(f"    {k}" for k in katmanlar if k)
    return (f'<svg xmlns="http://www.w3.org/2000/svg" width="400" height="560" viewBox="-40 0 80 112">\n'
            f"  <title>{baslik}</title>\n"
            f'  <g transform="translate(0 {107 * (1 - olcek):.2f}) scale({olcek:g})">\n{govde}\n  </g>\n</svg>\n')


def main():
    for ad, (baslik, olcek, ciz) in CIZIMLER.items():
        (PORTRAITS / f"{ad}.svg").write_text(svg(baslik, olcek, ciz()), encoding="utf-8")


if __name__ == "__main__":
    main()
