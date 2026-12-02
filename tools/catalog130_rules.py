"""Auditable, fail-closed resource rules for finite sources (no room/name allowlists)."""
import collections,re

def pid(p):return p.get('m_PathID',0) if isinstance(p,dict) else 0
def calls(value):
    if isinstance(value,dict):
        if 'm_TargetAssemblyTypeName' in value and 'm_MethodName' in value and value.get('m_CallState',2)!=0:yield value
        for v in value.values():yield from calls(v)
    elif isinstance(value,list):
        for v in value:yield from calls(v)

def progression(d,resolve_variable):
    """Return target activation functions. bool and int execute independently; within
    one controller the native delayed check is bool then int. Cross-controller order
    is deliberately NOT invented by this parser. Only total SetActive functions qualify.
    """
    output={};unknown=set()
    def branch(true,false,spec):
        values=collections.defaultdict(dict)
        for truth,data in ((True,true),(False,false)):
            for call in calls(data):
                target=call.get('m_Target',{});tid=pid(target)
                if target.get('m_FileID') or not tid:continue
                if call.get('m_MethodName')=='SetActive':
                    if call.get('m_Mode')==6:values[tid][truth]=bool(call.get('m_Arguments',{}).get('m_BoolArgument'))
                    else:unknown.add(tid)
                elif call.get('m_MethodName') in ('ReplaceItem','SetItemAmount','SetEnabledIfNotPickedup','set_enabled'):
                    # Component-level targets are considered separately by the caller.
                    if 'Renderer' not in call.get('m_TargetAssemblyTypeName',''):unknown.add(tid)
        for target,v in values.items():
            if set(v)!={True,False} or not spec:unknown.add(target);continue
            output[target]=dict(spec,Expected=True,TrueActive=v[True],FalseActive=v[False])
    var=d.get('m_variable',{});arr=d.get('m_variableArray',[])
    refs=([var] if pid(var) else [])+arr;names=[resolve_variable(p) for p in refs]
    valid=bool(names) and all(names) and not d.get('m_disableListener') and d.get('m_Enabled',1)
    spec=dict(Kind='VariableActivation',Keys=names) if valid else None
    for field,truth in (('m_enableGameObjects',True),('m_disableGameObjects',False)):
        for pp in d.get(field,[]):
            if valid:output[pid(pp)]=dict(spec,Expected=True,TrueActive=truth,FalseActive=not truth)
            else:unknown.add(pid(pp))
    # Native bool callback toggles the arrays before invoking the explicit events.
    branch(d.get('m_onTrueEvents',{}),d.get('m_onFalseEvents',{}),spec)
    int_name=resolve_variable(d.get('m_intVariable',{}))
    for event in d.get('m_intEvents',[]):
        spec=dict(Kind='IntegerActivation',Key=int_name,Threshold=event.get('m_value',0),Comparison=event.get('m_intCheckType',-1)) if int_name and event.get('m_intCheckType') in (0,1,2) and not d.get('m_disableListener') and d.get('m_Enabled',1) else None
        branch(event.get('m_onTrueEvent',{}),event.get('m_onFalseEvent',{}),spec)
    return output,unknown

