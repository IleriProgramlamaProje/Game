using System;
using System.Collections.Generic;
using System.Linq;

namespace Krallik.Hikaye;

public enum HikayeIktidar { Aras, ZorunluTogan, GonulluTogan, Cokus }

public sealed partial class HikayeOturumu
{
    internal static readonly IReadOnlySet<string> AnlatiKurallari = new HashSet<string>
    {
        "selcen_mektup", "selcen_mektup_bitis", "erken_aciklama", "erken_itiraf", "ahu_duygular", "gizleme_aciklandi", "iade_hazirligi",
        "gecit_hazirligi", "taht_teklifi", "taht_teklifi_bitis", "elif_tehlike", "elif_sonucu", "elif_donus", "eren_tutumu",
        "eren_son_tutum", "v08_guvenlik", "kilic_sinir",
        "selim_hukmu", "gecit_anlasma", "reform", "son_meclis", "son_meclis_onay", "zorunlu_devir", "gonullu_devir",
        "siyasi_son", "evlilik_konustu", "evlilik_onay", "ahu_konustu", "ahu_onay", "kisisel_son"
    };

    internal static readonly IReadOnlySet<string> AnlatiOlaylari = new HashSet<string>
    {
        "rota_divan", "rota_kilic", "rota_baris", "iade_basladi", "gecit_hazir",
        "selcen_erken", "selcen_gec", "selcen_dis_delil", "selim_erken", "selim_ima", "ahu_erken", "ahu_karsilikli",
        "selcen_aciklama_firsati", "selcen_yakinligi_biliyor", "gizleme_farki_uygulandi",
        "togan_talip", "togan_muzakere", "togan_ret", "timur_togan", "timur_tarafsiz", "timur_aras",
        "darbe_onlendi", "darbe_uzlasma_firsati", "darbe_uzlasildi", "darbe_aktif",
        "elif_guvende", "elif_olum", "elif_cekildi", "elif_tehlikeyi_atlatti", "elif_korundu",
        "eren_rakip", "eren_bagimsiz", "eren_muttefik", "eren_son_rakip", "eren_son_bagimsiz", "eren_son_muttefik",
        "selim_telafi", "selim_surgun", "selim_yargi",
        "gecit_onayli", "reform_tamam", "uclu_onayli", "savunma_zaferi", "iktidar_guvende", "dis_mudahale_bitti",
        "gecit_kabul_hazir", "reform_kabul_hazir", "uclu_kabul_hazir", "savunma_rapor_hazir",
        "iktidar_guvence_hazir", "dis_cekilme_hazir",
        "zorunlu_devir_acik", "gonullu_devir_acik", "zorunlu_devir_oldu", "gonullu_devir_oldu",
        "altin_cag_ideal", "altin_cag_mutevazi", "demir_taht", "iki_sancak", "kirik_tac", "son_han", "sessiz_veda",
        "evlilik_onarildi", "evlilik_bitti", "ahu_veda", "ahu_ortak_hayat", "evlilik_onarim_hazir",
        "evlilik_ayrilik_hazir", "ahu_ortak_hayat_hazir", "g1", "g2", "g3", "g4", "g5", "g6",
        "v08_savunma", "sinir_ateskes", "sinir_catisma", "altin_cag", "togan_komutan", "aile_birlik",
        "elif_hayatta", "cemal_dost", "kutalmis_uzlasti",
        "kutalmis_makam_kaybi", "kutalmis_olu", "kutalmis_galip"
    };

