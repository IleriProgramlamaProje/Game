"""Sınırlı, oturuma/tura/duruma bağlı hazır kart havuzu; anlamsal bekçi değildir."""
from collections import Counter, deque
from dataclasses import dataclass, field
import threading
import time

from ai.kart_uretici.model_uretici import UretimHatasi


def anahtar(req):
    return tuple(req[k] for k in ('yonetim', 'halk', 'para', 'ordu')) + (
        req['konu'].strip().replace(' ', '_'), req['konusan'])


def kart_dogrula(kart, req):
    from ai.ortak.kart_bicimi import ANAHTAR_UNVAN, egitim_metni, konu_ascii
    from ai.kart_uretici.dogrulayici import dogrula
    try:
        if (kart['kaynak'] != 'model' or kart['konusan'] != req['konusan']
                or kart['konu'] != konu_ascii(req['konu']) or not kart['lisans']):
            return False
        temiz = {'metin': kart['metin'], **{
            d: {'karar': kart[d]['etiket'], 'sonuc': kart[d]['sonuc'], 'etki': kart[d]['etki']}
            for d in ('sol', 'sag')}}
        malzeme = {'karakter': ANAHTAR_UNVAN[req['konusan']],
                   'durum': dict(zip(('Yönetim', 'Halk', 'Para', 'Ordu'), anahtar(req)[:4])),
                   'ekstra': {'konu': req['konu']}}
        return dogrula(egitim_metni(temiz, malzeme), kip='calisma')['gecerli']
    except (KeyError, TypeError, ValueError):
        return False


@dataclass
class Oturum:
    tur: int = -1
    son: float = field(default_factory=time.monotonic)


@dataclass
class Is:
    oturum: str
    sahip: Oturum
    tur: int
    istek: dict
    iptal: threading.Event = field(default_factory=threading.Event)


