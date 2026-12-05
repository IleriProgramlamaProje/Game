"""Gerçek GPT kart API'si. Sadece yerel HTTP; tek model işçisi, sıfır üretim kuyruğu."""
import argparse
import json
import os
from pathlib import Path
import socket
import sys
import threading
import time
import uuid
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer

sys.path.insert(0, str(Path(__file__).resolve().parents[2]))
from ai.kart_uretici.model_uretici import ModelAyarlari, TekModelIsci, UretimHatasi
from ai.kart_uretici.sahte_sunucu import ALANLAR
from ai.ortak.ayarlar import TEMA_DOSYASI


def istek_oku(ham, roller):
    def tekil(pairs):
        result = {}
        for key, value in pairs:
            if key in result:
                raise ValueError('Yinelenen alan')
            result[key] = value
        return result
    try:
        req = json.loads(ham.decode('utf-8'), object_pairs_hook=tekil)
    except (ValueError, UnicodeDecodeError, RecursionError):
        raise UretimHatasi('bozuk_json', 'Geçerli ve tekil alanlı JSON gerekli.', 400)
    if (not isinstance(req, dict) or set(req) != ALANLAR
            or any(type(req[k]) is not int or not 0 <= req[k] <= 100 or req[k] % 5
                   for k in ('yonetim', 'halk', 'para', 'ordu'))
            or not isinstance(req['konu'], str) or not 1 <= len(req['konu'].strip()) <= 80
            or any(c in req['konu'] for c in '<>\r\n\x00')
            or not isinstance(req['konusan'], str) or req['konusan'] not in roller):
        raise UretimHatasi('gecersiz_istek', 'İstek alanları geçersiz.', 422)
    return req


class SinirliSunucu(ThreadingHTTPServer):
    daemon_threads = True
    request_queue_size = 8
    def __init__(self, address, handler):
        self._slots = threading.BoundedSemaphore(8)
        super().__init__(address, handler)

    def process_request(self, request, client_address):
        if not self._slots.acquire(blocking=False):
            try:
                request.settimeout(0.05)
                body = b'{"hata":{"kod":"mesgul","mesaj":"Sunucu mesgul."}}'
                request.sendall(b'HTTP/1.0 503 Service Unavailable\r\nContent-Type: application/json\r\n'
                                + f'Content-Length: {len(body)}\r\nConnection: close\r\n\r\n'.encode() + body)
            except OSError:
                pass
            self.shutdown_request(request)
            return
        try:
            super().process_request(request, client_address)
        except Exception:
            self._slots.release()
            raise

    def process_request_thread(self, request, client_address):
        try:
            super().process_request_thread(request, client_address)
        finally:
            self._slots.release()