    private int R(string id) => _iliski[id];
    private bool Oldu(string id) => OlayGerceklesti(id);
    private void Olay(string id) => _olaylar.Add(id);
    internal static string Aralik(int deger, string dusuk, string orta, string yuksek) =>
        deger switch { < 45 => dusuk, < 65 => orta, _ => yuksek };
    internal static string SelimItirafOlayi(int iliski) =>
        iliski switch { >= 80 => "selim_erken", >= 65 => "selim_ima", _ => null };
    internal static bool AhuErkenItiraf(int iliski) => iliski >= 80;
    internal static string ElifKaderi(bool aktif, int timur, int elif) => !aktif ? "elif_guvende" : timur switch
    {
        < 35 => elif >= 65 ? "elif_olum" : "elif_cekildi",
        < 65 => "elif_tehlikeyi_atlatti",
        _ => "elif_korundu"
    };
    private int Divan => R("selim") + R("kemal") + R("elif");
    private int Kilic => R("timur") + R("alper") + R("sungur");
    private Dictionary<string, int> RotaToplamlari() => new()
    {
        ["divan"] = Divan, ["kilic"] = Kilic, ["baris"] = R("suna") + R("savci") + R("batur")
    };
    private HikayeSiyasiDenge SiyasiDenge => _oncekiDenge?.Siyasi ?? _paket.Denge.Siyasi;
    private bool IcDestek => Divan >= SiyasiDenge.IcToplam && _devlet["yonetim"] >= SiyasiDenge.AsgariYonetim;
    private bool AskeriDestek => Kilic >= SiyasiDenge.AskeriToplam && _devlet["ordu"] >= SiyasiDenge.AsgariOrdu;
    private bool MeclisGuvenceyiSaglayabilir => _oncekiDenge != null || !Oldu("darbe_aktif") ||
        Oldu("v08_savunma") || Oldu("dis_cekilme_hazir");
    public HikayeIktidar? Iktidar => SiyasiSon switch
    {
        "kirik_tac" => HikayeIktidar.ZorunluTogan,
        "sessiz_veda" => HikayeIktidar.GonulluTogan,
        "son_han" => HikayeIktidar.Cokus,
        null => null,
        _ => HikayeIktidar.Aras
    };

    private Dictionary<string, string> KartYetkileri()
    {
        if (!KrizKuyruguVar || !Oldu("c098_b") && !Oldu("c097_b")) return _yasam;
        return new(_yasam) { ["selim"] = "ayrilmis" };
    }

