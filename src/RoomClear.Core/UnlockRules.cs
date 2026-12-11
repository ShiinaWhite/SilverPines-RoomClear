namespace RoomClear;

public enum UnlockStatus { Unknown, Locked, Unlocked, Dormant, Excluded }
public enum PermissionEntryStatus { NotLoaded, Unknown, Active, Inactive }
public sealed class DynamicPermissionEntry
{
    public string Scene { get; set; } = "";
    public string Key { get; set; } = "";
}
// Type is the native persistent-data class, never an interaction/animation completion bit.
public readonly record struct PermissionState(string Type, bool? Unlocked=null, bool? Destroyed=null, bool? Flag=null, int? Health=null);
public sealed class UnlockStateRef
{
    // Explicit resource-audited shared-variable persistence; never inferred from missing save records.
    public bool SharedVariableOnly { get; set; }
    public string Kind { get; set; } = "";
    public List<string> Keys { get; set; } = new();
    public string SharedVariable { get; set; } = "";
    public string Scene { get; set; } = "";
    public string Bundle { get; set; } = "";
}
public sealed class UnlockSpec
{
    public string Id { get; set; } = "";
    public string Kind { get; set; } = "";
    public int EvidenceVersion { get; set; }
    public bool EntryVerified { get; set; }
    public bool OwnershipReliable { get; set; }
    public bool LifecycleCertain { get; set; }
    public bool Excluded { get; set; }
    public string NativeScope { get; set; } = "";
    public string StateMeaning { get; set; } = "";
    public string StateExpression { get; set; } = "";
    public string RequiredItem { get; set; } = "";
    public bool Consume { get; set; }
    public string UnlockSide { get; set; } = "";
    public string PrimaryArea { get; set; } = "";
    public string OwnershipProof { get; set; } = "";
    public string ResetRisk { get; set; } = "";
    public List<string> EvidenceReferences { get; set; } = new();
    public List<string> AreaRefs { get; set; } = new();
    // AreaRefs are obligation owners. Completion still belongs to the one global Id.
    public List<string> RefreshAreaRefs { get; set; } = new();
    public string OperationEvidence { get; set; } = "";
    public List<GateSpec> ApplicabilityGates { get; set; } = new();
    public DynamicPermissionEntry? DynamicEntry { get; set; }
    public List<UnlockStateRef> States { get; set; } = new();
    public Dictionary<string,string> ResourceFiles { get; set; } = new();
}
public static class UnlockRules
{
    public static UnlockStatus Evaluate(UnlockSpec spec,IWorldState world)
    {
        if(spec.EvidenceVersion!=1 || spec.EvidenceReferences.Count==0) return UnlockStatus.Unknown;
        if(spec.Excluded) return UnlockStatus.Excluded;
        if(!spec.EntryVerified || !spec.OwnershipReliable || !spec.LifecycleCertain) return UnlockStatus.Unknown;
        if(spec.DynamicEntry!=null)
        {
            var entry=world.ReadPermissionEntry(spec.Id);
            if(entry!=PermissionEntryStatus.NotLoaded)
            {
                var current=spec.States.Select(s=>State(s,world)).ToArray();
                if(current.Length>0 && current.All(s=>s==UnlockStatus.Unlocked))return UnlockStatus.Unlocked;
                // A live enabled entry is stronger evidence than the one-shot
                // listener's saved integer. An inactive entry only excludes the
                // obligation when the audited inactive branch also agrees.
                if(entry==PermissionEntryStatus.Active)
                    return current.Contains(UnlockStatus.Locked)?UnlockStatus.Locked:UnlockStatus.Unknown;
                if(entry==PermissionEntryStatus.Inactive && spec.ApplicabilityGates.Any(g=>g.ScopeComplete && GateRules.Value(g,world) is bool v && v!=g.Expected))
                    return UnlockStatus.Dormant;
                return UnlockStatus.Unknown;
            }
        }
        bool unknown=false;
        foreach(var gate in spec.ApplicabilityGates)
        {
            bool? v=GateRules.Value(gate,world);
            if(!v.HasValue || !gate.ScopeComplete) unknown=true;
            else if(v.Value!=gate.Expected) return UnlockStatus.Dormant;
        }
        if(unknown || spec.States.Count==0) return UnlockStatus.Unknown;
        // Each endpoint follows its own native IsLocked formula. Missing endpoints cannot
        // certify the whole shared entity complete; a proven locked endpoint remains useful.
        var states=spec.States.Select(s=>State(s,world)).ToArray();
        if(states.Contains(UnlockStatus.Locked)) return UnlockStatus.Locked;
        return states.All(s=>s==UnlockStatus.Unlocked) ? UnlockStatus.Unlocked : UnlockStatus.Unknown;
    }
    private static UnlockStatus State(UnlockStateRef spec,IWorldState world)
    {
        string type=spec.Kind switch {"Door"=>"LevelTransitionDoor/PersistentData","SideDoor"=>"NewSideDoor/PersistentData","SceneFlag"=>"PersistentSceneTriggerEvents/PersistentData","Barrier"=>"SimpleHealth/PersistentData",_=>""};
        if(type.Length==0 || spec.Keys.Count==0 && spec.SharedVariable.Length==0) return UnlockStatus.Unknown;
        var records=spec.Keys.Select(world.ReadPermission).ToArray();
        var present=records.Where(r=>r.HasValue && r.Value.Type!="Null").Select(r=>r!.Value).ToArray();
        if(present.Any(r=>r.Type!=type) || present.Distinct().Skip(1).Any()) return UnlockStatus.Unknown;
        PermissionState? value=present.Length>0?present[0]:null;
        bool? complete=spec.Kind switch {
            "Door"=>value?.Unlocked,
            "SideDoor"=>value?.Unlocked==true || value?.Destroyed==true ? true : value?.Unlocked==false && value?.Destroyed==false ? false : null,
            "SceneFlag"=>value?.Flag,
            "Barrier"=>value?.Health.HasValue==true && value.Value.Health>=0 ? value.Value.Health==0 : null,
            _=>null};
        if(spec.Kind=="Door" && spec.SharedVariable.Length>0)
        {
            bool? shared=world.Variable(spec.SharedVariable);
            // Native IsLocked uses OR, not equality between local persistence and a variable.
            if(complete==true || shared==true) return UnlockStatus.Unlocked;
            if(spec.SharedVariableOnly && spec.Keys.Count==0 && shared==false) return UnlockStatus.Locked;
            return complete==false && shared==false ? UnlockStatus.Locked : UnlockStatus.Unknown;
        }
        return complete.HasValue ? complete.Value?UnlockStatus.Unlocked:UnlockStatus.Locked : UnlockStatus.Unknown;
    }
}
public static class ExplorationEvaluator
{
    public static RoomResult Room(AreaSpec area,IReadOnlyDictionary<string,SourceSpec> sources,IReadOnlyDictionary<string,UnlockSpec> unlocks,IEnumerable<string> references,IWorldState world,bool includeUnlocks=true,Func<UnlockSpec,bool>? resourceValid=null)
    {
        var collection=Evaluator.Room(area,sources,world);
        if(!includeUnlocks || !world.IsVisited(area.Id) || collection.Status==RoomStatus.Remaining) return collection;
        bool unknown=collection.Status==RoomStatus.Original;
        foreach(var id in references)
        {
            if(!unlocks.TryGetValue(id,out var spec) || !spec.AreaRefs.Contains(area.Id)) { unknown=true; continue; }
            var status=resourceValid?.Invoke(spec)==false?UnlockStatus.Unknown:UnlockRules.Evaluate(spec,world);
            if(status==UnlockStatus.Locked) return new(RoomStatus.Remaining,"confirmed permanent access remaining");
            if(status==UnlockStatus.Unknown) unknown=true;
        }
        return unknown ? new(RoomStatus.Original,"incomplete collection or permission evidence") : new(RoomStatus.Complete,"audited applicable obligations complete");
    }
}
public static class PermissionCatalog
{
    public static bool IsValid(Catalog catalog)
    {
        try { return Validate(catalog); }
        catch(NullReferenceException) { return false; }
        catch(ArgumentException) { return false; }
    }
    private static bool Validate(Catalog catalog)
    {
        if(catalog.Format!=10 || !ObjectiveCatalog.IsValid(catalog) || catalog.Unlocks.Count==0 || catalog.AreaUnlockRefs.Count==0) return false;
        if(catalog.Areas.Any(a=>a.ResourceFiles.Any(f=>!(catalog.Files.TryGetValue(f.Key,out var hash)||catalog.SharedFiles.TryGetValue(f.Key,out hash)) || !hash.Equals(f.Value,StringComparison.OrdinalIgnoreCase))))return false;
        var ids=catalog.Unlocks.Select(u=>u.Id).ToHashSet(StringComparer.Ordinal);
        var areas=catalog.Areas.Select(a=>a.Id).ToHashSet(StringComparer.Ordinal);
        var coffeeCups=catalog.Sources.Where(s=>s.Coffee!=null).Select(s=>s.Coffee!.CupKey).ToArray();
        if(coffeeCups.Distinct(StringComparer.Ordinal).Count()!=coffeeCups.Length) return false;
        if(ids.Count!=catalog.Unlocks.Count || ids.Contains("")) return false;
        foreach(var u in catalog.Unlocks)
        {
            if(u.DynamicEntry is { } entry && (entry.Scene.Length==0 || entry.Key.Length==0 ||
                u.States.Count!=1 || u.States[0].Kind!="SideDoor" || u.States[0].Scene!=entry.Scene ||
                !u.States[0].Keys.Contains(entry.Key) || u.ApplicabilityGates.Count!=1 ||
                u.ApplicabilityGates[0].Kind!="IntegerActivation" || !u.ApplicabilityGates[0].ScopeComplete))return false;
            if(u.EvidenceVersion!=1 || !u.EntryVerified || !u.LifecycleCertain || u.EvidenceReferences.Count==0 || u.States.Count==0 || u.ResourceFiles.Count==0) return false;
            if(u.OperationEvidence is not ("ConfirmedNormalOperation" or "RetainedAuditedReferences")) return false;
            if(u.RefreshAreaRefs.Distinct().Count()!=u.RefreshAreaRefs.Count || u.RefreshAreaRefs.Any(a=>!areas.Contains(a)) || u.AreaRefs.Any(a=>!u.RefreshAreaRefs.Contains(a))) return false;
            if(u.OwnershipReliable && u.AreaRefs.Count==0 || !u.OwnershipReliable && u.AreaRefs.Count>0 || u.AreaRefs.Distinct().Count()!=u.AreaRefs.Count) return false;
            foreach(var state in u.States) if(state.SharedVariableOnly && (state.Kind!="Door" || state.Keys.Count!=0 || state.SharedVariable.Length==0)) return false;
            foreach(var state in u.States) if(state.Kind is not("Door" or "SideDoor" or "SceneFlag" or "Barrier") || state.Keys.Count==0 && state.SharedVariable.Length==0) return false;
            foreach(var file in u.ResourceFiles)
                if(!(catalog.Files.TryGetValue(file.Key,out var hash)||catalog.SharedFiles.TryGetValue(file.Key,out hash)) || !hash.Equals(file.Value,StringComparison.OrdinalIgnoreCase)) return false;
            foreach(var a in u.AreaRefs)
                if(!areas.Contains(a) || !catalog.AreaUnlockRefs.TryGetValue(a,out var refs) || !refs.Contains(u.Id)) return false;
        }
        foreach(var s in catalog.Sources)
        {
            if(s.ReloadContainer204Version!=0 && !ReloadContainer204Rules.Contract(s))return false;
            if(s.Kind=="Upgrade" && s.Coffee==null) return false;
            if(s.ShootableEntry && (s.Kind!="Container" || s.Obligation?.Acquisition!="EventPickup" || s.Obligation.ResourceFiles.Count==0))return false;
            if(s.Coffee is { } c && (s.Kind!="Upgrade" || c.Version!=1 ||
                !c.BrewKey.EndsWith(":PersistentSceneTriggerEvents",StringComparison.Ordinal) ||
                !c.CupKey.EndsWith(":Interactable",StringComparison.Ordinal) || s.Keys.Count!=1 || s.Keys[0]!=c.CupKey ||
                s.Obligation?.ResourceFiles.Count is not >0 || c.BrewKey==c.CupKey)) return false;
            if(s.Keys.Any(k=>k.StartsWith("research:",StringComparison.Ordinal))) return false;
            if(s.Obligation?.Acquisition=="AuditedNoEntry" && s.Obligation.ResourceFiles.Count==0) return false;
            foreach(var file in s.Obligation?.ResourceFiles ?? new Dictionary<string,string>())
                if(!(catalog.Files.TryGetValue(file.Key,out var hash)||catalog.SharedFiles.TryGetValue(file.Key,out hash)) || !hash.Equals(file.Value,StringComparison.OrdinalIgnoreCase)) return false;
        }
        return catalog.AreaUnlockRefs.All(pair=>areas.Contains(pair.Key) && pair.Value.Count==pair.Value.Distinct().Count() && pair.Value.All(id=>ids.Contains(id) && catalog.Unlocks.Single(u=>u.Id==id).AreaRefs.Contains(pair.Key)));
    }
}
