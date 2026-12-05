"""Tek kez yüklenen GPT; isteğe bağlı token dilbilgisi, ham doğrulama ve tek işçi."""
from dataclasses import dataclass
import hashlib
import multiprocessing as mp
from pathlib import Path
import threading
import time

ON_EGITIM_SHA256 = '677405c545358df827338cc517353d332dd6a648bfbaf92325442a872bf06369'
KOK = Path(__file__).resolve().parents[3]


class UretimHatasi(Exception):
    def __init__(self, kod, mesaj, durum=503, bilgi=None):
        super().__init__(mesaj)
        self.kod, self.durum = kod, durum
        self.bilgi = bilgi or {}


@dataclass(frozen=True)
class ModelAyarlari:
    checkpoint: str = str(KOK / 'exports/BUYRUK/30m-v3-karsilastirma/egitim/en_iyi.pt')
    tokenizer: str = str(KOK / 'AI-github/data/uretilen/egitim/duz/tokenizer.json')
    checkpoint_sha256: str = ON_EGITIM_SHA256
    threads: int = 2
    max_token: int = 220
    sicaklik: float = 0.8
    top_k: int = 50
    kisitli: bool = True


def sha256(path):
    with Path(path).open('rb') as f:
        return hashlib.file_digest(f, 'sha256').hexdigest()


