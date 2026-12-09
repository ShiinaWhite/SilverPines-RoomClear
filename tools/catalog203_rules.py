"""Format10 registrations: exact rewards and scoped valve evidence, no save inputs.

Destructible blockers are resolved by build_catalog's recursive audit. This stage
requires that proof and attaches its actual resource dependencies to owner areas.
"""
import copy,json,pathlib,functools
from catalog201_rules import signature,digest,verify_binding,pid
ROOT=pathlib.Path(__file__).resolve().parents[1]
def require(ok,reason):
    if not ok:raise ValueError('2.0.3 evidence rejected: '+reason)
def enrich(catalog,game,audit_out,context,evidence=None):
    import UnityPy
    e=copy.deepcopy(evidence if evidence is not None else json.loads((ROOT/'tools/exploration203.json').read_text(encoding='utf8')))
    game=pathlib.Path(game);aa=game/'Carpenter_Data/StreamingAssets/aa/StandaloneWindows64'
    require(e['Version']==1 and len(e['Patches']['Sources'])==3 and len(e['Patches']['Objectives'])==3,'registration set')
    for key,rel in [('GameAssemblyHash','GameAssembly.dll'),('MetadataHash','Carpenter_Data/il2cpp_data/Metadata/global-metadata.dat'),('AddressablesHash','Carpenter_Data/StreamingAssets/aa/catalog.bin')]:require(e[key]==catalog[key]==digest(game/rel),'native build '+key)
    for name,expected in e['Files'].items():
        require(digest(aa/name)==expected,'resource '+name)
        if name not in catalog['SharedFiles']:catalog['Files'][name]=expected
    scripts=context['scripts']
    @functools.lru_cache(maxsize=6)
    def load(name):return UnityPy.load(str(aa/name))
    for b in e['Contracts']:
        asset=next(a for a in load(b['Bundle']).assets if a.name==b['Asset']);obj=asset.objects[b['Component']];d=obj.read_typetree()
        row=dict(Class=scripts.get(pid(d.get('m_Script'))) if obj.type.name=='MonoBehaviour' else obj.type.name,Data=d)
        verify_binding(b,row)
    for guid,proof in e['Assets'].items():
        target=context['asset_reference'](guid)
        require(target==tuple(proof['Target']) and context['visual_only'](target),'actual recursive asset closure '+guid)
    for group in ['Sources','Objectives']:
        for patch in e['Patches'][group]:
            matches=[x for x in catalog[group] if x['Id']==patch['Id']]
            require(len(matches)==1 and signature(matches[0])==patch['ExpectedBeforeSHA256'],'prior policy '+patch['Id'])
            matches[0].clear();matches[0].update(copy.deepcopy(patch['Template']))
    dependencies={}
    for area in catalog['Areas']:
        if area['Id'] not in e['Areas']:continue
        require('unresolved destructible asset' not in area['Blockers'],'blocker must close in generator '+area['Id'])
        roots=[r for r in context['destructibles'] if area['Id'] in r['AreaRefs']]
        require(roots and all(r['Certified'] and r['AssetGUID'] in e['Assets'] for r in roots),'complete actual area spawn set')
        resources={name:expected for r in roots for name,expected in e['Assets'][r['AssetGUID']]['Resources'].items()}
        area['ResourceFiles']=resources;dependencies[area['Id']]=dict(Spawners=len(roots),Resources=resources)
    require(set(dependencies)==set(e['Areas']),'all audited area owners')
    catalog['Format']=10
    dest=pathlib.Path(audit_out);dest.mkdir(parents=True,exist_ok=True)
    (dest/'exploration203-audit.json').write_text(json.dumps(dict(Passed=True,ContractsVerified=len(e['Contracts']),ResourcesVerified=len(e['Files']),ScopedAreaDependencies=dependencies,NoBlockerBypass=True,ReadsSaves=False),indent=2),encoding='utf8')
    return catalog
