"""Ağ, model yükleme veya üretim yapmadan teslim önkoşulları."""
from pathlib import Path
import json


def tema_kontrol(paket):
    path = Path(paket) / 'docs/Docs/tema.json'
    if not path.is_file():
        raise FileNotFoundError('Paketin ortak tema dosyası eksik: docs/Docs/tema.json')
    tema = json.loads(path.read_text(encoding='utf-8'))
    roller = [r['anahtar'] for r in tema['karakterler']]
    if len(roller) != 23 or len(set(roller)) != 23 or not isinstance(tema['yasak_kelimeler'], list):
        raise ValueError('Paket tema rolleri/yasak kelimeleri geçersiz.')
    return path
