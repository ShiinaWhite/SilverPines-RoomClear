"""Reviewed 2.0.2 native evidence registrations. No save inputs or room colour overrides."""
import copy, functools, json, pathlib
from catalog201_rules import Scene, signature, candidate_signature, digest, pid, verify_binding
from catalog140_rules import commands
from catalog130_rules import calls
from area_rules import native_region, ownership_candidates, contains
from fsm_activation import activation_targets
ROOT=pathlib.Path(__file__).resolve().parents[1]
def require(ok,reason):
    if not ok: raise ValueError('2.0.2 evidence rejected: '+reason)
def enabled_surface(scene,g):
    return scene.gos[g]['m_Layer']==11 and any(r['Class'].endswith('Collider2D') and r['Data'].get('m_Enabled',1) for r in scene.comps(g))
def event_bool(data,target,method,value):
    return any(not c['m_Target'].get('m_FileID') and pid(c['m_Target'])==target and c['m_MethodName']==method and c.get('m_Mode')==6 and bool(c['m_Arguments'].get('m_BoolArgument'))==value for c in calls(data))
def prove_ancestor(scene,c,source,variable):
    row=scene.by[c['Controller']];d=row['Data'];require(row['Class']=='ProgressionVariableEvents' and d.get('m_Enabled',1),'ancestor controller')
    require(pid(d['m_GameObject'])==c['ControllerGO'] and c['TargetGO'] in scene.lineage(c['Host']) and c['ControllerGO'] in scene.lineage(c['TargetGO']),'ancestor relation')
    require(variable==c['Variable'] and len(d['m_intEvents'])==1,'ancestor variable')
    event=d['m_intEvents'][0];require((event['m_value'],event['m_intCheckType'])==(2,2),'ancestor threshold')
    require(event_bool(event['m_onTrueEvent'],c['TargetGO'],'SetActive',True) and event_bool(event['m_onFalseEvent'],c['TargetGO'],'SetActive',False),'total ancestor branches')
    require(source['Obligation']['LifecycleCertain'] is False and source['Obligation']['Acquisition']=='Unknown','retain later lifecycle protection')
def prove_dig(scene,c,source):
    dg=c['DigHost'];host=c['Host'];dig=scene.by[c['Dig']];entry=scene.by[c['Entry']];reward=scene.by[c['RewardInteraction']]
    require(dig['Class']=='DigSpot' and entry['Class']==reward['Class']=='Interactable','dig component types')
    require(pid(dig['Data']['m_GameObject'])==pid(entry['Data']['m_GameObject'])==dg and pid(reward['Data']['m_GameObject'])==host,'dig hosts')
    require(dig['Data'].get('m_Enabled',1) and entry['Data'].get('m_Enabled',1) and not reward['Data'].get('m_Enabled',1),'two-stage entry')
    require(enabled_surface(scene,dg) and enabled_surface(scene,host),'enabled dig/reward surfaces')
    target=pid(dig['Data']['m_digTransform']);targetgo=pid(scene.by.get(target,{}).get('Data',{}).get('m_GameObject'))
    require(targetgo and targetgo in scene.lineage(host),'reward transform descendant')
    descendants=[g for g in scene.gos if targetgo in scene.lineage(g)]
    interactions=[r['Id'] for g in descendants for r in scene.comps(g) if r['Class']=='Interactable'];require(interactions==[reward['Id']],'unique descendant interaction')
    require(any(v.get('type',{}).get('class')=='InteractableAnimatedButtonSequenceCommand' and pid(v['data']['m_sequence'])==dig['Id'] for v in commands(entry['Data'])),'dig sequence binding')
    cs=commands(reward['Data']);require(len(cs)==1 and cs[0]['type']['class']=='InteractableLootContainerCommand','finite reward command')
    require(reward['Data'].get('m_reusableMode')==0 and not reward['Data'].get('m_resetInteractableCommands') and cs[0]['data']['m_forcedItemAmount']>0,'no refill/reset or nonpositive reward')
    require(source['Keys']==[c['Scene']+':'+scene.identity(host)+':InteractableCommand:0'] and source['Obligation']['LifecycleCertain'] and source['Obligation']['Acquisition']=='Unknown','reward identity/policy')