# Native enemy behaviour families inspected in the existing Torso prefab/native evidence.
# Unknown scripts and item-capable actions still reject the entire closure.
ENEMY_SCRIPTS=set('AIBrain AIDangerSense AIFSMAttackStrategy AIHearing AISenses AIVision AIWanderStrategy AimTarget AnimationEventsHelper CharacterDamageRage CharacterDirection CharacterEffectEvents CharacterFSMUtilities CharacterHealth CharacterHitReact CharacterIdentifier CharacterMovement CharacterNecromancy CharacterRandomizedScale CharacterShadersManager CharacterStance DamageCollider DamageModifierZone DifficultyToggle EnemyPresence GhostTrailSprites ObjectVisibility PersistentDataIdentifier PlayMakerFSM PlayMakerFixedUpdate PlaymakerFSMPersistent PolygonColliderSpriteMatcher SpriteAnim SpriteAnimNodeFollower SpriteAnimNodes SpriteAtlasUVRemapper SpriteWarpDuplicate StatusEffectReceiver StumbleCollider SurfaceType'.split())
ENEMY_ACTIONS=set('AIAttackBehavior AllowMovementCharacterPassthrough ApplyHitReact BlockAIAbilityCooldowns BlockHitReact CheckFSMStartingEvent CheckLastHitImpactType ClearFSMStartingEvent DiedFromWeakpoint DisableDamageCollidersOnExit DropMeleeWeapon EnableStumbleCollider FlipCharacterDirection ForgetTarget HasTarget InitializeReviveCheck InputAIAbility InputSprint IsDead IsFacingWall IsFalling IsGrounded IsMovingHorizontally IsStatusEffectActive IsTargetWithinRange OverrideDeadEvent OverrideHitReactEvent OverrideKnockdownEvent PlaySpriteAnimation RemapFloat Revive SetAICanAttack SetAIVisionScalar SetAllAbilityCooldown SetCharacterStance SetDamageReceivedMulitplier SetIsTurning SetSprint SetZDepthCharacterOffset SetupDeadPhysics StatusEffectTempMultiplier StopAllMovement UpdateCharacterDirection UpdateFromPersistentDataStore AnimatedCurveMovementAction CharacterMovementAction ForcedCharacterMovementAction ActivateGameObject BoolTest EnableBehaviour FinishFSM RandomWait RunFSM SendEvent SendRandomEvent SetSpriteColor TweenColor TweenFade Wait MomentumMovementAction'.split())
ENEMY_ACTIONS.add('PlayAudioEvent') # Torso_AmbushIdleAudio external template independently resolved.

def enemy_closure(key,api,seen=None):
    """Resolve every component, child and external FSM template; reject finite reward
    components, nested spawners, unknown scripts/actions or unresolved references."""
    seen=set() if seen is None else seen
    if not key:return False,[]
    if key in seen:return True,[]
    seen.add(key);obj=api['resolve'](key)
    if obj is None:return False,[]
    d=obj.read_typetree();asset=obj.assets_file;proof=[list(key)]
    if obj.type.name=='GameObject':
        for cp in d.get('m_Component',[]):
            ok,more=enemy_closure(api['ref'](asset,cp['component']),api,seen);proof+=more
            if not ok:return False,proof
    elif obj.type.name=='Transform':
        for ch in d.get('m_Children',[]):
            tr=api['tree'](api['ref'](asset,ch))
            if not tr:return False,proof
            ok,more=enemy_closure(api['ref'](asset,tr['m_GameObject']),api,seen);proof+=more
            if not ok:return False,proof
    elif obj.type.name=='MonoBehaviour':
        cc=api['class'](d)
        if cc not in ENEMY_SCRIPTS|{'FsmTemplate'}:return False,proof
        if pid(d.get('m_GameObject')):
            ok,more=enemy_closure(api['ref'](asset,d['m_GameObject']),api,seen);proof+=more
            if not ok:return False,proof
        for call in calls(d):
            if re.search('Spawn|Create|Pickup|Item|Reward|Collect',call.get('m_MethodName','')):return False,proof
            if call.get('m_MethodName') in ('SetActive','set_enabled') and pid(call.get('m_Target')):
                ok,more=enemy_closure(api['ref'](asset,call['m_Target']),api,seen);proof+=more
                if not ok:return False,proof
        for st in d.get('fsm',d.get('fsmTemplate',{})).get('states',[]):
            ad=st.get('actionData',{})
            if any(n.split('.')[-1] not in ENEMY_ACTIONS for n in ad.get('actionNames',[])):return False,proof
            if any(n.endswith(('.ActivateGameObject','.EnableBehaviour')) for n in ad.get('actionNames',[])):
                targets=list(ad.get('fsmGameObjectParams',[]))+[p.get('gameObject',{}) for p in ad.get('fsmOwnerDefaultParams',[]) if p.get('ownerOption')==1]
                for target in targets:
                    if target.get('useVariable'):return False,proof
                    if pid(target.get('value')):
                        ok,more=enemy_closure(api['ref'](asset,target['value']),api,seen);proof+=more
                        if not ok:return False,proof
            for control in ad.get('fsmTemplateControlParams',[]):
                ok,more=enemy_closure(api['ref'](asset,control.get('target',{})),api,seen);proof+=more
                if not ok:return False,proof
    elif obj.type.name not in {'Animator','Rigidbody2D','CapsuleCollider2D','PolygonCollider2D','BoxCollider2D','CircleCollider2D','SpriteRenderer','MeshRenderer','MeshFilter','ParticleSystem','ParticleSystemRenderer'}:return False,proof
    return True,proof
