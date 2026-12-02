"""Offline equivalent of native XY Rect.Contains and LevelMetadata's first-match lookup."""
import struct,math
def f32(v):return struct.unpack('<f',struct.pack('<f',v))[0]
def contains(data,point,margin=0.0):
    if not data['m_isSubMap']:return True
    for axis,i in [('x',0),('y',1)]:
        size=f32(data['m_mapBoundsSize'][axis]);offset=f32(data['m_mapBoundsOffset'][axis])
        low=f32(f32(offset-f32(size*0.5))-f32(margin*0.5))
        high=f32(low+f32(size+margin))
        if not (low<=point[i]<high):return False
    return True
def native_region(names,maps,point):
    if point is None or not all(math.isfinite(x) for x in point):return []
    # GetActivePlayerMapAreaMetadata returns the first IsPlayerInArea match in serialized order.
    for name in names:
        if contains(maps[name]['m_inLevelData'],point):return [name]
    best=None;result=[]
    for name in names:
        data=maps[name]['m_inLevelData']
        if not data['m_isSubMap']:continue
        delta=[]
        for axis,i in [('x',0),('y',1)]:
            size=f32(data['m_mapBoundsSize'][axis]);low=f32(data['m_mapBoundsOffset'][axis]-f32(size*0.5));high=f32(low+size)
            value=f32(point[i]);clamped=max(low,min(high,value));delta.append(f32(value-clamped))
        distance=f32(math.sqrt(f32(f32(delta[0]*delta[0])+f32(delta[1]*delta[1]))))
        if best is None or distance<best:best=distance;result=[name]
    return result
def ownership_candidates(names,maps,point):
    if point is None:return []
    # Float transform reconstruction is not bit-exact Unity matrix multiplication.
    # Preserve all outcomes in a small numerical envelope near boundaries/ties.
    results={n for dx in (-0.0001,0,0.0001) for dy in (-0.0001,0,0.0001)
             for n in native_region(names,maps,[f32(point[0]+dx),f32(point[1]+dy)])}
    return [n for n in names if n in results]
