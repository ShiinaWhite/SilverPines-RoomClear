namespace RoomClear;

public enum InitialItemQuality { Unavailable, Missing, InitializedNull, ItemData, InvalidType, Conflict, ReadFailure }
public readonly record struct NativeInitialItem(InitialItemQuality Quality, int? Remaining=null);
public sealed class InitialItemSpec
{
    public int Version {get;set;}
    public string Key {get;set;}="";
    public int Amount {get;set;}
    public string NativeType {get;set;}="";
    public bool DepletionRetained {get;set;}
    public bool NoAlternateMutation {get;set;}
    public List<string> Proof {get;set;}=new();
}
// Opt-in proof for one audited finite reward, NOT a generic missing-record rule.
public static class InitialItemRules
{
    public static SourceStatus Evaluate(SourceSpec s,IWorldState w)
    {
        var a=s.InitialItem;var p=s.Obligation;
        if(a is null || a.Version!=1 || a.Amount<=0 || a.NativeType!="ItemPickup/PersistentData" ||
           !a.DepletionRetained || !a.NoAlternateMutation || a.Proof.Count==0 ||
           s.Kind!="Item" || !s.InitialPositive || !s.NativeExact || s.Repeatable || s.ActivationUnknown ||
           s.Keys.Count!=1 || s.Keys[0]!=a.Key || s.RewardKeys.Count!=0 ||
           p?.Version!=1 || !p.LifecycleCertain || !p.OwnershipReliable || p.HostRepeatable ||
           p.RewardLifetime!="Finite" || p.Acquisition is not("Collider2D" or "ForcePickup" or "EventPickup" or "Inspection") ||
           p.ResourceFiles.Count==0 || !w.IsSourceEvidenceValid(s.Id))return SourceStatus.Unknown;
        bool uncertain=false;
        foreach(var gate in p.ApplicabilityGates)
        {
            if(gate.Keys.Any(w.ObjectiveVariableConflicting) || !string.IsNullOrEmpty(gate.Key) && w.ObjectiveVariableConflicting(gate.Key))return SourceStatus.Unknown;
            var v=GateRules.Value(gate,w);
            if(!v.HasValue)uncertain=true;
            else if(v.Value!=gate.Expected && (gate.ScopeComplete || gate.Destructive || p.LifecycleCertain))return SourceStatus.Dormant;
        }
        // Read a classified record from a complete current snapshot. Do not infer absence
        // from Read()==null, an unreadable map, a duplicate key, or a failed native cast.
        var e=w.ReadInitialItem(a.Key);
        if(e.Quality==InitialItemQuality.ItemData)
        {
            if(e.Remaining is null || e.Remaining<0 || e.Remaining>a.Amount)return SourceStatus.Unknown;
            if(e.Remaining==0)return SourceStatus.Collected; // depletion wins over stale live and map flags
            return !uncertain?SourceStatus.Remaining:SourceStatus.Unknown;
        }
        if(e.Quality is not(InitialItemQuality.Missing or InitialItemQuality.InitializedNull))return SourceStatus.Unknown;
        if(uncertain)return SourceStatus.Unknown;
        // Contradictory completion cannot be replaced by initial-reward inference.
        if(!string.IsNullOrEmpty(s.CompletionId) && w.IsCompleted(s.CompletionId) || s.Icons.Any(w.IsCleared))return SourceStatus.Unknown;
        return SourceStatus.Remaining;
    }
    public static string Evidence(SourceSpec s,IWorldState w)
    {
        var e=s.InitialItem is null?new NativeInitialItem(InitialItemQuality.Unavailable):w.ReadInitialItem(s.InitialItem.Key);
        return $"audited fixed finite initial item; native record={e.Quality}; remaining={e.Remaining}; result={Evaluate(s,w)}";
    }
}