class KartHavuzu:
    def __init__(self, uretici, kapasite=3, kuyruk=2, omur=45, uretim_butcesi=20, log=None):
        if not 1 <= kapasite <= 8 or not 1 <= kuyruk <= 4 or omur <= 0 or uretim_butcesi <= 0:
            raise ValueError('Havuz sınırları geçersiz.')
        self.uretici, self.kapasite, self.kuyruk = uretici, kapasite, kuyruk
        self.omur, self.uretim_butcesi, self.log = omur, uretim_butcesi, log
        self._cv = threading.Condition()
        self._oturumlar, self._hazir = {}, deque()
        self._kapali = deque(maxlen=64)
        self._bekleyen, self._aktif = deque(), None
        self._bitti = False
        self.sayac = Counter()
        self._thread = threading.Thread(target=self._calis, name='kart-havuzu', daemon=True)
        self._thread.start()

    def _temizle(self):
        now = time.monotonic()
        while self._hazir and now - self._hazir[0]['_zaman'] > self.omur:
            self._hazir.popleft()
            self.sayac['eski_kart_silindi'] += 1
        for key, value in list(self._oturumlar.items()):
            if now - value.son > 120:
                self._kapat(key)

    def ac(self, token, onceki=None):
        with self._cv:
            self._temizle()
            if onceki and onceki != token:
                self._kapat(onceki)
            if token in self._kapali:
                raise UretimHatasi('eski_oturum', 'Kapanmış oturum yeniden kullanılamaz.', 409)
            if token not in self._oturumlar:
                if len(self._oturumlar) >= 8:
                    raise UretimHatasi('mesgul', 'Oturum sınırı dolu.')
                self._oturumlar[token] = Oturum()
            self._oturumlar[token].son = time.monotonic()

    def _oturum(self, token):
        self._temizle()
        if token not in self._oturumlar:
            if token in self._kapali:
                raise UretimHatasi('eski_oturum', 'Kapanmış oturum kullanılamaz.', 409)
            raise UretimHatasi('oturum_yok', 'Sunucuda bu oturum bulunmuyor.', 409)
        state = self._oturumlar[token]
        state.son = time.monotonic()
        return state

    def _kapat(self, token):
        self._oturumlar.pop(token, None)
        self._kapali.append(token)
        self._bekleyen = deque(j for j in self._bekleyen if j.oturum != token)
        self._hazir = deque(r for r in self._hazir if r['oturum'] != token)
        if self._aktif and self._aktif.oturum == token:
            self._aktif.iptal.set()

    def kapat(self, token):
        with self._cv:
            self._kapat(token)
            self._cv.notify_all()

    def hazirla(self, token, tur, adaylar):
        with self._cv:
            state = self._oturum(token)
            if tur < state.tur:
                raise UretimHatasi('eski_tur', 'Eski kart turunun planı reddedildi.', 409)
            if tur > state.tur:
                state.tur = tur
                self._bekleyen = deque(j for j in self._bekleyen if j.oturum != token)
                self._hazir = deque(r for r in self._hazir if r['oturum'] != token)
                if self._aktif and self._aktif.oturum == token:
                    self._aktif.iptal.set()
            kabul = 0
            for req in adaylar:
                key = anahtar(req)
                if any(j.oturum == token and j.tur == tur and anahtar(j.istek) == key
                       for j in list(self._bekleyen) + ([self._aktif] if self._aktif else [])):
                    continue
                if any(r['oturum'] == token and r['tur'] == tur and anahtar(r['uretilen_istek']) == key for r in self._hazir):
                    continue
                if len(self._bekleyen) >= self.kuyruk:
                    self.sayac['kuyruk_dolu'] += 1
                    continue
                self._bekleyen.append(Is(token, state, tur, dict(req)))
                kabul += 1
            self._cv.notify_all()
            return {'kabul': kabul, 'bekleyen': len(self._bekleyen), 'hazir': len(self._hazir)}

    def al(self, token, tur, req):
        with self._cv:
            state = self._oturum(token)
            if state.tur != tur:
                return None
            for row in list(self._hazir):
                if row['oturum'] == token and row['tur'] == tur and anahtar(row['uretilen_istek']) == anahtar(req):
                    self._hazir.remove(row)
                    self.sayac['isabet'] += 1
                    return {k: v for k, v in row.items() if not k.startswith('_')} | {
                        'yas_ms': round((time.monotonic() - row['_zaman']) * 1000, 2)}
            self.sayac['bos_veya_uyumsuz'] += 1
            return None

    def durum(self):
        with self._cv:
            self._temizle()
            return {'hazir': len(self._hazir), 'bekleyen': len(self._bekleyen),
                    'aktif': int(self._aktif is not None), 'oturum': len(self._oturumlar), 'sayac': dict(self.sayac)}

    def _calis(self):
        while True:
            with self._cv:
                self._temizle()
                while not self._bekleyen and not self._bitti:
                    self._cv.wait(0.5)
                    self._temizle()
                if self._bitti:
                    return
                job = self._bekleyen.popleft()
                self._aktif = job
            row, error = None, None
            try:
                row = self.uretici.iste(job.istek, time.monotonic() + self.uretim_butcesi, iptal=job.iptal)
                if not kart_dogrula(row['kart'], job.istek):
                    raise UretimHatasi('gecersiz_kart', 'Havuz biçim doğrulaması başarısız.', 422)
            except Exception as exc:
                error = getattr(exc, 'kod', 'gecersiz_kart')
            with self._cv:
                state = self._oturumlar.get(job.oturum)
                guncel = state is job.sahip and state.tur == job.tur and not job.iptal.is_set() and not self._bitti
                if error:
                    self.sayac[error] += 1
                elif not guncel:
                    self.sayac['eski_sonuc_atildi'] += 1
                elif not any(r['oturum'] == job.oturum and r['kart'].get('id') == row['kart'].get('id') for r in self._hazir):
                    if len(self._hazir) >= self.kapasite:
                        self._hazir.popleft()
                    self._hazir.append({'oturum': job.oturum, 'tur': job.tur, 'uretilen_istek': dict(job.istek),
                                        'uretim_zamani_unix': time.time(), '_zaman': time.monotonic(), 'kart': row['kart']})
                    self.sayac['uretildi'] += 1
                self._aktif = None
                stats = {'havuz': self.durum(), 'olay': error or ('hazir' if guncel else 'eski_sonuc'),
                         'oturum': job.oturum, 'tur': job.tur}
            if self.log:
                self.log(stats)

    def close(self):
        with self._cv:
            self._bitti = True
            self._bekleyen.clear()
            self._hazir.clear()
            if self._aktif:
                self._aktif.iptal.set()
            self._cv.notify_all()
        self._thread.join(timeout=self.uretim_butcesi + 1)
