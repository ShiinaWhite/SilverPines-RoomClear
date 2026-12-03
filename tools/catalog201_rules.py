"""Three reviewed Format9 evidence corrections; generator only, no save inputs.

Registrations retain the approved investigation's evidence text and exact policy
signatures as provenance. Every registration is revalidated against native assets
before it can change a policy; it is never a room-colour exception.
"""
import copy, functools, hashlib, json, pathlib
from catalog140_rules import commands, refs
from catalog130_rules import calls, progression
from fsm_activation import activation_targets
from area_rules import contains, native_region, ownership_candidates

ROOT = pathlib.Path(__file__).resolve().parents[1]
def signature(d):
    return hashlib.sha256(json.dumps(d, sort_keys=True, separators=(',', ':')).encode()).hexdigest()
def candidate_signature(d):
    return hashlib.sha256(json.dumps(d, sort_keys=True).encode()).hexdigest()
def digest(p):
    with pathlib.Path(p).open('rb') as f: return hashlib.file_digest(f, 'sha256').hexdigest()
def pid(p): return p.get('m_PathID', 0) if isinstance(p, dict) else 0
def require(value, reason):
    if not value: raise ValueError('2.0.1 evidence rejected: ' + reason)
def verify_binding(binding, row):
    require(row is not None and row['Class'] == binding['Class'] and signature(row['Data']) == binding['StructureSHA256'], 'component structure ' + str(binding['Component']))

class Scene:
    def __init__(self, rows):
        self.rows = rows
        self.by = {r['Id']: r for r in rows}
        self.gos = {r['Id']: r['Data'] for r in rows if r['Class'] == 'GameObject'}
        self.trs = {pid(r['Data'].get('m_GameObject')): r for r in rows if r['Class'] == 'Transform'}
    def lineage(self, g):
        result = []
        while g in self.gos and g not in result:
            result.append(g)
            t = self.trs.get(g, {}).get('Data', {})
            g = pid(self.by.get(pid(t.get('m_Father')), {}).get('Data', {}).get('m_GameObject'))
        return result
    def comps(self, g): return [r for r in self.rows if pid(r['Data'].get('m_GameObject')) == g]
    def identity(self, g):
        values = [r['Data'].get('m_guid') for r in self.comps(g) if r['Class'] == 'PersistentDataIdentifier']
        require(len(values) == 1 and values[0], 'persistent identity')
        return values[0]
    def point(self, g):
        v = [0., 0., 0.]
        def cross(a, b): return [a[1]*b[2]-a[2]*b[1], a[2]*b[0]-a[0]*b[2], a[0]*b[1]-a[1]*b[0]]
        for go in self.lineage(g):
            t = self.trs[go]['Data']; q = t['m_LocalRotation']; u = [q[k] for k in 'xyz']
            v = [v[i]*t['m_LocalScale'][k] for i,k in enumerate('xyz')]
            uv = cross(u, v); uuv = cross(u, uv)
            v = [v[i]+2*(q['w']*uv[i]+uuv[i])+t['m_LocalPosition'][k] for i,k in enumerate('xyz')]
        return v

def prove_deferred(scene, case, objective):
    producer = scene.by[case['Producer']]; endpoint = scene.by[case['RewardInteraction']]; pickup = scene.by[case['Pickup']]
    require(producer['Class'] == 'PersistentSceneTriggerEvents' and producer['Data'].get('m_Enabled', 1) and not producer['Data'].get('m_initialValue'), 'production flag')
    require(scene.identity(case['ProducerGO']) + ':PersistentSceneTriggerEvents' == case['ProducerKey'], 'production key')
    require(pid(producer['Data']['m_GameObject']) == case['ProducerGO'], 'production host')
    parent = case['InactiveParent']; reward = case['RewardGO']
    require(parent in scene.lineage(reward) and not scene.gos[parent]['m_IsActive'], 'deferred reward ancestry')
    require(any(not p.get('m_FileID') and pid(p) == parent for p in producer['Data'].get('m_enableGameObjects', [])), 'production enable edge')
    require(endpoint['Class'] == 'Interactable' and endpoint['Data'].get('m_Enabled', 1) and endpoint['Data'].get('m_reusableMode') == 0 and not endpoint['Data'].get('m_resetInteractableCommands'), 'finite reward endpoint')
    require(pid(endpoint['Data']['m_GameObject']) == reward and pickup['Class'] == 'ItemPickup' and pid(pickup['Data']['m_GameObject']) == reward and pickup['Data'].get('m_itemAmountRange') == {'x': 1, 'y': 1}, 'independent positive reward')
    cs = commands(endpoint['Data'])
    require(cs and cs[0].get('type', {}).get('class') == 'InteractablePickupItemCommand' and pid(cs[0]['data']['m_itemPickup']) == case['Pickup'], 'pickup entry order')
    clear = [c for cmd in cs for c in calls(cmd) if not c['m_Target'].get('m_FileID') and pid(c['m_Target']) == objective['Component'] and c['m_MethodName'] == 'SetCleared']
    require(len(clear) == 1, 'independent attention-point terminal event')
    require(objective['Completion']['Key'] == scene.identity(reward) + ':Interactable', 'reward endpoint completion binding')

