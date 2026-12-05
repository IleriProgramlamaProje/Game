"""Çalıştırma yükünü denetler, kaynak ve kişisel kayıt olmadan ZIP yapar."""
from pathlib import Path
import hashlib, json, struct, zipfile, sys
from build_checks import tema_kontrol

ROOT=Path(__file__).resolve().parents[1]
D=Path(sys.argv[1]).resolve()
tema_kontrol(D)  # Dosya yoksa büyük arşiv başlamadan açık hata verir.
def sha(p):
    with p.open('rb') as f: return hashlib.file_digest(f,'sha256').hexdigest()
def write(p,o): p.write_text(json.dumps(o,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')

# PCK v4 dizini: tam sürümün resmi okuyucusuyla aynı alan sırası.
# https://github.com/godotengine/godot/blob/ed1daf0bf001b61586d9930840f2f1394092c079/core/io/file_access_pack.cpp
pck=(D/'runtime/game/BUYRUK.Game.pck').read_bytes()
u32=lambda o: struct.unpack_from('<I',pck,o)[0]
u64=lambda o: struct.unpack_from('<Q',pck,o)[0]
assert u32(0)==0x43504447 and u32(4)==4 and not u32(20)&1
base=u64(24); pos=u64(32); count=u32(pos); pos+=4
entries=[]
for _ in range(count):
    n=u32(pos); pos+=4
    name=pck[pos:pos+n].rstrip(b'\0').decode().removeprefix('res://'); pos+=n
    off,size=u64(pos),u64(pos+8); md5=pck[pos+16:pos+32]; flags=u32(pos+32); pos+=36
    payload=pck[base+off:base+off+size]
    assert len(payload)==size and hashlib.md5(payload).digest()==md5, name
    assert not flags&1, name
    assert not any(x in name for x in ('Testler/','Araclar/','.csproj','.sln')), name
    if name.endswith('.cs'): assert payload==b'\n', 'C# kaynak içeriği paketlenmez: '+name
    if name == 'Veri/tema.json':
        assert payload == (D/'docs/Docs/tema.json').read_bytes(), 'PCK ve Python teması farklı.'
    entries.append(name)
assert 'Veri/yedek_deste.json' in entries
assert 'Sahneler/AnaMenu.tscn.remap' in entries
assert 'Betikler/Arayuz/OyunEkranlari.cs' in entries
write(D/'PCK_CHECKS.json', {'surum':4,'dosya':count,'tum_girdiler_md5':'geçti',
    'csharp_kaynak_icerigi':'yok; yalnız boş script yer tutucuları',
    'yedek_deste_ve_ana_sahne':'var','test_sahneleri':'hariç'})

assert sha(D/'exports/BUYRUK/30m-v3-karsilastirma/egitim/en_iyi.pt')=='677405c545358df827338cc517353d332dd6a648bfbaf92325442a872bf06369'
assert sha(D/'AI-github/data/uretilen/egitim/duz/tokenizer.json')=='cf8aa8076ed61b35c7a130b829910b150c98bd51f6e5a213ca8b6130e9585078'
for rel in ['BUYRUK.exe','BUYRUK.dll','BUYRUK.runtimeconfig.json','runtime/game/BUYRUK.Game.exe','runtime/game/data_Game_windows_x86_64/Game.dll','runtime/python/python.exe','runtime/dotnet/dotnet.exe']:
    assert (D/rel).is_file(), rel

bad=[]; home=str(Path.home()); needles=[home.encode(),home.replace('\\','/').encode(),home.encode('utf-16le')]
for p in D.rglob('*'):
    if not p.is_file(): continue
    rel=p.relative_to(D).as_posix()
    if rel=='runtime/python/Lib/site-packages/certifi/cacert.pem':
        assert b'PRIVATE KEY' not in p.read_bytes(); continue
    if any(x.lower() in ('.git','hukumdarliklar','kayitlar','__pycache__','test-user','unit-user','acceptance') for x in p.relative_to(D).parts) or p.suffix.lower() in ('.pdb','.log','.pem','.pfx','.jks','.keystore','.cs','.csproj','.sln') or p.name.startswith('.env'):
        bad.append(rel); continue
    overlap=b''
    with p.open('rb') as f:
        while b:=f.read(1024*1024):
            data=overlap+b
            if any(n in data for n in needles): bad.append(rel+': kişisel yol'); break
            overlap=data[-512:]
assert not bad, bad
write(D/'PRIVACY_CHECKS.json',{'kisisel_kayit_gizli_dosya_mutlak_kullanici_yolu':'bulunmadı','genel_ca_sertifikasi':'certifi Mozilla CA; özel anahtar yok'})
reserved={'FILE_LIST.txt','MANIFEST.json','SHA256SUMS.txt'}
names=sorted(p.relative_to(D).as_posix() for p in D.rglob('*') if p.is_file() and p.name not in reserved)
(D/'FILE_LIST.txt').write_text('\n'.join(sorted(names+list(reserved)))+'\n',encoding='utf-8')
rows=[{'dosya':n,'bayt':(D/n).stat().st_size,'sha256':sha(D/n)} for n in names+['FILE_LIST.txt']]
write(D/'MANIFEST.json',{'dosyalar':rows,'kapsam':'Manifest ve kendi özet dosyası dışında tüm yük.'})
rows.append({'dosya':'MANIFEST.json','sha256':sha(D/'MANIFEST.json')})
(D/'SHA256SUMS.txt').write_text(''.join(r['sha256']+'  '+r['dosya']+'\n' for r in sorted(rows,key=lambda r:r['dosya'])),encoding='utf-8')
archive=Path(sys.argv[2]).resolve(); assert not archive.exists()
with zipfile.ZipFile(archive,'x',compression=zipfile.ZIP_DEFLATED,compresslevel=5) as z:
    for p in sorted(D.rglob('*')):
        if p.is_file(): z.write(p,D.name+'/'+p.relative_to(D).as_posix())
with zipfile.ZipFile(archive) as z: assert z.testzip() is None
digest=sha(archive)
archive.with_suffix('.zip.sha256').write_text(digest+'  '+archive.name+'\n',encoding='ascii')
write(ROOT/'build/REBUILT_ARTIFACT.json',{'arsiv':archive.relative_to(ROOT).as_posix(),'bayt':archive.stat().st_size,'sha256':digest,'zip_crc':'geçti','runtime_kabul':'Yeniden derlenen çıktı kabul edilmedi; tekrar test gereklidir.'})
print(json.dumps({'arsiv':archive.name,'MB':round(archive.stat().st_size/1e6,1),'sha256':digest,'dosya':len(rows)+1,'pck_dosya':count},ensure_ascii=False),flush=True)
