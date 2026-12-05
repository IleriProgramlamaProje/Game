"""Model eğitmeden: süre sınırı, tek işçi, ham doğrulama ve HTTP sözleşmesi."""
import json
from pathlib import Path
import threading
import time
from types import SimpleNamespace
from urllib.error import HTTPError
from urllib.request import Request, urlopen

import pytest

from ai.kart_uretici.model_uretici import ModelAyarlari, ModelUretici, TekModelIsci, UretimHatasi
from ai.kart_uretici.sunucu import istek_oku, sunucu_olustur


def istek():
    return dict(yonetim=50, halk=50, para=50, ordu=50, konu='serbest', konusan='coban')


def _takilan(conn, config):
    conn.send(('hazir', {}))
    conn.recv()
    time.sleep(60)


def _yavas(conn, config):
    conn.send(('hazir', {}))
    while True:
        conn.recv()
        time.sleep(0.25)
        conn.send(('kart', {'kart': {}, 'token': 1}))


def test_takilan_isci_sonlanir_ve_istekle_yeniden_baslamaz():
    w = TekModelIsci(None, worker_target=_takilan)
    try:
        bas = time.monotonic()
        with pytest.raises(UretimHatasi, match='Takılan') as e:
            w.iste(istek(), bas + 0.3)
        assert e.value.durum == 504 and time.monotonic() - bas < 1
        with pytest.raises(UretimHatasi) as e:
            w.iste(istek(), time.monotonic() + 1)
        assert e.value.kod == 'model_kapali'
    finally:
        w.join()
    assert not w._process.is_alive()


def test_ikinci_istek_kuyruga_girmez():
    w = TekModelIsci(None, worker_target=_yavas)
    errors = []
    def ilk():
        try:
            w.iste(istek(), time.monotonic() + 2)
        except Exception as e:
            errors.append(e)
    t = threading.Thread(target=ilk)
    try:
        t.start()
        for _ in range(100):
            if w._kilit.locked():
                break
            time.sleep(0.001)
        bas = time.monotonic()
        with pytest.raises(UretimHatasi) as e:
            w.iste(istek(), bas + 2)
        assert e.value.kod == 'mesgul' and time.monotonic() - bas < 0.1
        t.join(3)
        assert not t.is_alive() and not errors
    finally:
        w.join()


@pytest.mark.parametrize('patch', [{'para': True}, {'para': 47}, {'konu': '<kart>'},
                                  {'konusan': ['coban']}, {'ek': 1}])
def test_gecersiz_istek_model_calistirmaz(patch):
    with pytest.raises(UretimHatasi) as e:
        istek_oku(json.dumps(istek() | patch).encode(), {'coban'})
    assert e.value.durum == 422


def test_yinelenen_alan_reddedilir():
    with pytest.raises(UretimHatasi) as e:
        istek_oku(b'{"para":50,"para":55}', {'coban'})
    assert e.value.durum == 400


def hazir_uretici(body):
    import torch
    from tokenizers import Tokenizer
    tok = Tokenizer.from_file(str(Path(__file__).resolve().parents[2] / 'data/uretilen/egitim/duz/tokenizer.json'))
    ids = tok.encode(body).ids
    class SabitModel:
        ayar = SimpleNamespace(baglam=256)
        def __init__(self):
            self.n = 0
        def __call__(self, x):
            scores = torch.full((1, 1, tok.get_vocab_size()), -float('inf'))
            scores[0, 0, ids[min(self.n, len(ids)-1)]] = 0
            self.n += 1
            return scores, None
    u = ModelUretici.__new__(ModelUretici)
    u.torch, u.tok, u.model = torch, tok, SabitModel()
    u.son, u.kart_sonu = tok.token_to_id('<|son|>'), tok.token_to_id('</kart>')
    u.ayar = ModelAyarlari(top_k=1, kisitli=False)
    return u


def body():
    return (' ' + ' '.join(['köyde'] * 25) + '\n'
            '<sol> Kapıyı hemen aç<halk-><para+>\n<sonuc> Halk sevindi ama hazine azaldı.\n'
            '<sag> Kapıyı kapalı tut<ordu-->\n<sonuc> Askerler yoruldu ve köy bekledi.\n</kart>')


def test_bitis_dogrulama_ve_oyun_json():
    u = hazir_uretici(body())
    r = u.uret(istek(), time.monotonic()+5)
    assert r['kart']['kaynak'] == 'model' and r['kart']['konusan'] == 'coban'
    assert r['kart']['sol']['etiket'] == 'Kapıyı hemen aç'
    count = u.model.n
    u.model.n = 0
    assert u.uret(istek(), time.monotonic()+5)['kart']['id'] == r['kart']['id']
    assert u.model.n == count  # Bitiş etiketinden sonra ek token üretilmez.


def test_ham_bozuk_kart_onarilmadan_reddedilir():
    u = hazir_uretici(body().replace('<ordu-->', '<ordu++>'))
    with pytest.raises(UretimHatasi) as e:
        u.uret(istek(), time.monotonic()+5)
    assert e.value.kod == 'gecersiz_kart'


def test_token_ve_sure_siniri():
    u = hazir_uretici(' köyde')
    u.ayar = ModelAyarlari(max_token=2, top_k=1, kisitli=False)
    with pytest.raises(UretimHatasi) as e:
        u.uret(istek(), time.monotonic()+5)
    assert e.value.kod == 'token_siniri' and u.model.n == 2
    with pytest.raises(UretimHatasi) as e:
        u.uret(istek(), time.monotonic()-1)
    assert e.value.kod == 'sure_asimi' and u.model.n == 2


def test_http_basarili_ve_hata_sozlesmesi():
    class Worker:
        fail = False
        def iste(self, req, deadline):
            if self.fail:
                raise UretimHatasi('sure_asimi', 'Bütçe tükendi.', 504)
            return {'kart': {'kaynak': 'model'}, 'token': 5, 'uretim_ms': 1}
    worker = Worker()
    server = sunucu_olustur(worker, port=0)
    t = threading.Thread(target=server.serve_forever, daemon=True)
    t.start()
    url = f'http://127.0.0.1:{server.server_port}/kart'
    req = lambda: Request(url, json.dumps(istek()).encode(), {'Content-Type': 'application/json'})
    try:
        with urlopen(req(), timeout=3) as r:
            assert r.status == 200 and json.load(r) == {'kaynak': 'model'}
        worker.fail = True
        with pytest.raises(HTTPError) as e:
            urlopen(req(), timeout=3)
        assert e.value.code == 504 and json.load(e.value)['hata']['kod'] == 'sure_asimi'
    finally:
        server.shutdown()
        server.server_close()
        t.join()


def test_iptal_ileri_gecis_oncesi_ve_sonrasi():
    u = hazir_uretici(body())
    event = threading.Event(); event.set()
    with pytest.raises(UretimHatasi) as e:
        u.uret(istek(), time.monotonic()+5, event)
    assert e.value.kod == 'iptal' and u.model.n == 0
    class IleriGecisteIptal:
        n = 0
        def is_set(self):
            self.n += 1
            return self.n >= 2
    with pytest.raises(UretimHatasi) as e:
        u.uret(istek(), time.monotonic()+5, IleriGecisteIptal())
    assert e.value.kod == 'iptal' and u.model.n == 1
    u.model.n = 0
    assert u.uret(istek(), time.monotonic()+5)['kart']['kaynak'] == 'model'
