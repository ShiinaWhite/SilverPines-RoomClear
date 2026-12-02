using Evaluator=RoomClear.Evaluator130;
using RoomClear;

static class LootTests
{
    public static void Run(string root,Action<object,object,string> equal)
    {
        void Eq(object e,object a,string n)=>equal(e,a,"loot: "+n);
        var w=new LootWorld();
        var row=new LootCandidate{Type=1,ItemValid=true,Weight=1,Amount=2,Flags=256};
        var loot=new LootSpec{Resolved=true,Candidates=new(){row}};
        Eq(PendingLoot.Unknown,LootRules.Pending(loot,w),"missing difficulty is not failed filter");
        w.Flags=260;
        Eq(PendingLoot.PositiveCandidate,LootRules.Pending(loot,w),"actual normal mask intersects 256");
        row.Flags=4;
        Eq(PendingLoot.PositiveCandidate,LootRules.Pending(loot,w),"non difficulty bits use native OR intersection");
        row.Flags=256;w.Flags=141;
        Eq(PendingLoot.Empty,LootRules.Pending(loot,w),"all difficulty filtered");
        row.Flags=0; row.ScoreType=2; row.RequiredLevel=1;
        Eq(PendingLoot.Unknown,LootRules.Pending(loot,w),"unknown resource level does not mean empty");
        w.Level=1; Eq(PendingLoot.PositiveCandidate,LootRules.Pending(loot,w),"score exact equality");
        w.Level=2; Eq(PendingLoot.Empty,LootRules.Pending(loot,w),"score does not use inequality");
        row.ScoreType=0; Eq(PendingLoot.PositiveCandidate,LootRules.Pending(loot,w),"score None ignores required level");
        row.Random=true; row.Min=0;row.Max=1;
        Eq(PendingLoot.Empty,LootRules.Pending(loot,w),"int exclusive upper range zero to one is zero");
        row.Min=1;row.Max=1;Eq(PendingLoot.PositiveCandidate,LootRules.Pending(loot,w),"equal endpoints produce endpoint");
        row.Min=2;row.Max=4; Eq((2,3),LootRules.AmountBounds(row)!.Value,"exclusive upper bound");
        row.Min=4;row.Max=2;Eq(PendingLoot.Unknown,LootRules.Pending(loot,w),"reversed range conservative");
        row.Random=false;Eq(PendingLoot.PositiveCandidate,LootRules.Pending(loot,w),"fixed amount ignores invalid range");
        loot.Forced=true;loot.ForcedValid=true;loot.ForcedAmount=5;row.Weight=-1;
        Eq(PendingLoot.PositiveCandidate,LootRules.Pending(loot,w),"forced path overrides broken table");
        loot.ForcedAmount=0;Eq(PendingLoot.Empty,LootRules.Pending(loot,w),"forced zero ignores positive table");
        loot.ForcedValid=false;Eq(PendingLoot.Unknown,LootRules.Pending(loot,w),"unresolved forced asset not fallback");
        loot.Forced=false;loot.Candidates.Clear();Eq(PendingLoot.Empty,LootRules.Pending(loot,w),"resolved empty table");
        loot.Resolved=false;Eq(PendingLoot.Unknown,LootRules.Pending(loot,w),"unresolved table not empty");
        loot.Resolved=true;loot.Candidates.Add(row);row.Weight=0;
        Eq(PendingLoot.Empty,LootRules.Pending(loot,w),"zero weight does not qualify");
        row.Weight=-1;Eq(PendingLoot.Unknown,LootRules.Pending(loot,w),"negative weight rejected");
        row.Weight=float.NaN;Eq(PendingLoot.Unknown,LootRules.Pending(loot,w),"NaN weight rejected");
        row.Weight=1;row.Type=5;Eq(PendingLoot.Unknown,LootRules.Pending(loot,w),"unsupported loot kind rejected");
        row.Type=1;row.ItemValid=false;Eq(PendingLoot.Unknown,LootRules.Pending(loot,w),"bad item definition rejected");
        var src=new SourceSpec{Id="s",Kind="Container",Keys=new(){"k"},Icons=new(){"i"},Loot=loot};
        w.Entries["k"]=new(0,true);w.Clear=true;
        Eq(SourceStatus.Collected,Evaluator.Source(src,w),"generated empty result overrides prediction");
        w.Entries["k"]=new(2,true);Eq(SourceStatus.Remaining,Evaluator.Source(src,w),"reset positive overrides stale clear");
        row.ItemValid=true;w.Entries["k"]=new(0,false);
        Eq(SourceStatus.Remaining,Evaluator.Source(src,w),"reset unprocessed never consumed by old clear");
        row.Amount=0;loot.EmptyExcludable=false;
        Eq(SourceStatus.Unknown,Evaluator.Source(src,w),"empty prediction cannot exclude opaque interaction");
        loot.EmptyExcludable=true;Eq(SourceStatus.Dormant,Evaluator.Source(src,w),"audited empty path excluded");
        src.ActivationUnknown=true;Eq(SourceStatus.Unknown,Evaluator.Source(src,w),"unknown gating still blocks empty exclusion");
        src.ActivationUnknown=false;row.Amount=1;w.Entries.Clear();w.Clear=false;
        Eq(SourceStatus.Unknown,Evaluator.Source(src,w),"no record or discovery does not invent pending source");
        w.Discovered=true;Eq(SourceStatus.Remaining,Evaluator.Source(src,w),"discovered candidate source may be red");
        src.RegionCertain=false;Eq(SourceStatus.Unknown,Evaluator.Source(src,w),"ambiguous candidate cannot paint red");
        var cases=System.Text.Json.JsonSerializer.Deserialize<List<StudyCase>>(File.ReadAllText(Path.Combine(root,"artifacts/loot-rule-cases.json")))!;
        foreach(var c in cases)
        {
            w.Flags=c.Flags;w.Level=c.Level;
            Eq(c.Expected,LootRules.Pending(c.Loot,w).ToString(),$"independent study {c.Name}/{c.Flags}/{c.Level}");
        }
    }
    class StudyCase
    {
        public string Name{get;set;}="";
        public int Flags{get;set;}
        public int? Level{get;set;}
        public LootSpec Loot{get;set;}=new();
        public string Expected{get;set;}="";
    }
    class LootWorld:IWorldState
    {
        public int? Flags,Level;
        public bool Clear,Discovered;
        public Dictionary<string,EntryState> Entries=new();
        public int? DifficultyFlags=>Flags;
        public int? ResourceLevel(int type)=>Level;
        public bool IsVisited(string a)=>true;
        public EntryState? Read(string k)=>Entries.TryGetValue(k,out var e)?e:null;
        public bool? Variable(string k)=>null;
        public bool IsCleared(string k)=>Clear;
        public bool IsDiscovered(string k)=>Discovered;
        public bool IsCompleted(string k)=>false;
        public bool IsLiveRemaining(string k)=>false;
    }
}
