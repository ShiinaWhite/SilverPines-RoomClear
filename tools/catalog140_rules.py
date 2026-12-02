"""Offline, versioned acquisition/access/lifetime evidence for actual scene instances.
No game calls, save inputs, colour overrides or approximate runtime pathfinding.
"""
import collections,json,hashlib,pathlib,re
from catalog130_rules import calls
def pid(p):return p.get('m_PathID',0) if isinstance(p,dict) else 0
def refs(v):
 if isinstance(v,dict):
  if pid(v):yield v
  for x in v.values():yield from refs(x)
 elif isinstance(v,list):
  for x in v:yield from refs(x)
def commands(d):
 rs={r['rid']:r for r in d.get('references',{}).get('RefIds',[])}
 return [rs.get(x.get('rid'),{}) for x in d.get('m_interactableCommands',[])]
def signature(value):return hashlib.sha256(json.dumps(value,sort_keys=True,separators=(',',':')).encode()).hexdigest()
def persistent_targets(d):
 """A persistent opening flag may have a one-sided enable branch: false keeps the
 baked object state. This is access evidence only, never a false=>collected rule."""
 yes={pid(p):True for p in d.get('m_enableGameObjects',[]) if not p.get('m_FileID') and pid(p)}
 yes.update({pid(p):False for p in d.get('m_disableGameObjects',[]) if not p.get('m_FileID') and pid(p)})
 for x in calls(d.get('m_onSet',{})):
  if x.get('m_MethodName')=='SetActive' and x.get('m_Mode')==6 and not x['m_Target'].get('m_FileID'):yes[pid(x['m_Target'])]=bool(x['m_Arguments']['m_BoolArgument'])
 return {k for k,v in yes.items() if k and v}