def prove_item_fallback(scene,c,source,level,maps):
    host=c['Host'];inter=scene.by[c['Interaction']];pickup=scene.by[c['Pickup']]
    require(source['Kind']=='Item' and source['Ownership']=='NearestFallback' and not source['Obligation']['OwnershipReliable'],'original item fallback')
    require(all(scene.gos[g]['m_IsActive'] for g in scene.lineage(host)) and enabled_surface(scene,host) and inter['Data'].get('m_Enabled',1),'actual fallback entry')
    cs=commands(inter['Data']);require(cs and cs[0]['type']['class']=='InteractablePickupItemCommand' and pid(cs[0]['data']['m_itemPickup'])==pickup['Id'],'pickup binding')
    require(pickup['Class']=='ItemPickup' and pid(pickup['Data']['m_GameObject'])==host and pid(inter['Data']['m_GameObject'])==host and pickup['Data']['m_itemAmountRange']['x']>0,'positive item identity')
    require(source['Keys']==[scene.identity(host)+':ItemPickup'],'item persistent key')
    byid={r['Id']:r['Data']['m_Name'] for r in maps};require(all(not p.get('m_FileID') and pid(p) in byid for p in level['m_mapAreaMetadatas']),'native map order')
    order=[byid[pid(p)] for p in level['m_mapAreaMetadatas']];md={r['Data']['m_Name']:r['Data'] for r in maps};pt=scene.point(host)
    require(not any(contains(md[n]['m_inLevelData'],pt) for n in order),'outside-bounds fallback contract')
    for dx,dz in [(0,0),(-.01,0),(.01,0),(0,-.01),(0,.01)]:
        point=[pt[0]+dx,pt[1],pt[2]+dz];require(native_region(order,md,point)==ownership_candidates(order,md,point)==c['AreaRefs'],'unique native fallback')
def activates(ad,target,caller):
    names=ad.get('actionNames',[])
    for i,name in enumerate(names):
        if name!='HutongGames.PlayMaker.Actions.ActivateGameObject' or not ad['actionEnabled'][i]:continue
        start=ad['actionStartIndex'][i];end=ad['actionStartIndex'][i+1] if i+1<len(names) else len(ad['paramName'])
        one=dict(ad,actionNames=[name],actionEnabled=[1],actionStartIndex=[start],paramName=ad['paramName'][:end])
        targets,bad=activation_targets(one,caller=caller)
        slots=[j for j in range(start,end) if ad['paramName'][j]=='activate']
        if not bad and target in targets and len(slots)==1:
            j=slots[0]
            if ad['paramDataType'][j]==17:
                value=ad['fsmBoolParams'][ad['paramDataPos'][j]]
                if not value.get('useVariable') and bool(value.get('value')):return True
    return False
def prove_well(scene,c,objective):
    entry=scene.by[c['Entry']];seq=scene.by[c['Sequence']];flag=scene.by[c['Producer']];death=scene.by[c['Death']];pickup=scene.by[c['Pickup']]
    require(entry['Class']=='Interactable' and entry['Data'].get('m_Enabled',1) and enabled_surface(scene,c['ProducerGO']),'well interaction entry')
    cs=commands(entry['Data']);require(cs and cs[-1]['type']['class']=='InteractableAnimatedButtonSequenceCommand' and pid(cs[-1]['data']['m_sequence'])==seq['Id'],'well sequence')
    require(flag['Class']==death['Class']=='PersistentSceneTriggerEvents' and seq['Class']=='GenericAnimatedButtonSequence' and event_bool(seq['Data']['m_onCompleteEvent'],flag['Id'],'SetState',True),'production persistence edge')
    require(scene.identity(c['ProducerGO'])+':PersistentSceneTriggerEvents'==c['ProducerKey'] and scene.identity(c['DeathGO'])+':PersistentSceneTriggerEvents'==c['DeathKey'],'well keys')
    require(pickup['Class']=='ItemPickup' and pickup['Data']['m_itemAmountRange']=={'x':1,'y':1} and objective['Completion']['Key']==scene.identity(c['RewardGO'])+':ItemPickup','positive independent well reward')
    require(any(pid(e['m_Target'])==objective['Component'] and e['m_MethodName']=='SetCleared' for e in calls(pickup['Data']['m_onPickupEvent'])),'independent POI terminal')
    require(any(pid(e['m_Target'])==death['Id'] and e['m_MethodName']=='SetState' and e['m_Arguments'].get('m_BoolArgument') for e in calls(scene.by[c['Health']]['Data'])),'death persistent activation')
    for fsm,target in [(c['ProducerFSM'],c['DeathGO']),(c['DeathFSM'],c['InactiveRewardParent'])]:
        states=scene.by[fsm]['Data']['fsm']['states'];require(any(activates(st['actionData'],target,pid(scene.by[fsm]['Data']['m_GameObject'])) for st in states),'well reward FSM activation')
