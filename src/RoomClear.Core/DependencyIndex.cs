namespace RoomClear;

// Conservative reverse dependencies. Ambiguous native notifications still use
// full invalidation; these indices never infer discovery, ownership or completion.
public sealed class DependencyIndex
{
    public Dictionary<string,HashSet<string>> StateAreas { get; }=new(StringComparer.Ordinal);
    public Dictionary<string,HashSet<string>> ResourceAreas { get; }=new(StringComparer.Ordinal);
    private static void Add(Dictionary<string,HashSet<string>> index,string key,IEnumerable<string> areas)
    {
        if(string.IsNullOrEmpty(key))return;
        if(!index.TryGetValue(key,out var values))index[key]=values=new(StringComparer.Ordinal);
        foreach(string a in areas)values.Add(a);
    }
    private void Gates(IEnumerable<GateSpec> gates,IEnumerable<string> areas)
    {foreach(var g in gates){Add(StateAreas,g.Key,areas);foreach(var key in g.Keys)Add(StateAreas,key,areas);}}
    private void Condition(ObjectiveCondition? c,IEnumerable<string> areas)
    {if(c==null)return;Add(StateAreas,c.Key,areas);foreach(var t in c.Terms)Condition(t,areas);}
    public DependencyIndex(Catalog catalog)
    {
        var sourceAreas=new Dictionary<string,HashSet<string>>(StringComparer.Ordinal);
        foreach(var area in catalog.Areas)
        {
            Add(ResourceAreas,area.Bundle,new[]{area.Id});
            foreach(string file in area.ResourceFiles.Keys)Add(ResourceAreas,file,new[]{area.Id});
            foreach(var id in area.Sources)Add(sourceAreas,id,new[]{area.Id});
        }
        foreach(var s in catalog.Sources)
        {
            if(!sourceAreas.TryGetValue(s.Id,out var areas))continue;
            foreach(var key in s.Keys.Concat(s.RewardKeys).Concat(s.Icons))Add(StateAreas,key,areas);
            Add(StateAreas,s.CompletionId,areas);
            if(s.Id==Lighthouse205Rules.SourceId)Add(StateAreas,Lighthouse205Rules.Interaction,areas);
            if(s.Coffee is {} coffee){Add(StateAreas,coffee.BrewKey,areas);Add(StateAreas,coffee.CupKey,areas);}
            if(s.Access!=null)foreach(var key in s.Access.Keys)Add(StateAreas,key,areas);
            Gates(s.Gates,areas);
            if(s.Obligation is {} o){Gates(o.ApplicabilityGates,areas);Gates(o.AccessConditions,areas);foreach(var file in o.ResourceFiles.Keys)Add(ResourceAreas,file,areas);}
        }
        foreach(var u in catalog.Unlocks)
        {
            var areas=u.AreaRefs.Concat(u.RefreshAreaRefs).Distinct(StringComparer.Ordinal).ToArray();
            foreach(var state in u.States){foreach(var key in state.Keys)Add(StateAreas,key,areas);Add(StateAreas,state.SharedVariable,areas);}
            Gates(u.ApplicabilityGates,areas);foreach(var file in u.ResourceFiles.Keys)Add(ResourceAreas,file,areas);
        }
        foreach(var o in catalog.Objectives)
        {
            var areas=o.AreaRefs.Concat(o.RefreshAreaRefs).Distinct(StringComparer.Ordinal).ToArray();
            Add(StateAreas,o.IconGUID,areas);Condition(o.Discovery,areas);Condition(o.Completion,areas);Condition(o.CompletionWitness,areas);Condition(o.Retirement,areas);foreach(var c in o.Applicability)Condition(c,areas);
            if(o.ScopedSuccess is {} success){Add(StateAreas,success.Variable,areas);Add(StateAreas,success.CommandKey,areas);}
            foreach(var file in o.ResourceFiles.Keys)Add(ResourceAreas,file,areas);
        }
        foreach(var group in catalog.Sources.Where(s=>s.OwnedReward!=null).GroupBy(s=>s.OwnedReward!.Kind+":"+s.OwnedReward.AssetGUID))
        {
            var affected=group.SelectMany(s=>sourceAreas.GetValueOrDefault(s.Id,new())).Distinct(StringComparer.Ordinal).ToArray();
            foreach(var s in group)foreach(string key in s.Keys)Add(StateAreas,key,affected);
        }
    }
}
