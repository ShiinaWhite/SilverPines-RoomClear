import pathlib,sys,unittest,tempfile,copy
from unittest.mock import patch
sys.path.insert(0,str(pathlib.Path(__file__).resolve().parents[1]/'tools'))
import catalog170_rules as rules
class PositiveEvidence170(unittest.TestCase):
 def execute(self,mutate=lambda c,t,ds:None,renew=False):
  ds={9:dict(m_Script=dict(m_PathID=1),m_Enabled=1,m_interactable=dict(m_PathID=10)),10:dict(m_Script=dict(m_PathID=2),m_reusableMode=0,m_resetInteractableCommands=[],m_interactableCommands=[dict(rid=1)],references=dict(RefIds=[dict(rid=1,type=dict(**{'class':'InteractableLootContainerCommand'}),data=dict(m_forcedItemToSpawn=dict(m_AssetGUID='c655ed0b4af7b3940bc69b8274f92c9a'),m_forcedItemAmount=1))])),11:dict(m_Enabled=1)}
  classes={9:'ShootableLootContainer',10:'Interactable',11:'CapsuleCollider2D'}
  bs=[dict(Bundle='scene',Asset='cab',Component=i,Class=cl,StructureSHA256=rules.signature(ds[i])) for i,cl in classes.items()]
  case=dict(Source='source',ExpectedKeys=['native:command'],ExpectedKind='Container',Shootable=9,Interactable=10,ExpectedAreas=['a'],Bindings=bs)
  t=dict(GameAssemblyHash='native',MetadataHash='meta',AddressablesHash='catalog',Files=dict(scene='scenehash',**{'Script_monoscripts.bundle':'scripts','scriptableobjects-static_assets_all.bundle':'static'}),PlayerContracts=[],Birds=[case],Coffees=[],ScopedLifetimes=[])
  cat=dict(GameAssemblyHash='native',MetadataHash='meta',AddressablesHash='catalog',Files=dict(scene='scenehash'),SharedFiles={},Sources=[dict(Id='source',Kind='Container',Keys=['native:command'],Obligation=dict(OwnershipReliable=True,LifecycleCertain=True,Proof=[]))],Areas=[dict(Id='a',Sources=['source'])])
  mutate(cat,t,ds)
  if renew:
   for b in bs:b['StructureSHA256']=rules.signature(ds[b['Component']])
  class Obj:
   def __init__(self,i):self.path_id=i;self.type=type('Typ',(),dict(name='MonoBehaviour' if i!=11 else 'CapsuleCollider2D'))()
   def read_typetree(self):return ds[self.path_id]
  scripts=[type('Script',(),dict(path_id=i,type=type('T',(),dict(name='MonoScript'))(),read_typetree=lambda self,i=i:dict(m_ClassName={1:'ShootableLootContainer',2:'Interactable'}[i])))() for i in [1,2]]
  env=type('Env',(),dict(objects=scripts,assets=[type('Asset',(),dict(name='cab',objects={i:Obj(i) for i in ds}))()]))()
  hashes={'GameAssembly.dll':'native','global-metadata.dat':'meta','catalog.bin':'catalog',**t['Files']}
  out=pathlib.Path(__file__).resolve().parents[1]/'artifacts/research-1.9.0';out.mkdir(parents=True,exist_ok=True)
  with tempfile.TemporaryDirectory(dir=out) as tmp,patch.object(rules,'digest',lambda p:hashes[p.name]),patch('UnityPy.load',return_value=env):return rules.enrich(cat,pathlib.Path(tmp),tmp,t)
 def test_proven_entry(self):self.assertEqual(self.execute()['Sources'][0]['Obligation']['Acquisition'],'EventPickup')
 def test_native_mismatch(self):
  with self.assertRaisesRegex(ValueError,'fingerprint'):self.execute(lambda c,t,d:c.update(MetadataHash='other'))
 def test_component_mutation(self):
  with self.assertRaisesRegex(ValueError,'structure'):self.execute(lambda c,t,d:d[9].update(m_Enabled=0))
 def test_entry_link_wrong_even_if_rehashed(self):
  with self.assertRaisesRegex(ValueError,'entry'):self.execute(lambda c,t,d:d[9].update(m_interactable=dict(m_PathID=99)),True)
 def test_disabled_collision_not_promoted(self):
  with self.assertRaisesRegex(ValueError,'entry'):self.execute(lambda c,t,d:d[11].update(m_Enabled=0),True)
 def test_repeatable_not_finite(self):
  with self.assertRaisesRegex(ValueError,'finite'):self.execute(lambda c,t,d:d[10].update(m_reusableMode=2),True)
 def test_identity_not_name(self):
  with self.assertRaisesRegex(ValueError,'identity'):self.execute(lambda c,t,d:c['Sources'][0].update(Keys=['other']))
 def test_wrong_ownership(self):
  with self.assertRaisesRegex(ValueError,'identity'):self.execute(lambda c,t,d:c['Sources'][0]['Obligation'].update(OwnershipReliable=False))
 def test_map_binding_not_guessed(self):
  with self.assertRaisesRegex(ValueError,'area'):self.execute(lambda c,t,d:c['Areas'][0].update(Sources=[]))