def enrich(sources,trace,areas,api,out):
 out.mkdir(parents=True,exist_ok=True);bytrace={r['Source']:r for r in trace};byScene=collections.defaultdict(list)
 for s in sources:byScene[s['Scene']].append(s)
 bundleByScene={a['Scene']:a['Bundle'] for a in areas.values() if a['Scene']};audit=[];external=set();orphans=[];unknowns=[];accessaudit=[];contexts={};indirectaudit=[]
 for scene,bn in sorted(bundleByScene.items()):
  for asset in api['load'](bn).assets:
   gos={};trs={};mb={};cols=collections.defaultdict(list);components=collections.defaultdict(list);records=[]
   for o in asset.objects.values():
    typ=o.type.name
    if typ not in ['GameObject','Transform','MonoBehaviour'] and not typ.endswith('Collider2D'):continue
    d=o.read_typetree();g=pid(d.get('m_GameObject'));cc=api['classname'](d) if typ=='MonoBehaviour' else typ
    records.append(dict(Id=o.path_id,Class=cc,Data=d))
    if typ=='GameObject':gos[o.path_id]=d
    elif typ=='Transform':trs[g]=d
    elif typ=='MonoBehaviour':mb[o.path_id]=(cc,d)
    elif typ.endswith('Collider2D'):cols[g].append((o.path_id,d))
    components[g].append((o.path_id,cc,d))
    if typ=='MonoBehaviour':
     for p in refs(d):
      if p.get('m_FileID'):
       k=api['ref'](asset,p)
       if k:external.add(k)
   if not gos:continue
   from indirect_pickup_rules import discover,apply as apply_indirect
   bindings=collections.defaultdict(list)
   for binding in discover(records):bindings[binding['GO']].append(binding)
   trgo={i:pid(o.read_typetree().get('m_GameObject')) for i,o in asset.objects.items() if o.type.name=='Transform'}
   def lineage(g):
    result=[]
    while g in gos and g not in result:result.append(g);g=trgo.get(pid(trs.get(g,{}).get('m_Father')),0)
    return result
   def comp(g,c):return next(((i,d) for i,cc,d in components[g] if cc==c),(0,None))
   def surface(g):return any(d.get('m_Enabled',True) and gos.get(g,{}).get('m_Layer')==11 for i,d in cols[g])
   allcalls=[(i,cc,x) for i,(cc,d) in mb.items() for x in calls(d)]
   access={};controllers=set()
   for i,(cc,d) in mb.items():
    if cc!='PersistentSceneTriggerEvents' or not d.get('m_Enabled',1):continue
    owner=pid(d['m_GameObject']);pdi=comp(owner,'PersistentDataIdentifier')[1]
    if not pdi or not pdi.get('m_guid'):continue
    writers=[]
    for j,(cj,dj) in mb.items():
     if cj=='Interactable':
      cs=commands(dj)
      for ix,cmd in enumerate(cs):
       body=cmd.get('data',{})
       if cmd.get('type',{}).get('class')=='InteractableSetPersistentSceneStateTriggerCommand' and pid(body.get('m_sceneState'))==i and not body['m_sceneState'].get('m_FileID') and body.get('m_value')==1:
        g=pid(dj['m_GameObject'])
        if surface(g) and dj.get('m_Enabled',1) and not any(comp(a,'ProgressionVariableEvents')[1] for a in lineage(g)):
         writers.append(j)
     if cj=='SimplePushableObject':
      if any(pid(x.get('m_Target'))==i and x.get('m_MethodName')=='SetState' and x.get('m_Mode')==6 and x.get('m_Arguments',{}).get('m_BoolArgument') for x in calls(dj)):writers.append(j)
    targets=persistent_targets(d)
    # Other direct state writers must agree on a monotonic opening. Unknown writers
    # keep access unresolved instead of assuming a remembered current variable.
    bad=any(pid(x.get('m_Target'))==i and x.get('m_MethodName')=='SetState' and not(x.get('m_Mode')==6 and x.get('m_Arguments',{}).get('m_BoolArgument')) for j,cj,x in allcalls)
    if not writers or bad:continue
    controllers.add(i)
    for target in targets:
     related=owner in lineage(target) or len(lineage(owner))>1 and len(lineage(target))>1 and lineage(owner)[1]==lineage(target)[1]
     if target in gos and related:access.setdefault(target,[]).append(dict(Kind='PersistentFlag',Key=pdi['m_guid']+':PersistentSceneTriggerEvents',Expected=True,ScopeComplete=True))
    accessaudit.append(dict(Scene=scene,Component=i,Owner=owner,Writers=writers,Targets=sorted(targets),Key=pdi['m_guid']+':PersistentSceneTriggerEvents'))
   for s in byScene.get(scene,[]):
    tr=bytrace.get(s['Id']);g=int(s['Id'].split('/')[1])
    if g not in gos:continue # inspection child scenes are handled below
    parents=lineage(g);interid,inter=comp(g,'Interactable');cs=commands(inter or {});definition=tr['Definition'] if tr else {};p=dict(Version=1,OwnershipMethod=s['Ownership'],OwnershipReliable=s['RegionCertain'],Acquisition='Unknown',RewardLifetime='Unknown' if s['Repeatable'] else 'Finite',HostRepeatable=s['Repeatable'],LifecycleCertain=not s['ActivationUnknown'],ApplicabilityGates=s['Gates'],AccessConditions=[],Proof=[f'actual scene {asset.name}/{g}; serialized component audit v1'],StructureSignature=signature(dict(Trace=tr,Components=[(i,cc) for i,cc,d in components[g]])))
    s['Obligation']=p
    if inter and surface(g) and inter.get('m_Enabled',1):p['Acquisition']='Collider2D';p['Proof'].append('enabled layer11 Collider2D on actual interaction host')
    conditional=[]
    if inter and p['Acquisition']=='Unknown' and gos[g].get('m_Layer')==11 and cols[g]:
     colliderids={i for i,d in cols[g]}
     for caller,(cc,d) in mb.items():
      owner=pid(d['m_GameObject']);pdi=comp(owner,'PersistentDataIdentifier')[1]
      if not pdi:continue
      if cc=='PersistentSceneTriggerEvents' and caller in controllers:
       event=d.get('m_onSet',{});suffix='PersistentSceneTriggerEvents';kind='PersistentFlag'
      elif cc=='SimpleHealth' and d.get('m_health',0)>0 and not d.get('m_onlyCategories') and any(cd.get('m_Enabled',True) for ci,cd in cols[owner]):
       event=[st.get('m_persistentEvent',{}) for st in d.get('m_damageStates',[]) if st.get('m_health')==0];suffix='SimpleHealth';kind='Health'
      else:continue
      if any(pid(x.get('m_Target')) in colliderids and x.get('m_MethodName')=='set_enabled' and x.get('m_Mode')==6 and x.get('m_Arguments',{}).get('m_BoolArgument') for x in calls(event)):
       conditional.append(dict(Kind=kind,Key=pdi['m_guid']+':'+suffix,Expected=True,ScopeComplete=True));p['Acquisition']='Collider2D';p['Proof'].append(f'actual Collider2D enabled through audited {cc} {caller}')
    if definition.get('m_forcePickup'):p['Acquisition']='ForcePickup';p['Proof'].append('native serialized force-pickup path')
    if s.get('InspectionProxy') and s.get('InspectionAudited'):p['Acquisition']='Inspection'
    if s['Kind']=='Upgrade' and inter and surface(g):p['Acquisition']='Collider2D'
    # A callback can be an alternative pickup entry even when the reward itself has
    # no trigger. Require a concrete, enabled host surface, not just a target name.
    targetids={i for i,cc,d in components[g] if cc in ['ItemPickup','LorePickup']}
    for caller,(cc,d) in mb.items():
     cg=pid(d['m_GameObject'])
     if cc=='Interactable' and surface(cg) and d.get('m_Enabled',1):
      if any(cmd.get('type',{}).get('class') in ['InteractablePickupItemCommand','InteractablePickupLoreCommand'] and any(pid(pp) in targetids and not pp.get('m_FileID') for pp in refs(cmd.get('data',{}))) for cmd in commands(d)):
       p['Acquisition']='Collider2D' if cg==g else 'EventPickup';p['Proof'].append(f'pickup command from interactable {caller}')
    if s.get('RewardKeys'):p['RewardLifetime']='FirstWin'
    if s.get('Exclusion')=='RepeatableMinigameSupply':p['RewardLifetime']='Replenishable'
    if s['Repeatable'] and s['Kind']=='Item' and inter and p['Acquisition']!='Unknown':
     pickup=any(cmd.get('type',{}).get('class')=='InteractablePickupItemCommand' and pid(cmd.get('data',{}).get('m_itemPickup')) in targetids for cmd in cs)
     mutators=[(i,cc,x['m_MethodName']) for i,cc,x in allcalls if pid(x.get('m_Target')) in targetids and x.get('m_MethodName') in ['ReplaceItem','SetItemAmount','Reset']]
     fsmreset=any(any(re.search('SetItemPickup|SetItemAmount|ReplaceItem',n) for st in d.get('fsm',{}).get('states',[]) for n in st.get('actionData',{}).get('actionNames',[])) and any(pid(pp) in targetids for pp in refs(d)) for cc,d in mb.values() if cc=='PlayMakerFSM')
     terminal=any(cmd.get('type',{}).get('class')=='InteractableDisableSelfCommand' for cmd in cs)
     noreset=not inter.get('m_resetInteractableCommands') and all(not cmd.get('data',{}).get('m_minigameReplayable') for cmd in cs if cmd.get('type',{}).get('class')=='InteractableMinigameCommand')
     if pickup and terminal and noreset and not mutators and not fsmreset:
      p['RewardLifetime']='Finite';p['Proof'].append('independent ItemPickup depletion; repeatable host has no reward replenishment writer in scene')
    ac=[gate for a in parents for gate in access.get(a,[])];p['AccessConditions']=ac+conditional
    if s.get('Access'):p['Proof'].append('SimpleHealth death-child access; independent reward depletion required')
    if ac:
     unresolved=[a for a in parents if not gos[a].get('m_IsActive') and not access.get(a)]
     # Treat only explicitly understood local opening controls as access. Stage
     # PVE, unrelated disabled ancestors, dynamic lifetimes and other reasons stay.
     reasons=set(s['ActivationReasons'])
     if not unresolved and reasons<= {'event/FSM activation','unexplained inactive ancestor'} and not any(comp(a,'ProgressionVariableEvents')[1] for a in parents):
      p['LifecycleCertain']=True;p['Proof'].append('local persistent opening/pushable access is not plot applicability')
    if s['Kind']=='Money' and definition.get('m_moneyAmount',0)>0 and inter and inter.get('m_reusableMode')==0:
     p['Proof'].append('finite positive native money command; initialized null is unprocessed, not picked up')
     p['InitialMoneyPositive']=True
    if s.get('UnwiredVisual') or s.get('NoCollectibleDefinition') or s.get('Exclusion'):
     p['Proof'].append('retained separately audited original exclusion')
    # No-entry exclusion requires a closed, animation-only host and no replacement
    # caller/lifecycle. Otherwise missing a trigger only gives Unknown.
    if s['Kind']=='Container' and inter and p['Acquisition']=='Unknown' and not s['ActivationUnknown'] and not s['Repeatable']:
     subtree=[x for x in gos if g in lineage(x)];allowed={'GameObject','Transform','MeshFilter','MeshRenderer','MeshCollider','SpriteRenderer','PersistentDataIdentifier','Interactable','AppearsOnMap','PlayMakerFSM','ObjectVisibility'}
     safe=not any(cols[x] for x in subtree) and not inter.get('m_autoInteract') and len(cs)==1 and cs[0].get('type',{}).get('class')=='InteractableLootContainerCommand'
     ids={i for x in subtree for i,cc,d in components[x]}|set(subtree)
     for x in subtree:
      for cp in gos[x]['m_Component']:
       o=api['resolve'](api['ref'](asset,cp['component']))
       if not o:safe=False;continue
       cc=api['classname'](o.read_typetree()) if o.type.name=='MonoBehaviour' else o.type.name
       if cc not in allowed:safe=False
       if cc=='PlayMakerFSM' and any(n.split('.')[-1] not in ['SetRotation','TweenRotation','PlayAudioEvent'] for st in o.read_typetree().get('fsm',{}).get('states',[]) for n in st['actionData']['actionNames']):safe=False
     incoming=[i for i,(cc,d) in mb.items() if pid(d['m_GameObject']) not in subtree and any(not pp.get('m_FileID') and pid(pp) in ids for k,v in d.items() if k not in ['m_GameObject','m_Script'] for pp in refs(v))]
     risky=any(re.search('AddComponent|ForcePlayerInteract|CallMethod|SendMessage|SetProperty',n) for cc,d in mb.values() if cc=='PlayMakerFSM' for st in d.get('fsm',{}).get('states',[]) for n in st['actionData']['actionNames'])
     if safe and not incoming and not risky:orphans.append((s,asset.name,ids))
    if len(bindings[g])==1 and apply_indirect(s,bindings[g][0],{**api.get('entry_files',{}),bn:api['files'][bn]}):
     indirectaudit.append(dict(Source=s['Id'],Scene=scene,Binding=bindings[g][0],ResourceFiles=p['ResourceFiles']))
    audit.append(dict(Source=s['Id'],Scene=scene,Host=g,Colliders=[i for i,d in cols[g]],Obligation=p))
 for s,cab,ids in orphans:
  if not any((cab,i) in external for i in ids):s['Obligation']['Acquisition']='AuditedNoEntry';s['Obligation']['Proof'].append('closed animation-only instance without 2D surface; no local/external serialized callers across all Catalog scenes')
 for s in sources:
  if 'Obligation' not in s:
   # Existing inspection parser fully validates the isolated UI scene and host
   # namespace. Reuse that independent proof, rather than pretend it has 2D physics.
   inspection=s.get('Ownership')=='InspectionHost' and s.get('AcquisitionVerified')
   s['Obligation']=dict(Version=1,OwnershipMethod=s['Ownership'],OwnershipReliable=s['RegionCertain'],Acquisition='Inspection' if inspection else 'Unknown',RewardLifetime='Finite' if not s['Repeatable'] else 'Unknown',HostRepeatable=s['Repeatable'],LifecycleCertain=not s['ActivationUnknown'],ApplicabilityGates=s['Gates'],AccessConditions=[],Proof=['isolated inspection parser proof' if inspection else 'unresolved actual scene entry'],StructureSignature=signature(s['Id']))
 hidden=apply_hidden(sources,trace,api)
 (out/'indirect-pickup-audit.json').write_text(json.dumps(indirectaudit,ensure_ascii=False,indent=2),encoding='utf8')
 (out/'acquisition-audit.json').write_text(json.dumps(audit,ensure_ascii=False,indent=2),encoding='utf8')
 (out/'access-audit.json').write_text(json.dumps(accessaudit,indent=2),encoding='utf8')
 (out/'hidden-space-audit.json').write_text(json.dumps(hidden,indent=2),encoding='utf8')
 (out/'obligation-summary.json').write_text(json.dumps(dict(Sources=len(sources),Acquisition=dict(collections.Counter(s['Obligation']['Acquisition'] for s in sources)),Lifetime=dict(collections.Counter(s['Obligation']['RewardLifetime'] for s in sources)),AccessSources=sum(bool(s['Obligation']['AccessConditions']) for s in sources),NoEntry=[s['Id'] for s in sources if s['Obligation']['Acquisition']=='AuditedNoEntry']),indent=2),encoding='utf8')
