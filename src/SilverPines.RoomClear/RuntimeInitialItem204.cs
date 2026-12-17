using Il2CppInterop.Runtime;
namespace RoomClear;
internal sealed partial class RuntimeState
{
    private bool initialItemSnapshotComplete;
    private readonly System.Collections.Generic.HashSet<string> initialItemKeys=new(System.StringComparer.Ordinal);
    private bool InvalidateInitialItemKey(string key)
    {
        if(!initialItemKeys.Contains(key))return false;
        initialItemSnapshotComplete=false;Invalidate();return true;
    }
    public NativeInitialItem ReadInitialItem(string key)
    {
        try
        {
            var data=GlobalReferences.Instance?.DataStore?.Data;
            var list=data?.m_dataEntries;
            if(dirty || !initialItemSnapshotComplete || data==null || data.Pointer!=dataPointer ||
               list==null || list.Pointer!=entriesPointer || list.Count!=entryCount)
                return new(InitialItemQuality.Unavailable);
            if(duplicateKeys.Contains(key))return new(InitialItemQuality.Conflict);
            if(!entries.TryGetValue(key,out var entry))return new(InitialItemQuality.Missing);
            if(entry==null || entry.GUID!=key)return new(InitialItemQuality.ReadFailure);
            var d=entry.Data;
            if(d==null)return new(InitialItemQuality.InitializedNull);
            var item=d.TryCast<ItemPickup.PersistentData>();
            return item==null?new(InitialItemQuality.InvalidType):new(InitialItemQuality.ItemData,item.m_itemsRemaining);
        }
        catch(System.Exception ex){Plugin.Warn("read-01",ex);return new(InitialItemQuality.ReadFailure);}
    }
}
