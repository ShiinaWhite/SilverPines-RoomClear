import pathlib,sys,unittest,struct,os
sys.path.insert(0,str(pathlib.Path(__file__).resolve().parents[1]/'tools'))
from binary_catalog import BinaryCatalog

class CatalogTests(unittest.TestCase):
    def test_unknown_version_rejected(self):
        with self.assertRaises(ValueError): BinaryCatalog(struct.pack('<III',0x0de38942,99,12))
    def test_truncated_key_table_rejected(self):
        with self.assertRaises((ValueError,struct.error)): BinaryCatalog(struct.pack('<III',0x0de38942,2,8000))
    def test_dynamic_string_cycle_rejected(self):
        c=object.__new__(BinaryCatalog); c.data=struct.pack('<II',0,0x40000000)
        with self.assertRaises((ValueError,struct.error)): c.string(0x40000000,'/')
    def test_real_catalog_guid_is_exact_location_not_string_proximity(self):
        game=os.environ.get('SILVER_PINES_GAME_DIR')
        if not game: self.skipTest('SILVER_PINES_GAME_DIR not set; local game test not run')
        path=pathlib.Path(game)/'Carpenter_Data/StreamingAssets/aa/catalog.bin'
        if not path.exists(): self.skipTest('local game unavailable')
        c=BinaryCatalog(path.read_bytes())
        self.assertGreater(len(c.keys),50000)
        locations=c.keys['504abd23240b8b649ae8b3d3c6c4fded']
        self.assertEqual(len(locations),1)
        self.assertEqual(c.location(locations[0])['Internal'],'Assets/VFX/World_VFX/Office_Debris_Small_VFX.prefab')
    def test_empty_array_sentinel(self):
        c=object.__new__(BinaryCatalog); c.data=b''
        self.assertEqual(c.array(0xffffffff),[])

if __name__=='__main__': unittest.main()
