import unittest,sys,pathlib
from types import SimpleNamespace as N
sys.path.insert(0,str(pathlib.Path(__file__).resolve().parents[1]/'tools'))
from minigame_catalog import inspect

class InspectionTests(unittest.TestCase):
    def run_audit(self,extra=(),pickup=True,identity=True):
        def obj(kind,data):return N(type=N(name=kind),read_typetree=lambda:data)
        data=[('MinigameScene',{'m_GameObject':{'m_PathID':1}})]
        if pickup:
            data.append(('ItemPickup',{'m_GameObject':{'m_PathID':2},'m_itemType':{'m_PathID':33},'m_itemAmountRange':{'x':1,'y':1}}))
            if identity:data.append(('PersistentDataIdentifier',{'m_GameObject':{'m_PathID':2},'m_guid':'child'}))
        data.extend(extra)
        objects={1:obj('GameObject',{'m_Name':'root'}),2:obj('GameObject',{'m_Name':'item'})}
        objects.update({100+i:obj('MonoBehaviour',dict(d,Class=c)) for i,(c,d) in enumerate(data)})
        for path_id,value in objects.items():value.path_id=path_id
        env=N(container={'Assets/inspection.unity':None},assets=[N(objects=objects)])
        api={'address':N(keys={'guid':[1]},location=lambda i:{'Internal':'Assets/inspection.unity','Dependencies':[2]} if i==1 else {'Internal':'scenes-minigame_test.unity.bundle'}),
             'load':lambda n:env,'class':lambda d:d['Class'],'pid':lambda p:(p or {}).get('m_PathID',0),
             'tree':lambda p:{},'ref':lambda a,p:None,'is_item':lambda t:True}
        return inspect({'m_sceneAssetReference':{'m_AssetGUID':'guid'}},'host','level',42,['area'],api)
    def test_native_inspection_namespace(self):
        result,reason=self.run_audit();self.assertEqual(['host:child:ItemPickup'],result[0][0]['Keys'])
        self.assertEqual('',result[0][0]['CompletionId']);self.assertTrue(result[0][0]['ActivationUnknown'])
    def test_unknown_script_blocks_completion(self):
        result,reason=self.run_audit([('UnknownRewardScript',{})]);self.assertIsNone(result)
    def test_missing_child_identity_blocks_completion(self):
        result,reason=self.run_audit(identity=False);self.assertIsNone(result)
    def test_audited_puzzle_only_has_no_phantom_item(self):
        result,reason=self.run_audit(pickup=False);self.assertEqual([],result[0]);self.assertIn('puzzle-only',reason)
    def test_existing_object_activation_is_not_generation(self):
        result,reason=self.run_audit([('ProgressionVariableEvents',{'m_enableGameObjects':[{'m_PathID':2}]})]);self.assertIsNotNone(result)
    def test_spawn_callback_blocks_completion(self):
        result,reason=self.run_audit([('AudioTrigger',{'event':{'m_TargetAssemblyTypeName':'Spawner','m_MethodName':'SpawnItem'}})]);self.assertIsNone(result)
    def test_nested_reward_command_is_not_silently_skipped(self):
        result,reason=self.run_audit([('Interactable',{'m_GameObject':{'m_PathID':2},'references':{'RefIds':[{'type':{'class':'InteractableLootContainerCommand'}}]}})]);self.assertIsNone(result)

if __name__=='__main__':unittest.main()
