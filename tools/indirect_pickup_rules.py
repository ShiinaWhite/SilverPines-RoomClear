"""Offline proof of a dialogue callback's one-shot, independently depleted pickup.

No save input, names, room colours or new runtime state. Unsupported chains stay
unproven. Trigger state is access, never applicability or reward completion.
"""
from catalog130_rules import calls

def pid(p):return p.get('m_PathID',0) if isinstance(p,dict) else 0
def local(p):return bool(pid(p)) and not p.get('m_FileID')

def discover(rows):
    from catalog140_rules import commands,refs,signature
    by={r['Id']:r for r in rows}
    if len(by)!=len(rows):return []
    gos={r['Id']:r['Data'] for r in rows if r['Class']=='GameObject'}
    trs={pid(r['Data'].get('m_GameObject')):r['Data'] for r in rows if r['Class']=='Transform'}
    def lineage(g):
        result=[]
        while g in gos and g not in result:
            result.append(g);g=pid(by.get(pid(trs.get(g,{}).get('m_Father')),{}).get('Data',{}).get('m_GameObject'))
        return result
    def identity(g):
        ids=[r for r in rows if r['Class']=='PersistentDataIdentifier' and pid(r['Data'].get('m_GameObject'))==g]
        return ids[0] if len(ids)==1 and ids[0]['Data'].get('m_guid') and ids[0]['Data'].get('m_Enabled',1) else None
    def target(p,cl):
        r=by.get(pid(p)) if local(p) else None
        return r if r and r['Class']==cl and r['Data'].get('m_Enabled',1) else None
    allcalls=[c for r in rows for c in calls(r['Data'])]
    result=[]
    for host in (r for r in rows if r['Class']=='Interactable' and r['Data'].get('m_Enabled',1)):
        hg=pid(host['Data'].get('m_GameObject'));hp=lineage(hg)
        surfaces=[r for r in rows if r['Class'].endswith('Collider2D') and pid(r['Data'].get('m_GameObject'))==hg and r['Data'].get('m_Enabled',1)]
        if not hp or not gos[hg].get('m_IsActive') or gos[hg].get('m_Layer')!=11 or not surfaces or not identity(hg) or host['Data'].get('m_requiresItemForInteract',{}).get('m_PathID'):continue
        cs=commands(host['Data'])
        # A preceding command could gate or abort the dialogue. Only the audited
        # first command's finite initial dialogues qualify, never end-loop events.
        if not cs or cs[0].get('type',{}).get('class')!='InteractableDialogueCommand':continue
        for index,dialogue in enumerate(cs[0]['data'].get('m_dialogues',[])):
            if not pid(dialogue.get('m_dialogue')):continue
            for event in calls(dialogue.get('m_settings',{}).get('m_onDialogueFinished',{})):
                if event['m_MethodName']!='SetState' or event.get('m_Mode')!=6 or not event.get('m_Arguments',{}).get('m_BoolArgument'):continue
                trigger=target(event['m_Target'],'PersistentSceneTriggerEvents')
                if not trigger or trigger['Data'].get('m_initialValue'):continue
                tg=pid(trigger['Data'].get('m_GameObject'));ti=identity(tg)
                if not ti:continue
                for force in calls(trigger['Data'].get('m_onSetTransition',{})):
                    if force['m_MethodName']!='ForcePlayerInteract' or force.get('m_Mode')!=1:continue
                    inter=target(force['m_Target'],'Interactable')
                    if not inter or inter['Data'].get('m_reusableMode')!=0 or inter['Data'].get('m_resetInteractableCommands'):continue
                    pickup_commands=commands(inter['Data'])
                    if [c.get('type',{}).get('class') for c in pickup_commands]!=['InteractablePickupItemCommand','InteractableDisableSelfCommand']:continue
                    pickup=target(pickup_commands[0]['data'].get('m_itemPickup'),'ItemPickup')
                    if not pickup:continue
                    g=pid(pickup['Data'].get('m_GameObject'));pp=lineage(g);pi=identity(g)
                    if pid(inter['Data'].get('m_GameObject'))!=g or not pi or not local(pickup['Data'].get('m_GameObject')):continue
                    amount=pickup['Data'].get('m_itemAmountRange',{})
                    if amount.get('x',0)<=0 or amount.get('x')!=amount.get('y') or not pid(pickup['Data'].get('m_itemType')):continue
                    # The host and reward share every controlling ancestor. Only
                    # baked-active, uncontrolled local access nodes may intervene.
                    if len(hp)<2 or hp[1] not in pp or pp[pp.index(hp[1]):]!=hp[1:]:continue
                    access=pp[:pp.index(hp[1])]
                    if tg not in access or any(not gos[a].get('m_IsActive') for a in access):continue
                    if any(r['Class']=='ProgressionVariableEvents' and pid(r['Data'].get('m_GameObject')) in access+[hg] for r in rows):continue
                    if any(c['m_MethodName']=='SetActive' and local(c['m_Target']) and pid(c['m_Target']) in access+[hg] for c in allcalls):continue
                    if any(local(p) and pid(p) in access+[hg] for r in rows if r['Class']=='PlayMakerFSM' for k,v in r['Data'].items() if k not in ['m_GameObject','m_Script'] for p in refs(v)):continue
                    # No refilling, reset-to-false or opaque FSM writer can turn
                    # the one-shot transition into a recurring reward.
                    if any(local(c['m_Target']) and pid(c['m_Target'])==pickup['Id'] and c['m_MethodName'] in ['ReplaceItem','SetItemAmount','set_ItemAmount','Reset'] for c in allcalls):continue
                    if any(local(c['m_Target']) and pid(c['m_Target'])==trigger['Id'] and c['m_MethodName']=='SetState' and not(c.get('m_Mode')==6 and c.get('m_Arguments',{}).get('m_BoolArgument')) for c in allcalls):continue
                    if any(local(p) and pid(p) in [pickup['Id'],trigger['Id']] for r in rows if r['Class']=='PlayMakerFSM' for p in refs(r['Data'])):continue
                    if any(c.get('type',{}).get('class')=='InteractableSetPersistentSceneStateTriggerCommand' and local(c.get('data',{}).get('m_sceneState')) and pid(c['data']['m_sceneState'])==trigger['Id'] and not c['data'].get('m_value') for r in rows if r['Class']=='Interactable' for c in commands(r['Data'])):continue
                    bindings=[host,identity(hg),trigger,ti,inter,pickup,pi,*surfaces]
                    result.append(dict(GO=g,Host=host['Id'],Dialogue=index,Trigger=trigger['Id'],PickupInteraction=inter['Id'],Pickup=pickup['Id'],Key=pi['Data']['m_guid']+':ItemPickup',InitialAmount=amount['x'],StructureSignature=signature(bindings)))
    return result

def apply(source,binding,resource_files):
    """Only fill an unresolved acquisition; never alter eligibility or depletion."""
    p=source.get('Obligation',{})
    if source.get('Kind')!='Item' or source.get('Keys')!=[binding['Key']] or not source.get('InitialPositive') or source.get('Repeatable') or source.get('ActivationUnknown') or not p.get('OwnershipReliable') or not p.get('LifecycleCertain') or p.get('Acquisition')!='Unknown' or p.get('RewardLifetime')!='Finite':return False
    if not resource_files or any(not h for h in resource_files.values()):return False
    p['Acquisition']='EventPickup'
    p['StructureSignature']=binding['StructureSignature']
    p['ResourceFiles']=dict(sorted(resource_files.items()))
    p['Proof'].append(f"Audited dialogue host {binding['Host']} initial dialogue {binding['Dialogue']} finished -> persistent trigger {binding['Trigger']} transition -> forced one-shot interaction {binding['PickupInteraction']} -> independent ItemPickup {binding['Pickup']}; shared applicability, fixed positive amount, no replenishment; trigger/dialogue state is not reward depletion")
    return True
