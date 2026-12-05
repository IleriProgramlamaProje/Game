"""Yalnız yerel yedek desteyi sunan, model yüklemeyen test API'si."""
import argparse
import json
import random
import sys
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parents[2]))
from ai.ortak.ayarlar import TEMA_DOSYASI

_OYUN = Path(__file__).resolve().parents[3] / 'game' / 'Veri'
ALANLAR = {'yonetim', 'halk', 'para', 'ordu', 'konu', 'konusan'}


def sunucu_olustur(host='127.0.0.1', port=8000, deste=_OYUN / 'yedek_deste.json', tema=None):
    roller = {k['anahtar'] for k in json.loads(Path(tema or TEMA_DOSYASI).read_text(encoding='utf-8'))['karakterler']}
    kartlar = json.loads(Path(deste).read_text(encoding='utf-8'))
    if isinstance(kartlar, dict):
        kartlar = kartlar['kartlar']

    class Isleyici(BaseHTTPRequestHandler):
        def cevap(self, durum, veri):
            body = json.dumps(veri, ensure_ascii=False).encode('utf-8')
            self.send_response(durum)
            self.send_header('Content-Type', 'application/json; charset=utf-8')
            self.send_header('Content-Length', str(len(body)))
            self.end_headers()
            self.wfile.write(body)

        def hata(self, durum, kod, mesaj):
            self.cevap(durum, {'hata': {'kod': kod, 'mesaj': mesaj}})

        def do_POST(self):
            try:
                boyut = int(self.headers.get('Content-Length', '0'))
                if boyut < 1 or boyut > 4096:
                    return self.hata(413, 'govde_boyutu', 'İstek gövdesi 1–4096 bayt olmalı.')
                ham = self.rfile.read(boyut)
                if self.path != '/kart':
                    return self.hata(404, 'bulunamadi', 'Uç bulunamadı.')
                def tekil(ciftler):
                    d = {}
                    for k, v in ciftler:
                        if k in d:
                            raise ValueError('Yinelenen alan')
                        d[k] = v
                    return d
                istek = json.loads(ham.decode('utf-8'), object_pairs_hook=tekil)
            except (ValueError, UnicodeDecodeError):
                return self.hata(400, 'bozuk_json', 'Geçerli JSON gerekli.')
            if (not isinstance(istek, dict) or set(istek) != ALANLAR
                    or any(type(istek[k]) is not int or not 0 <= istek[k] <= 100 or istek[k] % 5 for k in ('yonetim', 'halk', 'para', 'ordu'))
                    or not isinstance(istek['konu'], str) or not istek['konu'].strip()
                    or not isinstance(istek['konusan'], str) or istek['konusan'] not in roller):
                return self.hata(422, 'gecersiz_istek', 'İstek alanları geçersiz.')
            uygun = [k for k in kartlar if k.get('konusan') == istek['konusan']]
            if not uygun:
                return self.hata(422, 'kart_bulunamadi', 'Bu rol için kart bulunamadı.')
            konulu = [k for k in uygun if k.get('konu') == istek['konu']]
            self.cevap(200, random.choice(konulu or uygun))

        def log_message(self, format, *args):
            pass

    return ThreadingHTTPServer((host, port), Isleyici)


def main():
    parser = argparse.ArgumentParser(description='Modelsiz yerel kart API testi')
    parser.add_argument('--host', default='127.0.0.1')
    parser.add_argument('--port', type=int, default=8000)
    parser.add_argument('--deste', type=Path, default=_OYUN / 'yedek_deste.json')
    args = parser.parse_args()
    server = sunucu_olustur(args.host, args.port, args.deste)
    print(f'Kart sunucusu: http://{args.host}:{server.server_port}/kart', flush=True)
    try:
        server.serve_forever()
    except KeyboardInterrupt:
        pass
    finally:
        server.server_close()


if __name__ == '__main__':
    main()
