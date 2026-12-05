import copy
import json
import threading
import time
import uuid
from urllib.request import Request, urlopen

import pytest

from ai.kart_uretici.havuz import KartHavuzu
from ai.kart_uretici.model_uretici import UretimHatasi
from ai.kart_uretici.sunucu import sunucu_olustur
from ai.testler.test_dogrulayici import kart
from ai.kart_uretici.dogrulayici import dogrula
from ai.ortak.kart_bicimi import oyun_json


def req(**patch):
    return dict(yonetim=50, halk=50, para=50, ordu=50, konu='serbest', konusan='coban') | patch


class Worker:
    def __init__(self, block=False, bad=False):
        self.started, self.finish = threading.Event(), threading.Event()
        if not block:
            self.finish.set()
        self.bad = bad
    def iste(self, request, deadline, iptal=None):
        self.started.set()
        assert self.finish.wait(2)  # Bazı testlerde iptali bilerek yok sayan geç yanıt.
        checked = dogrula(kart())['kart']
        result = oyun_json(checked, checked['malzeme'], kaynak='model', id=str(uuid.uuid4()))
        if self.bad:
            result['sag']['etiket'] = result['sol']['etiket']
        return {'kart': result}


def bekle(condition):
    until = time.monotonic() + 3
    while not condition():
        assert time.monotonic() < until, 'Havuz işi tamamlanmadı.'
        time.sleep(0.005)


def test_tam_eslesme_metadata_tek_tuketim():
    p = KartHavuzu(Worker())
    try:
        token = str(uuid.uuid4()); p.ac(token); p.hazirla(token, 1, [req()])
        bekle(lambda: p.durum()['hazir'] == 1)
        for bad in (req(para=55), req(konu='ekmek'), req(konusan='elci')):
            assert p.al(token, 1, bad) is None
        r = p.al(token, 1, req())
        assert r['uretilen_istek'] == req() and r['oturum'] == token and r['tur'] == 1
        assert 0 <= r['yas_ms'] < 1000 and r['uretim_zamani_unix'] > 0
        assert p.al(token, 1, req()) is None
    finally:
        p.close()


def test_yasli_kart_ve_gecersiz_kart_kullanilmaz():
    p = KartHavuzu(Worker(), omur=0.02)
    try:
        p.ac('a'); p.hazirla('a', 1, [req()]); bekle(lambda: p.durum()['hazir'] == 1)
        time.sleep(0.03)
        assert p.al('a', 1, req()) is None
    finally:
        p.close()
    p = KartHavuzu(Worker(bad=True))
    try:
        p.ac('b'); p.hazirla('b', 1, [req()])
        bekle(lambda: p.durum()['sayac'].get('gecersiz_kart') == 1)
        assert p.al('b', 1, req()) is None
    finally:
        p.close()


def test_tek_aktif_iki_bekleyen_ve_uc_hazir_siniri():
    w = Worker(block=True); p = KartHavuzu(w)
    try:
        p.ac('a'); p.hazirla('a', 1, [req()]); assert w.started.wait(1)
        p.hazirla('a', 1, [req(para=45), req(para=40)])
        p.hazirla('a', 1, [req(para=35), req(para=30)])
        assert p.durum()['bekleyen'] == 2 and p.durum()['aktif'] == 1
        w.finish.set(); bekle(lambda: p.durum()['sayac'].get('uretildi') == 3)
        p.hazirla('a', 1, [req(para=25)])
        bekle(lambda: p.durum()['sayac'].get('uretildi') == 4)
        assert p.durum()['hazir'] == 3
    finally:
        w.finish.set(); p.close()


def test_eski_turun_gec_sonucu_atilir():
    w = Worker(block=True); p = KartHavuzu(w)
    try:
        p.ac('a'); p.hazirla('a', 1, [req()]); assert w.started.wait(1)
        p.hazirla('a', 2, [])
        with pytest.raises(UretimHatasi): p.hazirla('a', 1, [req()])
        w.finish.set(); bekle(lambda: p.durum()['sayac'].get('eski_sonuc_atildi') == 1)
        assert p.al('a', 1, req()) is None and p.al('a', 2, req()) is None
    finally:
        w.finish.set(); p.close()


