import pathlib,sys,unittest
sys.path.insert(0,str(pathlib.Path(__file__).resolve().parents[1]/'tools'))
from resource_scope import ResourceScope
class ScopeTests(unittest.TestCase):
 def test_cached_proof_keeps_transitive_owners(self):
  s=ResourceScope();calls=[]
  @s.proof
  def leaf():calls.append(1);s.note('effect');return True
  @s.proof
  def root():return leaf()
  s.current=['a'];self.assertTrue(root());s.current=['b'];self.assertTrue(root())
  self.assertEqual([1],calls);self.assertEqual({'a','b'},s.owners['effect'])
 def test_unscoped_use_prevents_silent_localization(self):
  s=ResourceScope();s.note('effect');s.current=['a'];s.note('effect');self.assertIn('effect',s.unscoped)
 def test_validation_does_not_add_colour_owners(self):
  s=ResourceScope();s.current=['a'];s.note('effect');s.enabled=False;s.current=None;s.note('effect')
  self.assertEqual({'a'},s.owners['effect']);self.assertNotIn('effect',s.unscoped)