def sunucu_olustur(uretici, host='127.0.0.1', port=8000, tema=None, butce=2.85, log=None, havuz=None):
    if not 0.2 <= butce <= 2.85:
        raise ValueError('Sunucu bütçesi 0.2–2.85 saniye olmalı; istemci toplamı 3 saniye.')
    roller = {k['anahtar'] for k in json.loads(Path(tema or TEMA_DOSYASI).read_text(encoding='utf-8'))['karakterler']}
    log_kilit = threading.Lock()

    class Isleyici(BaseHTTPRequestHandler):
        def setup(self):
            self.bas = time.monotonic()
            self.deadline = self.bas + butce
            super().setup()
            self.connection.settimeout(butce)

        def cevap(self, durum, veri, bilgi=None):
            body = b'' if durum == 204 else json.dumps(veri, ensure_ascii=False).encode('utf-8')
            try:
                self.connection.settimeout(max(0.01, self.deadline - time.monotonic()))
                self.send_response(durum)
                self.send_header('Content-Type', 'application/json; charset=utf-8')
                self.send_header('Content-Length', str(len(body)))
                self.end_headers()
                self.wfile.write(body)
            except (BrokenPipeError, ConnectionResetError, socket.timeout):
                pass
            if log:
                entry = {'http': durum, 'toplam_ms': round((time.monotonic() - self.bas) * 1000, 2),
                         **(bilgi or {})}
                with log_kilit:
                    log(entry)

        def hata(self, e):
            self.cevap(e.durum, {'hata': {'kod': e.kod, 'mesaj': str(e)}}, {'hata': e.kod, **e.bilgi})

        def do_GET(self):
            if self.path == '/havuz/durum' and havuz is not None:
                return self.cevap(200, havuz.durum())
            self.hata(UretimHatasi('bulunamadi', 'Uç bulunamadı.', 404))

        def havuz_istegi(self, raw):
            if havuz is None:
                raise UretimHatasi('havuz_kapali', 'Hazır kart havuzu kullanılamıyor.')
            # Yinelenen alanlar ve JSON ayrıştırma kuralları kart isteğiyle aynıdır.
            def tekil(pairs):
                result = {}
                for key, value in pairs:
                    if key in result:
                        raise ValueError('Yinelenen alan')
                    result[key] = value
                return result
            try:
                body = json.loads(raw.decode('utf-8'), object_pairs_hook=tekil)
                if not isinstance(body, dict):
                    raise ValueError()
                token = str(uuid.UUID(body['oturum']))
                if token != body['oturum']:
                    raise ValueError()
            except (KeyError, TypeError, ValueError, AttributeError, UnicodeDecodeError, RecursionError):
                raise UretimHatasi('gecersiz_istek', 'Havuz oturumu geçerli UUID olmalı.', 422)
            if self.path == '/havuz/ac' and set(body) <= {'oturum', 'onceki'}:
                previous = body.get('onceki')
                if previous is not None:
                    try:
                        if str(uuid.UUID(previous)) != previous:
                            raise ValueError()
                    except (ValueError, TypeError, AttributeError):
                        raise UretimHatasi('gecersiz_istek', 'Önceki oturum geçersiz.', 422)
                havuz.ac(token, previous)
                return self.cevap(200, {'oturum': token})
            if self.path == '/havuz/kapat' and set(body) == {'oturum'}:
                havuz.kapat(token)
                return self.cevap(200, {'kapandi': True})
            if type(body.get('tur')) is not int or not 0 <= body['tur'] <= 2**53:
                raise UretimHatasi('gecersiz_istek', 'Havuz turu geçersiz.', 422)
            if self.path == '/havuz/hazirla' and set(body) == {'oturum', 'tur', 'adaylar'}:
                if not isinstance(body['adaylar'], list) or not 0 <= len(body['adaylar']) <= 2:
                    raise UretimHatasi('gecersiz_istek', 'En fazla iki aday durum kabul edilir.', 422)
                candidates = [istek_oku(json.dumps(r).encode(), roller) for r in body['adaylar']]
                return self.cevap(202, havuz.hazirla(token, body['tur'], candidates))
            if self.path == '/havuz/al' and set(body) == {'oturum', 'tur', 'istek'}:
                req = istek_oku(json.dumps(body['istek']).encode(), roller)
                result = havuz.al(token, body['tur'], req)
                return self.cevap(200 if result else 204, result, {'havuz_isabet': result is not None})
            raise UretimHatasi('gecersiz_istek', 'Havuz alanları geçersiz.', 422)

        def do_POST(self):
            try:
                if self.path not in ('/kart', '/havuz/ac', '/havuz/kapat', '/havuz/hazirla', '/havuz/al'):
                    raise UretimHatasi('bulunamadi', 'Uç bulunamadı.', 404)
                lengths = self.headers.get_all('Content-Length', [])
                try:
                    size = int(lengths[0]) if len(lengths) == 1 else 0
                except ValueError:
                    size = 0
                if not 1 <= size <= 4096 or self.headers.get('Transfer-Encoding'):
                    raise UretimHatasi('govde_boyutu', 'İstek gövdesi 1–4096 bayt olmalı.', 413)
                self.connection.settimeout(max(0.01, self.deadline - time.monotonic()))
                raw = self.rfile.read(size)
                if len(raw) != size:
                    raise UretimHatasi('bozuk_json', 'Eksik istek gövdesi.', 400)
                if self.path != '/kart':
                    return self.havuz_istegi(raw)
                req = istek_oku(raw, roller)
                result = uretici.iste(req, self.deadline - 0.03)
                if time.monotonic() >= self.deadline:
                    raise UretimHatasi('sure_asimi', 'İstek bütçesi tükendi.', 504)
                self.cevap(200, result['kart'], {k: v for k, v in result.items() if k != 'kart'})
            except UretimHatasi as e:
                self.hata(e)
            except (socket.timeout, TimeoutError):
                self.hata(UretimHatasi('sure_asimi', 'İstek okuma bütçesi tükendi.', 504))
            except (OSError, EOFError):
                self.hata(UretimHatasi('model_kapali', 'İstek tamamlanamadı.'))

        def log_message(self, format, *args):
            pass

    return SinirliSunucu((host, port), Isleyici)


def main():
    defaults = ModelAyarlari()
    ap = argparse.ArgumentParser(description='Yerel CPU GPT kart sunucusu; eğitim yapmaz')
    ap.add_argument('--checkpoint', default=os.getenv('BUYRUK_CHECKPOINT', defaults.checkpoint))
    ap.add_argument('--checkpoint-sha256', default=os.getenv('BUYRUK_CHECKPOINT_SHA256', defaults.checkpoint_sha256))
    ap.add_argument('--tokenizer', default=os.getenv('BUYRUK_TOKENIZER', defaults.tokenizer))
    ap.add_argument('--host', default='127.0.0.1')
    ap.add_argument('--port', type=int, default=8000)
    ap.add_argument('--threads', type=int, default=2)
    ap.add_argument('--max-token', type=int, default=220)
    ap.add_argument('--bekci-kapali', action='store_true', help='Yalnız karşılaştırma için token dilbilgisini kapat')
    ap.add_argument('--log', type=Path)
    args = ap.parse_args()
    config = ModelAyarlari(args.checkpoint, args.tokenizer, args.checkpoint_sha256,
                          args.threads, args.max_token, kisitli=not args.bekci_kapali)
    worker = TekModelIsci(config)
    log_file = None
    pool = None
    try:
        if args.log:
            args.log.parent.mkdir(parents=True, exist_ok=True)
            log_file = args.log.open('a', encoding='utf-8')
        def log(row):
            text = json.dumps(row, ensure_ascii=False)
            print(text, flush=True)
            if log_file:
                log_file.write(text + '\n')
                log_file.flush()
        log({'baslangic': worker.bilgi})
        from ai.kart_uretici.havuz import KartHavuzu
        pool = KartHavuzu(worker, log=log)
        server = sunucu_olustur(worker, args.host, args.port, log=log, havuz=pool)
        print(f'Kart sunucusu: http://{args.host}:{server.server_port}/kart', flush=True)
        try:
            server.serve_forever()
        except KeyboardInterrupt:
            pass
        finally:
            server.server_close()
    finally:
        if pool:
            pool.close()
        worker.join()
        if log_file:
            log_file.close()


if __name__ == '__main__':
    main()
