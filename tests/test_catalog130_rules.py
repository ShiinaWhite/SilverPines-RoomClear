import unittest,sys,pathlib
sys.path.insert(0,str(pathlib.Path(__file__).resolve().parents[1]/'tools'))
from catalog130_rules import progression,enemy_closure

def call(target,value):return {'m_Target':{'m_PathID':target},'m_TargetAssemblyTypeName':'UnityEngine.GameObject','m_MethodName':'SetActive','m_Mode':6,'m_Arguments':{'m_BoolArgument':value},'m_CallState':2}
def event(*cs):return {'m_PersistentCalls':{'m_Calls':list(cs)}}
def var(pp):return {1:'night',2:'npc'}.get(pp.get('m_PathID'))
def boolean():return dict(m_variable={'m_PathID':1},m_intVariable={'m_PathID':2},m_intEvents=[],m_onTrueEvents=event(call(9,True)),m_onFalseEvents=event(call(9,False)))

class ProgressionTests(unittest.TestCase):
    def test_empty_integer_events_preserve_bool(self):
        gates,bad=progression(boolean(),var);self.assertFalse(bad);self.assertEqual(gates[9]['Keys'],['night'])
    def test_integer_only(self):
        d=dict(m_intVariable={'m_PathID':2},m_intEvents=[dict(m_value=2,m_intCheckType=0,m_onTrueEvent=event(call(9,True)),m_onFalseEvent=event(call(9,False)))])
        g,bad=progression(d,var);self.assertFalse(bad);self.assertEqual(g[9]['Kind'],'IntegerActivation')
    def test_native_delayed_bool_then_integer_order(self):
        d=boolean();d['m_intEvents']=[dict(m_value=3,m_intCheckType=2,m_onTrueEvent=event(call(9,False)),m_onFalseEvent=event(call(9,True)))]
        g,bad=progression(d,var);self.assertEqual(g[9]['TrueActive'],False);self.assertEqual(g[9]['Kind'],'IntegerActivation')
    def test_explicit_bool_event_runs_after_arrays(self):
        d=boolean();d['m_disableGameObjects']=[{'m_PathID':9}]
        g,bad=progression(d,var);self.assertTrue(g[9]['TrueActive'])
    def test_disabled_listener_unknown(self):
        d=boolean();d['m_disableListener']=1;g,bad=progression(d,var);self.assertIn(9,bad);self.assertNotIn(9,g)
    def test_unknown_comparison(self):
        d=boolean();d['m_intEvents']=[dict(m_value=2,m_intCheckType=99,m_onTrueEvent=event(call(8,True)),m_onFalseEvent=event(call(8,False)))]
        g,bad=progression(d,var);self.assertIn(8,bad);self.assertIn(9,g)
    def test_one_sided_writer_never_claims_complement(self):
        d=boolean();d['m_onFalseEvents']=event();g,bad=progression(d,var);self.assertIn(9,bad)
    def test_animation_and_conversation_not_lifecycle(self):
        d=boolean();c=call(8,True);c.update(m_MethodName='SendEvent');d['m_onTrueEvents']=event(call(9,True),c)
        g,bad=progression(d,var);self.assertNotIn(8,bad)
    def test_unresolved_variable_array(self):
        d=boolean();d['m_variableArray']=[{'m_PathID':999}];g,bad=progression(d,var);self.assertIn(9,bad)

class Obj:
    def __init__(self,t,d):self.type=type('Type',(),{'name':t})();self.d=d;self.assets_file='cab'
    def read_typetree(self):return self.d
class SpawnTests(unittest.TestCase):
    def api(self,objects):return {'resolve':objects.get,'ref':lambda a,p:('cab',p.get('m_PathID',0)) if p.get('m_PathID') else None,'tree':lambda k:objects[k].d if k in objects else None,'class':lambda d:d['Class']}
    def test_resolved_enemy_no_reward(self):
        objs={('cab',1):Obj('GameObject',{'m_Component':[{'component':{'m_PathID':2}}]}),('cab',2):Obj('MonoBehaviour',{'Class':'CharacterHealth'})}
        self.assertTrue(enemy_closure(('cab',1),self.api(objs))[0])
    def test_finite_reward_component_blocks_enemy_exemption(self):
        objs={('cab',1):Obj('GameObject',{'m_Component':[{'component':{'m_PathID':2}}]}),('cab',2):Obj('MonoBehaviour',{'Class':'ItemPickup'})}
        self.assertFalse(enemy_closure(('cab',1),self.api(objs))[0])
    def test_unresolved_direct_target(self):self.assertFalse(enemy_closure(('cab',1),self.api({}))[0])
    def test_external_template_closure_is_required(self):
        objs={('cab',1):Obj('MonoBehaviour',{'Class':'PlayMakerFSM','fsm':{'states':[{'actionData':{'actionNames':['HutongGames.PlayMaker.Actions.RunFSM'],'fsmTemplateControlParams':[{'target':{'m_PathID':2}}]}}]}})}
        self.assertFalse(enemy_closure(('cab',1),self.api(objs))[0])
    def test_unknown_enemy_script_rejected(self):
        self.assertFalse(enemy_closure(('cab',1),self.api({('cab',1):Obj('MonoBehaviour',{'Class':'FutureEnemyRewards'})}))[0])
    def test_external_activation_reward_rejected(self):
        objs={('cab',1):Obj('MonoBehaviour',{'Class':'PlayMakerFSM','fsm':{'states':[{'actionData':{'actionNames':['HutongGames.PlayMaker.Actions.ActivateGameObject'],'fsmGameObjectParams':[{'value':{'m_PathID':2}}]}}]}}),('cab',2):Obj('GameObject',{'m_Component':[{'component':{'m_PathID':3}}]}),('cab',3):Obj('MonoBehaviour',{'Class':'ItemPickup'})}
        self.assertFalse(enemy_closure(('cab',1),self.api(objs))[0])

if __name__=='__main__':unittest.main()
