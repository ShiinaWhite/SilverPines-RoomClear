using RoomClear;
using System.Text.Json;
static class State190Tests
{
    public static void Run(string root,Action<object?,object?,string> equal)
    {
        void E<T>(T expected,T actual,string name)=>equal(expected,actual,"1.9 "+name);
        var c=JsonSerializer.Deserialize<Catalog>(File.ReadAllText(Path.Combine(root,"artifacts/catalog.json")))!;
        E(10,c.Format,"format9");E(true,PermissionCatalog.IsValid(c),"complete three-type graph");
        E(57,c.Objectives.Count,"all candidates retained");E(47,c.Objectives.Count(o=>o.Strategy!="Excluded"),"audited in-scope targets");
        ObjectiveSpec Find(string scene)=>c.Objectives.Single(o=>o.Scene==scene && o.Strategy!="Excluded");
        var burn=Find("Outskirts_Shore_Beach");var dig=Find("Downtown_Caravan_Exterior");var lift=Find("Apartment_Elevator");var paint=Find("Apartment_1C_Painter");
        var w=new World();
        void Init(ObjectiveCondition? condition)
        {
            if(condition==null)return;
            if(condition.Kind=="Record")w.States[condition.Key]=new(condition.Type,false,0,false);
            if(condition.Kind=="Variable")w.V[condition.Key]=false;
            foreach(var t in condition.Terms)Init(t);
        }
        void Reset()
        {
            w=new();foreach(var o in new[]{burn,dig,lift,paint}){Init(o.Discovery);Init(o.Completion);Init(o.CompletionWitness);}
        }
        void Engaged(ObjectiveSpec o)
        {
            var first=o.Discovery!;
            if(first.Kind=="IconDiscovered")w.Discovered.Add(first.Key);
            else {var proof=first.Terms[0];w.States[proof.Key]=new(proof.Type,true,1);}
        }
        void DoneBurn(bool done)
        {
            w.V[burn.Completion!.Key]=done;
            var witness=burn.CompletionWitness!;w.States[witness.Key]=new(witness.Type,Number:done?1:0);
        }
        void DoneDig(bool done){var cond=dig.Completion!;w.States[cond.Key]=new(cond.Type,done);}
        for(int b=0;b<2;b++)for(int d=0;d<2;d++)for(int discovered=0;discovered<2;discovered++)for(int cleared=0;cleared<2;cleared++)
        {
            Reset();Engaged(burn);Engaged(dig);DoneBurn(b==1);DoneDig(d==1);
            if(discovered==1)w.Discovered.Add(burn.IconGUID);if(cleared==1)w.Cleared.Add(burn.IconGUID);
            E(b==1?ObjectiveStatus.Completed:ObjectiveStatus.Remaining,ObjectiveRules.Evaluate(burn,w),$"burn independent matrix {b}{d}{discovered}{cleared}");
            E(d==1?ObjectiveStatus.Completed:ObjectiveStatus.Remaining,ObjectiveRules.Evaluate(dig,w),$"dig independent matrix {b}{d}{discovered}{cleared}");
        }
        Reset();w.Discovered.Add(burn.IconGUID);Engaged(dig);
        E(ObjectiveStatus.Undiscovered,ObjectiveRules.Evaluate(burn,w),"shared discovery does not find burnt man");
        Reset();w.Discovered.Add(dig.IconGUID);Engaged(burn);
        E(ObjectiveStatus.Undiscovered,ObjectiveRules.Evaluate(dig,w),"shared discovery does not find digger");
        E(ObjectiveStatus.Remaining,ObjectiveRules.Evaluate(burn,w),"only own burn engagement");
        w.V["PV_Outskirts_Beach_AllMementos"]=true;E(ObjectiveStatus.Remaining,ObjectiveRules.Evaluate(burn,w),"collection qualification is not final interaction");
        DoneBurn(true);E(ObjectiveStatus.Completed,ObjectiveRules.Evaluate(burn,w),"own final milestone releases despite lingering icon");
        var witness=burn.CompletionWitness!;w.States[witness.Key]=new(witness.Type,Number:0);E(ObjectiveStatus.Unknown,ObjectiveRules.Evaluate(burn,w),"explicit impossible final dialogue contradiction");
        w.States.Remove(witness.Key);E(ObjectiveStatus.Completed,ObjectiveRules.Evaluate(burn,w),"optional witness absence does not replace valid primary milestone");
        w.V.Remove(burn.Completion!.Key);E(ObjectiveStatus.Unknown,ObjectiveRules.Evaluate(burn,w),"missing primary state is actual unknown");
        Reset();Engaged(dig);var dc=dig.Completion!;w.States[dc.Key]=new("WrongType",false);E(ObjectiveStatus.Unknown,ObjectiveRules.Evaluate(dig,w),"wrong primary type");
        w.States[dc.Key]=new("Conflict");E(ObjectiveStatus.Unknown,ObjectiveRules.Evaluate(dig,w),"conflicting duplicated primary");
        w.States[dc.Key]=new("Null");E(ObjectiveStatus.Remaining,ObjectiveRules.Evaluate(dig,w),"native initialized null uses audited false initial flag");
        Reset();Engaged(burn);var proof=burn.Discovery!.Terms[0];w.States[proof.Key]=new("Conflict");E(ObjectiveStatus.Unknown,ObjectiveRules.Evaluate(burn,w),"conflict cannot hide behind another valid proof");
        Reset();Engaged(lift);w.V["PV_Apartment_Elevator_Button_inserted"]=false;E(ObjectiveStatus.Remaining,ObjectiveRules.Evaluate(lift,w),"missing item remains pending");
        w.V["PV_Apartment_Elevator_Button_inserted"]=true;E(ObjectiveStatus.Remaining,ObjectiveRules.Evaluate(lift,w),"installed button is preparation");
        w.Cleared.Add(lift.IconGUID);E(ObjectiveStatus.Completed,ObjectiveRules.Evaluate(lift,w),"output4 history plus installed button");
        Reset();Engaged(paint);E(ObjectiveStatus.Remaining,ObjectiveRules.Evaluate(paint,w),"examined wall not complete");w.Cleared.Add(paint.IconGUID);E(ObjectiveStatus.Remaining,ObjectiveRules.Evaluate(paint,w),"independent false survives premature native clear");
        var pc=paint.Completion!;w.States[pc.Key]=new(pc.Type,true);w.Cleared.Clear();E(ObjectiveStatus.Completed,ObjectiveRules.Evaluate(paint,w),"independent true survives delayed icon clear");
        E(ObjectiveStatus.Unknown,ObjectiveRules.Evaluate(paint,w,false),"resource structure mismatch");
        var native=c.Objectives.First(o=>o.Strategy=="Native");w.Discovered.Add(native.IconGUID);E(ObjectiveStatus.Remaining,ObjectiveRules.Evaluate(native,w),"trusted native cue");w.Cleared.Add(native.IconGUID);E(ObjectiveStatus.Completed,ObjectiveRules.Evaluate(native,w),"trusted native terminal transition");
        foreach(var o in c.Objectives.Where(o=>o.Strategy=="Excluded"))E(ObjectiveStatus.Excluded,ObjectiveRules.Evaluate(o,w),"excluded "+o.Id);
        E(true,c.Objectives.Single(o=>o.Scene=="Sheriff_Backlot").ExclusionReason.Contains("Solution"),"phase2 radio correction");
        E(false,c.Objectives.Any(o=>o.Scene=="Outskirts_Shore_Shack" && o.Strategy!="Excluded"),"no ending/furnace obligation");
        var bridge=Find("Downtown_WestBridge");E("MA_Downtown_WestBridge_SubMap_3_Path",bridge.AreaRefs.Single(),"bridge native POI ownership");E(true,bridge.OperationAreaRefs.Contains("MA_Downtown_WestBridge_SubMap_1_Path"),"button ownership retained as evidence only");
        var area=new AreaSpec{Id=paint.AreaRefs.Single(),Audited=true};var objectives=new Dictionary<string,ObjectiveSpec>{{paint.Id,paint}};var sources=new Dictionary<string,SourceSpec>();var unlocks=new Dictionary<string,UnlockSpec>();
        RoomStatus R(bool access,bool special)=>ObjectiveEvaluator.Room(area,sources,unlocks,Array.Empty<string>(),objectives,new[]{paint.Id},w,access,special).Status;
        Reset();Engaged(paint);
        foreach(bool access in new[]{false,true})foreach(bool special in new[]{false,true})E(special?RoomStatus.Remaining:RoomStatus.Complete,R(access,special),$"independent config {access}/{special}");
        w.ThrowObjective=true;E(RoomStatus.Complete,R(true,false),"OFF never reads objective state");w.ThrowObjective=false;w.Visited=false;E(RoomStatus.Original,R(true,true),"unvisited before objective state");w.Visited=true;
        w.States.Remove(pc.Key);E(RoomStatus.Original,R(true,true),"missing included state blocks blue");
        var item=new SourceSpec{Id="item",Kind="Item",Keys=new(){"item"},Obligation=new(){Version=1,Acquisition="Collider2D",OwnershipReliable=true,LifecycleCertain=true,RewardLifetime="Finite",Proof=new(){"fixture"}}};sources[item.Id]=item;area.Sources.Add(item.Id);w.Items["item"]=new(Remaining:1);
        E(RoomStatus.Remaining,R(true,true),"remaining collection wins over objective unknown");
        var clone=JsonSerializer.Deserialize<ObjectiveSpec>(JsonSerializer.Serialize(paint))!;clone.Applicability.Add(new(){Kind="Variable",Key="active"});w.V["active"]=false;E(ObjectiveStatus.Dormant,ObjectiveRules.Evaluate(clone,w),"explicit dormant predicate");clone.Applicability.Clear();clone.Retirement=new(){Kind="Variable",Key="retired"};w.V["retired"]=true;E(ObjectiveStatus.Retired,ObjectiveRules.Evaluate(clone,w),"audited retirement separate from temporary invisibility");
        void Reject(Action<Catalog> mutate,string name){var bad=JsonSerializer.Deserialize<Catalog>(JsonSerializer.Serialize(c))!;mutate(bad);E(false,PermissionCatalog.IsValid(bad),name);}
        Reject(b=>b.AreaObjectiveRefs=null!,"null objective graph safely rejected");Reject(b=>b.Objectives.Single(o=>o.Scene==burn.Scene).SharedIcon=false,"unmarked collision rejected");
        Reject(b=>b.Format=8,"format8 rejected");Reject(b=>b.Objectives.Add(b.Objectives[0]),"duplicate identity rejected");Reject(b=>b.Objectives.Clear(),"missing objective graph rejected");
        Reject(b=>b.AreaObjectiveRefs.Clear(),"lost reverse refs rejected");Reject(b=>b.Objectives.First(o=>o.Strategy!="Excluded").AreaRefs.Add("bad-area"),"invalid area rejected");
        Reject(b=>b.Objectives.First(o=>o.Strategy!="Excluded").ResourceFiles.Clear(),"missing resource binding rejected");Reject(b=>b.Objectives.First(o=>o.Strategy!="Excluded").Completion=null,"missing typed completion rejected");
        Reject(b=>b.Objectives.Single(o=>o.Scene==burn.Scene).Discovery=new(){Kind="IconDiscovered",Key=burn.IconGUID},"shared discovery-only rejected");
        Reject(b=>b.Objectives.First(o=>o.Strategy!="Excluded").Completion!.Kind="Imaginary","invalid predicate rejected");
    }
    private sealed class World:IWorldState
    {
        public bool Visited=true,ThrowObjective;
        public Dictionary<string,NativeObjectiveState> States=new();public Dictionary<string,bool> V=new();public Dictionary<string,EntryState> Items=new();public HashSet<string> Discovered=new(),Cleared=new();
        public NativeObjectiveState? ReadObjective(string k)=>ThrowObjective?throw new Exception("OFF read"):States.TryGetValue(k,out var v)?v:null;
        public bool? Variable(string k)=>V.TryGetValue(k,out bool v)?v:null;public bool IsVisited(string a)=>Visited;public EntryState? Read(string k)=>Items.TryGetValue(k,out var v)?v:null;
        public bool IsDiscovered(string k)=>Discovered.Contains(k);public bool IsCleared(string k)=>Cleared.Contains(k);public bool IsCompleted(string k)=>false;public bool IsLiveRemaining(string k)=>false;
    }
}
