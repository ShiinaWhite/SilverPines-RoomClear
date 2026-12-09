namespace RoomClear;

public static class LegacyEvaluator
{
    public static SourceStatus Source(SourceSpec source, IWorldState world)
    {
        if (source.Repeatable) return SourceStatus.Unknown;
        bool live = world.IsLiveRemaining(source.Id);
        if (live) return source.RegionCertain ? SourceStatus.Remaining : SourceStatus.Unknown;
        var entries = source.Keys.Select(world.Read).Where(x => x.HasValue).Select(x => x!.Value).ToArray();
        // Conflicting aliases must never choose the more optimistic value.
        bool conflict = entries.Distinct().Skip(1).Any();
        EntryState? entry = !conflict && entries.Length > 0 ? entries[0] : null;
        bool gateUnknown = source.ActivationUnknown;
        foreach (var g in source.Gates)
        {
            bool? value = g.Variable ? world.Variable(g.Key) : world.Read(g.Key)?.Flag;
            if (!value.HasValue) gateUnknown = true;
            else if (value.Value != g.Expected && !source.ActivationUnknown) return SourceStatus.Dormant;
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
                return !gateUnknown && source.RegionCertain && source.GuaranteedLoot ? SourceStatus.Remaining : SourceStatus.Unknown;
        }
        // A valid native completion is useful even if the old object's activation is no longer observable.
        if (entry.HasValue)
        {
            var e = entry.Value;
            if (source.Kind == "Item" && e.Remaining == 0) return SourceStatus.Collected;
            if (source.Kind is "Lore" or "Money" && e.PickedUp == true) return SourceStatus.Collected;
            if (source.Kind == "Container" && e.Generated == true && e.Remaining == 0) return SourceStatus.Collected;
            if (source.Kind == "Upgrade" && e.Flag==true) return SourceStatus.Collected;
        }
        if ((!string.IsNullOrEmpty(source.CompletionId) && world.IsCompleted(source.CompletionId)) ||
            source.Icons.Any(world.IsCleared)) return SourceStatus.Collected;
        if (gateUnknown) return SourceStatus.Unknown;
        // This is not a missing-record inference: the native map has discovered a finite,
        // positive, one-shot source, whose activation/lifetime audit permits this evidence.
        if(source.RegionCertain && source.NativeRemainder && source.Icons.Any(world.IsDiscovered)) return SourceStatus.Remaining;
        if (entry.HasValue)
        {
            var e = entry.Value;
            if (source.Kind == "Item" && e.Remaining > 0) return SourceStatus.Remaining;
            if (source.Kind is "Lore" or "Money" && e.PickedUp == false) return SourceStatus.Remaining;
            if (source.Kind == "Container")
            {
                if (e.Generated == true && e.Remaining > 0) return SourceStatus.Remaining;
                if (e.Generated == false && source.GuaranteedLoot && source.RegionCertain) return SourceStatus.Remaining;
            }
        }
        return SourceStatus.Unknown;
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
