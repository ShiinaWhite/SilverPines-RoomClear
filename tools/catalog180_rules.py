"""Fingerprint-bound physical reachability, background reuse and refill-loop evidence.
No save inputs, generated completion values, room colours or name/coordinate shortcuts.
"""
import pathlib, json, hashlib, functools

ROOT = pathlib.Path(__file__).resolve().parents[1]

def digest(p):
    with pathlib.Path(p).open('rb') as f:
        return hashlib.file_digest(f, 'sha256').hexdigest()

def signature(d):
    return hashlib.sha256(json.dumps(d, sort_keys=True, separators=(',', ':')).encode()).hexdigest()

def commands(d):
    refs = {r['rid']: r for r in d.get('references', {}).get('RefIds', [])}
    return [refs.get(v['rid'], {}) for v in d.get('m_interactableCommands', [])]

def event_calls(value):
    if isinstance(value, dict):
        if 'm_TargetAssemblyTypeName' in value and 'm_MethodName' in value:
            yield value
        for v in value.values():
            yield from event_calls(v)
    elif isinstance(value, list):
        for v in value:
            yield from event_calls(v)

def local_refs(value):
    if isinstance(value, dict):
        if 'm_PathID' in value and not value.get('m_FileID'):
            yield value['m_PathID']
        for v in value.values():
            yield from local_refs(v)
    elif isinstance(value, list):
        for v in value:
            yield from local_refs(v)

