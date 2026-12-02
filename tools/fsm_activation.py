"""Decode only an enabled ActivateGameObject action's own gameObject parameter."""
def activation_targets(ad,caller=None):
    targets=set();dynamic=False
    names=ad.get('actionNames',[])
    for i,name in enumerate(names):
        if name!='HutongGames.PlayMaker.Actions.ActivateGameObject':continue
        enabled=ad.get('actionEnabled',[])
        if i>=len(enabled):dynamic=True;continue
        if not enabled[i]:continue
        try:
            start=ad['actionStartIndex'][i]
            end=ad['actionStartIndex'][i+1] if i+1<len(names) else len(ad['paramName'])
            slots=[j for j in range(start,end) if ad['paramName'][j]=='gameObject']
            if len(slots)!=1:dynamic=True;continue
            j=slots[0];typ,pos=ad['paramDataType'][j],ad['paramDataPos'][j]
            if typ==20:
                owner=ad['fsmOwnerDefaultParams'][pos]
                mode=owner.get('ownerOption')
                if mode==0:
                    if caller is None:dynamic=True
                    else:targets.add(caller)
                    continue
                if mode!=1:dynamic=True;continue
                target=owner['gameObject']
            elif typ==19:target=ad['fsmGameObjectParams'][pos]
            else:dynamic=True;continue
            if target.get('useVariable'):dynamic=True;continue
            p=target.get('value',{})
            if p.get('m_FileID'):dynamic=True
            elif p.get('m_PathID'):targets.add(p['m_PathID'])
        except (KeyError,IndexError,TypeError):dynamic=True
    return targets,dynamic