def prove_door(scene,c,template,variable):
    d=scene.by[c['Door']]['Data'];p=scene.by[c['Controller']]['Data'];require(variable==c['Variable'] and len(p['m_intEvents'])==1,'door integer controller')
    require([d[k]['m_lockType'] for k in ['m_leftLockSettings','m_rightLockSettings']]==[1,5],'key operation and opposite side')
    require(scene.identity(c['Host'])+':NewSideDoor'==c['Key'] and not scene.by[c['EntryCollider']]['Data']['m_Enabled'],'dynamic door identity/initial entry')
    require(scene.by[c['PhysicalCollider']]['Data']['m_Enabled'] and scene.gos[c['Host']]['m_Layer']==11,'physical passage')
    event=p['m_intEvents'][0];require((event['m_value'],event['m_intCheckType'])==(0,0) and event_bool(event['m_onTrueEvent'],c['EntryCollider'],'set_enabled',False) and event_bool(event['m_onFalseEvent'],c['EntryCollider'],'set_enabled',True),'dynamic entry branches')
    require(template['DynamicEntry']==dict(Scene=c['Scene'],Key=c['Key']) and template['States'][0]['Keys']==[c['Key']] and template['AreaRefs']==c['AreaRefs'],'dynamic runtime guard and operation owner')
