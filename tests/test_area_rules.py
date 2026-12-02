import pathlib,sys,unittest
sys.path.insert(0,str(pathlib.Path(__file__).resolve().parents[1]/'tools'))
from area_rules import contains,native_region,ownership_candidates
def area(x,y,w,h,sub=True,priority=0):return {'m_inLevelData':dict(m_isSubMap=sub,m_mapBoundsOffset={'x':x,'y':y},m_mapBoundsSize={'x':w,'y':h},m_priority=priority)}
class AreaRulesTests(unittest.TestCase):
    def test_native_half_open_bounds(self):
        a=area(0,0,2,2)['m_inLevelData']
        self.assertTrue(contains(a,[-1,-1]));self.assertFalse(contains(a,[1,0]));self.assertFalse(contains(a,[0,1]))
    def test_callsite_zero_margin_not_default_half_metre(self):
        a=area(0,0,2,2)['m_inLevelData'];self.assertFalse(contains(a,[1.1,0]));self.assertTrue(contains(a,[1.1,0],0.5))
    def test_serialized_order_not_max_priority(self):
        maps={'a':area(0,0,4,4,priority=0),'b':area(0,0,4,4,priority=10)}
        self.assertEqual(native_region(['a','b'],maps,[0,0]),['a'])
    def test_native_nearest_rectangle_not_nearest_centre(self):
        maps={'wide':area(-50,0,100,2),'small':area(3.5,0,1,2)}
        self.assertEqual(native_region(['wide','small'],maps,[1,0]),['wide'])
    def test_nearest_equal_distance_preserves_order(self):
        maps={'a':area(-2,0,2,2),'b':area(2,0,2,2)}
        self.assertEqual(native_region(['b','a'],maps,[0,0]),['b'])
    def test_precision_envelope_keeps_both_possible_rooms(self):
        maps={'a':area(-1,0,2,2),'b':area(1,0,2,2)}
        self.assertEqual(ownership_candidates(['a','b'],maps,[0,0]),['a','b'])
    def test_far_from_boundary_is_unambiguous(self):
        maps={'a':area(-1,0,2,2),'b':area(1,0,2,2)}
        self.assertEqual(ownership_candidates(['a','b'],maps,[-1,0]),['a'])
    def test_nonfinite_point_is_never_assigned(self):
        self.assertEqual(native_region(['a'],{'a':area(0,0,2,2)},[float('nan'),0]),[])
if __name__=='__main__':unittest.main()