class ModelUretici:
    def __init__(self, ayar):
        for path in (ayar.checkpoint, ayar.tokenizer):
            if not Path(path).is_file():
                raise FileNotFoundError(f'Gerekli model dosyası bulunamadı: {path}')
        import torch
        from tokenizers import Tokenizer
        from ai.model.model import GPT, Ayar
        self.torch, self.ayar = torch, ayar
        if not 1 <= ayar.threads <= 16 or not 1 <= ayar.max_token <= 220:
            raise ValueError('threads 1–16, max_token 1–220 olmalı.')
        if ayar.sicaklik <= 0 or ayar.top_k < 1:
            raise ValueError('Örnekleme ayarları pozitif olmalı.')
        torch.set_num_threads(ayar.threads)
        torch.set_num_interop_threads(1)
        self.checkpoint_sha = sha256(ayar.checkpoint)
        if self.checkpoint_sha != ayar.checkpoint_sha256:
            raise ValueError('Checkpoint SHA-256 uyuşmuyor; ön eğitim/ince ayar dosyalarını karıştırmayın.')
        ck = torch.load(ayar.checkpoint, map_location='cpu', weights_only=True)
        if ck.get('kimlik', {}).get('tokenizer_sha256') != sha256(ayar.tokenizer):
            raise ValueError('Checkpoint tokenizer SHA-256 uyuşmuyor.')
        self.tok = Tokenizer.from_file(ayar.tokenizer)
        from ai.kart_uretici.kisitli_uretim import TokenSozlugu
        self.kisit_sozlugu = TokenSozlugu(self.tok)
        self.model = GPT(Ayar.sozlukten(ck['ayar']))
        if not 25_000_000 <= self.model.parametre_sayisi() <= 35_000_000:
            raise ValueError('25–35M parametreli checkpoint gerekli.')
        if self.model.ayar.sozluk != self.tok.get_vocab_size():
            raise ValueError('Tokenizer sözlük boyutu uyuşmuyor.')
        self.model.load_state_dict(ck['model'], strict=True)
        self.model.eval()
        self.son, self.kart_sonu = (self.tok.token_to_id(t) for t in ('<|son|>', '</kart>'))
        if self.son is None or self.kart_sonu is None:
            raise ValueError('Bitiş tokenları bulunamadı.')
        # İlk isteğin yükleme/başlatma maliyetini taşımaması için üretimsiz ileri geçiş.
        with torch.inference_mode():
            self.model(torch.tensor([[self.son]], dtype=torch.long))
        self.bilgi = {'checkpoint': str(Path(ayar.checkpoint).resolve()), 'checkpoint_sha256': self.checkpoint_sha,
                      'parametre': self.model.parametre_sayisi(), 'cihaz': 'cpu', 'threads': ayar.threads,
                      'torch': str(torch.__version__), 'max_token': ayar.max_token, 'bekci': ayar.kisitli}

    def uret(self, istek, deadline, iptal=None):
        bas = time.monotonic()
        self._token_sayisi = 0
        try:
            return self._uret(istek, deadline, iptal)
        except UretimHatasi as e:
            e.bilgi = {'token': self._token_sayisi, 'uretim_ms': round((time.monotonic() - bas) * 1000, 2)}
            raise

    def _uret(self, istek, deadline, iptal=None):
        from ai.kart_uretici.dogrulayici import dogrula
        from ai.ortak.kart_bicimi import oyun_json
        from ai.kart_uretici.kisitli_uretim import KartDilbilgisi, KisitCikmazi
        torch = self.torch
        bas = time.monotonic()
        konu = istek['konu'].strip().replace(' ', '_')
        istem = ''.join(f'<{g}:{istek[g]}>' for g in ('yonetim', 'halk', 'para', 'ordu'))
        istem += f'<konu:{konu}><konuşan:{istek["konusan"]}>\n<kart>'
        ids = [self.son] + self.tok.encode(istem).ids
        if len(ids) >= self.model.ayar.baglam:
            raise UretimHatasi('istem_siniri', 'İstem model bağlamına sığmıyor.', 422)
        x = torch.tensor([ids], dtype=torch.long)
        tokens, bitti = 0, False
        bekci = KartDilbilgisi(self.kisit_sozlugu) if self.ayar.kisitli else None
        with torch.inference_mode():
            for _ in range(self.ayar.max_token):
                if iptal is not None and iptal.is_set():
                    raise UretimHatasi('iptal', 'Eski hazırlama işi iptal edildi.', 409)
                if time.monotonic() >= deadline:
                    raise UretimHatasi('sure_asimi', 'Üretim süre bütçesini aştı.', 504)
                logits, _ = self.model(x[:, -self.model.ayar.baglam:])
                if iptal is not None and iptal.is_set():
                    raise UretimHatasi('iptal', 'Eski hazırlama işi iptal edildi.', 409)
                if time.monotonic() >= deadline:
                    raise UretimHatasi('sure_asimi', 'Üretim süre bütçesini aştı.', 504)
                logits = logits[:, -1, :] / self.ayar.sicaklik
                if bekci:
                    try:
                        bekci.sozluk.maskele(logits, bekci, torch)
                    except KisitCikmazi as e:
                        raise UretimHatasi('kisit_cikmazi', str(e), 422) from e
                top, _ = torch.topk(logits, min(self.ayar.top_k, logits.size(-1)))
                logits[logits < top[:, [-1]]] = -float('inf')
                nxt = torch.multinomial(torch.softmax(logits, dim=-1), 1)
                x = torch.cat((x, nxt), dim=1)
                tokens += 1
                self._token_sayisi = tokens
                if bekci:
                    try:
                        bekci.ilerle(int(nxt.item()))
                    except KisitCikmazi as e:
                        raise UretimHatasi('kisit_cikmazi', str(e), 422) from e
                if int(nxt.item()) == self.kart_sonu:
                    bitti = True
                    break
        if time.monotonic() >= deadline:
            raise UretimHatasi('sure_asimi', 'Üretim süre bütçesini aştı.', 504)
        if not bitti:
            raise UretimHatasi('token_siniri', 'Kart bitiş etiketine token sınırında ulaşılamadı.', 422)
        ham = self.tok.decode(x[0, 1:].tolist(), skip_special_tokens=False).strip()
        sonuc = dogrula(ham, kip='calisma')
        if not sonuc['gecerli']:
            raise UretimHatasi('gecersiz_kart', ', '.join(sonuc['hatalar']), 422)
        kart = sonuc['kart']
        # Kimlik üretilen gövdeye dayanır; aynı kart yeni rastgele kimlikle tekrar sayılmaz.
        govde = self.tok.decode(x[0, len(ids):].tolist(), skip_special_tokens=False)
        kimlik = 'model-' + hashlib.sha256(govde.encode('utf-8')).hexdigest()
        oyun = oyun_json(kart, kart['malzeme'], kaynak='model', id=kimlik, olay_grubu=kimlik)
        if oyun['konusan'] != istek['konusan']:
            raise UretimHatasi('rol_uyusmazligi', 'Kart rolü istekle uyuşmuyor.', 422)
        return {'kart': oyun, 'token': tokens, 'uretim_ms': round((time.monotonic() - bas) * 1000, 2)}


