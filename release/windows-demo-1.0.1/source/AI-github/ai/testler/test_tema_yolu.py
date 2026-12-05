"""Tema kaynağı, CWD bağımsızlığı ve gerçek HTTP sunucusunun ortak varsayılanı."""
import json
from pathlib import Path
from types import SimpleNamespace

from ai.ortak import ayarlar
from ai.kart_uretici import sunucu
from ai.filtre import filtre


def test_ortak_kaynak_cwd_den_bagimsiz(tmp_path, monkeypatch):
    monkeypatch.chdir(tmp_path)
    monkeypatch.delenv('PROJE_DOCS_DIR', raising=False)
    path = ayarlar.belge_klasoru() / 'tema.json'
    assert path.is_absolute() and path.is_file()
    assert path == sunucu.TEMA_DOSYASI == filtre.TEMA_DOSYASI
    server = sunucu.sunucu_olustur(SimpleNamespace(), port=0)
    server.server_close()


def test_goreli_ayar_paket_kokune_bagli(tmp_path, monkeypatch):
    monkeypatch.chdir(tmp_path)
    monkeypatch.setenv('PROJE_DOCS_DIR', 'docs/Docs')
    assert ayarlar.belge_klasoru() == (ayarlar.KOK.parent / 'docs/Docs').resolve()


def test_acik_eksik_tema_hatasi(tmp_path):
    import pytest
    with pytest.raises(FileNotFoundError):
        sunucu.sunucu_olustur(SimpleNamespace(), port=0, tema=tmp_path/'olmayan.json')
