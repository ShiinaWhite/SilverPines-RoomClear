import copy, json, pathlib, sys, tempfile, unittest
from unittest.mock import patch
ROOT=pathlib.Path(__file__).resolve().parents[1]
sys.path.insert(0,str(ROOT/'tools'))
from catalog205_rules import enrich

class Registration205Tests(unittest.TestCase):
    def setUp(self):
        self.e=json.loads((ROOT/'tools/exploration205.json').read_text(encoding='utf8'))
        self.target=self.e['Patches'][0]['Template']
        # Reconstruct the exact prior Format10 shape. Nothing else may be altered.
        self.before=copy.deepcopy(self.target)
        del self.before['InitialItem']
        del self.before['Obligation']['ResourceFiles']
        self.c={k:self.e[k] for k in ('Format','GameAssemblyHash','MetadataHash','AddressablesHash')}
        self.c.update(Files=self.e['Files'].copy(),SharedFiles={},Sources=[self.before,dict(Id='unrelated')])
        self.digests=dict(self.e['Files'],**{'GameAssembly.dll':self.e['GameAssemblyHash'],
            'global-metadata.dat':self.e['MetadataHash'],'catalog.bin':self.e['AddressablesHash']})
    def run_case(self):
        with tempfile.TemporaryDirectory() as temp, patch('catalog204_rules.digest',side_effect=lambda p:self.digests[p.name]):
            result=enrich(self.c,pathlib.Path(temp),pathlib.Path(temp)/'audit',self.e)
            audit=json.loads((pathlib.Path(temp)/'audit/exploration205-audit.json').read_text())
            self.assertEqual(audit['ExactPolicies'],[self.target['Id']])
            return result['Sources']
    def test_exact_only(self):
        self.assertEqual(self.run_case(),[self.target,dict(Id='unrelated')])
    def test_stale_digest(self):
        self.digests[next(iter(self.e['Files']))]='wrong'
        with self.assertRaises(ValueError):self.run_case()
    def test_reject_forged_registration(self):
        self.target['InitialItem']['Amount']=2
        with self.assertRaises(ValueError):self.run_case()
    def test_reject_other_host(self):
        self.e['Patches'][0]['Id']='unrelated'
        with self.assertRaises(ValueError):self.run_case()
    def test_duplicate_identity(self):
        self.c['Sources'].append(copy.deepcopy(self.before))
        with self.assertRaises(ValueError):self.run_case()
    def test_foreign_prior(self):
        self.before['Scene']='unknown'
        with self.assertRaises(ValueError):self.run_case()
