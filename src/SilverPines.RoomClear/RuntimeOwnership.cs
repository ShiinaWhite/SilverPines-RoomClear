namespace RoomClear;

internal sealed partial class RuntimeState
{
    internal readonly record struct InventoryRestore(string Kind,long Epoch,IntPtr Root,IntPtr Payload,IntPtr Inventory);
    private sealed record OwnershipBinding(long Epoch,IntPtr Root,IntPtr Inventory,IntPtr List);
    private sealed record OwnershipSnapshot(int Count,HashSet<string>? GUIDs);
    private readonly Dictionary<string,OwnershipBinding> ownershipBindings=new(StringComparer.Ordinal);
    private readonly Dictionary<string,OwnershipSnapshot> ownershipSnapshots=new(StringComparer.Ordinal);
    private long ownershipEpoch;

    internal void ForgetOwnership()
    {ownershipEpoch++;ownershipBindings.Clear();ownershipSnapshots.Clear();Invalidate();}

    private (IntPtr Inventory,IntPtr Payload,IntPtr List,int Count) OwnershipView(string kind)
    {
        var refs=GlobalReferences.Instance;var data=refs?.DataStore?.Data;
        if(kind=="Lore")
        {
            var inventory=refs?.LoreInventory;var list=inventory?.m_collectedLore;
            return (inventory?.Pointer??IntPtr.Zero,data?.m_loreInventory?.Pointer??IntPtr.Zero,list?.Pointer??IntPtr.Zero,list?.Count??-1);
        }
        if(kind=="Artifact")
        {
            var inventory=refs?.MainInventory;var list=inventory?.ArtifactItems;
            return (inventory?.Pointer??IntPtr.Zero,data?.m_characterInventory?.Pointer??IntPtr.Zero,list?.Pointer??IntPtr.Zero,list?.Count??-1);
        }
        return default;
    }

    // Prefix revokes readiness even if native restoration throws. The argument
    // must be the exact child inventory of the current PersistentData, and the
    // destination must be the actual global live inventory for this generation.
    internal InventoryRestore BeginInventoryRestore(string kind,IntPtr inventory,IntPtr payload)
    {
        ownershipBindings.Remove(kind);Invalidate();
        var root=GlobalReferences.Instance?.DataStore?.Data?.Pointer??IntPtr.Zero;
        var view=OwnershipView(kind);
        return root!=IntPtr.Zero && payload!=IntPtr.Zero && inventory!=IntPtr.Zero && view.Payload==payload && view.Inventory==inventory
            ?new(kind,ownershipEpoch,root,payload,inventory):default;
    }
    internal void CompleteInventoryRestore(InventoryRestore token)
    {
        if(string.IsNullOrEmpty(token.Kind) || token.Epoch!=ownershipEpoch)return;
        var root=GlobalReferences.Instance?.DataStore?.Data?.Pointer??IntPtr.Zero;var view=OwnershipView(token.Kind);
        if(root!=token.Root || view.Payload!=token.Payload || view.Inventory!=token.Inventory || view.List==IntPtr.Zero || view.Count<0)return;
        ownershipBindings[token.Kind]=new(ownershipEpoch,root,view.Inventory,view.List);Invalidate();
    }
    internal void NewInventorySession()
    {
        // New-game initialization has no ReadFromPersistentData callback. Only
        // matching, explicitly empty native and persistent lists can establish
        // initial absence here; stale positive lists cannot inherit readiness.
        var refs=GlobalReferences.Instance;var data=refs?.DataStore?.Data;
        if(data==null)return;
        if(refs?.LoreInventory?.m_collectedLore?.Count==0 && data.m_loreInventory?.m_lore?.Count==0)
            CompleteInventoryRestore(BeginInventoryRestore("Lore",refs.LoreInventory.Pointer,data.m_loreInventory.Pointer));
        if(refs?.MainInventory?.ArtifactItems?.Count==0 && data.m_characterInventory?.m_artifactItems?.Count==0)
            CompleteInventoryRestore(BeginInventoryRestore("Artifact",refs.MainInventory.Pointer,data.m_characterInventory.Pointer));
    }
    public bool? OwnsAsset(string kind,string assetGuid)
    {
        try
        {
            var refs=GlobalReferences.Instance;var data=refs?.DataStore?.Data;
            if(dirty || data==null || data.Pointer!=dataPointer || !ownershipBindings.TryGetValue(kind,out var binding) || binding.Epoch!=ownershipEpoch || binding.Root!=data.Pointer)return null;
            var view=OwnershipView(kind);
            if(view.Inventory!=binding.Inventory || view.List!=binding.List || view.Payload==IntPtr.Zero || view.Count<0)return null;
            // Saving may replace the persistent child with a fresh snapshot of
            // this live list. Readiness is attested at restore time; it follows
            // the live list and epoch, not a stale saved-child pointer.
            if(ownershipSnapshots.TryGetValue(kind,out var cached) && cached.Count==view.Count)return cached.GUIDs?.Contains(assetGuid);
            var guids=new HashSet<string>(StringComparer.OrdinalIgnoreCase);bool valid=true;
            for(int i=0;i<view.Count;i++)
            {
                string guid=kind=="Lore"?refs!.LoreInventory.m_collectedLore![i]?.LoreEntryAssetReference?.AssetGUID??"":refs!.MainInventory.ArtifactItems![i]?.m_itemDefinitionAssetReference?.AssetGUID??"";
                if(guid.Length!=32 || guid.Any(c=>!Uri.IsHexDigit(c))){valid=false;break;}
                guids.Add(guid);
            }
            var after=OwnershipView(kind);
            if(after.List!=view.List || after.Count!=view.Count || after.Inventory!=view.Inventory)return null;
            ownershipSnapshots[kind]=new(view.Count,valid?guids:null);
            return valid?guids.Contains(assetGuid):null;
        }
        catch(Exception ex){Plugin.Warn("owned-reward-read",ex);return null;}
    }
}