    private void AnlatiKuraliniUygula(string kural)
    {
        switch (kural)
        {
            case null: return;
            case "iade_hazirligi":
                if (Oldu("c047_a") && Oldu("c050_a") || Oldu("c065_a") && Oldu("c068_a")) Olay("iade_basladi");
                break;
            case "gecit_hazirligi":
                if (Oldu("c079_a") && Oldu("c084_a") || Oldu("c034_a") && Oldu("c061_a")) Olay("gecit_hazir");
                break;
            case "kilic_sinir":
                Olay(Oldu("c075_a") && R("batur") >= SiyasiDenge.AnlasmaGuveni ? "sinir_ateskes" : "sinir_catisma");
                break;
            case "selcen_mektup":
                Olay(Aralik(R("selcen"), "selcen_dis_delil", "selcen_gec", "selcen_erken"));
                break;
            case "selcen_mektup_bitis":
                if (Oldu("selcen_erken")) _aktorBilgileri[Oyuncu].Add("darbe_mektup");
                break;
            case "ahu_duygular":
                if (Oldu("c059_a") && Oldu("c060_a") && R("ahu") >= 65)
                {
                    Olay("ahu_karsilikli");
                    if (Oldu("c031_a") && Oldu("c058_a")) Olay("selcen_aciklama_firsati");
                }
                break;
            case "erken_aciklama":
                if (Oldu("selcen_aciklama_firsati")) Olay("selcen_yakinligi_biliyor");
                break;
            case "erken_itiraf":
                if (SelimItirafOlayi(R("selim")) is { } itiraf) Olay(itiraf);
                if (AhuErkenItiraf(R("ahu"))) Olay("ahu_erken");
                break;
            case "gizleme_aciklandi":
                if (Oldu("selcen_gec")) _aktorBilgileri[Oyuncu].Add("darbe_mektup");
                if (Oldu("c096_a") && Oldu("ahu_karsilikli") && !Oldu("selcen_yakinligi_biliyor"))
                {
                    Olay("gizleme_farki_uygulandi");
                    Olay("selcen_yakinligi_biliyor");
                }
                break;
            case "taht_teklifi":
                TahtTeklifi();
                break;
            case "taht_teklifi_bitis":
                if (Oldu("darbe_uzlasma_firsati")) Olay("darbe_uzlasildi");
                break;
            case "elif_tehlike":
                Olay(ElifKaderi(Oldu("darbe_aktif"), R("timur"), R("elif")));
                break;
            case "elif_sonucu":
                if (Oldu("elif_olum")) _yasam["elif"] = "olu";
                if (Oldu("elif_cekildi")) _yasam["elif"] = "ayrilmis";
                break;
            case "elif_donus":
                if (Oldu("elif_cekildi")) _yasam["elif"] = "canli";
                break;
            case "v08_guvenlik":
                if (Oldu("darbe_aktif") && (Oldu("togan_ret") && Oldu("timur_aras") ||
                    Oldu("c109_a") && Oldu("c110_a") && R("sungur") >= 65 && R("alper") >= 65))
                    Olay("v08_savunma");
                break;
            case "eren_tutumu":
                Olay(Aralik(R("eren"), "eren_rakip", "eren_bagimsiz", "eren_muttefik"));
                break;
            case "eren_son_tutum":
                Olay(Aralik(R("eren"), "eren_son_rakip", "eren_son_bagimsiz", "eren_son_muttefik"));
                break;
            case "selim_hukmu":
                Olay(Oldu("c116_b") ? "selim_yargi" : Oldu("selim_erken") && Oldu("c097_a") && R("selim") >= 65
                    ? "selim_telafi" : "selim_surgun");
                break;
            case "gecit_anlasma":
                if (Oldu("c119_a") && R("batur") >= SiyasiDenge.AnlasmaGuveni &&
                    (Oldu("gecit_hazir") || Oldu("c061_a") && (Oldu("c041_a") || Oldu("c045_a"))))
                    Olay("gecit_kabul_hazir");
                break;
            case "reform":
                if (Oldu("c120_a") && R("kemal") >= 55 && R("idris") >= 45 && _devlet["para"] >= SiyasiDenge.AsgariPara &&
                    (Oldu("iade_basladi") || Oldu("c047_a") && Oldu("c048_a")))
                    Olay("reform_kabul_hazir");
                break;
            case "son_meclis":
                SonMeclis();
                break;
            case "son_meclis_onay":
                SonMeclisiOnayla();
                break;
            case "zorunlu_devir":
                if (Oldu("c123_a") || Oldu("c123_b") && !IcDestek && !AskeriDestek &&
                    _devlet["yonetim"] >= (SiyasiDenge.CekismeliDevirYonetimi ?? SiyasiDenge.DuzenliDevirYonetimi))
                    Olay("zorunlu_devir_oldu");
                else if (MeclisGuvenceyiSaglayabilir && (IcDestek || AskeriDestek)) Olay("iktidar_guvende");
                break;
            case "gonullu_devir":
                if (Oldu("c124_a")) Olay("gonullu_devir_oldu");
                break;
            case "siyasi_son":
                var son = SiyasiSonuCoz();
                Olay(son);
                if (son.StartsWith("altin_cag", StringComparison.Ordinal)) Olay("altin_cag");
                if (son is not ("kirik_tac" or "son_han" or "sessiz_veda")) Olay("togan_komutan");
                if (R("togan") >= 65 && son is not ("kirik_tac" or "son_han")) Olay("aile_birlik");
                if (!Oldu("elif_olum")) Olay("elif_hayatta");
                if (R("cemal") >= 60) Olay("cemal_dost");
                if (Oldu("uclu_onayli") || Oldu("c121_a") && Oldu("dis_mudahale_bitti")) Olay("kutalmis_uzlasti");
                else if (son == "demir_taht")
                {
                    if (Oldu("darbe_aktif") && Oldu("c121_b") && Oldu("c110_b") && R("kutalmis") < 45)
                    {
                        Olay("kutalmis_olu");
                        _yasam["kutalmis"] = "olu";
                    }
                    else Olay("kutalmis_makam_kaybi");
                }
                else if (son is "kirik_tac" or "son_han") Olay("kutalmis_galip");
                break;
            case "evlilik_konustu":
                if (Oldu("c125_a") && R("selcen") >= 65 && (!Oldu("ahu_karsilikli") || Oldu("selcen_yakinligi_biliyor")))
                    Olay("evlilik_onarim_hazir");
                if (Oldu("c125_b") && R("selcen") < 45 && KisiselGuvenlik())
                    Olay("evlilik_ayrilik_hazir");
                break;
            case "evlilik_onay":
                if (Oldu("evlilik_onarim_hazir")) Olay("evlilik_onarildi");
                if (Oldu("evlilik_ayrilik_hazir")) Olay("evlilik_bitti");
                break;
            case "ahu_konustu":
                if (Oldu("c126_a") && Oldu("evlilik_bitti") && R("ahu") >= 65 && R("selcen") < 45 &&
                    KisiselGuvenlik() && KapanisUygun(2))
                    Olay("ahu_ortak_hayat_hazir");
                else Olay("ahu_veda");
                break;
            case "ahu_onay":
                if (Oldu("ahu_ortak_hayat_hazir")) Olay("ahu_ortak_hayat");
                break;
            case "kisisel_son":
                Olay(KisiselSonuCoz());
                break;
            default: throw new FormatException($"Bilinmeyen anlatı kuralı: {kural}");
        }
    }