def prove_fallback(scene, case, source, level, maps):
    host = case['Host']; inter = scene.by[case['Interaction']]; collider = scene.by[case['Collider']]
    require(source['Kind'] == 'Container' and source['Ownership'] == 'NearestFallback' and not source['Obligation']['OwnershipReliable'], 'original uncertain ownership')
    require(all(scene.gos[g]['m_IsActive'] for g in scene.lineage(host)) and scene.gos[host]['m_Layer'] == 11, 'active interaction host')
    require(inter['Class'] == 'Interactable' and pid(inter['Data']['m_GameObject']) == host and inter['Data'].get('m_Enabled', 1), 'interaction entry')
    require(collider['Class'].endswith('Collider2D') and pid(collider['Data']['m_GameObject']) == host and collider['Data'].get('m_Enabled', 1), 'enabled collider entry')
    cs = commands(inter['Data'])
    require(len(cs) == 1 and cs[0].get('type', {}).get('class') == 'InteractableLootContainerCommand' and inter['Data'].get('m_reusableMode') == 0 and not inter['Data'].get('m_resetInteractableCommands'), 'finite dynamic loot command')
    require(source['Keys'] == [case['Scene'] + ':' + scene.identity(host) + ':InteractableCommand:0'], 'scoped loot identity')
    byid = {r['Id']: r['Data']['m_Name'] for r in maps}
    require(all(not p.get('m_FileID') and pid(p) in byid for p in level['m_mapAreaMetadatas']), 'native map order')
    order = [byid[pid(p)] for p in level['m_mapAreaMetadatas']]; md = {r['Data']['m_Name']: r['Data'] for r in maps}; point = scene.point(host)
    require(not any(contains(md[n]['m_inLevelData'], point) for n in order), 'fallback geometry changed')
    require(native_region(order, md, point) == ownership_candidates(order, md, point) == case['AreaRefs'], 'unique native fallback ownership')

def prove_false_gate(scene, case, source, resolve_variable):
    row = scene.by[case['Controller']]; d = row['Data']; owner = case['ControllerGO']
    require(row['Class'] == 'ProgressionVariableEvents' and pid(d['m_GameObject']) == owner and owner in scene.lineage(case['Host']), 'self listener ancestry')
    require(d.get('m_Enabled', 1) and not d.get('m_disableListener') and not d.get('m_variableArray') and not pid(d.get('m_intVariable')) and not d.get('m_intEvents'), 'enabled single bool listener')
    require(all(scene.gos[g]['m_IsActive'] for g in scene.lineage(case['Host'])), 'baked active ancestry')
    parsed, bad = progression(d, resolve_variable); gate = parsed.get(owner)
    require(not bad and gate and gate['Keys'] == [case['Variable']] and gate['TrueActive'] is True and gate['FalseActive'] is False, 'total self bool callbacks')
    targets = set(scene.lineage(case['Host'])); ids = targets | {r['Id'] for g in targets for r in scene.comps(g)}
    for other in scene.rows:
        if other['Id'] == row['Id']: continue
        for call in calls(other['Data']):
            if call['m_MethodName'] in ['SetActive','ReplaceItem','SetItemAmount','set_ItemAmount','SetEnabledIfNotPickedup','Destroy','Reset'] and not call['m_Target'].get('m_FileID'):
                require(pid(call['m_Target']) not in ids, 'alternate activation or reward writer')
        if other['Class'] == 'PlayMakerFSM':
            for state in other['Data'].get('fsm', {}).get('states', []):
                activated, dynamic = activation_targets(state['actionData'], caller=pid(other['Data']['m_GameObject']))
                require(not dynamic and not (set(activated) & targets), 'opaque FSM activation')
    require(source['Obligation']['LifecycleCertain'] is False, 'true-branch history protection')
    return gate

