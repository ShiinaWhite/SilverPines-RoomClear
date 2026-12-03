import copy, pathlib, sys, unittest
sys.path.insert(0, str(pathlib.Path(__file__).resolve().parents[1]/'tools'))
from catalog201_rules import Scene, prove_deferred, prove_fallback, prove_false_gate, signature, verify_binding

def ptr(n, external=0): return dict(m_FileID=external, m_PathID=n)
def event(target, value=True, method='SetActive'):
    return dict(m_PersistentCalls=dict(m_Calls=[dict(m_Target=ptr(target),m_TargetAssemblyTypeName='Synthetic.Component',m_MethodName=method,m_Mode=6,m_Arguments=dict(m_BoolArgument=value),m_CallState=2)]))
def commands(*values):
    return dict(m_interactableCommands=[dict(rid=i) for i in range(len(values))],references=dict(RefIds=[dict(rid=i,type={'class':c},data=d) for i,(c,d) in enumerate(values)]))
def add(rows, i, cl, go=0, **data):
    rows.append(dict(Id=i,Class=cl,Data=dict(m_Enabled=1,**({'m_GameObject':ptr(go)} if go else {}),**data)))
def host(rows,g,parent=0,active=True,x=0):
    add(rows,g,'GameObject',m_IsActive=active,m_Layer=11)
    add(rows,g+100,'Transform',g,m_Father=ptr(parent+100 if parent else 0),m_LocalPosition=dict(x=x,y=0.,z=0.),m_LocalScale=dict(x=1.,y=1.,z=1.),m_LocalRotation=dict(x=0.,y=0.,z=0.,w=1.))