    private void TahtTeklifi()
    {
        Olay(Aralik(R("togan"), "togan_talip", "togan_muzakere", "togan_ret"));
        Olay(Aralik(R("timur"), "timur_togan", "timur_tarafsiz", "timur_aras"));
        bool erken = Oldu("selcen_erken") || Oldu("selim_erken");
        bool kanit = Oldu("arsiv_suretleri") && ArasBiliyor("darbe_plani") && Oldu("c105_a");
        if (erken && R("timur") >= 65 && R("togan") >= 45 || kanit && R("togan") >= 65 && R("timur") >= 45)
            Olay("darbe_onlendi");
        else if (R("kutalmis") >= 65 && Oldu("c099_a") && Oldu("c100_a") && R("togan") >= 45 && R("timur") >= 45)
            Olay("darbe_uzlasma_firsati");
        else Olay("darbe_aktif");
    }

    private void SonMeclis()
    {
        bool cekilme = Oldu("c121_a") && R("kutalmis") >= SiyasiDenge.AnlasmaGuveni && Oldu("c099_a");
        if (cekilme || Oldu("darbe_uzlasildi")) Olay("dis_cekilme_hazir");
        if (Oldu("gecit_kabul_hazir") && cekilme && Oldu("c100_a")) Olay("uclu_kabul_hazir");
        if (AskeriDestek && (Oldu("sinir_catisma") && Oldu("c072_a") && Oldu("c077_b") ||
            (Oldu("v08_savunma") || Oldu("darbe_aktif") && Oldu("c109_a") && Oldu("c110_a")) && Oldu("c122_a")))
        {
            Olay("savunma_rapor_hazir");
            Olay("dis_cekilme_hazir");
        }
        if (Oldu("darbe_onlendi") || Oldu("darbe_uzlasildi") || Oldu("savunma_rapor_hazir") ||
            Oldu("c122_a") && MeclisGuvenceyiSaglayabilir && (IcDestek || AskeriDestek))
            Olay("iktidar_guvence_hazir");
    }

    private void SonMeclisiOnayla()
    {
        if (Oldu("gecit_kabul_hazir")) Olay("gecit_onayli");
        if (Oldu("reform_kabul_hazir")) Olay("reform_tamam");
        if (Oldu("uclu_kabul_hazir")) Olay("uclu_onayli");
        if (Oldu("savunma_rapor_hazir")) Olay("savunma_zaferi");
        if (Oldu("iktidar_guvence_hazir")) Olay("iktidar_guvende");
        if (Oldu("dis_cekilme_hazir")) Olay("dis_mudahale_bitti");
        if (Oldu("darbe_aktif") && Oldu("togan_talip") && Oldu("timur_togan") && !Oldu("iktidar_guvende") &&
            !IcDestek && !AskeriDestek && _devlet["yonetim"] >= SiyasiDenge.DuzenliDevirYonetimi)
            Olay("zorunlu_devir_acik");
        if (Oldu("iktidar_guvende") && !Oldu("togan_talip") && R("togan") >= 65 &&
            !Oldu("timur_togan") && R("timur") >= 45 && Oldu("c117_a") &&
            (IcDestek || AskeriDestek || Oldu("dis_mudahale_bitti")))
            Olay("gonullu_devir_acik");
    }

