using Evaluator=RoomClear.Evaluator130;
using RoomClear;

static class State120Tests
{
    public static void Run(Action<object,object,string> equal)
    {
        void Eq(object expected,object actual,string label)=>equal(expected,actual,"1.2: "+label);
        var w=new StateWorld();var s=new SourceSpec{Id="source",Kind="Item",Keys=new(){"id:ItemPickup"},InitialPositive=true,Icons=new(){"icon"},CompletionId="id"};
        Eq(SourceStatus.Unknown,Evaluator.Source(s,w),"missing entry alone never proves completion or remainder");
        w.Entries["id:ItemPickup"]=new(Initialized:true);
        Eq(SourceStatus.Remaining,Evaluator.Source(s,w),"present native null data proves finite positive source unprocessed");
        w.Complete=true;
        Eq(SourceStatus.Remaining,Evaluator.Source(s,w),"initialized positive source overrides inconsistent old completion");
        s.InitialPositive=false;
        w.Complete=false;
        Eq(SourceStatus.Unknown,Evaluator.Source(s,w),"null data without positive lower bound is unknown");
        s.InitialPositive=true;s.ActivationUnknown=true;
        Eq(SourceStatus.Unknown,Evaluator.Source(s,w),"null data cannot override unknown activation");
        s.Gates.Add(new(){Kind="Unlock",Mask=4,Expected=true,Destructive=true});w.Unlocks=0;
        Eq(SourceStatus.Dormant,Evaluator.Source(s,w),"native disabled game unlock destroys source despite unrelated gate uncertainty");
        w.Unlocks=4;
        Eq(SourceStatus.Unknown,Evaluator.Source(s,w),"enabled unlock does not explain other unknown activators");
        s.ActivationUnknown=false;
        Eq(SourceStatus.Remaining,Evaluator.Source(s,w),"enabled unlock with positive initialization is remaining");
        w.Unlocks=null;
        Eq(SourceStatus.Unknown,Evaluator.Source(s,w),"absent unlock flags cannot exclude a source");
        s.Gates=new(){new(){Kind="FlagAliases",Keys=new(){"toggle","alias"},Expected=false,Destructive=true}};
        w.Entries["toggle"]=new(Flag:true);w.Flags=77;
        Eq(SourceStatus.Dormant,Evaluator.Source(s,w),"persisted difficulty destruction beats current easier difficulty");
        w.Entries["toggle"]=new(Flag:false);
        Eq(SourceStatus.Remaining,Evaluator.Source(s,w),"persisted retained decision is usable");
        w.Entries["alias"]=new(Flag:true);
        Eq(SourceStatus.Unknown,Evaluator.Source(s,w),"conflicting controller aliases never exclude content");
        w.Entries.Remove("alias");w.Entries.Remove("toggle");
        Eq(SourceStatus.Unknown,Evaluator.Source(s,w),"missing difficulty record is not reconstructed from current flags");
        s.Gates=new(){new(){Kind="AllVariables",Keys=new(){"a","b"},Expected=true}};
        w.Variables["a"]=true;
        Eq(SourceStatus.Unknown,Evaluator.Source(s,w),"array predicate missing operand stays unknown");
        w.Variables["b"]=false;
        Eq(SourceStatus.Dormant,Evaluator.Source(s,w),"native single and array variables use conjunction");
        w.Variables["b"]=true;
        Eq(SourceStatus.Remaining,Evaluator.Source(s,w),"all required variables true");
        s.Gates=new(){new(){Kind="VariableActivation",Keys=new(){"a"},TrueActive=false,FalseActive=null,Expected=true}};
        Eq(SourceStatus.Dormant,Evaluator.Source(s,w),"one-sided current branch explicitly disables source");
        w.Variables["a"]=false;
        Eq(SourceStatus.Unknown,Evaluator.Source(s,w),"missing opposite callback is not invented as inverse");
        s.Gates.Clear();s.UnwiredVisual=true;
        Eq(SourceStatus.Dormant,Evaluator.Source(s,w),"audited unused prop is not a collectible");
        w.Entries["id:ItemPickup"]=new(Remaining:1);
        Eq(SourceStatus.Remaining,Evaluator.Source(s,w),"unexpected native positive state conservatively overrides prop exclusion");
        s.ActivationUnknown=true;
        Eq(SourceStatus.Unknown,Evaluator.Source(s,w),"unexpected positive and uncertain activation cannot make blue");
        s.ActivationUnknown=false;s.UnwiredVisual=false;s.Kind="Lore";
        w.Entries["id:ItemPickup"]=new(Initialized:true);
        Eq(SourceStatus.Remaining,Evaluator.Source(s,w),"persistent lore null state is unread");
        s.InitialPositive=false;s.NoCollectibleDefinition=true;
        Eq(SourceStatus.Dormant,Evaluator.Source(s,w),"LorePickup without lore definition is not a document");
        s.NoCollectibleDefinition=false;s.Kind="Item";s.InitialPositive=true;
        var other=new SourceSpec{Id="other copy",Kind="Item",Keys=s.Keys,InitialPositive=true,CompletionId="id"};
        w.Entries["id:ItemPickup"]=new(Remaining:0);
        Eq(SourceStatus.Collected,Evaluator.Source(s,w),"native shared key restores consumed first copy");
        Eq(SourceStatus.Collected,Evaluator.Source(other,w),"native shared key restores consumed second copy");
        w.Entries.Clear();
        Eq(SourceStatus.Unknown,Evaluator.Source(s,w),"another slot has no inherited completion database");
        w.Entries["id:ItemPickup"]=new(Remaining:2);w.Complete=true;
        Eq(SourceStatus.Remaining,Evaluator.Source(s,w),"ReplaceItem positive state overrides old global completed ID");
        w.Live=true;s.UnwiredVisual=true;
        Eq(SourceStatus.Remaining,Evaluator.Source(s,w),"actual live interactable observation overrides static prop classification");
        w.Live=false;s.Repeatable=true;
        Eq(SourceStatus.Unknown,Evaluator.Source(s,w),"repeatable sources are not certified by prop rules");
        s.Repeatable=false;s.UnwiredVisual=false;w.Entries.Clear();w.IconOnly=true;w.Complete=false;
        Eq(SourceStatus.Unknown,Evaluator.Source(s,w),"unaudited cleared icon is not pickup completion");
        s.Kind="Container";s.CompletionId="";
        Eq(SourceStatus.Unknown,Evaluator.Source(s,w),"container icon without generated state is not sufficient");
        s.Kind="Lore";s.InitialPositive=false;s.IconCompletionTrusted=true;
        Eq(SourceStatus.Collected,Evaluator.Source(s,w),"Lore verified OnPickup icon may witness reading");
        s.Kind="Item";
        Eq(SourceStatus.Collected,Evaluator.Source(s,w),"audited actual ItemPickup transfer icon is trusted");
        s.IconCompletionTrusted=false;s.InspectionProxy=true;
        Eq(SourceStatus.Unknown,Evaluator.Source(s,w),"unresolved inspection proxy cannot certify a room");
        s.InspectionAudited=true;
        w.Entries["id:ItemPickup"]=new(Initialized:true);
        Eq(SourceStatus.Dormant,Evaluator.Source(s,w),"inspection display proxy null data is not a remaining item");
        var child=new SourceSpec{Id="inspection child",Kind="Item",Keys=new(){"host:child:ItemPickup"},ActivationUnknown=true};
        Eq(SourceStatus.Unknown,Evaluator.Source(child,w),"proxy clear does not complete inspection reward");
        w.Entries["host:child:ItemPickup"]=new(Remaining:0);
        Eq(SourceStatus.Collected,Evaluator.Source(child,w),"native scoped inspection reward zero is complete");
    }
    class StateWorld:IWorldState
    {
        public Dictionary<string,EntryState> Entries=new();
        public Dictionary<string,bool> Variables=new();
        public int? Flags,Unlocks;
        public bool Complete,Live,IconOnly;
        public int? DifficultyFlags=>Flags;
        public int? GameUnlocks=>Unlocks;
        public bool IsVisited(string a)=>true;
        public EntryState? Read(string key)=>Entries.TryGetValue(key,out var e)?e:null;
        public bool? Variable(string key)=>Variables.TryGetValue(key,out var b)?b:null;
        public bool IsCleared(string key)=>Complete||IconOnly;
        public bool IsDiscovered(string key)=>false;
        public bool IsCompleted(string key)=>Complete;
        public bool IsLiveRemaining(string key)=>Live;
    }
}
