"""Read PE/CLR metadata without loading any game assembly or native initializer."""
import pathlib,sys,re,json,argparse,subprocess,hashlib,os
root=pathlib.Path(__file__).resolve().parents[1]
p=argparse.ArgumentParser();p.add_argument('--game',default=os.environ.get('SILVER_PINES_GAME_DIR'));args=p.parse_args()
out=root/'artifacts/release-2.0.1';out.mkdir(exist_ok=True,parents=True);hooks=[]
for line in (root/'src/SilverPines.RoomClear/Hooks.cs').read_text(encoding='utf8').splitlines():
 m=re.search(r'Post\(h,typeof\(([^)]+)\),"([^"]+)",(.+?),nameof',line)
 if not m:continue
 cls,name,arguments=m.groups();types=[v.split('.')[-1] for v in re.findall(r'typeof\(([^)]+)\)',arguments)];types=[{'bool':'Boolean','int':'Int32','float':'Single','string':'String'}.get(v,v) for v in types]
 hooks.append(dict(Type=cls,Method=name,Arguments=types))
request=out/'metadata-audit-input.json';plugin=root/'src/SilverPines.RoomClear/bin/Release/net6.0/SilverPines.RoomClear.dll'
request.write_text(json.dumps(dict(Game=args.game,Plugin=str(plugin),Catalog=str(root/'artifacts/catalog.json'),Hooks=hooks)),encoding='utf8')
result=subprocess.run(['dotnet','run','--project',str(root/'tools/MetadataAudit/MetadataAudit.csproj'),'-c','Release','--',str(request)],capture_output=True,text=True,encoding='utf8')
if result.returncode:raise RuntimeError(result.stdout+result.stderr)
data=json.loads(result.stdout[result.stdout.index('{'):]);data['PluginSHA256']=hashlib.sha256(plugin.read_bytes()).hexdigest();(out/'binary-audit.json').write_text(json.dumps(data,indent=2),encoding='utf8')
print('PASS',data['HookCount'],'exact hook signatures, dependencies and embedded catalog; PE metadata only.')