class Exploration201Rules(unittest.TestCase):
    def deferred(self):
        rows=[];host(rows,1);host(rows,2,1,False);host(rows,3,2);host(rows,4,1)
        add(rows,10,'PersistentSceneTriggerEvents',4,m_initialValue=False,m_enableGameObjects=[ptr(2)])
        add(rows,11,'Interactable',3,m_reusableMode=0,m_resetInteractableCommands=[],**commands(('InteractablePickupItemCommand',dict(m_itemPickup=ptr(12))),('InteractableUnityEventCommand',dict(finish=event(66,method='SetCleared')))))
        add(rows,12,'ItemPickup',3,m_itemAmountRange=dict(x=1,y=1))
        add(rows,13,'PersistentDataIdentifier',3,m_guid='reward');add(rows,14,'PersistentDataIdentifier',4,m_guid='producer')
        case=dict(Producer=10,ProducerGO=4,RewardGO=3,RewardInteraction=11,Pickup=12,InactiveParent=2,ProducerKey='producer:PersistentSceneTriggerEvents')
        objective=dict(Component=66,Completion=dict(Key='reward:Interactable'))
        return rows,case,objective
    def reject_deferred(self,mutation):
        rows,c,o=self.deferred();mutation({r['Id']:r for r in rows},c,o)
        self.assertRaises(ValueError,prove_deferred,Scene(rows),c,o)
    def test_deferred_proves_actual_predecessor_and_endpoint(self):
        rows,c,o=self.deferred();prove_deferred(Scene(rows),c,o)
    def test_deferred_disabled_producer(self):self.reject_deferred(lambda b,c,o:b[10]['Data'].update(m_Enabled=0))
    def test_deferred_missing_enable_edge(self):self.reject_deferred(lambda b,c,o:b[10]['Data'].update(m_enableGameObjects=[]))
    def test_deferred_wrong_producer_identity(self):self.reject_deferred(lambda b,c,o:b[14]['Data'].update(m_guid='other'))
    def test_deferred_repeatable_endpoint(self):self.reject_deferred(lambda b,c,o:b[11]['Data'].update(m_reusableMode=2))
    def test_deferred_wrong_pickup_target(self):self.reject_deferred(lambda b,c,o:b[11]['Data']['references']['RefIds'][0]['data'].update(m_itemPickup=ptr(99)))
    def test_deferred_unexecuted_cleared_reference(self):self.reject_deferred(lambda b,c,o:b[11]['Data'].update(m_interactableCommands=[dict(rid=0)]))
    def test_deferred_zero_reward(self):self.reject_deferred(lambda b,c,o:b[12]['Data'].update(m_itemAmountRange=dict(x=0,y=0)))
    def fallback(self):
        rows=[];host(rows,1);host(rows,3,1,x=-3.)
        add(rows,301,'Interactable',3,m_reusableMode=0,m_resetInteractableCommands=[],**commands(('InteractableLootContainerCommand',{})))
        add(rows,302,'BoxCollider2D',3);add(rows,303,'PersistentDataIdentifier',3,m_guid='reward')
        c=dict(Host=3,Interaction=301,Collider=302,Scene='synthetic',AreaRefs=['left'])
        s=dict(Kind='Container',Ownership='NearestFallback',Keys=['synthetic:reward:InteractableCommand:0'],Obligation=dict(OwnershipReliable=False))
        maps=[dict(Id=i,Data=dict(m_Name=n,m_inLevelData=dict(m_isSubMap=True,m_mapBoundsSize=dict(x=4.,y=4.),m_mapBoundsOffset=dict(x=x,y=0.)))) for i,n,x in [(1001,'left',0.),(1002,'right',8.)]]
        level=dict(m_mapAreaMetadatas=[ptr(1001),ptr(1002)])
        return rows,c,s,level,maps
    def reject_fallback(self,mutation):
        rows,c,s,l,m=self.fallback();mutation({r['Id']:r for r in rows},c,s,l,m)
        self.assertRaises(ValueError,prove_fallback,Scene(rows),c,s,l,m)
    def test_native_fallback_uses_serialized_order_and_geometry(self):
        rows,c,s,l,m=self.fallback();prove_fallback(Scene(rows),c,s,l,m)
    def test_fallback_disabled_entry(self):self.reject_fallback(lambda b,c,s,l,m:b[302]['Data'].update(m_Enabled=0))
    def test_fallback_wrong_scoped_key(self):self.reject_fallback(lambda b,c,s,l,m:s.update(Keys=['wrong']))
    def test_fallback_changed_transform(self):self.reject_fallback(lambda b,c,s,l,m:b[103]['Data']['m_LocalPosition'].update(x=8.))
    def test_fallback_changed_expected_area(self):self.reject_fallback(lambda b,c,s,l,m:c.update(AreaRefs=['right']))
    def test_fallback_external_geometry_pointer(self):self.reject_fallback(lambda b,c,s,l,m:l.update(m_mapAreaMetadatas=[ptr(1001,1),ptr(1002)]))
    def test_fallback_repeatable_command(self):self.reject_fallback(lambda b,c,s,l,m:b[301]['Data'].update(m_reusableMode=2))
    def false_gate(self):
        rows=[];host(rows,1);host(rows,4,1);host(rows,3,4)
        add(rows,400,'ProgressionVariableEvents',4,m_variable=ptr(900,1),m_variableArray=[],m_disableListener=False,m_intVariable=ptr(0),m_intEvents=[],m_onTrueEvents=event(4),m_onFalseEvents=event(4,False))
        return rows,dict(Controller=400,ControllerGO=4,Host=3,Variable='stage'),dict(Obligation=dict(LifecycleCertain=False))
    def reject_gate(self,mutation):
        rows,c,s=self.false_gate();mutation(rows,{r['Id']:r for r in rows},c,s)
        self.assertRaises(ValueError,prove_false_gate,Scene(rows),c,s,lambda p:'stage' if p==ptr(900,1) else None)
    def test_false_branch_keeps_true_lifecycle_protection(self):
        rows,c,s=self.false_gate();g=prove_false_gate(Scene(rows),c,s,lambda p:'stage' if p==ptr(900,1) else None);self.assertFalse(g['FalseActive']);self.assertFalse(s['Obligation']['LifecycleCertain'])
    def test_false_listener_disabled(self):self.reject_gate(lambda rows,b,c,s:b[400]['Data'].update(m_disableListener=True))
    def test_false_branch_not_total(self):self.reject_gate(lambda rows,b,c,s:b[400]['Data'].update(m_onFalseEvents={}))
    def test_false_branch_wrong_variable(self):self.reject_gate(lambda rows,b,c,s:b[400]['Data'].update(m_variable=ptr(901,1)))
    def test_false_branch_inactive_ancestor(self):self.reject_gate(lambda rows,b,c,s:b[1]['Data'].update(m_IsActive=False))
    def test_false_branch_alternate_activation(self):self.reject_gate(lambda rows,b,c,s:add(rows,500,'TriggerEvents',1,event=event(3)))
    def test_false_branch_does_not_relax_true_history(self):self.reject_gate(lambda rows,b,c,s:s['Obligation'].update(LifecycleCertain=True))
    def test_resource_structure_changed(self):
        row=dict(Class='Synthetic',Data={'value':1});binding=dict(Component=1,Class='Synthetic',StructureSHA256=signature(row['Data']));verify_binding(binding,row);row['Data']['value']=2;self.assertRaises(ValueError,verify_binding,binding,row)
    def test_resource_component_type_changed(self):
        row=dict(Class='Synthetic',Data={});binding=dict(Component=1,Class='Other',StructureSHA256=signature({}));self.assertRaises(ValueError,verify_binding,binding,row)
