import copy,json,pathlib,tempfile,unittest,sys
from unittest.mock import patch
sys.path.insert(0,str(pathlib.Path(__file__).resolve().parents[1]/'tools'))
import catalog160_rules as rules
class Evidence160(unittest.TestCase):
 def setup_case(self,folder):
  data={'m_Script':{'m_PathID':1},'m_GameObject':{'m_PathID':7},'m_Enabled':0}
  template=dict(GameAssemblyHash='native',MetadataHash='meta',AddressablesHash='catalog',AuditFiles={'scene':'scenehash'},Sources=[dict(Source='source',ExpectedKeys=['key'],ExpectedName='prop',Bindings=[dict(Bundle='scene',Asset='cab',Component=9,Class='Interactable',StructureSHA256=rules.signature(data))],StructureSignature='closed',Proof=['closed native callers'])])
  (folder/'tools').mkdir();(folder/'tools/source_exclusions160.json').write_text(json.dumps(template))
  catalog=dict(GameAssemblyHash='native',MetadataHash='meta',AddressablesHash='catalog',Files={'scene':'scenehash'},Sources=[dict(Id='source',Name='prop',Keys=['key'],Obligation=dict(Acquisition='Unknown',Proof=[]))],Areas=[])
  class Obj:
   type=type('Typ',(),{'name':'MonoBehaviour'})()
   path_id=1
   def read_typetree(self):return data
  script=type('Script',(),{'type':type('T',(),{'name':'MonoScript'})(),'path_id':1,'read_typetree':lambda _:{'m_ClassName':'Interactable'}})()
  env=type('Env',(),{'objects':[script],'assets':[type('Asset',(),{'name':'cab','objects':{9:Obj()}})()]})()
  def digest(p):return {'GameAssembly.dll':'native','global-metadata.dat':'meta','catalog.bin':'catalog','scene':'scenehash'}[p.name]
  return catalog,template,data,env,digest
 def execute(self,mutate=lambda c,t,d:None):
  root=pathlib.Path(__file__).resolve().parents[1];out=root/'artifacts/research-1.9.0';out.mkdir(parents=True,exist_ok=True)
  with tempfile.TemporaryDirectory(dir=out) as name:
   folder=pathlib.Path(name);cat,t,data,env,digest=self.setup_case(folder);mutate(cat,t,data);(folder/'tools/source_exclusions160.json').write_text(json.dumps(t))
   with patch.object(rules,'ROOT',folder),patch.object(rules,'digest',digest),patch('UnityPy.load',return_value=env):return rules.enrich(cat,folder/'game',folder/'audit')
 def test_closed_scope_allows_exclusion(self):
  cat=self.execute();self.assertEqual(cat['Sources'][0]['Obligation']['Acquisition'],'AuditedNoEntry');self.assertEqual(cat['Sources'][0]['Obligation']['ResourceFiles'],{'scene':'scenehash'})
 def test_native_change_rejected(self):
  with self.assertRaisesRegex(ValueError,'native fingerprint'):self.execute(lambda c,t,d:c.update(MetadataHash='changed'))
 def test_external_caller_scope_change_rejected(self):
  with self.assertRaisesRegex(ValueError,'caller scope'):self.execute(lambda c,t,d:c['Files'].update(scene='changed'))
 def test_enabled_entry_structure_rejected(self):
  with self.assertRaisesRegex(ValueError,'structure'):self.execute(lambda c,t,d:d.update(m_Enabled=1))
 def test_same_name_other_identity_rejected(self):
  with self.assertRaisesRegex(ValueError,'identity'):self.execute(lambda c,t,d:c['Sources'][0].update(Keys=['other']))
 def test_missing_proven_source_fails(self):
  with self.assertRaises(KeyError):self.execute(lambda c,t,d:c.update(Sources=[]))
