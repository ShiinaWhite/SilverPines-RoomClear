import pathlib,sys,unittest,copy
sys.path.insert(0,str(pathlib.Path(__file__).resolve().parents[1]/'tools'))
from fsm_activation import activation_targets
class ActivationSlots(unittest.TestCase):
 def state(self):
  return dict(actionNames=['HutongGames.PlayMaker.Actions.TweenPosition','HutongGames.PlayMaker.Actions.ActivateGameObject'],actionEnabled=[1,1],actionStartIndex=[0,1],paramName=['gameObject','gameObject'],paramDataType=[20,20],paramDataPos=[0,1],fsmOwnerDefaultParams=[dict(ownerOption=1,gameObject=dict(useVariable=1,name='moving')),dict(ownerOption=1,gameObject=dict(useVariable=0,value=dict(m_FileID=0,m_PathID=7)))])
 def test_unrelated_move_variable_not_activation(self):self.assertEqual(activation_targets(self.state()),({7},False))
 def test_animation_variable_not_activation(self):
  d=self.state();d['actionNames'][0]='Actions.PlaySpriteAnimation';self.assertEqual(activation_targets(d),({7},False))
 def test_actual_dynamic_activation_remains_unknown(self):
  d=self.state();d['fsmOwnerDefaultParams'][1]['gameObject']['useVariable']=1;self.assertEqual(activation_targets(d),(set(),True))
 def test_disabled_action_does_not_poison(self):
  d=self.state();d['actionEnabled'][1]=0;self.assertEqual(activation_targets(d),(set(),False))
 def test_malformed_slots_conservative(self):
  d=self.state();d['paramDataPos']=[];self.assertEqual(activation_targets(d),(set(),True))
 def test_external_reference_unresolved(self):
  d=self.state();d['fsmOwnerDefaultParams'][1]['gameObject']['value']['m_FileID']=1;self.assertEqual(activation_targets(d),(set(),True))
 def test_owner_default_not_guessed(self):
  d=self.state();d['fsmOwnerDefaultParams'][1]['ownerOption']=0;self.assertEqual(activation_targets(d),(set(),True))
 def test_owner_default_resolves_exact_caller(self):
  d=self.state();d['fsmOwnerDefaultParams'][1]['ownerOption']=0;self.assertEqual(activation_targets(d,caller=42),({42},False))
 def test_gameobject_parameter_slot(self):
  d=self.state();d['paramDataType'][1]=19;d['paramDataPos'][1]=0;d['fsmGameObjectParams']=[dict(useVariable=0,value=dict(m_FileID=0,m_PathID=9))];self.assertEqual(activation_targets(d),({9},False))
