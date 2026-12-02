namespace RoomClear;

// A native visited bit is independent from MapArea3D.Active. Also works when Quick Map
// remains open and there is no full map presentation or persistent-data dirty callback.
public sealed class VisitedCache
{
    private readonly Dictionary<string,(bool Visited,RoomResult Result)> cache=new(StringComparer.Ordinal);
    public bool TryGet(string id,bool visited,out RoomResult result)
    {
        if(cache.TryGetValue(id,out var old) && old.Visited==visited){result=old.Result;return true;}
        result=null!;return false;
    }
    public void Set(string id,bool visited,RoomResult result)=>cache[id]=(visited,result);
    public void Invalidate(IEnumerable<string> ids){foreach(string id in ids)cache.Remove(id);}
    public RoomResult Get(string id,bool visited,Func<RoomResult> evaluate)
    {
        if(cache.TryGetValue(id,out var old) && old.Visited==visited) return old.Result;
        var result=evaluate(); cache[id]=(visited,result); return result;
    }
    public void Clear()=>cache.Clear();
}
