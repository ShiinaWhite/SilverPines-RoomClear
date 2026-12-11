import copy, json, pathlib, sys, tempfile, unittest
from unittest.mock import patch
sys.path.insert(0,str(pathlib.Path(__file__).resolve().parents[1]/'tools'))
from catalog204_rules import enrich
from catalog201_rules import signature
class Registration204Tests(unittest.TestCase):
    def fixture(self):
        row=dict(Id='synthetic-source',State='before')
        c=dict(Format=10,GameAssemblyHash='build',MetadataHash='build',AddressablesHash='build',Files={'resource.bundle':'build'},SharedFiles={},Sources=[row])
        e=dict(Version=1,Format=10,GameAssemblyHash='build',MetadataHash='build',AddressablesHash='build',Files={'resource.bundle':'build'},Patches=[dict(Collection='Sources',Id=row['Id'],ExpectedBeforeSHA256=signature(row),Template=dict(Id=row['Id'],State='after'))])
        return c,e
    def run_case(self,c,e,digest='build'):
        with tempfile.TemporaryDirectory() as temp, patch('catalog204_rules.digest',return_value=digest):
            return enrich(c,pathlib.Path(temp),pathlib.Path(temp)/'audit',e)
    def test_exact_reviewed_registration(self):
        c,e=self.fixture();self.assertEqual('after',self.run_case(c,e)['Sources'][0]['State'])
    def test_native_build_mismatch_rejected(self):
        c,e=self.fixture()
        with self.assertRaises(ValueError):self.run_case(c,e,'changed')
    def test_old_policy_mismatch_rejected(self):
        c,e=self.fixture();c['Sources'][0]['State']='changed'
        with self.assertRaises(ValueError):self.run_case(c,e)
    def test_resource_catalog_mismatch_rejected(self):
        c,e=self.fixture();c['Files']['resource.bundle']='changed'
        with self.assertRaises(ValueError):self.run_case(c,e)
    def test_duplicate_identity_rejected(self):
        c,e=self.fixture();c['Sources']*=2
        with self.assertRaises(ValueError):self.run_case(c,e)
    def test_resource_path_traversal_rejected(self):
        c,e=self.fixture();e['Files']={'../resource.bundle':'build'}
        with self.assertRaises(ValueError):self.run_case(c,e)