    private string SiyasiSonuCoz()
    {
        if (Oldu("zorunlu_devir_oldu") && Oldu("gonullu_devir_oldu"))
            throw new FormatException("Aynı oturumda iki farklı taht devri kesinleşemez.");
        if (Oldu("zorunlu_devir_oldu")) return "kirik_tac";
        if (Oldu("gonullu_devir_oldu")) return "sessiz_veda";
        if (!Oldu("iktidar_guvende")) return "son_han";
        if (Oldu("uclu_onayli"))
            return Oldu("reform_tamam") && Divan >= SiyasiDenge.IcToplam &&
                new[] { "selim", "kemal", "elif", "kutalmis", "batur" }.Any(k => R(k) >= SiyasiDenge.IdealOrtak)
                ? "altin_cag_ideal" : "altin_cag_mutevazi";
        if (Oldu("gecit_onayli") && Oldu("dis_mudahale_bitti")) return "iki_sancak";
        return Oldu("savunma_zaferi") ? "demir_taht" : "altin_cag_mutevazi";
    }

    private bool KisiselGuvenlik() => SiyasiSon switch
    {
        "son_han" => _devlet["halk"] >= 35 && Oldu("c107_a") && Oldu("c108_a"),
        "kirik_tac" => R("togan") >= 45 || Oldu("c114_a"),
        _ => SiyasiSon != null
    };

    internal static char KapanisUyumu(string siyasi, int kisisel)
    {
        string matrisSatiri = siyasi switch
        {
            "altin_cag_ideal" or "altin_cag_mutevazi" or "demir_taht" => "UKUUUU",
            "iki_sancak" => "UUUUUU",
            "kirik_tac" => "KKUUUK",
            "son_han" => "XKUKKX",
            "sessiz_veda" => "UUUUUX",
            _ => throw new FormatException($"Kişisel kapanış için siyasi son geçersiz: {siyasi}")
        };
        return matrisSatiri[kisisel - 1];
    }

    private bool KapanisUygun(int kapanis) => KapanisUyumu(SiyasiSon, kapanis) switch
    {
        'X' => false,
        'K' when !KisiselGuvenlik() => false,
        'K' when kapanis == 2 && SiyasiSon is ("altin_cag_ideal" or "altin_cag_mutevazi" or "demir_taht") =>
            Oldu("c108_a") || Oldu("uclu_onayli"),
        _ => true
    };

    private string KisiselSonuCoz()
    {
        if (Oldu("ahu_ortak_hayat") && KapanisUygun(2)) return "g2";
        if (Oldu("evlilik_onarildi") && KapanisUygun(1)) return "g1";
        if (Oldu("evlilik_bitti") && KapanisUygun(4)) return "g4";
        if (Oldu("ahu_veda") && KapanisUygun(5)) return "g5";
        if (KapanisUygun(6)) return "g6";
        return "g3";
    }

    private void KosulluIliski(string kart, HikayeYon yon, Dictionary<string, int> etkiler)
    {
        if (kart == "C091" && yon == HikayeYon.Sol && Oldu("selcen_yakinligi_biliyor")) etkiler["selcen"] = 5;
        if (kart == "C096" && yon == HikayeYon.Sol && Oldu("ahu_karsilikli") && !Oldu("selcen_yakinligi_biliyor"))
            etkiler["selcen"] -= 5;
        if (kart == "C115" && _yasam["elif"] != "olu") etkiler["elif"] = yon == HikayeYon.Sol ? 5 : -5;
    }

    public IReadOnlyList<(string KarakterId, string Metin)> KarakterEpiloglari =>
        _paket.EpilogAlbumu
            .Select(k => (k.KarakterId, Varyant: k.Varyantlar.FirstOrDefault(v => v.Olay == null || Oldu(v.Olay))))
            .Where(k => k.Varyant != null)
            .Select(k => (k.KarakterId, k.Varyant.Metin)).ToArray();
}