def apply_hidden(sources,trace,api,registry=None):
 from area_rules import contains
 registry=json.loads((pathlib.Path(__file__).parent/'hidden_spaces.json').read_text(encoding='utf8')) if registry is None else registry;result=[]
 for record in registry:
  reason=[];targets=[s for s in sources if s['Id'] in record['Sources']];tr={r['Source']:r for r in trace};bn=record['Bundle']
  if api['files'].get(bn)!=record['BundleSHA256']:reason.append('scene resource fingerprint mismatch')
  if api.get('build_hashes')!={k:record[k] for k in ['GameAssemblyHash','MetadataHash','AddressablesHash']}:reason.append('native/metadata/addressables fingerprint mismatch')
  if len(targets)!=len(record['Sources']):reason.append('source identity set mismatch')
  for s in targets:
   expected=record['Sources'][s['Id']]
   if s['Keys']!=expected['Keys'] or tr[s['Id']]['Position']!=expected['World'] or s['Ownership']!='NearestFallback':reason.append('source identity/transform changed')
  entry=None;camera=None
  for asset in api['load'](bn).assets:
   if record['EntryComponent'] in asset.objects:entry=asset.objects[record['EntryComponent']].read_typetree()
   if record['CameraComponent'] in asset.objects:camera=asset.objects[record['CameraComponent']].read_typetree()
  if not entry or pid(entry.get('m_GameObject'))!=record['EntryGO'] or signature(entry)!=record['EntrySignature']:reason.append('entry relationship mismatch')
  if not camera or signature(camera)!=record['CameraSignature']:reason.append('camera relationship mismatch')
  mapdata=api['maps'].get(record['Area'])
  if not mapdata or not contains(mapdata['m_inLevelData'],record['EntryWorld']):reason.append('entry does not belong to specified native area')
  for s in targets:
   if tr[s['Id']]['Areas']!=[record['Area']]:reason.append('conflicting candidate map area')
  for s in targets:
   s['Obligation'].update(OwnershipMethod=s['Ownership'],OwnershipReliable=s['RegionCertain'])
  if not reason:
   for s in targets:
    s['Obligation'].update(OwnershipMethod='AuditedHiddenSpaceEntry',OwnershipReliable=True)
    s['Obligation']['Proof'].append(record['Witness']);s['Obligation']['Proof'].append('scene hash + source keys/transforms + native entry/map and camera structure validated')
  result.append(dict(Space=record['Space'],Applied=not reason,Failures=reason,Sources=list(record['Sources']),EvidenceType='AuditedHiddenSpaceEntry'))
 return result
