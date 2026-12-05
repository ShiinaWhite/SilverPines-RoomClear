"""Synthetic entry chains: no assets, save records or player identifiers."""
import copy, unittest
from test_catalog201_rules import host, add, ptr, commands, event
from catalog201_rules import Scene
from catalog202_rules import prove_dig, prove_ancestor, prove_door

class Exploration202Rules(unittest.TestCase):
    def dig(self):
        rows=[];host(rows,1);host(rows,2,1)
        add(rows,10,'DigSpot',1,m_digTransform=ptr(102))
        add(rows,11,'Interactable',1,**commands(('InteractableAnimatedButtonSequenceCommand',dict(m_sequence=ptr(10)))))
        add(rows,12,'Interactable',2,m_reusableMode=0,m_resetInteractableCommands=[],**commands(('InteractableLootContainerCommand',dict(m_forcedItemAmount=1))))
        rows[-1]['Data']['m_Enabled']=0
        add(rows,13,'BoxCollider2D',1);add(rows,14,'BoxCollider2D',2);add(rows,15,'PersistentDataIdentifier',2,m_guid='reward')
        case=dict(Scene='synthetic',Host=2,DigHost=1,Dig=10,Entry=11,RewardInteraction=12)
        source=dict(Keys=['synthetic:reward:InteractableCommand:0'],Obligation=dict(LifecycleCertain=True,Acquisition='Unknown'))
        return rows,case,source
    def reject(self,mutate):
        rows,c,s=self.dig();mutate({r['Id']:r for r in rows},c,s)
        self.assertRaises((ValueError,KeyError),prove_dig,Scene(rows),c,s)
    def test_dig_two_stage_chain(self):
        rows,c,s=self.dig();prove_dig(Scene(rows),c,s)
    def test_dig_missing_transform(self):self.reject(lambda b,c,s:b[10]['Data'].update(m_digTransform=ptr(0)))
    def test_dig_disabled_entry(self):self.reject(lambda b,c,s:b[11]['Data'].update(m_Enabled=0))
    def test_dig_disabled_surface(self):self.reject(lambda b,c,s:b[13]['Data'].update(m_Enabled=0))
    def test_dig_wrong_sequence(self):self.reject(lambda b,c,s:b[11]['Data']['references']['RefIds'][0]['data'].update(m_sequence=ptr(99)))
    def test_dig_repeatable(self):self.reject(lambda b,c,s:b[12]['Data'].update(m_reusableMode=2))
    def test_dig_reset(self):self.reject(lambda b,c,s:b[12]['Data'].update(m_resetInteractableCommands=[ptr(12)]))
    def test_dig_nonpositive(self):self.reject(lambda b,c,s:b[12]['Data']['references']['RefIds'][0]['data'].update(m_forcedItemAmount=0))
    def test_dig_wrong_identity(self):self.reject(lambda b,c,s:s.update(Keys=['other']))
    def test_dig_wrong_layer(self):self.reject(lambda b,c,s:b[1]['Data'].update(m_Layer=0))
    def test_dig_preserves_lifecycle_certainty(self):self.reject(lambda b,c,s:s['Obligation'].update(LifecycleCertain=False))
    def ancestor(self):
        rows=[];host(rows,1);host(rows,2,1);host(rows,3,2)
        add(rows,10,'ProgressionVariableEvents',1,m_intEvents=[dict(m_value=2,m_intCheckType=2,m_onTrueEvent=event(2),m_onFalseEvent=event(2,False))])
        c=dict(Controller=10,ControllerGO=1,TargetGO=2,Host=3,Variable='phase')
        s=dict(Obligation=dict(LifecycleCertain=False,Acquisition='Unknown'))
        return rows,c,s
    def test_ancestor_keeps_late_unknown(self):
        rows,c,s=self.ancestor();prove_ancestor(Scene(rows),c,s,'phase');self.assertFalse(s['Obligation']['LifecycleCertain'])
    def test_ancestor_wrong_variable(self):
        rows,c,s=self.ancestor();self.assertRaises(ValueError,prove_ancestor,Scene(rows),c,s,'wrong')
    def test_ancestor_incomplete_false_branch(self):
        rows,c,s=self.ancestor();rows[-1]['Data']['m_intEvents'][0]['m_onFalseEvent']={};self.assertRaises(ValueError,prove_ancestor,Scene(rows),c,s,'phase')
    def test_ancestor_no_terminal_shortcut(self):
        rows,c,s=self.ancestor();s['Obligation']['LifecycleCertain']=True;self.assertRaises(ValueError,prove_ancestor,Scene(rows),c,s,'phase')

if __name__=='__main__':unittest.main()
