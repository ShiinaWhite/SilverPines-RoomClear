using RoomClear;
using System.Text.Json;
using S=RoomClear.SourceStatus;

static class State206Tests
{
    private sealed class World:IWorldState
    {
        public Dictionary<string,EntryState> Data=new();
        public bool? Storm=true;
        public bool Valid=true,Seen,Cleared,Conflict,StormConflict,Live;
        public int? DifficultyFlags {get;set;}
        public bool IsVisited(string id)=>true;
        public bool IsSourceEvidenceValid(string id)=>Valid;
        public bool? Variable(string id)=>id=="PV_StormVOTriggered"?Storm:null;
        public bool ObjectiveVariableConflicting(string id)=>StormConflict;
        public EntryState? Read(string id)
        {
            if(id.Contains("a8cf27e0")||id.Contains("a59137e5")||id.Contains("f8b285eb")) throw new Exception("retired key queried");
            return Data.TryGetValue(id,out var e)?e:null;
        }
        public NativeObjectiveState? ReadObjective(string id)=>Conflict?new("Conflict"):null;
        public NativeCompletionState? ReadCompletion(string id)=>Conflict?new("Conflict"):null;
        public bool IsDiscovered(string id)=>Seen;
        public bool IsCleared(string id)=>Cleared;
        public bool IsCompleted(string id)=>false;
        public bool IsLiveRemaining(string id)=>Live;
    }

    public static void Run(string root,Action<object,object,string> equal)
    {
        var cat=JsonSerializer.Deserialize<Catalog>(File.ReadAllText(Path.Combine(root,"artifacts/catalog.json")))!;
        var sources=cat.Sources.ToDictionary(x=>x.Id);
        const string ship="Downtown_Ship_Interior/300/Container/0", ferry="Downtown_Ferry_Landing/1941/Container/1";
        const string old="Downtown_Ship_Interior:a8cf27e0-e44e-4a58-b20d-2b5861f94692:InteractableCommand:0";
        equal("c04aee3e-7004-49f9-982e-24189809f34c",sources[ship].Icons.Single(),"ship marker survived");
        equal("Downtown_Ship_Interior:33a6c44a-8ef4-4645-9b97-ca130ce10f1b:InteractableCommand:0",sources[ship].Keys.Single(),"ship replacement only");
        equal(false,sources.ContainsKey("Downtown_Ship_Interior/298/Container/0"),"no legacy cabinet");
        foreach(string id in new[]{ship,"Downtown_Ship_Interior/366/Item/-1",ferry,"Outskirts_Ferry_Landing/6762/Container/1"})
        {
            var s=sources[id];string key=s.Keys.Single();bool item=s.Kind=="Item";
            void Check(string label,World w,S expected)=>equal(expected,Evaluator.Source(s,w),"27470357 "+id+" "+label);
            EntryState Value(int n)=>item?new(Remaining:n):new(Remaining:n,Generated:true);
            Check("missing",new(),S.Unknown);
            Check("invalid bundle",new(){Valid=false,Data={{key,Value(0)}}},S.Unknown);
            Check("negative",new(){Data={{key,Value(-1)}}},S.Unknown);
            Check("conflict",new(){Conflict=true,Data={{key,Value(0)}}},S.Unknown);
            Check("depleted",new(){Data={{key,Value(0)}}},S.Collected);
            Check("positive",new(){Data={{key,Value(1)}}},S.Remaining);
            if(!item)Check("pending no difficulty",new(){Data={{key,new(Generated:false)}}},S.Unknown);
            foreach(int flags in new[]{77,141,260,512})
            {
                Check("unseen "+flags,new(){DifficultyFlags=flags},S.Unknown);
                Check("seen "+flags,new(){Seen=true,DifficultyFlags=flags},item||id==ship?S.Unknown:S.Remaining);
                if(!item)Check("current pending "+flags,new(){DifficultyFlags=flags,Data={{key,new(Generated:false)}}},S.Remaining);
                if(id==ship)
                {
                    Check("old depleted "+flags,new(){DifficultyFlags=flags,Data={{old,Value(0)}}},S.Unknown);
                    Check("reused cleared "+flags,new(){DifficultyFlags=flags,Seen=true,Cleared=true,Data={{old,Value(0)}}},S.Unknown);
                    Check("initialized "+flags,new(){DifficultyFlags=flags,Seen=true,Data={{key,new(Initialized:true)}}},S.Unknown);
                    Check("new positive "+flags,new(){DifficultyFlags=flags,Cleared=true,Data={{old,Value(0)},{key,Value(1)}}},S.Remaining);
                    Check("new depleted "+flags,new(){DifficultyFlags=flags,Seen=true,Data={{old,Value(1)},{key,Value(0)}}},S.Collected);
                }
            }
            if(id==ferry)
            {
                Check("false",new(){Storm=false},S.Dormant);
                Check("unknown",new(){Storm=null},S.Unknown);
                Check("conflicting storm",new(){Storm=false,StormConflict=true},S.Unknown);
                Check("unknown positive",new(){Storm=null,Data={{key,Value(1)}}},S.Unknown);
            }
            if(item)Check("live",new(){Live=true},S.Remaining);
        }
        foreach(string id in new[]{"LinusTest/1519/Item/-1","LinusTest/2043/Container/0"})
            equal(S.Unknown,Evaluator.Source(sources[id],new World{Seen=true,Cleared=true,DifficultyFlags=260}),"replaced host "+id);
        var crate=sources["Outskirts_Ferry_Landing/5545/Container/0"];
        const string barrier="00a289e7-9284-46c4-9183-3778d5968e51:SimpleHealth";
        const string oldBarrier="f8b285eb-be96-4971-aa1f-c68d793bd7be:SimpleHealth";
        equal(barrier,crate.Obligation!.AccessConditions.Single().Key,"new barrier binding");
        equal("Outskirts_Ferry_Landing:10bd9a72-9c69-427e-8997-49448203c4d5:InteractableCommand:0",crate.Keys.Single(),"crate replacement only");
        foreach(int health in new[]{0,12})
        {
            var w=new World{Data={{oldBarrier,new(Health:12-health)},{barrier,new(Health:health)}}};
            equal(S.Dormant,Evaluator.Source(crate,w),"barrier does not prove an entry "+health);
            w.Data.Add(crate.Keys.Single(),new(Generated:true,Remaining:1));
            equal(S.Unknown,Evaluator.Source(crate,w),"contradiction at barrier "+health);
        }
        equal(S.Dormant,Evaluator.Source(crate,new World{Seen=true,Cleared=true,Data={{"Outskirts_Ferry_Landing:a59137e5-b21b-4555-afea-bcfb89011787:InteractableCommand:0",new(Generated:true,Remaining:0)}}}),"crate no entry");
        equal(S.Unknown,Evaluator.Source(crate,new World{Data={{crate.Keys.Single(),new(Generated:true,Remaining:1)}}}),"crate contradicts exclusion");
    }
}