def _isci(conn, ayar, iptal=None):
    try:
        uretici = ModelUretici(ayar)
        conn.send(('hazir', uretici.bilgi))
        while True:
            istek, deadline = conn.recv()
            try:
                conn.send(('kart', uretici.uret(istek, deadline, iptal)))
            except UretimHatasi as e:
                conn.send(('hata', (e.kod, str(e), e.durum, e.bilgi)))
    except (EOFError, BrokenPipeError):
        pass
    except Exception as e:
        try:
            conn.send(('hata', ('model_hatasi', str(e), 503)))
        except (EOFError, BrokenPipeError, OSError):
            pass
    finally:
        conn.close()


class TekModelIsci:
    """Kuyruk yok. Bir ileri geçiş takılırsa tüm işçi sonlandırılır; istekle yeniden yüklenmez."""
    def __init__(self, ayar, yukleme_suresi=120, worker_target=_isci):
        self._kilit = threading.Lock()
        self._saglam = True
        ctx = mp.get_context('spawn')
        self._iptal = ctx.Event()
        self._conn, child = ctx.Pipe()
        args = (child, ayar, self._iptal) if worker_target is _isci else (child, ayar)
        self._process = ctx.Process(target=worker_target, args=args, daemon=True)
        self._process.start()
        child.close()
        if not self._conn.poll(yukleme_suresi):
            self.join()
            raise RuntimeError('Model başlangıç süresini aştı.')
        try:
            tur, veri = self._conn.recv()
        except (EOFError, OSError):
            self.join()
            raise RuntimeError('Model başlangıçta kapandı.')
        if tur != 'hazir':
            self.join()
            raise RuntimeError(f'Model yüklenemedi: {veri}')
        self.bilgi = veri

    def iste(self, istek, deadline, uretim_payi=0.15, iptal=None):
        if not self._kilit.acquire(blocking=False):
            raise UretimHatasi('mesgul', 'Model başka bir istek üretiyor; yedek desteyi kullanın.')
        try:
            if not self._saglam or not self._process.is_alive():
                raise UretimHatasi('model_kapali', 'Model işçisi kapalı; sunucuyu yeniden başlatın.')
            if time.monotonic() >= deadline - uretim_payi:
                raise UretimHatasi('sure_asimi', 'İstek bütçesi tükendi.', 504)
            if iptal is not None and iptal.is_set():
                raise UretimHatasi('iptal', 'Hazırlama işi artık güncel değil.', 409)
            self._iptal.clear()
            self._conn.send((istek, deadline - uretim_payi))
            while not self._conn.poll(min(0.05, max(0, deadline - time.monotonic()))):
                if iptal is not None and iptal.is_set():
                    self._iptal.set()
                if time.monotonic() >= deadline:
                    self.close()
                    raise UretimHatasi('sure_asimi', 'Takılan işçi durduruldu; sunucuyu yeniden başlatın.', 504)
            try:
                tur, veri = self._conn.recv()
            except (EOFError, OSError):
                self.close()
                raise UretimHatasi('model_kapali', 'Model işçisi kapandı.')
            if tur == 'hata':
                raise UretimHatasi(*veri)
            return veri
        finally:
            self._kilit.release()

    def close(self):
        self._saglam = False
        if self._process.is_alive():
            self._process.terminate()
        # Yanıt bütçesinde uzun join yok; kapanışta ayrıca join yapılabilir.

    def join(self):
        self.close()
        self._process.join(timeout=2)
        if self._process.is_alive():
            self._process.kill()
            self._process.join(timeout=2)
        self._conn.close()
