namespace RoomClear;

public enum ContainerQuality204 { Unavailable, Missing, InitializedNull, ContainerData, InvalidType, Conflict, ReadFailure }
public enum ContainerScene204 { Unknown, NotLoaded, Loaded }
public readonly record struct NativeContainer204(ContainerQuality204 Quality, bool Generated=false, int Amount=0, int ItemType=0, string AssetGUID="", bool Random=false);
// This is an explicitly audited re-entry obligation, not a current-live observation.
// No generic missing-record or lifecycle-certain inference is introduced.
public static class ReloadContainer204Rules
{
    public const string Id="Downtown_Cable_Car_Station_Exterior/1016/Container/0";
    public const string Scene="Downtown_Cable_Car_Station_Exterior";
    public const string Key="Downtown_Cable_Car_Station_Exterior:6dcfbdd2-baab-4880-9d12-971514941b78:InteractableCommand:0";
    public const string Herb="44cd5a7b4b540c54abe3616d360b1eaa";
    public const string Difficulty="a18f5bb1-79e4-491c-8735-2c2677235e7b:DifficultyToggle";
    public static bool Contract(SourceSpec s)
    {
        var p=s.Obligation;var loot=s.Loot;
        if(s.ReloadContainer204Version!=1 || s.Id!=Id || s.Scene!=Scene || s.Kind!="Container" ||
           !s.NativeExact || !s.RegionCertain || s.Repeatable || s.Keys.Count!=1 || s.Keys[0]!=Key || s.RewardKeys.Count!=0 ||
           p?.Version!=1 || !p.OwnershipReliable || p.OwnershipMethod!="BakedAOM" || p.Acquisition!="Collider2D" ||
           p.HostRepeatable || p.RewardLifetime!="Finite" || p.LifecycleCertain || p.ResourceFiles.Count!=3 ||
           p.Proof.Count==0 || p.StructureSignature!="975f887c19b9c39474d644ebf88b5098a2b71942d4a3bc7aa17238bb1c344dbe" ||
           loot==null || !loot.Resolved || loot.Forced || loot.Table!="LootTable_ContainerHerbGreen" || loot.Candidates.Count!=1)return false;
        var r=loot.Candidates[0];
        if(r.Weight!=1 || r.Flags!=0 || r.ScoreType!=0 || r.RequiredLevel!=0 || r.Type!=1 || !r.ItemValid || r.Random || r.Amount!=1)return false;
        if(p.ApplicabilityGates.Count!=2)return false;
        var ds=p.ApplicabilityGates.Where(g=>g.Kind=="FlagAliases").ToArray();
        var vs=p.ApplicabilityGates.Where(g=>g.Kind=="VariableActivation").ToArray();
        if(ds.Length!=1 || vs.Length!=1)return false;
        var d=ds[0];
        var v=vs[0];
        return d!=null && d.Keys.Count==1 && d.Keys[0]==Difficulty && !d.Expected && d.Destructive &&
            v!=null && v.Keys.Count==1 && v.Keys[0]=="PV_StormVOTriggered" && v.Key=="" && v.Expected && v.ScopeComplete && v.TrueActive==true && v.FalseActive==false;
    }
    public static SourceStatus Evaluate(SourceSpec s,IWorldState w)
    {
        if(!Contract(s) || !w.IsSourceEvidenceValid(s.Id))return SourceStatus.Unknown;
        bool unknown=false;
        foreach(var g in s.Obligation!.ApplicabilityGates)
        {
            if(g.Keys.Append(g.Key).Any(w.ObjectiveVariableConflicting))return SourceStatus.Unknown;
            var v=GateRules.Value(g,w);
            if(!v.HasValue)unknown=true;
            else if(v.Value!=g.Expected)return SourceStatus.Dormant;
        }
        var r=w.ReadContainer204();
        if(r.Quality!=ContainerQuality204.ContainerData || r.Amount<0 || r.Amount>1 || r.Random)return SourceStatus.Unknown;
        if(r.Generated)
        {
            if(r.ItemType!=1 || r.AssetGUID!=Herb)return SourceStatus.Unknown;
            if(r.Amount==0)return SourceStatus.Collected; // actual depletion wins over stale live and reload evidence
        }
        else if(r.Amount!=0 || r.ItemType!=0 || r.AssetGUID!="")return SourceStatus.Unknown;
        if(unknown)return SourceStatus.Unknown;
        // Only a trustworthy complete scene inventory may say NotLoaded. A loaded
        // inactive listener, duplicate instance, stale binding or transition is not re-entry.
        return w.ReadContainerScene204() switch
        {
            ContainerScene204.NotLoaded=>SourceStatus.Remaining,
            ContainerScene204.Loaded when w.IsLiveRemaining(s.Id)=>SourceStatus.Remaining,
            _=>SourceStatus.Unknown
        };
    }
    public static string Evidence(SourceSpec s,IWorldState w)=>$"audited single-container re-entry; scene={w.ReadContainerScene204()}; native={w.ReadContainer204().Quality}; result={Evaluate(s,w)}";
}
