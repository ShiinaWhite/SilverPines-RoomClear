using Evaluator=RoomClear.Evaluator130;
using RoomClear;

static class State130Tests
{
    public static void Run(Action<object,object,string> eq)
    {
        void E(object expected,object actual,string label)=>eq(expected,actual,"1.3: "+label);
        var w=new World();var s=new SourceSpec{Id="s",Kind="Item",Keys=new(){"pickup"},InitialPositive=true};
        w.Entries["pickup"]=new(Remaining:2);s.Ownership="NearestFallback";s.RegionCertain=false;w.Live=true;
        E(SourceStatus.Unknown,Evaluator.Source(s,w),"out-of-bounds ownership remains unknown even with positive live scan");
        s.RegionCertain=true;s.Ownership="BakedAOM";
        E(SourceStatus.Remaining,Evaluator.Source(s,w),"independent baked ownership permits positive evidence");
        w.Live=false;s.Gates.Add(new(){Kind="VariableActivation",Keys=new(){"night"},TrueActive=true,FalseActive=false,ScopeComplete=true,Expected=true});
        w.Bools["night"]=false;
        E(SourceStatus.Dormant,Evaluator.Source(s,w),"future phase does not leak item");
        w.Bools["night"]=true;E(SourceStatus.Remaining,Evaluator.Source(s,w),"phase activation restores finite obligation");
        s.Gates.Add(new(){Kind="IntegerActivation",Key="npc",Comparison=0,Threshold=2,TrueActive=true,FalseActive=false,Expected=true,ScopeComplete=true});
        w.Ints["npc"]=0;E(SourceStatus.Dormant,Evaluator.Source(s,w),"bool true plus integer false excludes current phase");
        w.Ints["npc"]=2;E(SourceStatus.Remaining,Evaluator.Source(s,w),"bool and int both true");
        for(int mode=0;mode<4;mode++) for(int n=-2;n<6;n++)
        {
            var g=new GateSpec{Kind="IntegerActivation",Key="npc",Comparison=mode,Threshold=2,TrueActive=true,FalseActive=false};w.Ints["npc"]=n;
            bool? expected=mode switch{0=>n==2,1=>n>2,2=>n>=2,_=>null};
            E(expected is null?"null":expected.ToString()!,GateRules.Value(g,w)?.ToString()??"null",$"native integer comparison {mode}/{n}");
        }
        s.ActivationUnknown=true;s.Gates[0].ScopeComplete=false;s.Gates[1].ScopeComplete=false;w.Ints["npc"]=0;
        E(SourceStatus.Unknown,Evaluator.Source(s,w),"unresolved competing writers never invent dormant");
        s.ActivationUnknown=false;s.Gates.Clear();
        s.RewardKeys.Add("win");w.Entries["pickup"]=new(Remaining:0);
        E(SourceStatus.Unknown,Evaluator.Source(s,w),"missing first-win record does not consume empty prize placeholder");
        w.Entries["win"]=new(Flag:false);E(SourceStatus.Remaining,Evaluator.Source(s,w),"not won is obtainable finite reward");
        w.Entries["win"]=new(Flag:true);w.Entries.Remove("pickup");E(SourceStatus.Unknown,Evaluator.Source(s,w),"won without pickup record is unknown");
        w.Entries["pickup"]=new(Remaining:1);E(SourceStatus.Remaining,Evaluator.Source(s,w),"won but unclaimed prize is red");
        w.Entries["pickup"]=new(Remaining:0);E(SourceStatus.Collected,Evaluator.Source(s,w),"won and consumed prize is collected");
        s.RewardKeys.Clear();s.Repeatable=true;E(SourceStatus.Unknown,Evaluator.Source(s,w),"reusable without lifecycle proof remains unknown");
        s.Exclusion="RepeatableMinigameSupply";E(SourceStatus.Dormant,Evaluator.Source(s,w),"proven replenishable minigame supply excluded");
        s.Exclusion="EnvironmentalReading";s.Kind="Lore";E(SourceStatus.Dormant,Evaluator.Source(s,w),"nonpersistent environmental reading excluded without read history");
        s.Exclusion="";s.Repeatable=false;w.Entries["pickup"]=new(PickedUp:false);E(SourceStatus.Remaining,Evaluator.Source(s,w),"permanent lore still counted");
        s.Kind="Money";w.Entries.Clear();w.Entries["host"]=new(PickedUp:true);E(SourceStatus.Unknown,Evaluator.Source(s,w),"host done is not money command state");
        w.Entries["pickup"]=new(PickedUp:false);E(SourceStatus.Remaining,Evaluator.Source(s,w),"money own false state");
        w.Entries["pickup"]=new(PickedUp:true);E(SourceStatus.Collected,Evaluator.Source(s,w),"money own true state");
        s.Exclusion="InaccessiblePerformance";E(SourceStatus.Dormant,Evaluator.Source(s,w),"fully audited disabled performance is excluded");
        s.Exclusion="";s.Kind="Item";s.Access=new(){Keys=new(){"health"},Thresholds=new(){20,10,0},ChildState=2};w.Entries.Clear();
        E(SourceStatus.Unknown,Evaluator.Source(s,w),"missing health and item records stay unknown");
        w.Entries["health"]=new(Health:10);E(SourceStatus.Remaining,Evaluator.Source(s,w),"unbroken accessible crate retains finite item obligation");
        w.Entries["health"]=new(Health:0);E(SourceStatus.Remaining,Evaluator.Source(s,w),"broken crate alone never means collected");
        w.Entries["pickup"]=new(Remaining:2);E(SourceStatus.Remaining,Evaluator.Source(s,w),"partially collected crate item");
        w.Entries["pickup"]=new(Remaining:0);E(SourceStatus.Collected,Evaluator.Source(s,w),"crate actual pickup depleted");
        w.Entries["pickup"]=new(Remaining:3);E(SourceStatus.Remaining,Evaluator.Source(s,w),"replaced positive quantity invalidates old zero");
        s.Kind="Container";s.Access=null;s.Loot=new(){Resolved=true,Forced=true,ForcedValid=true,ForcedAmount=1};
        w.Entries["pickup"]=new(Remaining:0,Generated:false);E(SourceStatus.Remaining,Evaluator.Source(s,w),"reset ungenerated zero is not consumed");
        w.Entries["pickup"]=new(Remaining:0,Generated:true);E(SourceStatus.Collected,Evaluator.Source(s,w),"generated empty state");
        w.Entries["pickup"]=new(Remaining:4,Generated:true);E(SourceStatus.Remaining,Evaluator.Source(s,w),"native regeneration current positive wins");
        var cache=new VisitedCache();int evaluated=0;
        RoomResult Get(bool visited)=>cache.Get("room",visited,()=>{evaluated++;return new(visited?RoomStatus.Complete:RoomStatus.Original,"native visited");});
        E(RoomStatus.Original,Get(false).Status,"first visit false");E(RoomStatus.Complete,Get(true).Status,"Quick Map continuous first visited invalidates locally");
        Get(true);E(2,evaluated,"stable visited reuses result");
        foreach(var reason in new[]{"slot switch","reload","death retry","new game"}){cache.Clear();Get(false);E(RoomStatus.Original,Get(false).Status,reason+" clears prior session");}
    }
    sealed class World:IWorldState
    {
        public Dictionary<string,EntryState> Entries=new();public Dictionary<string,bool> Bools=new();public Dictionary<string,int> Ints=new();public bool Live;
        public bool IsVisited(string k)=>true;public EntryState? Read(string k)=>Entries.TryGetValue(k,out var e)?e:null;
        public bool? Variable(string k)=>Bools.TryGetValue(k,out bool v)?v:null;public int? Integer(string k)=>Ints.TryGetValue(k,out int v)?v:null;
        public bool IsCleared(string k)=>false;public bool IsDiscovered(string k)=>false;public bool IsCompleted(string k)=>false;public bool IsLiveRemaining(string k)=>Live;
    }
}