def test_kapanan_oturum_ve_yeniden_baslama():
    w = Worker(block=True); p = KartHavuzu(w)
    try:
        p.ac('a'); p.hazirla('a', 1, [req()]); assert w.started.wait(1)
        p.kapat('a'); p.ac('b'); w.finish.set()
        bekle(lambda: p.durum()['sayac'].get('eski_sonuc_atildi') == 1)
        with pytest.raises(UretimHatasi): p.ac('a')
        with pytest.raises(UretimHatasi): p.al('a', 1, req())
        assert p.al('b', 1, req()) is None
    finally:
        w.finish.set(); p.close()


def test_http_hazirla_beklemez_ve_al_uretim_yapmaz():
    w = Worker(block=True); p = KartHavuzu(w)
    server = sunucu_olustur(w, port=0, havuz=p)
    t = threading.Thread(target=server.serve_forever, daemon=True); t.start()
    root = f'http://127.0.0.1:{server.server_port}/havuz/'
    def post(path, body):
        with urlopen(Request(root+path, json.dumps(body).encode(), {'Content-Type': 'application/json'}), timeout=3) as r:
            data = r.read()
            return r.status, json.loads(data) if data else None
    token = str(uuid.uuid4())
    try:
        post('ac', {'oturum': token})
        bas = time.monotonic()
        assert post('hazirla', {'oturum': token, 'tur': 1, 'adaylar': [req()]})[0] == 202
        assert time.monotonic()-bas < 0.5
        assert post('al', {'oturum': token, 'tur': 1, 'istek': req()})[0] == 204
        w.finish.set(); bekle(lambda: p.durum()['hazir'] == 1)
        code, result = post('al', {'oturum': token, 'tur': 1, 'istek': req()})
        assert code == 200 and result['uretilen_istek'] == req()
        assert post('kapat', {'oturum': token})[0] == 200
    finally:
        w.finish.set(); server.shutdown(); server.server_close(); t.join(); p.close()


def test_beklenmeyen_hata_isciyi_durdurmaz():
    class BirKezHata(Worker):
        ilk = True
        def iste(self, *args, **kwargs):
            if self.ilk:
                self.ilk = False
                raise RuntimeError('beklenmeyen üretici hatası')
            return super().iste(*args, **kwargs)
    p = KartHavuzu(BirKezHata())
    try:
        p.ac('a'); p.hazirla('a', 1, [req()])
        bekle(lambda: p.durum()['sayac'].get('gecersiz_kart') == 1)
        p.hazirla('a', 2, [req()])
        bekle(lambda: p.durum()['hazir'] == 1)
        assert p.al('a', 2, req())['kart']['kaynak'] == 'model'
    finally:
        p.close()


def test_kayip_kapali_ve_eski_tur_409_nedenleri_farkli():
    p = KartHavuzu(Worker())
    try:
        with pytest.raises(UretimHatasi) as e: p.al('bilinmeyen', 1, req())
        assert e.value.durum == 409 and e.value.kod == 'oturum_yok'
        p.ac('a'); p.hazirla('a', 2, [])
        with pytest.raises(UretimHatasi) as e: p.hazirla('a', 1, [req()])
        assert e.value.durum == 409 and e.value.kod == 'eski_tur'
        p.kapat('a')
        with pytest.raises(UretimHatasi) as e: p.al('a', 2, req())
        assert e.value.durum == 409 and e.value.kod == 'eski_oturum'
        with pytest.raises(UretimHatasi) as e: p.ac('a')
        assert e.value.kod == 'eski_oturum'
    finally:
        p.close()


def test_http_kayip_oturum_hata_zarfi():
    from urllib.error import HTTPError
    p = KartHavuzu(Worker()); server = sunucu_olustur(Worker(), port=0, havuz=p)
    t = threading.Thread(target=server.serve_forever, daemon=True); t.start()
    try:
        body = {'oturum': str(uuid.uuid4()), 'tur': 1, 'istek': req()}
        request = Request(f'http://127.0.0.1:{server.server_port}/havuz/al',json.dumps(body).encode(),{'Content-Type':'application/json'})
        with pytest.raises(HTTPError) as e: urlopen(request,timeout=3)
        assert e.value.code == 409 and json.load(e.value)['hata']['kod'] == 'oturum_yok'
    finally:
        server.shutdown();server.server_close();t.join();p.close()
