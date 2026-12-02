import unittest,sys,pathlib,copy
sys.path.insert(0,str(pathlib.Path(__file__).resolve().parents[1]/'tools'))
from catalog140_rules import persistent_targets,commands,signature,apply_hidden
def event(target,value,method='SetActive'):
 return {'m_PersistentCalls':{'m_Calls':[dict(m_Target={'m_PathID':target},m_MethodName=method,m_Mode=6,m_Arguments={'m_BoolArgument':value},m_CallState=2,m_TargetAssemblyTypeName='UnityEngine.GameObject')]}}
class Rules140(unittest.TestCase):
 def test_persistent_opening_is_access(self):self.assertEqual(persistent_targets({'m_onSet':event(4,True),'m_onNotSet':event(4,False)}),{4})
 def test_disable_does_not_become_reward_access(self):self.assertFalse(persistent_targets({'m_onSet':event(4,False)}))
 def test_one_sided_enable_keeps_access_only(self):self.assertEqual(persistent_targets({'m_onSet':event(7,True)}),{7})
 def test_marker_clear_not_access_activation(self):self.assertFalse(persistent_targets({'m_onSet':event(7,True,'SetCleared')}))
 def test_disabled_event_not_proof(self):
  d=event(7,True);d['m_PersistentCalls']['m_Calls'][0]['m_CallState']=0;self.assertFalse(persistent_targets({'m_onSet':d}))
 def test_runtime_command_order_not_ref_storage_order(self):
  d={'m_interactableCommands':[{'rid':2},{'rid':1}],'references':{'RefIds':[{'rid':1,'type':{'class':'Loot'}},{'rid':2,'type':{'class':'ApplyItem'}}]}};self.assertEqual([x['type']['class'] for x in commands(d)],['ApplyItem','Loot'])
 def context(self):
  class Obj:
   def __init__(self,d):self.d=d
   def read_typetree(self):return self.d
  e={'m_GameObject':{'m_PathID':3}};camera={'m_ignoreForMap':True};asset=type('Asset',(),{'objects':{4:Obj(e),5:Obj(camera)}})();bundle=type('Bundle',(),{'assets':[asset]})();s=dict(Id='a/1/Item/-1',Keys=['k'],Ownership='NearestFallback',RegionCertain=False,Obligation={'OwnershipMethod':'NearestFallback','OwnershipReliable':False,'Proof':[]});tr={'Source':s['Id'],'Position':[1,2,3],'Areas':['area']};r=dict(Space='test',Sources={s['Id']:{'Keys':['k'],'World':[1,2,3]}},Bundle='bundle',BundleSHA256='hash',EntryComponent=4,EntryGO=3,EntryWorld=[0,0,0],EntrySignature=signature(e),CameraComponent=5,CameraSignature=signature(camera),Area='area',Witness='player legal route',GameAssemblyHash='game',MetadataHash='meta',AddressablesHash='catalog');api=dict(files={'bundle':'hash'},load=lambda _:bundle,maps={'area':{'m_inLevelData':{'m_isSubMap':False}}},build_hashes={k:r[k] for k in ['GameAssemblyHash','MetadataHash','AddressablesHash']});return [s],[tr],api,[r]
 def test_hidden_relation_validated_not_native_bake(self):
  s,t,a,r=self.context();self.assertTrue(apply_hidden(s,t,a,r)[0]['Applied']);self.assertEqual(s[0]['Obligation']['OwnershipMethod'],'AuditedHiddenSpaceEntry');self.assertEqual(s[0]['Ownership'],'NearestFallback')
 def test_hidden_scene_hash_failure_revokes_stale_evidence(self):
  s,t,a,r=self.context();apply_hidden(s,t,a,r);a['files']['bundle']='changed';self.assertFalse(apply_hidden(s,t,a,r)[0]['Applied']);self.assertFalse(s[0]['Obligation']['OwnershipReliable'])
 def test_hidden_native_fingerprint_failure(self):
  s,t,a,r=self.context();a['build_hashes']['GameAssemblyHash']='changed';self.assertFalse(apply_hidden(s,t,a,r)[0]['Applied'])
 def test_hidden_entry_structure_failure(self):
  s,t,a,r=self.context();r[0]['EntrySignature']='bad';self.assertFalse(apply_hidden(s,t,a,r)[0]['Applied'])
 def test_hidden_cross_area_conflict(self):
  s,t,a,r=self.context();t[0]['Areas'].append('other-floor');self.assertFalse(apply_hidden(s,t,a,r)[0]['Applied'])
 def test_hidden_source_transform_failure(self):
  s,t,a,r=self.context();t[0]['Position'][0]+=1;self.assertFalse(apply_hidden(s,t,a,r)[0]['Applied'])
