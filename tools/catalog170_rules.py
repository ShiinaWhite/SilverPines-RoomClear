"""Positive acquisition, audited coffee depletion and scoped activation evidence.
No save inputs, generated completion values, room colours or name-based exceptions.
"""
import pathlib,json,hashlib,functools
ROOT=pathlib.Path(__file__).resolve().parents[1]
def digest(p):
 with pathlib.Path(p).open('rb') as f:return hashlib.file_digest(f,'sha256').hexdigest()
def signature(d):return hashlib.sha256(json.dumps(d,sort_keys=True,separators=(',',':')).encode()).hexdigest()
def commands(d):
 refs={r['rid']:r for r in d.get('references',{}).get('RefIds',[])}
 return [refs.get(v['rid'],{}) for v in d.get('m_interactableCommands',[])]
def true_flag_targets(fsm):
 result=set()
 for st in fsm.get('fsm',{}).get('states',[]):
  ad=st['actionData']
  for i,name in enumerate(ad.get('actionNames',[])):
   if name!='Actions.SetPersistentSceneTriggerEventFlag' or not ad['actionEnabled'][i]:continue
   start=ad['actionStartIndex'][i];end=ad['actionStartIndex'][i+1] if i+1<len(ad['actionNames']) else len(ad['paramName']);params={ad['paramName'][j]:(ad['paramDataType'][j],ad['paramDataPos'][j]) for j in range(start,end)}
   target=params.get('m_persistentSceneTriggerEvent');value=params.get('m_shouldSet')
   if not target or not value or target[0]!=5 or value[0]!=1:continue
   p=ad['unityObjectParams'][target[1]]
   if not p.get('m_FileID') and ad['byteData'][value[1]]==1:result.add(p['m_PathID'])
 return result
