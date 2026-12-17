namespace RoomClear;

public static class Evaluator
{
    public static SourceStatus Source(SourceSpec source, IWorldState world)
    {
        if(source.Id==Lighthouse205Rules.SourceId) return Lighthouse205Rules.Evaluate(source,world);
        var policy=source.Obligation;
        if(policy?.Version!=1 || policy.Proof.Count==0) return SourceStatus.Unknown;
        if(!world.IsSourceEvidenceValid(source.Id)) return SourceStatus.Unknown;
        // Build 27470357. These map markers survived replacement of the persistent host.
        // A discovered or cleared marker cannot establish anything about the new key.
        bool reusedMarker = source.Id is "Downtown_Ship_Interior/300/Container/0" or
            "LinusTest/1519/Item/-1" or "LinusTest/2043/Container/0" or "Outskirts_Ferry_Landing/5545/Container/0";
        if(reusedMarker || source.Id is "Downtown_Ship_Interior/366/Item/-1" or "Downtown_Ferry_Landing/1941/Container/1"
            or "Outskirts_Ferry_Landing/6762/Container/1" or "Church_Woods_Beach/1173/Item/-1")
        {
            if(source.Keys.Count!=1) return SourceStatus.Unknown;
            string key=source.Keys[0];
            // The flattened entry can hide duplicate native records or an unexpected type.
            if(source.Kind=="Item" ? world.ReadObjective(key) is { Type: not ("Null" or "ItemPickup/PersistentData") }
                : world.ReadCompletion(key) is { Type: not ("Null" or "InteractableLootContainerCommand/PersistentData") })
                return SourceStatus.Unknown;
            if(source.Id=="Downtown_Ferry_Landing/1941/Container/1" && world.ObjectiveVariableConflicting("PV_StormVOTriggered"))
                return SourceStatus.Unknown;
        }
        if(source.ReloadContainer204Version!=0) return ReloadContainer204Rules.Evaluate(source,world);
        if(source.InitialItem is not null) return InitialItemRules.Evaluate(source,world);
        if(source.OwnedReward is {} reward)
        {
            if(reward.Version!=1 || reward.Kind is not("Lore" or "Artifact") || reward.AssetGUID.Length!=32 || reward.AssetGUID.Any(c=>!Uri.IsHexDigit(c))) return SourceStatus.Unknown;
            foreach(string key in source.Keys)
            {
                var record=world.ReadObjective(key);
                if(record.HasValue && (record.Value.Type is not("Null" or "ItemPickup/PersistentData") || record.Value.Number<0))return SourceStatus.Unknown;
            }
        }
        bool ownership=policy.OwnershipReliable;
        bool acquisition=policy.Acquisition is "Collider2D" or "ForcePickup" or "EventPickup" or "Inspection";
        if(source.Coffee!=null) return Coffee(source,world,ownership && acquisition);
        if(source.ShootableEntry)
        {
            var native=source.Keys.Select(world.ReadCompletion).Where(v=>v.HasValue).Select(v=>v!.Value).ToArray();
            if(native.Length==0 || native.Any(v=>v.Type!="InteractableLootContainerCommand/PersistentData")) return SourceStatus.Unknown;
        }
        if(source.Exclusion is "EnvironmentalReading" or "RepeatableMinigameSupply" or "InaccessiblePerformance") return SourceStatus.Dormant;
        if(policy.RewardLifetime=="Replenishable") return SourceStatus.Dormant;
        bool live = world.IsLiveRemaining(source.Id);
        if(source.InspectionProxy) return source.InspectionAudited ? SourceStatus.Dormant : SourceStatus.Unknown;
        var entries = source.Keys.Select(world.Read).Where(x => x.HasValue).Select(x => x!.Value).ToArray();
        // Conflicting aliases must never choose the more optimistic value.
        bool conflict = entries.Distinct().Skip(1).Any();
        EntryState? entry = !conflict && entries.Length > 0 ? entries[0] : null;
        if(conflict || entry?.Remaining<0) return SourceStatus.Unknown;
        if (live && Clinic205Rules.DuplicateReward(source,world,entry)) return SourceStatus.Dormant;
        if (live && source.RewardKeys.Count==0 && policy.RewardLifetime=="Finite") return ownership && acquisition ? SourceStatus.Remaining : SourceStatus.Unknown;
        if(source.RewardKeys.Count>0)
        {
            var flags=source.RewardKeys.Select(k=>world.Read(k)?.Flag).Where(x=>x.HasValue).Distinct().ToArray();
            if(flags.Length!=1 || !policy.LifecycleCertain || !ownership || !acquisition) return SourceStatus.Unknown;
            if(conflict || entry?.Remaining<0) return SourceStatus.Unknown;
            // A pre-win zero is the native empty prize placeholder, not a collected key.
            if(flags[0]==false) return SourceStatus.Remaining;
            return live || entry?.Remaining>0 ? SourceStatus.Remaining : entry?.Remaining==0 ? SourceStatus.Collected : SourceStatus.Unknown;
        }
        bool gateUnknown = !policy.LifecycleCertain;
        foreach (var g in policy.ApplicabilityGates)
        {
            bool? value = GateRules.Value(g,world);
            if (!value.HasValue) gateUnknown = true;
            else if (value.Value != g.Expected && (g.Destructive || g.ScopeComplete || policy.LifecycleCertain)) return SourceStatus.Dormant;
        }
        if(policy.RewardLifetime is not ("Finite" or "FirstWin")) return SourceStatus.Unknown;
        if (conflict || entry?.Remaining<0) return SourceStatus.Unknown;
        if(policy.Acquisition=="AuditedNoEntry") return !policy.LifecycleCertain || entry?.Remaining>0 || (source.Kind is "Lore" or "Money" && entry?.PickedUp==false) || live ? SourceStatus.Unknown : SourceStatus.Dormant;
        // Current positive native state wins over an old monotonic completion/icon flag.
        if (!gateUnknown && entry.HasValue)
        {
            var e=entry.Value;
            if (source.Kind=="Item" && e.Remaining>0 || source.Kind is "Lore" or "Money" && e.PickedUp==false ||
                source.Kind=="Container" && e.Generated==true && e.Remaining>0 || source.Kind=="Upgrade" && e.Flag==false)
                return ownership && acquisition ? SourceStatus.Remaining : SourceStatus.Unknown;
        }
        if(entry.HasValue)
        {
            var e=entry.Value;
            if(e.Remaining<0) return SourceStatus.Unknown;
            // Uncertain eligibility cannot turn contradictory positive state into a completion.
            if(source.Kind=="Item" && e.Remaining>0 || source.Kind is "Lore" or "Money" && e.PickedUp==false ||
               source.Kind=="Container" && e.Generated==true && e.Remaining>0 || source.Kind=="Upgrade" && e.Flag==false) return SourceStatus.Unknown;
            if(source.Kind=="Container" && e.Generated==false)
                return PendingContainer(source,world,gateUnknown,true,ownership && acquisition);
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
        if(source.OwnedReward is {} owned && !gateUnknown && ownership && acquisition && policy.RewardLifetime=="Finite")
        {
            bool? has=world.OwnsAsset(owned.Kind,owned.AssetGUID);
            if(owned.Kind=="Lore" && source.Kind=="Lore" && source.Keys.Count==0 && source.InitialPositive)
                return has==true?SourceStatus.Collected:has==false?SourceStatus.Remaining:SourceStatus.Unknown;
            // Native/live positive state and actual depletion were handled above.
            // A unique artifact can retire a second host, never erase its observed positive remainder.
            if(owned.Kind=="Artifact" && source.Kind=="Item" && has==true)return SourceStatus.Dormant;
        }
        if(entry?.Initialized==true && source.Kind is "Item" or "Lore" && source.InitialPositive)
            return !gateUnknown && ownership && acquisition ? SourceStatus.Remaining : SourceStatus.Unknown;
        if(entry?.Initialized==true && source.Kind=="Money" && policy.InitialMoneyPositive)
            return !gateUnknown && ownership && acquisition ? SourceStatus.Remaining : SourceStatus.Unknown;
        // Generic interactions can call SetCleared explicitly. Only an audited pickup
        // binding without an independent marker writer may use its completion bit.
        if ((!string.IsNullOrEmpty(source.CompletionId) && world.IsCompleted(source.CompletionId)) ||
            !reusedMarker && source.IconCompletionTrusted && source.Icons.Any(world.IsCleared)) return SourceStatus.Collected;
        if(reusedMarker) return SourceStatus.Unknown;
        if (gateUnknown) return SourceStatus.Unknown;
        if(policy.AccessConditions.Count>0 && acquisition && ownership && source.InitialPositive && policy.AccessConditions.Any(g=>world.Read(g.Key)?.Flag.HasValue==true)) return SourceStatus.Remaining;
        if(source.Access!=null)
        {
            var health=source.Access.Keys.Select(k=>world.Read(k)?.Health).Where(x=>x.HasValue).Distinct().ToArray();
            if(health.Length!=1 || health[0]<0) return SourceStatus.Unknown;
            // Both intact and destroyed states retain the finite item obligation. Missing item
            // data never means collected. A saved health value proves the audited mechanism exists.
            if(source.Kind=="Item" && source.InitialPositive && ownership && acquisition) return SourceStatus.Remaining;
        }
        if(source.Kind=="Container") return PendingContainer(source,world,false,false,ownership && acquisition);
        // A present entry with native Data==null is initialization evidence, not a missing record.
        // Finite ItemPickup writes a zero record on PickupItem; it does not write its positive initial amount.
        // This is not a missing-record inference: the native map has discovered a finite,
        // positive, one-shot source, whose activation/lifetime audit permits this evidence.
        if(ownership && acquisition && source.NativeRemainder && source.Icons.Any(world.IsDiscovered)) return SourceStatus.Remaining;
        return SourceStatus.Unknown;
    }

    private static SourceStatus Coffee(SourceSpec s,IWorldState w,bool eligible)
    {
        var c=s.Coffee!;var p=s.Obligation!;
        if(c.Version!=1 || s.Kind!="Upgrade" || !eligible || !p.LifecycleCertain || p.RewardLifetime!="Finite") return SourceStatus.Unknown;
        foreach(var g in p.ApplicabilityGates)
        {
            var value=GateRules.Value(g,w);
            if(!value.HasValue) return SourceStatus.Unknown;
            if(value.Value!=g.Expected) return SourceStatus.Dormant;
        }
        var brew=w.ReadCompletion(c.BrewKey);var cup=w.ReadCompletion(c.CupKey);
        // Present null, unexpected native types and conflicting duplicates are not missing records.
        if(brew.HasValue && (brew.Value.Type!="PersistentSceneTriggerEvents/PersistentData" || !brew.Value.Value.HasValue) ||
           cup.HasValue && (cup.Value.Type!="Interactable/PersistentData" || !cup.Value.Value.HasValue)) return SourceStatus.Unknown;
        bool? brewed=brew?.Value,consumed=cup?.Value;
        if(brewed==false && consumed==true) return SourceStatus.Unknown;
        if(consumed==true) return SourceStatus.Collected;
        if(brewed==false || consumed==false) return SourceStatus.Remaining;
        return SourceStatus.Unknown;
    }

    private static SourceStatus PendingContainer(SourceSpec source,IWorldState world,bool gateUnknown,bool hasUngeneratedRecord,bool eligible)
    {
        if(gateUnknown) return SourceStatus.Unknown;
        var pending=LootRules.Pending(source.Loot,world);
        if(pending==PendingLoot.Empty && source.Loot?.EmptyExcludable==true) return SourceStatus.Dormant;
        bool observed=hasUngeneratedRecord || source.Icons.Any(world.IsDiscovered);
        return eligible && observed && pending==PendingLoot.PositiveCandidate ? SourceStatus.Remaining : SourceStatus.Unknown;
    }

    // Offline audit detail; the runtime UI continues to expose only aggregate room colours.
    public static string Evidence(SourceSpec s,IWorldState w)
    {
        if(s.Id==Lighthouse205Rules.SourceId) return Source(s,w) switch
        {
            SourceStatus.Remaining=>"verified ordinary lighthouse player-selected pickup entry and current finite remainder",
            SourceStatus.Collected=>"native processed/depleted state",
            SourceStatus.Dormant=>"scoped normal-route exception: no verified ordinary pickup entrance; not a completion",
            _=>"shared lighthouse pickup: identity, resource or state incomplete/conflicting"
        };
        if(s.ReloadContainer204Version!=0) return ReloadContainer204Rules.Evidence(s,w);
        if(s.InitialItem is not null) return InitialItemRules.Evidence(s,w);
        if(s.Coffee!=null) return Source(s,w) switch
        {
            SourceStatus.Collected=>"audited coffee cup native interaction completed after permanent reward",
            SourceStatus.Remaining=>"finite coffee upgrade not consumed; brewing is preparation only",
            _=>"coffee completion missing, invalid, conflicting or inapplicable evidence"
        };
        if(!string.IsNullOrEmpty(s.Exclusion)) return "audited exclusion: "+s.Exclusion;
        if(s.RewardKeys.Count>0) return "finite first-win reward: controller and pickup records checked independently";
        var entries=s.Keys.Select(w.Read).Where(x=>x.HasValue).Select(x=>x!.Value).ToArray();
        var state=Source(s,w);
        if(s.Id==Clinic205Rules.Interior && !s.InspectionProxy && state==SourceStatus.Dormant && w.IsLiveRemaining(s.Id)
            && entries.Length==1 && Clinic205Rules.DuplicateReward(s,w,entries[0]))
            return "duplicate fixed host: exact unique artifact owned, basement depleted, local record initialized null";
        if(w.IsLiveRemaining(s.Id)) return "live positive catalogued item";
        if(entries.Distinct().Skip(1).Any()) return "conflicting persistent aliases";
        if(state==SourceStatus.Collected)
        {
            if(s.OwnedReward?.Kind=="Lore" && s.Keys.Count==0)return "audited exact LoreInventory asset GUID owned";
            bool processed=entries.Any(e=>s.Kind=="Item" && e.Remaining==0 || s.Kind is "Lore" or "Money" && e.PickedUp==true || s.Kind=="Container" && e.Generated==true && e.Remaining==0 || s.Kind=="Upgrade" && e.Flag==true);
            return processed ? "native processed/depleted state" : !string.IsNullOrEmpty(s.CompletionId) && w.IsCompleted(s.CompletionId) ? "native completed item ID" : "audited pickup-bound cleared icon";
        }
        if(state==SourceStatus.Dormant) return s.Obligation?.Acquisition=="AuditedNoEntry" ? "audited no actual acquisition entry; no alternate caller or restoration" : s.InspectionProxy ? "display proxy; actual inspection pickups indexed separately" : s.NoCollectibleDefinition ? "no serialized collectible definition" : s.UnwiredVisual ? "audited non-interactive prop: no caller, map item identity, interaction surface or 2D pickup collider" : s.Kind=="Container" && LootRules.Pending(s.Loot,w)==PendingLoot.Empty ? "audited empty effective loot path" : "known inactive gate";
        if(state==SourceStatus.Remaining)
        {
            if(s.Obligation?.AccessConditions.Count>0) return "finite obligation behind audited access condition; reward not depleted";
            if(s.Kind=="Money" && entries.Any(e=>e.Initialized)) return "initialized null native money command with audited positive initial amount";
            if(s.Access!=null) return "audited destructible access + native health; actual pickup not depleted";
            if(s.Kind=="Container" && !entries.Any(e=>e.Generated==true && e.Remaining>0)) return "eligible positive loot candidate: "+(s.Loot?.Forced==true?"forced":s.Loot?.Table);
            if(entries.Any(e=>e.Initialized) && s.Kind=="Item")return "native initialized null entry + audited positive initial quantity";
            if(entries.Length>0) return "positive native persistent state";
            return "discovered audited positive initial item";
        }
        return s.Obligation?.Version!=1 ? "missing versioned obligation evidence" : s.Obligation.Acquisition=="Unknown" ? "unproven acquisition entry" : s.Obligation.Acquisition=="AuditedNoEntry" ? "audited no acquisition entry" : !s.Obligation.OwnershipReliable ? "unproven ownership: "+s.Ownership : s.ActivationUnknown ? "unresolved lifecycle: "+string.Join("; ",s.ActivationReasons) : "insufficient evidence";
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
