import unittest,copy,pathlib,sys
sys.path.insert(0,str(pathlib.Path(__file__).resolve().parents[1]/'tools'))
from indirect_pickup_rules import discover,apply

def ptr(n):return dict(m_FileID=0,m_PathID=n)
def event(target,method,value=True,mode=6):return dict(m_PersistentCalls=dict(m_Calls=[dict(m_Target=ptr(target),m_TargetAssemblyTypeName='Synthetic.Component',m_MethodName=method,m_Mode=mode,m_Arguments=dict(m_BoolArgument=value),m_CallState=2)]))
def command_list(*items):return dict(m_interactableCommands=[dict(rid=i+1) for i in range(len(items))],references=dict(RefIds=[dict(rid=i+1,type=dict(**{'class':cl}),data=d) for i,(cl,d) in enumerate(items)]))
def fixture():
 rows=[]
 def add(i,cl,go=0,**d):
  row=dict(Id=i,Class=cl,Data=dict(m_Enabled=1,**({'m_GameObject':ptr(go)} if go else {}),**d));rows.append(row);return row
 for g in [1,2,3,10,20]:add(g,'GameObject',m_Name='arbitrary',m_IsActive=True,m_Layer=11)
 for tid,go,parent in [(101,1,110),(102,2,103),(103,3,110),(110,10,120),(120,20,0)]:add(tid,'Transform',go,m_Father=ptr(parent))
 add(201,'Interactable',1,**command_list(('InteractableDialogueCommand',dict(m_dialogues=[dict(m_dialogue=ptr(900),m_settings=dict(m_onDialogueFinished=event(202,'SetState')))]))))
 add(301,'BoxCollider2D',1)
 for i,g in [(401,1),(402,2),(403,3)]:add(i,'PersistentDataIdentifier',g,m_guid='identity-'+str(g))
 add(202,'PersistentSceneTriggerEvents',3,m_initialValue=False,m_onSetTransition=event(203,'ForcePlayerInteract',mode=1))
 add(203,'Interactable',2,m_reusableMode=0,m_resetInteractableCommands=[],**command_list(('InteractablePickupItemCommand',dict(m_itemPickup=ptr(204))),('InteractableDisableSelfCommand',{})))
 add(204,'ItemPickup',2,m_itemAmountRange=dict(x=4,y=4),m_itemType=ptr(901))
 return rows
