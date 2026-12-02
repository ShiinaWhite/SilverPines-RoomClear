"""Format 9 attention-point obligations, bound to native resources, never save inputs."""
import pathlib,json,hashlib,functools,collections
ROOT=pathlib.Path(__file__).resolve().parents[1]
def digest(p):
    with pathlib.Path(p).open('rb') as f:return hashlib.file_digest(f,'sha256').hexdigest()
def signature(value):return hashlib.sha256(json.dumps(value,sort_keys=True,separators=(',',':')).encode()).hexdigest()
def validate(evidence):
    objectives=evidence['Objectives'];ids=[s['Id'] for s in objectives]
    if evidence['Version']!=1 or len(ids)!=len(set(ids)) or not all(ids):raise ValueError('Invalid objective identity evidence')
    for o in objectives:
        if o['Strategy'] not in ['Independent','Native','Excluded']:raise ValueError('Invalid objective strategy')
        if o['Strategy']=='Excluded':
            if o['AreaRefs'] or not o['ExclusionReason']:raise ValueError('Excluded objective has obligations')
            continue
        if not o['AreaRefs'] or set(o['AreaRefs'])!=set(o['NativeMapAreaRefs']):raise ValueError('Objective ownership must match native attention-point metadata')
        if not set(o['AreaRefs'])<=set(o['RefreshAreaRefs']):raise ValueError('Missing objective refresh dependency')
        if o['SharedIcon'] and (o['Strategy']!='Independent' or o['Discovery']=={'Kind':'IconDiscovered','Key':o['IconGUID']}):raise ValueError('Shared discovery cannot be target identity')
    return objectives
def enrich(catalog,game,audit_out,evidence=None):
    import UnityPy
    t=evidence if evidence is not None else json.loads((ROOT/'tools/objectives190.json').read_text(encoding='utf8'))
    objectives=validate(t);game=pathlib.Path(game);bundles=game/'Carpenter_Data/StreamingAssets/aa/StandaloneWindows64'
    for k,p in [('GameAssemblyHash','GameAssembly.dll'),('MetadataHash','Carpenter_Data/il2cpp_data/Metadata/global-metadata.dat'),('AddressablesHash','Carpenter_Data/StreamingAssets/aa/catalog.bin')]:
        if catalog[k]!=t[k] or digest(game/p)!=t[k]:raise ValueError('Objective native fingerprint mismatch: '+k)
    scripts={o.path_id:o.read_typetree()['m_ClassName'] for o in UnityPy.load(str(bundles/'Script_monoscripts.bundle')).objects if o.type.name=='MonoScript'}
    @functools.lru_cache(maxsize=4)
    def load(bn):return UnityPy.load(str(bundles/bn))
    filehash={}
    for o in objectives:
        for bn,h in o['ResourceFiles'].items():
            if bn not in filehash:filehash[bn]=digest(bundles/bn)
            if filehash[bn]!=h or (catalog['Files']|catalog['SharedFiles']).get(bn)!=h:raise ValueError('Objective resource mismatch: '+bn)
    for b in t['Contracts']:
        asset=next(a for a in load(b['Bundle']).assets if a.name==b['Asset']);obj=asset.objects[b['Component']];d=obj.read_typetree()
        cl=scripts.get(d.get('m_Script',{}).get('m_PathID')) if obj.type.name=='MonoBehaviour' else obj.type.name
        if cl!=b['Class'] or signature(d)!=b['StructureSHA256']:raise ValueError('Objective component structure mismatch: '+str(b['Component']))
    refs=collections.defaultdict(list);areas={a['Id'] for a in catalog['Areas']};sources={s['Id'] for s in catalog['Sources']};unlocks={u['Id'] for u in catalog['Unlocks']}
    for o in objectives:
        if not set(o['AreaRefs'])<=areas or not set(o['SourceRefs'])<=sources or not set(o['UnlockRefs'])<=unlocks:raise ValueError('Dangling objective reference')
        for a in o['AreaRefs']:refs[a].append(o['Id'])
    catalog['Format']=9;catalog['Objectives']=objectives;catalog['AreaObjectiveRefs']={a:sorted(v) for a,v in sorted(refs.items())}
    audit_out=pathlib.Path(audit_out);audit_out.mkdir(parents=True,exist_ok=True)
    (audit_out/'objective-generator-audit.json').write_text(json.dumps(dict(Format=9,Candidates=len(objectives),Strategies=dict(collections.Counter(o['Strategy'] for o in objectives)),ContractsVerified=len(t['Contracts']),AreaReferences=sum(map(len,refs.values())),FilesVerified=len(filehash),ReadsSaveFiles=False),indent=2),encoding='utf8')
    return catalog
