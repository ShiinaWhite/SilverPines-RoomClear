namespace RoomClear;

public enum PendingLoot { Unknown, PositiveCandidate, Empty }
public static class LootRules
{
    public static (int Min,int Max)? AmountBounds(LootCandidate row)
    {
        if (!row.Random) return (row.Amount,row.Amount);
        // No need to guess Unity's reversed-range behaviour: decline malformed metadata.
        if (row.Min>row.Max) return null;
        return (row.Min,row.Min==row.Max?row.Max:row.Max-1);
    }
    public static PendingLoot Pending(LootSpec? loot,IWorldState world)
    {
        if (loot==null || !loot.Resolved) return PendingLoot.Unknown;
        if (loot.Forced) return !loot.ForcedValid ? PendingLoot.Unknown :
            loot.ForcedAmount>0 ? PendingLoot.PositiveCandidate : loot.ForcedAmount==0 ? PendingLoot.Empty : PendingLoot.Unknown;
        bool uncertain=false, positive=false;
        foreach(var row in loot.Candidates)
        {
            if(!float.IsFinite(row.Weight) || row.Weight<0) return PendingLoot.Unknown;
            if(row.Weight==0) continue;
            if(row.Flags!=0)
            {
                if(!world.DifficultyFlags.HasValue) { uncertain=true; continue; }
                if((row.Flags & world.DifficultyFlags.Value)==0) continue;
            }
            if(row.ScoreType!=0)
            {
                int? level=world.ResourceLevel(row.ScoreType);
                if(!level.HasValue) { uncertain=true; continue; }
                if(level.Value!=row.RequiredLevel) continue;
            }
            var amount=AmountBounds(row);
            if(!amount.HasValue || amount.Value.Min<0) { uncertain=true; continue; }
            if(row.Type==0 || amount.Value.Max==0) continue;
            if(row.Type!=1 && row.Type!=2 || row.Type==1 && !row.ItemValid) { uncertain=true; continue; }
            if(amount.Value.Max>0) positive=true;
        }
        // Describes an unprocessed eligible source, not a promise about the random result.
        return positive ? PendingLoot.PositiveCandidate : uncertain ? PendingLoot.Unknown : PendingLoot.Empty;
    }
}
