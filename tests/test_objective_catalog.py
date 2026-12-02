import unittest,pathlib,json,copy,sys
ROOT=pathlib.Path(__file__).resolve().parents[1];sys.path.insert(0,str(ROOT/'tools'))
from objective_catalog import validate,signature
class ObjectiveCatalogTests(unittest.TestCase):
 def setUp(self):self.e=json.loads((ROOT/'tools/objectives190.json').read_text(encoding='utf8'))
 def test_identity_and_strategy_totals(self):
  s=validate(self.e);self.assertEqual(57,len(s));self.assertEqual(47,sum(o['Strategy']!='Excluded' for o in s))
 def test_duplicate_identity_rejected(self):
  self.e['Objectives'].append(self.e['Objectives'][0]);self.assertRaises(ValueError,validate,self.e)
 def test_shared_discovery_rejected(self):
  o=next(o for o in self.e['Objectives'] if o['SharedIcon'] and o['Strategy']=='Independent');o['Discovery']={'Kind':'IconDiscovered','Key':o['IconGUID']};self.assertRaises(ValueError,validate,self.e)
 def test_native_ownership_not_operation_side(self):
  o=next(o for o in self.e['Objectives'] if o['Scene']=='Downtown_WestBridge');self.assertNotEqual(o['NativeMapAreaRefs'],o['OperationAreaRefs']);o['AreaRefs']=o['OperationAreaRefs'];self.assertRaises(ValueError,validate,self.e)
 def test_excluded_has_no_obligations(self):
  o=next(o for o in self.e['Objectives'] if o['Strategy']=='Excluded');o['AreaRefs']=['invented'];self.assertRaises(ValueError,validate,self.e)
 def test_refresh_superset_required(self):
  next(o for o in self.e['Objectives'] if o['Strategy']!='Excluded')['RefreshAreaRefs']=[];self.assertRaises(ValueError,validate,self.e)
 def test_structure_hash_stable_and_sensitive(self):
  self.assertEqual(signature({'a':1,'b':2}),signature({'b':2,'a':1}));self.assertNotEqual(signature({'a':1}),signature({'a':2}))
 def test_three_shared_pairs_remain_scoped(self):
  from collections import Counter
  counts=Counter(o['IconGUID'] for o in self.e['Objectives']);self.assertEqual(3,sum(n==2 for n in counts.values()));self.assertEqual(57,len({o['Id'] for o in self.e['Objectives']}))
