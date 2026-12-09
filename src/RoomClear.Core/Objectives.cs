namespace RoomClear;

public enum ObjectiveStatus { Undiscovered, Dormant, Remaining, Completed, Retired, Unknown, Excluded }
public readonly record struct NativeObjectiveState(string Type, bool? Value=null, int? Number=null, bool? Secondary=null);
public sealed class ObjectiveCondition
{
    public string Kind { get; set; } = "";
    public string Key { get; set; } = "";
    public string Type { get; set; } = "";
    public string Field { get; set; } = "Value";
    public string Operator { get; set; } = "Equal";
    public int Number { get; set; }
    public bool MissingIsFalse { get; set; }
    public bool AllowInitialized { get; set; }
    public List<ObjectiveCondition> Terms { get; set; } = new();
}
public sealed class ObjectiveSpec
{
    public ScopedSuccessSpec? ScopedSuccess {get;set;}
    public string Id { get; set; } = "";
    public string Scene { get; set; } = "";
    public int Component { get; set; }
    public string IconGUID { get; set; } = "";
    public bool SharedIcon { get; set; }
    public int EvidenceVersion { get; set; }
    public string Strategy { get; set; } = "";
    public string ExclusionReason { get; set; } = "";
    public ObjectiveCondition? Discovery { get; set; }
    public ObjectiveCondition? Completion { get; set; }
    public ObjectiveCondition? CompletionWitness { get; set; }
    public List<ObjectiveCondition> Applicability { get; set; } = new();
    public ObjectiveCondition? Retirement { get; set; }
    public List<string> NativeMapAreaRefs { get; set; } = new();
    public List<string> OperationAreaRefs { get; set; } = new();
    public List<string> StateCarrierAreaRefs { get; set; } = new();
    public List<string> AreaRefs { get; set; } = new();
    public List<string> RefreshAreaRefs { get; set; } = new();
    public List<string> SourceRefs { get; set; } = new();
    public List<string> UnlockRefs { get; set; } = new();
    public Dictionary<string,string> ResourceFiles { get; set; } = new();
    public string StructureSignature { get; set; } = "";
    public List<string> Evidence { get; set; } = new();
}
public static class ObjectiveRules
{
    public static ObjectiveStatus Evaluate(ObjectiveSpec spec,IWorldState world,bool evidenceValid=true)
    {
        if(spec.Strategy=="Excluded") return ObjectiveStatus.Excluded;
        if(!evidenceValid || spec.EvidenceVersion!=1 || spec.Evidence.Count==0) return ObjectiveStatus.Unknown;
        if(Conflicting(spec.Discovery,world) || Conflicting(spec.Completion,world) || Conflicting(spec.CompletionWitness,world))return ObjectiveStatus.Unknown;
        bool? discovered=Value(spec.Discovery,world);
        if(discovered==false) return ObjectiveStatus.Undiscovered;
        if(discovered!=true) return ObjectiveStatus.Unknown;
        foreach(var gate in spec.Applicability)
        {
            var active=Value(gate,world);
            if(active==false) return ObjectiveStatus.Dormant;
            if(!active.HasValue) return ObjectiveStatus.Unknown;
        }
        if(spec.Retirement!=null)
        {
            var retired=Value(spec.Retirement,world);
            if(retired==true) return ObjectiveStatus.Retired;
            if(!retired.HasValue) return ObjectiveStatus.Unknown;
        }
        // Independent native completion wins over a polluted/lagging shared icon.
        bool? done=Value(spec.Completion,world);
        if(spec.ScopedSuccess is {} success)
        {
            if(success.Version!=1 || success.Variable.Length==0 || success.CommandKey.Length==0)return ObjectiveStatus.Unknown;
            var command=world.ReadObjective(success.CommandKey);
            if(command.HasValue && (command.Value.Type is not("Null" or "InteractableMinigameCommand/PersistentData") || command.Value.Number<0))return ObjectiveStatus.Unknown;
            var legacy=world.ReadObjective(spec.Completion!.Key);
            if(legacy.HasValue && (legacy.Value.Type is not("Null" or "Interactable/PersistentData") || legacy.Value.Number<0))return ObjectiveStatus.Unknown;
            if(world.ObjectiveVariableConflicting(success.Variable))return ObjectiveStatus.Unknown;
            bool? open=world.ObjectiveVariable(success.Variable);
            bool terminal=command?.Type=="InteractableMinigameCommand/PersistentData" && command?.Value==true;
            if(done==true && command?.Type=="InteractableMinigameCommand/PersistentData" && command?.Value==false)return ObjectiveStatus.Unknown;
            if(open==false && !success.AllowVariableReset && (done==true || terminal))return ObjectiveStatus.Unknown;
            if(terminal)return open==true || done==true?ObjectiveStatus.Completed:ObjectiveStatus.Unknown;
            if(open==true && command?.Type=="InteractableMinigameCommand/PersistentData" && command?.Value==false)return ObjectiveStatus.Unknown;
            // ColdStartup can set global open without completing this interaction.
            if(open==true && done!=true)return ObjectiveStatus.Unknown;
        }
        if(done==true && spec.CompletionWitness is { } witness)
        {
            var seen=world.ReadObjective(witness.Key);
            if(seen.HasValue && Value(witness,world)!=true)return ObjectiveStatus.Unknown;
        }
        return done.HasValue ? done.Value?ObjectiveStatus.Completed:ObjectiveStatus.Remaining : ObjectiveStatus.Unknown;
    }
    private static bool Conflicting(ObjectiveCondition? c,IWorldState world,int depth=0)=>c!=null && (depth>16 || c.Kind=="Record" && world.ReadObjective(c.Key)?.Type=="Conflict" || c.Terms.Any(t=>Conflicting(t,world,depth+1)));
    public static bool? Value(ObjectiveCondition? c,IWorldState world,int depth=0)
    {
        if(c==null || depth>16) return null;
        if(c.Kind is "Any" or "All")
        {
            if(c.Terms.Count==0 || c.Terms.Count>64)return null;
            bool unknown=false;
            foreach(var term in c.Terms)
            {
                var v=Value(term,world,depth+1);
                if(c.Kind=="Any" && v==true)return true;
                if(c.Kind=="All" && v==false)return false;
                if(!v.HasValue)unknown=true;
            }
            return unknown?null:c.Kind=="All";
        }
        if(c.Key.Length==0)return null;
        if(c.Kind=="Variable")return world.ObjectiveVariable(c.Key);
        if(c.Kind=="IconDiscovered")return world.IsDiscovered(c.Key);
        if(c.Kind=="IconCleared")return world.IsCleared(c.Key);
        if(c.Kind!="Record")return null;
        var state=world.ReadObjective(c.Key);
        if(!state.HasValue)return c.MissingIsFalse?false:null;
        if(state.Value.Type=="Null")return c.AllowInitialized?false:null;
        if(state.Value.Type!=c.Type)return null;
        if(state.Value.Number<0)return null;
        if(c.Field=="Value")return state.Value.Value;
        if(c.Field=="Secondary")return state.Value.Secondary;
        if(c.Field!="Number" || !state.Value.Number.HasValue)return null;
        int n=state.Value.Number.Value;
        if(n<0)return null;
        return c.Operator switch {"Equal"=>n==c.Number,"Greater"=>n>c.Number,"AtLeast"=>n>=c.Number,_=>null};
    }
}
public static class ObjectiveEvaluator
{
    public static RoomResult Room(AreaSpec area,IReadOnlyDictionary<string,SourceSpec> sources,IReadOnlyDictionary<string,UnlockSpec> unlocks,IEnumerable<string> unlockRefs,IReadOnlyDictionary<string,ObjectiveSpec> objectives,IEnumerable<string> objectiveRefs,IWorldState world,bool includeUnlocks=true,bool includeObjectives=true,Func<UnlockSpec,bool>? unlockEvidence=null,Func<ObjectiveSpec,bool>? objectiveEvidence=null)
    {
        var previous=ExplorationEvaluator.Room(area,sources,unlocks,unlockRefs,world,includeUnlocks,unlockEvidence);
        // OFF never reads third-type state or resources, preserving exact 1.8 behaviour.
        if(!includeObjectives || !world.IsVisited(area.Id) || previous.Status==RoomStatus.Remaining)return previous;
        bool unknown=previous.Status==RoomStatus.Original;
        foreach(string id in objectiveRefs)
        {
            if(!objectives.TryGetValue(id,out var spec) || !spec.AreaRefs.Contains(area.Id)) { unknown=true;continue; }
            var state=ObjectiveRules.Evaluate(spec,world,objectiveEvidence?.Invoke(spec)!=false);
            if(state==ObjectiveStatus.Remaining)return new(RoomStatus.Remaining,"confirmed special exploration remaining");
            if(state==ObjectiveStatus.Unknown)unknown=true;
        }
        return unknown?new(RoomStatus.Original,"incomplete exploration evidence"):new(RoomStatus.Complete,"audited applicable obligations complete");
    }
}
public static class ObjectiveCatalog
{
    private static bool Condition(ObjectiveCondition? c,bool discovery=false,int depth=0)
    {
        if(c==null || depth>16)return false;
        if(c.Kind is "Any" or "All")return c.Terms.Count is >0 and <=64 && c.Terms.All(v=>Condition(v,discovery,depth+1));
        if(c.Key.Length==0 || c.MissingIsFalse && !discovery)return false;
        if(c.Kind is "Variable" or "IconDiscovered" or "IconCleared")return c.Terms.Count==0;
        if(c.Kind!="Record" || c.Number<0 || c.Terms.Count!=0 || c.Operator is not("Equal" or "Greater" or "AtLeast"))return false;
        return c.Type switch {
            "PersistentSceneTriggerEvents/PersistentData" or "InteractableMinigameCommand/PersistentData" or "InteractableApplyItemCommand/PersistentData" or "LevelTransitionDoor/PersistentData"=>c.Field=="Value",
            "Interactable/PersistentData"=>c.Field is "Value" or "Number",
            "InteractableDialogueCommand/PersistentData" or "ItemPickup/PersistentData"=>c.Field=="Number",
            "NewSideDoor/PersistentData"=>c.Field is "Value" or "Secondary",
            _=>false};
    }
    private static bool UsesIcon(ObjectiveCondition? c,string key)=>c!=null && (c.Kind.StartsWith("Icon",StringComparison.Ordinal) && c.Key==key || c.Terms.Any(t=>UsesIcon(t,key)));
    public static bool IsValid(Catalog c)
    {
        if(c.Format!=10 || c.Objectives.Count==0)return false;
        var areas=c.Areas.Select(a=>a.Id).ToHashSet(StringComparer.Ordinal);
        var ids=c.Objectives.Select(o=>o.Id).ToHashSet(StringComparer.Ordinal);
        if(ids.Count!=c.Objectives.Count || ids.Contains(""))return false;
        var shared=c.Objectives.GroupBy(o=>o.IconGUID).Where(g=>g.Count()>1).Select(g=>g.Key).ToHashSet(StringComparer.Ordinal);
        var sources=c.Sources.Select(s=>s.Id).ToHashSet(StringComparer.Ordinal);var unlocks=c.Unlocks.Select(s=>s.Id).ToHashSet(StringComparer.Ordinal);
        foreach(var o in c.Objectives)
        {
            if(o.ScopedSuccess is {} scoped && (scoped.Version!=1 || scoped.Variable.Length==0 || scoped.CommandKey.Length==0 || o.Completion?.Kind!="Record" || o.Completion.Type!="Interactable/PersistentData"))return false;
            if(o.EvidenceVersion!=1 || o.Scene.Length==0 || o.Component<=0 || o.IconGUID.Length==0 || o.Evidence.Count==0 || o.Strategy is not("Independent" or "Native" or "Excluded"))return false;
            if(o.SharedIcon!=shared.Contains(o.IconGUID))return false;
            if(new[]{o.NativeMapAreaRefs,o.OperationAreaRefs,o.StateCarrierAreaRefs,o.AreaRefs,o.RefreshAreaRefs}.Any(r=>r.Distinct().Count()!=r.Count || r.Any(a=>!areas.Contains(a))))return false;
            if(o.SourceRefs.Any(id=>!sources.Contains(id)) || o.UnlockRefs.Any(id=>!unlocks.Contains(id)))return false;
            if(o.Strategy=="Excluded") { if(o.ExclusionReason.Length==0 || o.AreaRefs.Count!=0)return false;continue; }
            if(o.AreaRefs.Count==0 || !o.AreaRefs.ToHashSet().SetEquals(o.NativeMapAreaRefs) || o.AreaRefs.Any(a=>!o.RefreshAreaRefs.Contains(a)))return false;
            if(o.StructureSignature.Length!=64 || o.ResourceFiles.Count==0 || !Condition(o.Discovery,true) || !Condition(o.Completion) || o.CompletionWitness!=null && (!Condition(o.CompletionWitness) || o.CompletionWitness.Kind!="Record") || o.Applicability.Any(t=>!Condition(t)) || o.Retirement!=null && !Condition(o.Retirement))return false;
            if(o.SharedIcon && (o.Strategy!="Independent" || UsesIcon(o.Discovery,o.IconGUID) || UsesIcon(o.Completion,o.IconGUID)))return false;
            if(o.Strategy=="Native" && (o.Completion!.Kind!="IconCleared" || o.Completion.Key!=o.IconGUID || o.Discovery!.Kind!="IconDiscovered" || o.Discovery.Key!=o.IconGUID))return false;
            foreach(var f in o.ResourceFiles)if(!(c.Files.TryGetValue(f.Key,out var hash)||c.SharedFiles.TryGetValue(f.Key,out hash)) || !hash.Equals(f.Value,StringComparison.OrdinalIgnoreCase))return false;
            foreach(string a in o.AreaRefs)if(!c.AreaObjectiveRefs.TryGetValue(a,out var refs) || !refs.Contains(o.Id))return false;
        }
        return c.AreaObjectiveRefs.All(r=>areas.Contains(r.Key) && r.Value.Count==r.Value.Distinct().Count() && r.Value.All(id=>ids.Contains(id) && c.Objectives.Single(o=>o.Id==id).AreaRefs.Contains(r.Key)));
    }
}
public sealed class ScopedSuccessSpec
{
    public int Version {get;set;}
    public string Variable {get;set;}="";
    public string CommandKey {get;set;}="";
    public bool AllowVariableReset {get;set;}
}
