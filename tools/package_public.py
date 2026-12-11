"""Package only the explicit source inventory; create local release archives, never upload."""
import json,pathlib,zipfile,hashlib,datetime
root=pathlib.Path(__file__).resolve().parents[1]
version='2.0.4'
paths=json.loads((root/'release-files.json').read_text(encoding='utf8'))
for name in paths:
 p=pathlib.PurePosixPath(name)
 if p.is_absolute() or '..' in p.parts or ':' in name or '\\' in name:raise ValueError('Unsafe package path')
 if not (root/name).is_file():raise ValueError('Missing reviewed source '+name)
dest=root/'dist'/datetime.datetime.now().strftime('%Y%m%d-%H%M%S-%f')
dest.mkdir(parents=True,exist_ok=False)
with zipfile.ZipFile(dest/f'SilverPines-RoomClear-{version}-source.zip','x',compression=zipfile.ZIP_DEFLATED) as z:
 for n in paths:z.write(root/n,n)
with zipfile.ZipFile(dest/f'SilverPines-RoomClear-{version}.zip','x',compression=zipfile.ZIP_DEFLATED) as z:
 z.write(root/'artifacts/SilverPines.RoomClear.dll','BepInEx/plugins/SilverPines.RoomClear/SilverPines.RoomClear.dll')
 for n in paths:
  if n in ['README.md','README.zh-CN.md','LICENSE','THIRD-PARTY-NOTICES.md','CHANGELOG.md'] or n.startswith(('docs/','.github/')):z.write(root/n,n)
hashes={p.name:hashlib.sha256(p.read_bytes()).hexdigest() for p in dest.glob('*.zip')}
(dest/'manifest.json').write_text(json.dumps(hashes,indent=2),encoding='utf8')
print('Local release archives; no upload performed:',dest)
