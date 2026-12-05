import json
import threading
from urllib.error import HTTPError
from urllib.request import Request, urlopen

import pytest

from ai.kart_uretici.sahte_sunucu import sunucu_olustur


@pytest.fixture
def sunucu():
    server = sunucu_olustur('127.0.0.1', 0)
    thread = threading.Thread(target=server.serve_forever, daemon=True)
    thread.start()
    yield f'http://127.0.0.1:{server.server_port}'
    server.shutdown()
    server.server_close()
    thread.join()


def post(url, veri):
    body = json.dumps(veri).encode() if not isinstance(veri, bytes) else veri
    with urlopen(Request(url, data=body, headers={'Content-Type': 'application/json'}), timeout=3) as yanit:
        return yanit.status, json.load(yanit)


def istek():
    return dict(yonetim=50, halk=45, para=60, ordu=35, konu='serbest', konusan='elci')


def test_gecerli_kart(sunucu):
    kod, kart = post(sunucu + '/kart', istek())
    assert kod == 200 and kart['konusan'] == 'elci'
    assert kart['kaynak'] == 'altin_set' and kart['lisans'] == 'sadece_ders'
    assert 20 <= len(kart['metin'].split()) <= 50
    for yon in ('sol', 'sag'):
        assert 1 <= len(kart[yon]['etki']) <= 3
        assert min(kart[yon]['etki'].values()) < 0


@pytest.mark.parametrize('degisiklik', [{'para': 37}, {'para': True}, {'konusan': 'yok'}, {'fazla': 1}, {'konu': ''}])
def test_gecersiz_istek(sunucu, degisiklik):
    with pytest.raises(HTTPError) as err:
        post(sunucu + '/kart', istek() | degisiklik)
    assert err.value.code == 422
    assert json.load(err.value)['hata']['kod'] == 'gecersiz_istek'


def test_bozuk_json_ve_yol(sunucu):
    with pytest.raises(HTTPError) as err:
        post(sunucu + '/kart', b'{')
    assert err.value.code == 400
    with pytest.raises(HTTPError) as err:
        post(sunucu + '/yok', istek())
    assert err.value.code == 404