def enrich(catalog,game,audit_out,evidence=None):
 import UnityPy
 t=evidence if evidence is not None else json.loads((ROOT/'tools/special_acquisition170.json').read_text(encoding='utf8'))
 game=pathlib.Path(game);bundles=game/'Carpenter_Data/StreamingAssets/aa/StandaloneWindows64'
 for k,p in [('GameAssemblyHash','GameAssembly.dll'),('MetadataHash','Carpenter_Data/il2cpp_data/Metadata/global-metadata.dat'),('AddressablesHash','Carpenter_Data/StreamingAssets/aa/catalog.bin')]:
  if catalog[k]!=t[k] or digest(game/p)!=t[k]:raise ValueError('Special reward native fingerprint mismatch: '+k)
 for bn,h in t['Files'].items():
  if digest(bundles/bn)!=h:raise ValueError('Special reward resource changed: '+bn)
  if bn not in catalog['Files']:catalog['SharedFiles'][bn]=h
  elif catalog['Files'][bn]!=h:raise ValueError('Inconsistent scene resource: '+bn)
 scripts={o.path_id:o.read_typetree()['m_ClassName'] for o in UnityPy.load(str(bundles/'Script_monoscripts.bundle')).objects if o.type.name=='MonoScript'}
 @functools.lru_cache(maxsize=3)
 def load(bn):return UnityPy.load(str(bundles/bn))
 def verify(b):
  a=next(a for a in load(b['Bundle']).assets if a.name==b['Asset']);o=a.objects[b['Component']];d=o.read_typetree();cl=scripts.get(d.get('m_Script',{}).get('m_PathID')) if o.type.name=='MonoBehaviour' else o.type.name
  if cl!=b['Class'] or signature(d)!=b['StructureSHA256']:raise ValueError('Special reward structure mismatch: '+str(b['Component']))
  return d
 for b in t['PlayerContracts']:verify(b)
 index={s['Id']:s for s in catalog['Sources']};audit=[]
 def resource_policy(s,case):
  names={b['Bundle'] for b in case['Bindings']}|{'Script_monoscripts.bundle','scriptableobjects-static_assets_all.bundle'}
  if s['Kind']=='Upgrade':names|={b['Bundle'] for b in t['PlayerContracts']}
  p=s['Obligation'];p['ResourceFiles']={n:t['Files'][n] for n in sorted(names)}
  p['StructureSignature']=signature(case['Bindings']);return p
 for case in t['Birds']+t['Coffees']:
  s=index[case['Source']]
  if s['Keys']!=case['ExpectedKeys'] or s['Kind']!=case['ExpectedKind'] or not s['Obligation']['OwnershipReliable']:raise ValueError('Special reward identity changed: '+s['Id'])
  data={b['Component']:verify(b) for b in case['Bindings']}
  if s['Kind']=='Container':
   shoot=data[case['Shootable']];inter=data[case['Interactable']]
   if not shoot['m_Enabled'] or shoot.get('m_projectilesOnly',0)!=0 or shoot['m_interactable']['m_PathID']!=case['Interactable'] or not any(b['Class'].endswith('Collider2D') and data[b['Component']].get('m_Enabled') for b in case['Bindings']):raise ValueError('No audited damage/interaction entry: '+s['Id'])
   cs=commands(inter)
   if inter['m_reusableMode']!=0 or inter['m_resetInteractableCommands'] or not cs or cs[0].get('type',{}).get('class')!='InteractableLootContainerCommand' or cs[0]['data'].get('m_forcedItemToSpawn',{}).get('m_AssetGUID')!='c655ed0b4af7b3940bc69b8274f92c9a' or cs[0]['data']['m_forcedItemAmount']!=1:raise ValueError('Changed finite hanging reward: '+s['Id'])
   actual=[a['Id'] for a in catalog['Areas'] if s['Id'] in a['Sources']]
   if actual!=case['ExpectedAreas']:raise ValueError('Hanging reward area changed: '+s['Id'])
   p=resource_policy(s,case)
   if not p['LifecycleCertain']:raise ValueError('Hanging lifetime not closed: '+s['Id'])
   p['Acquisition']='EventPickup';s['AcquisitionVerified']=True;s['ShootableEntry']=True;p['Proof'].append('Audited native ShootableLootContainer -> settle -> EnableInteract -> finite original loot command; actual depletion remains independent')
   audit.append(dict(Source=s['Id'],Change='AuditedShootableEntry'))
  else:
   def component(go,cl):return next((b['Component'],data[b['Component']]) for b in case['Bindings'] if b['Class']==cl and data[b['Component']].get('m_GameObject',{}).get('m_PathID')==go)
   brewid,brew=component(case['BrewObject'],'PersistentSceneTriggerEvents');_,brewpdi=component(case['BrewObject'],'PersistentDataIdentifier');_,cuppdi=component(case['CupObject'],'PersistentDataIdentifier')
   _,maker=component(case['Object'],'Interactable');fsmid,fsm=component(case['Object'],'PlayMakerFSM')
   if brewpdi['m_guid']+':PersistentSceneTriggerEvents'!=case['BrewKey'] or cuppdi['m_guid']+':Interactable'!=case['CupKey'] or brewid not in true_flag_targets(fsm):raise ValueError('Coffee native PDI/brew binding changed: '+s['Id'])
   enabled=[x for x in brew.get('m_onSet',{}).get('m_PersistentCalls',{}).get('m_Calls',[]) if x.get('m_MethodName')=='SetActive' and x.get('m_Arguments',{}).get('m_BoolArgument') and not x['m_Target'].get('m_FileID')]
   if not any(x['m_Target']['m_PathID']==case['CupObject'] for x in enabled) or maker['m_reusableMode']!=0 or maker['m_resetInteractableCommands'] or not any(x.get('type',{}).get('class')=='InteractableSelfPlaymakerEventCommand' and x['data']['m_playmakerFSM']['m_PathID']==fsmid and x['data']['m_event']=='Start' for x in commands(maker)):raise ValueError('Coffee maker/cup chain changed: '+s['Id'])
   cup=next(data[b['Component']] for b in case['Bindings'] if b['Class']=='Interactable' and data[b['Component']]['m_GameObject']['m_PathID']==case['CupObject']);cs=commands(cup)
   if cup['m_reusableMode']!=0 or cup['m_resetInteractableCommands'] or [r.get('type',{}).get('class') for r in cs]!=['InteractableCharacterPlaymakerEventCommand','InteractableUnityEventCommand','InteractableDisableSelfCommand'] or cs[0]['data'].get('m_event')!='Interact/DrinkCoffeeCup' or not cs[0]['data']['m_waitForCompletion']:raise ValueError('Coffee consumption contract changed: '+s['Id'])
   if any(v!='indirect FSM activation' for v in s['ActivationReasons']):raise ValueError('Unclosed coffee lifetime: '+s['Id'])
   s['Coffee']=dict(Version=1,BrewKey=case['BrewKey'],CupKey=case['CupKey']);s['Keys']=[case['CupKey']]
   s['ActivationUnknown']=False;s['ActivationReasons']=[];p=resource_policy(s,case);p['LifecycleCertain']=True
   p['Proof'].append('Audited one-shot cup waits for DrinkCoffeeEnd permanent upgrade before final native Interactable.m_isDone; brewed flag is preparation only')
   audit.append(dict(Source=s['Id'],Change='CoffeeCupConsumed',Binding=s['Coffee']))
 for case in t['ScopedLifetimes']:
  s=index[case['Source']]
  for b in case['Bindings']:verify(b)
  if any(v!='indirect FSM activation' for v in s['ActivationReasons']):raise ValueError('Independent lifetime unknown retained: '+s['Id'])
  s['ActivationUnknown']=False;s['ActivationReasons']=[];p=resource_policy(s,case);p['LifecycleCertain']=True;p['Proof'].append(case['Proof'])
  if s['Kind']=='Item':s['NativeRemainder']=s['InitialPositive'] and not s['Repeatable']
  audit.append(dict(Source=s['Id'],Change='ScopedActivationLifetime'))
 catalog['Format']=8
 dest=pathlib.Path(audit_out);dest.mkdir(exist_ok=True,parents=True);(dest/'special-acquisition-audit.json').write_text(json.dumps(audit,ensure_ascii=False,indent=2),encoding='utf8')
 return catalog