def enrich(catalog,game,audit_out,evidence=None):
    import UnityPy
    e=copy.deepcopy(evidence if evidence is not None else json.loads((ROOT/'tools/exploration202.json').read_text(encoding='utf8')));game=pathlib.Path(game);aa=game/'Carpenter_Data/StreamingAssets/aa/StandaloneWindows64'
    require(e['Version']==1 and len(e['Cases'])==6 and len({x['Id'] for x in e['Cases']})==6,'registration identity set')
    require(sorted(x['Kind'] for x in e['Cases'])==sorted(['AncestorFalseGate','NativeItemFallback','DigAcquisition','DigAcquisition','WellLifecycle','DynamicSideDoor']),'registration kinds')
    for key,rel in [('GameAssemblyHash','GameAssembly.dll'),('MetadataHash','Carpenter_Data/il2cpp_data/Metadata/global-metadata.dat'),('AddressablesHash','Carpenter_Data/StreamingAssets/aa/catalog.bin')]:require(catalog[key]==e[key]==digest(game/rel),'native fingerprint '+key)
    files=catalog['Files']|catalog['SharedFiles']
    for n,h in e['Files'].items():require(files.get(n)==h==digest(aa/n),'resource fingerprint '+n)
    scripts={o.path_id:o.read_typetree()['m_ClassName'] for o in UnityPy.load(str(aa/'Script_monoscripts.bundle')).objects if o.type.name=='MonoScript'}
    @functools.lru_cache(maxsize=6)
    def load(n):return UnityPy.load(str(aa/n))
    def row(b):
        a=next(a for a in load(b['Bundle']).assets if a.name==b['Asset']);obj=a.objects[b['Component']];d=obj.read_typetree();return dict(Asset=a.name,Id=obj.path_id,Class=scripts.get(pid(d.get('m_Script'))) if obj.type.name=='MonoBehaviour' else obj.type.name,Data=d)
    for b in e['Contracts']:verify_binding(b,row(b))
    audit=[]
    for c in e['Cases']:
        a=next(a for a in load(c['Bundle']).assets if a.name==c['Asset']);rows=[]
        for obj in a.objects.values():
            if obj.type.name not in ['GameObject','Transform','MonoBehaviour'] and not obj.type.name.endswith('Collider2D'):continue
            d=obj.read_typetree();rows.append(dict(Id=obj.path_id,Class=scripts.get(pid(d.get('m_Script'))) if obj.type.name=='MonoBehaviour' else obj.type.name,Data=d))
        scene=Scene(rows);kind=c['Kind'];group='Objectives' if kind=='WellLifecycle' else 'Unlocks' if kind=='DynamicSideDoor' else 'Sources';matches=[s for s in catalog[group] if s['Id']==c['Id']]
        if kind=='DynamicSideDoor':
            require(not matches,'new independent door id');s=copy.deepcopy(c['Template']);prove_door(scene,c,s,row(c['VariableBinding'])['Data']['m_Name'])
            level=row(c['GeometryBindings'][0])['Data'];maps=[row(b) for b in c['GeometryBindings'][1:]];byid={v['Id']:v['Data']['m_Name'] for v in maps};md={v['Data']['m_Name']:v['Data'] for v in maps};order=[byid[pid(p)] for p in level['m_mapAreaMetadatas']];pt=scene.point(c['Host']);require(native_region(order,md,[pt[0]-.2,pt[1],pt[2]])==c['AreaRefs'] and native_region(order,md,[pt[0]+.2,pt[1],pt[2]])==c['OtherSideAreas'],'door operation side')
            catalog['Unlocks'].append(s)
            for area in s['AreaRefs']:catalog['AreaUnlockRefs'].setdefault(area,[]).append(s['Id'])
        else:
            require(len(matches)==1 and signature(matches[0])==c['ExpectedBeforeSHA256'],'original policy '+c['Id']);s=matches[0]
            if kind=='AncestorFalseGate':
                prove_ancestor(scene,c,s,row(c['VariableBinding'])['Data']['m_Name']);s['Obligation']['ApplicabilityGates']=copy.deepcopy(s['Obligation']['ApplicabilityGates']);s['Obligation']['ApplicabilityGates'].append(c['Gate'])
            elif kind=='NativeItemFallback':prove_item_fallback(scene,c,s,row(c['GeometryBindings'][0])['Data'],[row(b) for b in c['GeometryBindings'][1:]]);s['Obligation']['OwnershipReliable']=True;s['Obligation']['OwnershipMethod']='AuditedNativeFallback'
            elif kind=='DigAcquisition':prove_dig(scene,c,s);s['Obligation']['Acquisition']='Collider2D'
            elif kind=='WellLifecycle':
                prove_well(scene,c,s);end=copy.deepcopy(s['Completion']);end['AllowInitialized']=True
                term=lambda key:dict(Kind='Record',Key=key,Type='PersistentSceneTriggerEvents/PersistentData',Field='Value',Operator='Equal',Number=0,MissingIsFalse=False,AllowInitialized=True)
                s['Completion']=dict(Kind='All',Terms=[term(c['ProducerKey']),term(c['DeathKey']),end]);s['Evidence'].append(c['EvidenceSuffix']);s['StructureSignature']=candidate_signature(s['Completion'])
            else:raise ValueError('Unknown 2.0.2 case')
            if group=='Sources':
                p=s['Obligation'];p['ResourceFiles']=c['ResourceFiles'];p['Proof'].append(c['EvidenceSuffix']);p['StructureSignature']=candidate_signature(p)
        require(signature(s)==c['ExpectedAfterSHA256'],'approved final policy '+c['Id']);audit.append(dict(Id=s['Id'],Kind=kind,ContractsVerified=len(e['Contracts']),ResourcesVerified=True))
    dest=pathlib.Path(audit_out);dest.mkdir(parents=True,exist_ok=True);(dest/'exploration202-audit.json').write_text(json.dumps(dict(Passed=True,Cases=audit,ReadsSaves=False,NewRuntimeResources=0),indent=2),encoding='utf8');return catalog
