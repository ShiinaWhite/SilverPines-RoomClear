"""Index fixed pickup objects in a native collectible's inspection scene, without loading it."""
import pathlib,collections,re

UI_TYPES={'EventSystem','TextMeshProUGUI','Image','RawImage','Button','TrueShadow','DropShadow','CanvasScaler','ContentSizeFitter','GraphicRaycaster','LayoutElement','HorizontalLayoutGroup','VerticalLayoutGroup','GridLayoutGroup','RectMask2D','Mask','InputActionAsset','InputActionReference','InputSystemUIInputModule','LocalizeStringEvent','LocalizeTMPFontEvent',
 'MinigameUIParallax','UIMinigameHighlight','MinigamePhotoController','MinigameInteractor','MinigameInputPrompts','MinigameHoverTextTooltipPanel','MinigameActiveHighlightFocus','CursorInteractHighlightController','UltraWideBorders','UIUserCanvasScaler','InputPrompt','ExaminationInfoDisplay','GamepadCursorMagnetismTarget',
 'PersistentDataIdentifier','Interactable','ItemPickup','LorePickup','PersistentSceneTriggerEvents','ObjectVisibility','MinigameScene','AudioTrigger','PlayMakerFSM',
 'ProgressionVariableEvents','AnimatedInputPrompt','MinigameInteractiveDial','MinigameSafeExternalDial','Shape'}

def event_calls(value):
    if isinstance(value,dict):
        if 'm_TargetAssemblyTypeName' in value and 'm_MethodName' in value:yield value
        for child in value.values():yield from event_calls(child)
    elif isinstance(value,list):
        for child in value:yield from event_calls(child)

def inspect(metadata,host_guid,host_scene,host_go,regions,api):
    guid=metadata.get('m_sceneAssetReference',{}).get('m_AssetGUID')
    if not guid or len(api['address'].keys.get(guid,[]))!=1:return None,'unresolved inspection scene'
    loc=api['address'].location(api['address'].keys[guid][0]);env=None
    for dependency in loc['Dependencies']:
        name=re.split(r'[/\\]',api['address'].location(dependency)['Internal'])[-1]
        if not name.startswith('scenes-') or not name.endswith('.unity.bundle'):continue
        candidate=api['load'](name)
        if any(str(key).lower()==loc['Internal'].lower() for key in candidate.container):env=candidate;break
    if env is None:return None,'missing inspection scene bundle'
    scene=pathlib.PurePosixPath(loc['Internal']).stem;sources=[];details=[]
    for asset in env.assets:
        gos={};mb={};bygo=collections.defaultdict(list)
        for obj in asset.objects.values():
            if obj.type.name=='GameObject':gos[obj.path_id]=obj.read_typetree()
            if obj.type.name=='MonoBehaviour':
                data=obj.read_typetree();cc=api['class'](data);mb[obj.path_id]=(cc,data);bygo[api['pid'](data.get('m_GameObject'))].append((cc,data))
        if not gos:continue
        def component(go,cls):return next((d for cc,d in bygo.get(go,[]) if cc==cls),None)
        roots=[go for go in gos if component(go,'MinigameScene')]
        if len(roots)!=1:return None,'inspection namespace marker unresolved'
        unknown={cc for cc,d in mb.values() if cc not in UI_TYPES}
        if unknown:return None,'unsupported inspection script: '+','.join(sorted(unknown))
        for cc,d in mb.values():
            if any(re.search('Spawn|CreateObject|AddItem|GiveItem|GenerateItem|SetItemPickup|AddComponent',call.get('m_MethodName','')) for call in event_calls(d)):
                return None,'inspection callback may create sources'
            if cc=='PlayMakerFSM':
                actions={n for state in d.get('fsm',{}).get('states',[]) for n in state.get('actionData',{}).get('actionNames',[])}
                if any(re.search('Spawn|CreateObject|AddItem|GiveItem|GenerateItem|SetItemPickup|AddComponent',n) for n in actions):return None,'inspection FSM may create sources'
        for go in gos:
            inter=component(go,'Interactable')
            if inter:
                for command in inter.get('references',{}).get('RefIds',[]):
                    kind=command.get('type',{}).get('class','')
                    if kind in ('InteractableLootContainerCommand','InteractablePickupCollectableCommand','InteractablePickupMoneyCommand','InteractableMinigameCommand'):return None,'unsupported nested reward command: '+kind
            for kind,cls in [('Item','ItemPickup'),('Lore','LorePickup')]:
                data=component(go,cls)
                if not data:continue
                pdi=component(go,'PersistentDataIdentifier')
                if not pdi or not pdi.get('m_guid'):return None,'inspection pickup has no persistent identity'
                item=api['tree'](api['ref'](asset,data.get('m_itemType',{}))) if kind=='Item' else None
                lore=api['tree'](api['ref'](asset,data.get('m_loreItem',{}))) if kind=='Lore' else None
                amount=data.get('m_itemAmountRange',{})
                positive=api['is_item'](item) and 0<amount.get('x',0)<=amount.get('y',0) if kind=='Item' else bool(lore and lore.get('m_saveToLoreInventory'))
                if kind=='Item' and not api['is_item'](item):return None,'inspection item definition unresolved'
                source=dict(Id=f'{host_scene}/{host_go}/Inspection/{scene}/{go}/{kind}',Scene=scene,Name=gos[go]['m_Name'],Kind=kind,Ownership='InspectionHost',Keys=[f'{host_guid}:{pdi["m_guid"]}:{cls}'],Icons=[],CompletionId='',Gates=[],ActivationUnknown=True,ActivationReasons=['inspection interaction lifecycle'],Repeatable=False,GuaranteedLoot=False,RegionCertain=len(regions)==1 and api.get('host_certain',True),NativeRemainder=False,Loot=None,InitialPositive=bool(positive),UnwiredVisual=False,NoCollectibleDefinition=bool(kind=='Lore' and not api['pid'](data.get('m_loreItem'))),NativeExact=True,StateStore='native inspection namespace',InspectionHost=host_scene,AcquisitionVerified=True,InspectionProxy=False,InspectionAudited=False,IconCompletionTrusted=False)
                sources.append(source);details.append(dict(Source=source['Id'],Scene=scene,Object=go,Host=host_guid,NativeKey=source['Keys'][0],Definition=data))
    return (sources,details),'indexed native inspection pickups' if sources else 'audited puzzle-only inspection; level rewards indexed separately'
