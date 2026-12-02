namespace RoomClear;

public static class Evaluator130
{
    public static SourceStatus Source(SourceSpec source, IWorldState world)
    {
        if(source.Exclusion is "EnvironmentalReading" or "RepeatableMinigameSupply" or "InaccessiblePerformance") return SourceStatus.Dormant;
        if (source.Repeatable) return SourceStatus.Unknown;
        bool live = world.IsLiveRemaining(source.Id);
        if (live && source.RewardKeys.Count==0) return source.RegionCertain ? SourceStatus.Remaining : SourceStatus.Unknown;
        if(source.InspectionProxy) return source.InspectionAudited ? SourceStatus.Dormant : SourceStatus.Unknown;
        var entries = source.Keys.Select(world.Read).Where(x => x.HasValue).Select(x => x!.Value).ToArray();
        // Conflicting aliases must never choose the more optimistic value.
        bool conflict = entries.Distinct().Skip(1).Any();
        EntryState? entry = !conflict && entries.Length > 0 ? entries[0] : null;
        if(source.RewardKeys.Count>0)
        {
            var flags=source.RewardKeys.Select(k=>world.Read(k)?.Flag).Where(x=>x.HasValue).Distinct().ToArray();
            if(flags.Length!=1 || source.ActivationUnknown || !source.RegionCertain) return SourceStatus.Unknown;
            if(conflict || entry?.Remaining<0) return SourceStatus.Unknown;
            // A pre-win zero is the native empty prize placeholder, not a collected key.
            if(flags[0]==false) return SourceStatus.Remaining;
            return live || entry?.Remaining>0 ? SourceStatus.Remaining : entry?.Remaining==0 ? SourceStatus.Collected : SourceStatus.Unknown;
        }
        bool gateUnknown = source.ActivationUnknown;
        foreach (var g in source.Gates)
        {
            bool? value = GateRules130.Value(g,world);
            if (!value.HasValue) gateUnknown = true;
            else if (value.Value != g.Expected && (g.Destructive || g.ScopeComplete || !source.ActivationUnknown)) return SourceStatus.Dormant;
        }
        if (conflict) return SourceStatus.Unknown;
        // Current positive native state wins over an old monotonic completion/icon flag.
        if (!gateUnknown && entry.HasValue)
        {
            var e=entry.Value;
            if (source.Kind=="Item" && e.Remaining>0 || source.Kind is "Lore" or "Money" && e.PickedUp==false ||
                source.Kind=="Container" && e.Generated==true && e.Remaining>0 || source.Kind=="Upgrade" && e.Flag==false)
                return source.RegionCertain ? SourceStatus.Remaining : SourceStatus.Unknown;
        }
        if(entry.HasValue)
        {
            var e=entry.Value;
            if(e.Remaining<0) return SourceStatus.Unknown;
            // Uncertain eligibility cannot turn contradictory positive state into a completion.
            if(source.Kind=="Item" && e.Remaining>0 || source.Kind is "Lore" or "Money" && e.PickedUp==false ||
               source.Kind=="Container" && e.Generated==true && e.Remaining>0 || source.Kind=="Upgrade" && e.Flag==false) return SourceStatus.Unknown;
            if(source.Kind=="Container" && e.Generated==false)
                return PendingContainer(source,world,gateUnknown,true);
        }
        // Resource audit proves this prop has no collection entry point. Absence of a save
        // record is not the reason for exclusion; contradictory positive native state above wins.
        if(source.UnwiredVisual || source.NoCollectibleDefinition) return SourceStatus.Dormant;
        // A valid native completion is useful even if the old object's activation is no longer observable.
        if (entry.HasValue)
        {
            var e = entry.Value;
            if (source.Kind == "Item" && e.Remaining == 0) return SourceStatus.Collected;
            if (source.Kind is "Lore" or "Money" && e.PickedUp == true) return SourceStatus.Collected;
            if (source.Kind == "Container" && e.Generated == true && e.Remaining == 0) return SourceStatus.Collected;
            if (source.Kind == "Upgrade" && e.Flag==true) return SourceStatus.Collected;
        }
        if(entry?.Initialized==true && source.Kind is "Item" or "Lore" && source.InitialPositive)
            return !gateUnknown && source.RegionCertain ? SourceStatus.Remaining : SourceStatus.Unknown;
        // Generic interactions can call SetCleared explicitly. Only an audited pickup
        // binding without an independent marker writer may use its completion bit.
        if ((!string.IsNullOrEmpty(source.CompletionId) && world.IsCompleted(source.CompletionId)) ||
            source.IconCompletionTrusted && source.Icons.Any(world.IsCleared)) return SourceStatus.Collected;
        if (gateUnknown) return SourceStatus.Unknown;
        if(source.Access!=null)
        {
            var health=source.Access.Keys.Select(k=>world.Read(k)?.Health).Where(x=>x.HasValue).Distinct().ToArray();
            if(health.Length!=1 || health[0]<0) return SourceStatus.Unknown;
            // Both intact and destroyed states retain the finite item obligation. Missing item
            // data never means collected. A saved health value proves the audited mechanism exists.
            if(source.Kind=="Item" && source.InitialPositive && source.RegionCertain) return SourceStatus.Remaining;
        }
        if(source.Kind=="Container") return PendingContainer(source,world,false,false);
        // A present entry with native Data==null is initialization evidence, not a missing record.
        // Finite ItemPickup writes a zero record on PickupItem; it does not write its positive initial amount.
        // This is not a missing-record inference: the native map has discovered a finite,
        // positive, one-shot source, whose activation/lifetime audit permits this evidence.
        if(source.RegionCertain && source.NativeRemainder && source.Icons.Any(world.IsDiscovered)) return SourceStatus.Remaining;
        return SourceStatus.Unknown;
    }