class IndirectPickupRules(unittest.TestCase):
 def setUp(self):self.rows=fixture();self.by={r['Id']:r for r in self.rows}
 def reject(self):self.assertEqual(discover(self.rows),[])
 def test_valid_chain_and_independent_depletion(self):
  b=discover(self.rows);self.assertEqual(len(b),1);self.assertEqual((b[0]['GO'],b[0]['Key'],b[0]['InitialAmount']),(2,'identity-2:ItemPickup',4))
 def test_names_do_not_control_recognition(self):
  for r in self.rows:r['Data']['m_Name']='unrelated-name'
  self.assertEqual(len(discover(self.rows)),1)
 def test_disabled_surface(self):self.by[301]['Data']['m_Enabled']=0;self.reject()
 def test_disabled_dialogue_host(self):self.by[201]['Data']['m_Enabled']=0;self.reject()
 def test_missing_finished_callback(self):self.by[201]['Data']['references']['RefIds'][0]['data']['m_dialogues'][0]['m_settings']={};self.reject()
 def test_trigger_without_force(self):self.by[202]['Data']['m_onSetTransition']={};self.reject()
 def test_repeatable_reward_host(self):self.by[203]['Data']['m_reusableMode']=2;self.reject()
 def test_zero_reward(self):self.by[204]['Data']['m_itemAmountRange']=dict(x=0,y=0);self.reject()
 def test_nonfixed_reward(self):self.by[204]['Data']['m_itemAmountRange']=dict(x=1,y=4);self.reject()
 def test_missing_identity(self):self.by[402]['Class']='Unknown';self.reject()
 def test_disabled_pickup(self):self.by[204]['Data']['m_Enabled']=0;self.reject()
 def test_force_dialogue_without_item(self):self.by[203]['Data'].update(command_list(('InteractableDialogueCommand',{})));self.reject()
 def test_external_trigger_not_local_alias(self):self.by[201]['Data']['references']['RefIds'][0]['data']['m_dialogues'][0]['m_settings']['m_onDialogueFinished']['m_PersistentCalls']['m_Calls'][0]['m_Target']['m_FileID']=3;self.reject()
 def test_wrong_trigger_type(self):self.by[202]['Class']='TriggerEvents';self.reject()
 def test_disabled_callback(self):self.by[201]['Data']['references']['RefIds'][0]['data']['m_dialogues'][0]['m_settings']['m_onDialogueFinished']['m_PersistentCalls']['m_Calls'][0]['m_CallState']=0;self.reject()
 def test_repeat_loop_is_not_initial_reward(self):
  d=self.by[201]['Data']['references']['RefIds'][0]['data'];d['m_endLoopSettings']=dict(m_endLoopDialogues=d.pop('m_dialogues'));self.reject()
 def test_quantity_reset_rejects_finite_proof(self):self.by[202]['Data']['m_onSet']=event(204,'SetItemAmount');self.reject()
 def test_trigger_reset_rejects_one_shot(self):self.by[202]['Data']['m_onNotSet']=event(202,'SetState',False);self.reject()
 def test_fsm_ref_to_pickup_is_opaque_writer(self):self.rows.append(dict(Id=999,Class='PlayMakerFSM',Data=dict(target=ptr(204))));self.reject()
 def test_reward_and_npc_different_applicability(self):
  self.by[101]['Data']['m_Father']=ptr(120);self.rows.append(dict(Id=999,Class='ProgressionVariableEvents',Data=dict(m_GameObject=ptr(10))));self.reject()
 def test_inactive_local_access(self):self.by[3]['Data']['m_IsActive']=False;self.reject()
 def test_missing_dialogue_asset(self):self.by[201]['Data']['references']['RefIds'][0]['data']['m_dialogues'][0]['m_dialogue']=ptr(0);self.reject()
 def test_commands_are_runtime_order_not_reference_order(self):
  self.by[203]['Data']['references']['RefIds'].reverse();self.assertEqual(len(discover(self.rows)),1)
 def source(self):return dict(Kind='Item',Keys=['identity-2:ItemPickup'],InitialPositive=True,Repeatable=False,ActivationUnknown=False,Obligation=dict(OwnershipReliable=True,LifecycleCertain=True,Acquisition='Unknown',RewardLifetime='Finite',Proof=[],ApplicabilityGates=[dict(Key='plot')]))
 def test_apply_changes_proof_only(self):
  s=self.source();before=copy.deepcopy(s);self.assertTrue(apply(s,discover(self.rows)[0],{'scene':'hash'}));self.assertEqual(s['Obligation']['Acquisition'],'EventPickup');self.assertEqual(s['Obligation']['ApplicabilityGates'],before['Obligation']['ApplicabilityGates']);self.assertEqual(s['Keys'],before['Keys']);self.assertNotIn('RewardKeys',s)
 def test_unproven_current_applicability_not_promoted(self):s=self.source();s['Obligation']['LifecycleCertain']=False;self.assertFalse(apply(s,discover(self.rows)[0],{'scene':'hash'}))
 def test_unproven_ownership_not_promoted(self):s=self.source();s['Obligation']['OwnershipReliable']=False;self.assertFalse(apply(s,discover(self.rows)[0],{'scene':'hash'}))
 def test_wrong_persistent_identity_not_promoted(self):s=self.source();s['Keys']=['other'];self.assertFalse(apply(s,discover(self.rows)[0],{'scene':'hash'}))
 def test_missing_resource_proof_not_promoted(self):self.assertFalse(apply(self.source(),discover(self.rows)[0],{}))
 def test_existing_supported_acquisition_not_rewritten(self):s=self.source();s['Obligation']['Acquisition']='Collider2D';self.assertFalse(apply(s,discover(self.rows)[0],{'scene':'hash'}))
