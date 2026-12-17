import pathlib,sys,unittest
sys.path.insert(0,str(pathlib.Path(__file__).resolve().parents[1]/'tools'))
from scene_discovery import scene_bundles,verify_scene

class Discovery(unittest.TestCase):
    def setUp(self):
        self.keys={'alias':[1],'scene':[1]}
        self.levels={7:dict(m_sceneName='A/Clinic.unity',m_mapAreaMetadatas=[1])}
        self.index={'cab.sharedAssets':'patch.bundle','misc':'other.bundle'}
        self.locations={1:dict(Internal='a/clinic.unity',Dependencies=[2,3]),
                        2:dict(Internal='dir/other.bundle'),3:dict(Internal=r'dir\patch.bundle')}
    def location(self,i):return self.locations[i]
    def resolve(self):return scene_bundles(self,self.index,self.levels)
    def test_patch_dependency(self):
        self.assertEqual(self.resolve(),{'patch.bundle':7})
        verify_scene({'A/CLINIC.unity':1},'a/clinic.unity')
    def test_no_location(self):
        self.keys.clear()
        with self.assertRaises(ValueError):self.resolve()
    def test_duplicate_location(self):
        self.keys['alias']=[4];self.locations[4]=self.locations[1]
        with self.assertRaises(ValueError):self.resolve()
    def test_duplicate_bundle(self):
        self.index['extra.sharedAssets']='other.bundle'
        with self.assertRaises(ValueError):self.resolve()
    def test_missing_scene(self):
        self.index.clear()
        with self.assertRaises(ValueError):self.resolve()
    def test_wrong_container(self):
        with self.assertRaises(ValueError):verify_scene(['b/clinic.unity'],'a/clinic.unity')
    def test_ambiguous_container(self):
        with self.assertRaises(ValueError):verify_scene(['a/clinic.unity','b.unity'],'a/clinic.unity')
    def test_duplicate_metadata(self):
        self.levels[8]=self.levels[7]
        with self.assertRaises(ValueError):self.resolve()