    private static SourceStatus PendingContainer(SourceSpec source,IWorldState world,bool gateUnknown,bool hasUngeneratedRecord)
    {
        if(gateUnknown) return SourceStatus.Unknown;
        var pending=LootRules.Pending(source.Loot,world);
        if(pending==PendingLoot.Empty && source.Loot?.EmptyExcludable==true) return SourceStatus.Dormant;
        bool observed=hasUngeneratedRecord || source.Icons.Any(world.IsDiscovered);
        return source.RegionCertain && observed && pending==PendingLoot.PositiveCandidate ? SourceStatus.Remaining : SourceStatus.Unknown;
    }

    // Offline audit detail; the runtime UI continues to expose only aggregate room colours.
    public static string Evidence(SourceSpec s,IWorldState w)
    {
        if(!string.IsNullOrEmpty(s.Exclusion)) return "audited exclusion: "+s.Exclusion;
        if(s.RewardKeys.Count>0) return "finite first-win reward: controller and pickup records checked independently";
        var entries=s.Keys.Select(w.Read).Where(x=>x.HasValue).Select(x=>x!.Value).ToArray();
        var state=Source(s,w);
        if(w.IsLiveRemaining(s.Id)) return "live positive catalogued item";
        if(entries.Distinct().Skip(1).Any()) return "conflicting persistent aliases";
        if(state==SourceStatus.Collected)
        {
            bool processed=entries.Any(e=>s.Kind=="Item" && e.Remaining==0 || s.Kind is "Lore" or "Money" && e.PickedUp==true || s.Kind=="Container" && e.Generated==true && e.Remaining==0 || s.Kind=="Upgrade" && e.Flag==true);
            return processed ? "native processed/depleted state" : !string.IsNullOrEmpty(s.CompletionId) && w.IsCompleted(s.CompletionId) ? "native completed item ID" : "audited pickup-bound cleared icon";
        }
        if(state==SourceStatus.Dormant) return s.InspectionProxy ? "display proxy; actual inspection pickups indexed separately" : s.NoCollectibleDefinition ? "no serialized collectible definition" : s.UnwiredVisual ? "audited non-interactive prop: no caller, map item identity, interaction surface or 2D pickup collider" : s.Kind=="Container" && LootRules.Pending(s.Loot,w)==PendingLoot.Empty ? "audited empty effective loot path" : "known inactive gate";
        if(state==SourceStatus.Remaining)
        {
            if(s.Access!=null) return "audited destructible access + native health; actual pickup not depleted";
            if(s.Kind=="Container" && !entries.Any(e=>e.Generated==true && e.Remaining>0)) return "eligible positive loot candidate: "+(s.Loot?.Forced==true?"forced":s.Loot?.Table);
            if(entries.Any(e=>e.Initialized) && s.Kind=="Item")return "native initialized null entry + audited positive initial quantity";
            if(entries.Length>0) return "positive native persistent state";
            return "discovered audited positive initial item";
        }
        return !s.RegionCertain ? "unproven ownership: "+s.Ownership : s.ActivationUnknown ? "unresolved lifecycle: "+string.Join("; ",s.ActivationReasons) : "insufficient evidence";
    }

    public static RoomResult Room(AreaSpec area, IReadOnlyDictionary<string, SourceSpec> sources, IWorldState world)
    {
        if (!world.IsVisited(area.Id)) return new(RoomStatus.Original, "unvisited");
        bool unknown = !area.Audited || area.Blockers.Count > 0;
        foreach (string id in area.Sources)
        {
            if (!sources.TryGetValue(id, out var source)) { unknown = true; continue; }
            switch (Source(source, world))
            {
                case SourceStatus.Remaining: return new(RoomStatus.Remaining, "confirmed remaining source");
                case SourceStatus.Unknown: unknown = true; break;
            }
        }
        return unknown ? new(RoomStatus.Original, "incomplete evidence") : new(RoomStatus.Complete, "audited sources complete");
    }
}