def enrich(catalog, game, audit_out, evidence=None):
    import UnityPy
    evidence = copy.deepcopy(evidence if evidence is not None else json.loads((ROOT/'tools/exploration201.json').read_text(encoding='utf8')))
    require(evidence['Version'] == 1 and len(evidence['Cases']) == 3 and len({c['Id'] for c in evidence['Cases']}) == 3, 'registration identity set')
    game = pathlib.Path(game); bundles = game/'Carpenter_Data/StreamingAssets/aa/StandaloneWindows64'
    for key, rel in [('GameAssemblyHash','GameAssembly.dll'),('MetadataHash','Carpenter_Data/il2cpp_data/Metadata/global-metadata.dat'),('AddressablesHash','Carpenter_Data/StreamingAssets/aa/catalog.bin')]:
        require(catalog[key] == evidence[key] == digest(game/rel), 'native fingerprint ' + key)
    files = catalog['Files'] | catalog['SharedFiles']
    for name, expected in evidence['Files'].items():
        require(files.get(name) == expected == digest(bundles/name), 'existing resource fingerprint ' + name)
    scripts = {o.path_id:o.read_typetree()['m_ClassName'] for o in UnityPy.load(str(bundles/'Script_monoscripts.bundle')).objects if o.type.name == 'MonoScript'}
    @functools.lru_cache(maxsize=6)
    def load(name): return UnityPy.load(str(bundles/name))
    cache = {}
    def row(binding):
        key = (binding['Bundle'], binding['Asset'], binding['Component'])
        if key not in cache:
            asset = next(a for a in load(binding['Bundle']).assets if a.name == binding['Asset']); obj = asset.objects[binding['Component']]; data = obj.read_typetree()
            cache[key] = dict(Id=obj.path_id, Class=scripts.get(pid(data.get('m_Script'))) if obj.type.name == 'MonoBehaviour' else obj.type.name, Data=data)
        return cache[key]
    for b in evidence['Contracts']: verify_binding(b, row(b))
    audit=[]
    for case in evidence['Cases']:
        asset = next(a for a in load(case['Bundle']).assets if a.name == case['Asset']); rows=[]
        for obj in asset.objects.values():
            if obj.type.name not in ['GameObject','Transform','MonoBehaviour'] and not obj.type.name.endswith('Collider2D'): continue
            d=obj.read_typetree(); rows.append(dict(Id=obj.path_id, Class=scripts.get(pid(d.get('m_Script'))) if obj.type.name=='MonoBehaviour' else obj.type.name, Data=d))
        scene=Scene(rows); group='Objectives' if case['Kind']=='DeferredObjective' else 'Sources'; matches=[s for s in catalog[group] if s['Id']==case['Id']]
        require(len(matches)==1 and signature(matches[0])==case['ExpectedBeforeSHA256'], 'original catalog policy ' + case['Id']); s=matches[0]
        if case['Kind']=='DeferredObjective':
            prove_deferred(scene,case,s)
            first=dict(Kind='Record',Key=case['ProducerKey'],Type='PersistentSceneTriggerEvents/PersistentData',Field='Value',Operator='Equal',Number=0,MissingIsFalse=False,AllowInitialized=True)
            s['Completion']=dict(Kind='All',Terms=[first,s['Completion']]);s['Evidence'].append(case['EvidenceSuffix']);s['StructureSignature']=candidate_signature(s['Completion'])
        elif case['Kind']=='AuditedNativeFallback':
            bs=case['GeometryBindings']; level=row(bs[0])['Data']; maps=[row(b) for b in bs[1:]]
            require([a['Id'] for a in catalog['Areas'] if s['Id'] in a['Sources']]==case['AreaRefs'], 'source area references')
            prove_fallback(scene,case,s,level,maps);p=s['Obligation'];p['OwnershipReliable']=True;p['OwnershipMethod']='AuditedNativeFallback';p['Proof'].append(case['EvidenceSuffix'])
        elif case['Kind']=='FalseApplicability':
            def resolve_variable(pp):
                if not pid(pp): return None
                owner=asset if not pp.get('m_FileID') else next(a for a in load('scriptableobjects-logic_assets_all.bundle').assets if a.name==asset.externals[pp['m_FileID']-1].path.split('/')[-1])
                obj=owner.objects.get(pid(pp));return obj.read_typetree().get('m_Name') if obj else None
            prove_false_gate(scene,case,s,resolve_variable)
            # Older generator stages share this list with SourceSpec.Gates. The
            # approved correction belongs only to the versioned obligation policy.
            s['Obligation']['ApplicabilityGates']=copy.deepcopy(s['Obligation']['ApplicabilityGates'])
            gates=[g for g in s['Obligation']['ApplicabilityGates'] if g.get('Kind')=='VariableActivation' and g.get('Keys')==[case['Variable']] and g.get('Controller')==case['ControllerGO']]
            require(len(gates)==1 and gates[0]['ScopeComplete'] is False, 'specific false applicability gate')
            gates[0]['ScopeComplete']=True;s['Obligation']['Proof'].append(case['EvidenceSuffix'])
        else: raise ValueError('Unknown 2.0.1 evidence kind')
        if group=='Sources':
            s['Obligation']['ResourceFiles']=case['ResourceFiles'];s['Obligation']['StructureSignature']=candidate_signature(s['Obligation'])
        audit.append(dict(Id=s['Id'],Kind=case['Kind'],ContractsVerified=len(evidence['Contracts']),ResourcesUnchanged=True))
    dest=pathlib.Path(audit_out);dest.mkdir(parents=True,exist_ok=True)
    (dest/'exploration201-audit.json').write_text(json.dumps(dict(Passed=True,Cases=audit,ReadsSaves=False,NewRuntimeResources=0),indent=2),encoding='utf8')
    return catalog
