"""Gerçek Metaspace tokenları üzerinde kart dilbilgisi. Anlamsal bekçi değildir.

İstem zaten <kart> ile biter. Bu katman yalnız sonraki tokenları maskeler;
kelime sayısı, Türkçe, farklı seçenekler ve anlam son doğrulayıcıya bırakılır.
"""
import json
from dataclasses import dataclass

from ai.ortak.ayarlar import ETKI_KADEMELERI
from ai.ortak.kart_bicimi import SIRA


class KisitCikmazi(Exception):
    pass


class TokenSozlugu:
    def __init__(self, tokenizer):
        config = json.loads(tokenizer.to_str())
        decoder = config['decoder']
        if (decoder.get('type') != 'Metaspace' or decoder.get('prepend_scheme') != 'first'
                or not decoder.get('replacement')):
            raise ValueError('Bekçi bu tokenizer decoder yapısını desteklemiyor; sessiz varsayım yapılmaz.')
        special = {row['id'] for row in config['added_tokens'] if row['special']}
        replacement = decoder['replacement']
        self.parcalar = tuple(tokenizer.id_to_token(i).replace(replacement, ' ')
                              for i in range(tokenizer.get_vocab_size()))
        self.yapi = {}
        self.etki = {}
        for tag in ('<sol>', '<sag>', '<sonuc>', '</kart>', '{hitap}'):
            self.yapi[tag] = self._atomik(tokenizer, tag, special)
        for i, g in enumerate(SIRA):
            for sign in ETKI_KADEMELERI:
                idx = self._atomik(tokenizer, f'<{g}{sign}>', special)
                self.etki[idx] = (i, sign.startswith('-'))
        self.metin = frozenset(i for i, s in enumerate(self.parcalar)
                           if i not in special and '<' not in s and '>' not in s)
        self.bosluk = frozenset(i for i in self.metin if not self.parcalar[i].strip())
        self._maskeler = {}

    @staticmethod
    def _atomik(tokenizer, tag, special):
        idx = tokenizer.token_to_id(tag)
        if (idx not in special or tokenizer.encode(tag).ids != [idx]
                or tokenizer.decode([idx], skip_special_tokens=False) != tag):
            raise ValueError(f'Bekçi etiketi bu tokenizer içinde atomik değil: {tag}')
        return idx

    def maske(self, durum, torch):
        key = (durum.asama, durum.dolu, durum.satir_bos, durum.son_gosterge, durum.adet, durum.negatif)
        if key not in self._maskeler:
            mask = torch.zeros(len(self.parcalar), dtype=torch.bool)
            if durum.asama in ('metin', 'sol', 'sol_sonuc', 'sag', 'sag_sonuc'):
                mask[list(self.metin)] = True
                mask[self.yapi['{hitap}']] = True
            elif durum.asama in ('sol_etki', 'sag_etki'):
                mask[list(self.bosluk)] = True
            for idx in durum.yapisal_izinler():
                mask[idx] = True
            self._maskeler[key] = mask
        return self._maskeler[key]

    def maskele(self, logits, durum, torch):
        allowed = self.maske(durum, torch)
        logits.masked_fill_(~allowed, -float('inf'))
        logits.masked_fill_(~torch.isfinite(logits), -float('inf'))
        if not torch.isfinite(logits).any().item():
            raise KisitCikmazi('İzinli ve sonlu olasılıklı token kalmadı.')
        return logits


@dataclass
class KartDilbilgisi:
    sozluk: TokenSozlugu
    asama: str = 'metin'
    dolu: bool = False
    # <kart> ardından aynı satırdayız; yapı etiketinden önce yeni satır gerekir.
    satir_bos: bool = False
    son_gosterge: int = -1
    adet: int = 0
    negatif: bool = False

    def yapisal_izinler(self):
        y = self.sozluk.yapi
        if self.asama in ('sol', 'sag', 'sol_etki', 'sag_etki'):
            if self.dolu and self.adet < 3:
                for idx, (g, neg) in self.sozluk.etki.items():
                    # Sıralı/tekrarsız; son yuva veya son gösterge pozitifse
                    # negatif ekleyemeyeceğimiz bir çıkmaza girmeyelim.
                    if g > self.son_gosterge and (self.negatif or neg or (self.adet < 2 and g < len(SIRA)-1)):
                        yield idx
            if self.asama.endswith('_etki') and self.satir_bos and self.negatif:
                yield y['<sonuc>']
        elif self.dolu and self.satir_bos:
            tag = {'metin': '<sol>', 'sol_sonuc': '<sag>', 'sag_sonuc': '</kart>'}.get(self.asama)
            if tag:
                yield y[tag]

    def ilerle(self, idx):
        if self.asama == 'bitti':
            raise KisitCikmazi('Kart sonundan sonra token kabul edilmez.')
        y = self.sozluk.yapi
        # Normal metin tokenı, hatta tek token içindeki satır sonu + kelime,
        # decoder'ın gerçek parçasıyla izlenir. Bölünmüş <...> kaçışı yoktur.
        if idx in self.sozluk.etki:
            if idx not in set(self.yapisal_izinler()):
                raise KisitCikmazi('İzinsiz etki tokenı.')
            g, neg = self.sozluk.etki[idx]
            self.son_gosterge, self.adet = g, self.adet + 1
            self.negatif |= neg
            self.asama = 'sol_etki' if self.asama.startswith('sol') else 'sag_etki'
            self.satir_bos = False
            return
        if idx in (y['<sol>'], y['<sag>'], y['<sonuc>'], y['</kart>']):
            if idx not in set(self.yapisal_izinler()):
                raise KisitCikmazi('İzinsiz yapı tokenı.')
            self.asama = ('sol' if idx == y['<sol>'] else 'sag' if idx == y['<sag>'] else
                          'bitti' if idx == y['</kart>'] else 'sol_sonuc' if self.asama == 'sol_etki' else 'sag_sonuc')
            self.dolu, self.satir_bos = False, False
            self.son_gosterge, self.adet, self.negatif = -1, 0, False
            return
        free = self.asama in ('metin', 'sol', 'sag', 'sol_sonuc', 'sag_sonuc')
        if not (idx == y['{hitap}'] and free) and idx not in (self.sozluk.metin if free else self.sozluk.bosluk):
            raise KisitCikmazi('Bu alanda metin tokenına izin yok.')
        for char in self.sozluk.parcalar[idx]:
            if char == '\n':
                self.satir_bos = True
            elif not char.isspace():
                self.dolu, self.satir_bos = True, False