def enrich(catalog, game, audit_out, evidence=None):
    import UnityPy
    t = evidence if evidence is not None else json.loads((ROOT / 'tools/reachability_and_reuse180.json').read_text(encoding='utf8'))
    game = pathlib.Path(game)
    bundles = game / 'Carpenter_Data/StreamingAssets/aa/StandaloneWindows64'
    for k, p in [
        ('GameAssemblyHash', 'GameAssembly.dll'),
        ('MetadataHash', 'Carpenter_Data/il2cpp_data/Metadata/global-metadata.dat'),
        ('AddressablesHash', 'Carpenter_Data/StreamingAssets/aa/catalog.bin'),
    ]:
        if catalog[k] != t[k] or digest(game / p) != t[k]:
            raise ValueError('Reachability/reuse native fingerprint mismatch: ' + k)
    for bn, h in t['Files'].items():
        if digest(bundles / bn) != h:
            raise ValueError('Reachability/reuse resource changed: ' + bn)
        if bn not in catalog['Files']:
            catalog['SharedFiles'][bn] = h
        elif catalog['Files'][bn] != h:
            raise ValueError('Inconsistent scene resource: ' + bn)

    scripts = {
        o.path_id: o.read_typetree()['m_ClassName']
        for o in UnityPy.load(str(bundles / 'Script_monoscripts.bundle')).objects
        if o.type.name == 'MonoScript'
    }

    @functools.lru_cache(maxsize=4)
    def load(bn):
        return UnityPy.load(str(bundles / bn))

    def verify(b):
        a = next(a for a in load(b['Bundle']).assets if a.name == b['Asset'])
        o = a.objects[b['Component']]
        d = o.read_typetree()
        cl = scripts.get(d.get('m_Script', {}).get('m_PathID')) if o.type.name == 'MonoBehaviour' else o.type.name
        if cl != b['Class'] or signature(d) != b['StructureSHA256']:
            raise ValueError('Reachability/reuse structure mismatch: ' + str(b['Component']))
        return d

    player_data = {b['Component']: verify(b) for b in t['PlayerContracts']}
    interact_capsule = next(
        (player_data[b['Component']] for b in t['PlayerContracts'] if b['Class'] == 'CapsuleCollider2D'),
        None,
    )
    if (
        not interact_capsule
        or not interact_capsule.get('m_Enabled')
        or not interact_capsule.get('m_IsTrigger')
        or interact_capsule.get('m_Size', {}).get('x') != 0.5
        or interact_capsule.get('m_Size', {}).get('y') != 1.0
        or interact_capsule.get('m_Offset', {}).get('x') != 0.0
        or interact_capsule.get('m_Offset', {}).get('y') != 0.0
    ):
        raise ValueError('Player Interact capsule contract changed')

    index = {s['Id']: s for s in catalog['Sources']}
    audit = []

    def resource_policy(s, case, include_player=False):
        names = {b['Bundle'] for b in case['Bindings']} | {'Script_monoscripts.bundle', 'scriptableobjects-static_assets_all.bundle'}
        if include_player:
            names |= {b['Bundle'] for b in t['PlayerContracts']}
        p = s['Obligation']
        p['ResourceFiles'] = {n: t['Files'][n] for n in sorted(names)}
        p['StructureSignature'] = signature(case['Bindings'])
        return p

    for case in t['PhysicalReachability']:
        s = index[case['Source']]
        if s['Keys'] != case['ExpectedKeys'] or s['Kind'] != case['ExpectedKind'] or s['Name'] != case['ExpectedName']:
            raise ValueError('Physical reachability source identity changed: ' + s['Id'])
        actual_areas = [a['Id'] for a in catalog['Areas'] if s['Id'] in a['Sources']]
        if actual_areas != case['ExpectedAreas']:
            raise ValueError('Physical reachability area changed: ' + s['Id'])
        data = {b['Component']: verify(b) for b in case['Bindings']}
        cat = case['Category']
        if cat in ('PhysicalBarrier', 'PhysicalBarrierDeepBackground'):
            if not case.get('BarrierColliders'):
                raise ValueError('Barrier case missing barrier collider bindings: ' + s['Id'])
            for cid in case['BarrierColliders']:
                cd = data.get(cid)
                bmeta = next((b for b in case['Bindings'] if b['Component'] == cid), None)
                if not cd or not bmeta or not bmeta['Class'].endswith('Collider2D') or not cd.get('m_Enabled') or cd.get('m_IsTrigger'):
                    raise ValueError('Barrier collider invalidated: ' + s['Id'])
                bgo = data.get(cd.get('m_GameObject', {}).get('m_PathID'))
                if not bgo or not bgo.get('m_IsActive'):
                    raise ValueError('Barrier GameObject inactive: ' + s['Id'])
        elif cat == 'SubsurfaceVerticalIsolation':
            if any(b['Class'] == 'Rigidbody2D' for b in case['Bindings'] if data[b['Component']].get('m_GameObject', {}).get('m_PathID') == case['Object']):
                raise ValueError('Subsurface source gained Rigidbody2D: ' + s['Id'])
            tcols = [data[b['Component']] for b in case['Bindings'] if b['Class'].endswith('Collider2D') and data[b['Component']].get('m_GameObject', {}).get('m_PathID') == case['Object']]
            if not tcols or not all(c.get('m_IsTrigger') for c in tcols):
                raise ValueError('Subsurface source trigger collider changed: ' + s['Id'])
            for cid in case.get('BarrierColliders', []):
                cd = data.get(cid)
                if not cd or not cd.get('m_Enabled') or cd.get('m_IsTrigger'):
                    raise ValueError('Floor collider invalidated: ' + s['Id'])
        elif cat == 'InactiveBackgroundNoCollider':
            tcols = [data[b['Component']] for b in case['Bindings'] if b['Class'].endswith('Collider2D') and data[b['Component']].get('m_GameObject', {}).get('m_PathID') == case['Object']]
            if not tcols or any(c.get('m_Enabled') for c in tcols):
                raise ValueError('Background container collider became enabled: ' + s['Id'])
            if not any(b['Class'] == 'BackgroundPrefabHelper' for b in case['Bindings']):
                raise ValueError('Missing BackgroundPrefabHelper ancestor: ' + s['Id'])
            if not any(b['Class'] == 'GameObject' and not data[b['Component']].get('m_IsActive') for b in case['Bindings']):
                raise ValueError('Missing inactive background ancestor: ' + s['Id'])
            if any(r != 'unexplained inactive ancestor' for r in s['ActivationReasons']):
                raise ValueError('Unexpected activation reason retained: ' + s['Id'])
        else:
            raise ValueError('Unknown physical reachability category: ' + cat)

        p = resource_policy(s, case, include_player=(cat == 'SubsurfaceVerticalIsolation'))
        p['Acquisition'] = 'AuditedNoEntry'
        p['LifecycleCertain'] = True
        p['Proof'].append(case['Proof'])
        s['AcquisitionVerified'] = False
        s['IconCompletionTrusted'] = False
        s['InitialPositive'] = False
        s['NativeRemainder'] = False
        if case.get('ClearActivationUnknown'):
            s['ActivationUnknown'] = False
            s['ActivationReasons'] = []
        audit.append(dict(Source=s['Id'], Change='PhysicalReachabilityAuditedNoEntry', Category=cat))

    for case in t['BackgroundLore']:
        s = index[case['Source']]
        if s['Keys'] != case['ExpectedKeys'] or s['Kind'] != 'Lore' or s['Name'] != case['ExpectedName']:
            raise ValueError('Background lore identity changed: ' + s['Id'])
        actual_areas = [a['Id'] for a in catalog['Areas'] if s['Id'] in a['Sources']]
        if actual_areas != case['ExpectedAreas']:
            raise ValueError('Background lore area changed: ' + s['Id'])
        data = {b['Component']: verify(b) for b in case['Bindings']}
        lore_comps = [b['Component'] for b in case['Bindings'] if b['Class'] == 'LorePickup' and data[b['Component']].get('m_GameObject', {}).get('m_PathID') == case['Object']]
        if len(lore_comps) != 1:
            raise ValueError('Background lore missing unique LorePickup: ' + s['Id'])
        if any('Interactable' in b['Class'] for b in case['Bindings']):
            raise ValueError('Background lore gained Interactable: ' + s['Id'])
        if any(b['Class'].endswith('Collider2D') and data[b['Component']].get('m_GameObject', {}).get('m_PathID') == case['Object'] for b in case['Bindings']):
            raise ValueError('Background lore gained Collider2D: ' + s['Id'])
        if not any(b['Class'] == 'BackgroundPrefabHelper' and data[b['Component']].get('m_GameObject', {}).get('m_PathID') == case['BackgroundHelperObject'] for b in case['Bindings']):
            raise ValueError('Background lore missing BackgroundPrefabHelper ancestor: ' + s['Id'])
        # Confirm zero serialized MonoBehaviour callers across the scene asset.
        scene_b = case['Bindings'][0]
        scene_asset = next(a for a in load(scene_b['Bundle']).assets if a.name == scene_b['Asset'])
        watch = {case['Object'], lore_comps[0]}
        for oid, obj in scene_asset.objects.items():
            if obj.type.name != 'MonoBehaviour' or oid in watch:
                continue
            md = obj.read_typetree()
            for field, val in md.items():
                if field in ('m_GameObject', 'm_Script'):
                    continue
                if any(ref in watch for ref in local_refs(val)):
                    raise ValueError('Background lore gained scene caller: ' + s['Id'])

        p = resource_policy(s, case)
        p['Acquisition'] = 'AuditedNoEntry'
        p['LifecycleCertain'] = True
        p['Proof'].append(case['Proof'])
        s['AcquisitionVerified'] = False
        s['IconCompletionTrusted'] = False
        s['InitialPositive'] = False
        s['NativeRemainder'] = False
        audit.append(dict(Source=s['Id'], Change='BackgroundLoreAuditedNoEntry'))

    for case in t['ReplenishableRefills']:
        s = index[case['Source']]
        if s['Keys'] != case['ExpectedKeys'] or s['Kind'] != 'Item' or s['Name'] != case['ExpectedName']:
            raise ValueError('Replenishable refill identity changed: ' + s['Id'])
        actual_areas = [a['Id'] for a in catalog['Areas'] if s['Id'] in a['Sources']]
        if actual_areas != case['ExpectedAreas']:
            raise ValueError('Replenishable refill area changed: ' + s['Id'])
        data = {b['Component']: verify(b) for b in case['Bindings']}
        inter = data.get(case['Interactable'])
        ip = data.get(case['ItemPickup'])
        blue = data.get(case['BlueSyringeComponent'])
        empty = data.get(case['EmptySyringeComponent'])
        if not inter or not ip or not blue or not empty:
            raise ValueError('Replenishable refill missing bound components: ' + s['Id'])
        cs = commands(inter)
        apply_cmd = next((c['data'] for c in cs if c.get('type', {}).get('class') == 'InteractableApplyItemCommand'), None)
        pickup_cmd = next((c['data'] for c in cs if c.get('type', {}).get('class') == 'InteractablePickupItemCommand'), None)
        unity_cmds = [c['data'] for c in cs if c.get('type', {}).get('class') == 'InteractableUnityEventCommand']
        has_replace = any(
            call.get('m_MethodName') == 'ReplaceItem' and not call.get('m_Target', {}).get('m_FileID') and call.get('m_Target', {}).get('m_PathID') == case['ItemPickup']
            for u in unity_cmds
            for call in event_calls(u)
        )
        if (
            not apply_cmd
            or apply_cmd.get('m_consumeItem') != 1
            or apply_cmd.get('m_allowReuse') != 1
            or not pickup_cmd
            or pickup_cmd.get('m_itemPickup', {}).get('m_PathID') != case['ItemPickup']
            or not has_replace
            or ip.get('m_itemType', {}).get('m_PathID') != case['BlueSyringeComponent']
            or blue.get('m_useItemPostResult') != 3
            or blue.get('m_useResulttemDefinition', {}).get('m_PathID') != case['EmptySyringeComponent']
        ):
            raise ValueError('Replenishable refill contract changed: ' + s['Id'])
        if any(r != 'event/FSM activation' for r in s['ActivationReasons']):
            raise ValueError('Unclosed refill activation reason: ' + s['Id'])

        p = resource_policy(s, case)
        p['RewardLifetime'] = 'Replenishable'
        p['LifecycleCertain'] = True
        p['Proof'].append(case['Proof'])
        s['ActivationUnknown'] = False
        s['ActivationReasons'] = []
        s['NativeRemainder'] = False
        audit.append(dict(Source=s['Id'], Change='ReplenishableRefillStation'))

    catalog['Format'] = 8
    dest = pathlib.Path(audit_out)
    dest.mkdir(exist_ok=True, parents=True)
    (dest / 'reachability-and-reuse-audit.json').write_text(json.dumps(audit, ensure_ascii=False, indent=2), encoding='utf8')
    return catalog
