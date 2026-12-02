"""Fingerprint-bound negative acquisition evidence. No save data or colour exceptions."""
import pathlib,json,hashlib,functools
ROOT=pathlib.Path(__file__).resolve().parents[1]
def digest(p):
 with pathlib.Path(p).open('rb') as f:return hashlib.file_digest(f,'sha256').hexdigest()
def signature(d):return hashlib.sha256(json.dumps(d,sort_keys=True,separators=(',',':')).encode()).hexdigest()
def enrich(catalog,game,audit_out):
 import UnityPy
 t=json.loads((ROOT/'tools/source_exclusions160.json').read_text(encoding='utf8'));game=pathlib.Path(game);bundles=game/'Carpenter_Data/StreamingAssets/aa/StandaloneWindows64'
 for k,p in [('GameAssemblyHash','GameAssembly.dll'),('MetadataHash','Carpenter_Data/il2cpp_data/Metadata/global-metadata.dat'),('AddressablesHash','Carpenter_Data/StreamingAssets/aa/catalog.bin')]:
  if catalog[k]!=t[k] or digest(game/p)!=t[k]:raise ValueError('No-entry native fingerprint mismatch: '+k)
 for name,expected in t['AuditFiles'].items():
  if catalog['Files'].get(name)!=expected or digest(bundles/name)!=expected:raise ValueError('No-entry caller scope changed: '+name)
 scripts={o.path_id:o.read_typetree()['m_ClassName'] for o in UnityPy.load(str(bundles/'Script_monoscripts.bundle')).objects if o.type.name=='MonoScript'}
 @functools.lru_cache(maxsize=2)
 def load(n):return UnityPy.load(str(bundles/n))
 index={s['Id']:s for s in catalog['Sources']};audit=[]
 for case in t['Sources']:
  s=index[case['Source']]
  if s['Keys']!=case['ExpectedKeys'] or s['Name']!=case['ExpectedName']:raise ValueError('No-entry native identity changed: '+s['Id'])
  for b in case['Bindings']:
   a=next(a for a in load(b['Bundle']).assets if a.name==b['Asset']);o=a.objects[b['Component']];d=o.read_typetree();cl=scripts[d['m_Script']['m_PathID']] if o.type.name=='MonoBehaviour' else o.type.name
   if cl!=b['Class'] or signature(d)!=b['StructureSHA256']:raise ValueError('No-entry structure changed: '+s['Id'])
  policy=s['Obligation'];policy.update(Acquisition='AuditedNoEntry',LifecycleCertain=True,ResourceFiles=t['AuditFiles'],StructureSignature=case['StructureSignature']);policy['Proof']+=case['Proof'];audit.append(dict(Source=s['Id'],Acquisition=policy['Acquisition'],IdentityVerified=True,StructureVerified=True,CallerScopeFiles=len(t['AuditFiles'])))
 # Existing armory exclusion retains its original closed acquisition audit and local binding.
 for s in catalog['Sources']:
  if s['Obligation']['Acquisition']=='AuditedNoEntry' and not s['Obligation'].get('ResourceFiles'):
   area=next(a for a in catalog['Areas'] if s['Id'] in a['Sources']);s['Obligation']['ResourceFiles']={area['Bundle']:catalog['Files'][area['Bundle']]}
 dest=pathlib.Path(audit_out);dest.mkdir(parents=True,exist_ok=True);(dest/'no-entry-audit.json').write_text(json.dumps(audit,ensure_ascii=False,indent=2),encoding='utf8')
 return catalog
