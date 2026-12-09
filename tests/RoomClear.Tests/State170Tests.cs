using RoomClear;
using System.Text.Json;
static class State170Tests
{
 public static void Run(string root,Action<object,object,string> check)
 {
  void Eq(object a,object b,string n)=>check(a,b,"1.7 "+n);
  var cat=JsonSerializer.Deserialize<Catalog>(File.ReadAllText(Path.Combine(root,"artifacts/catalog.json")))!;
  Eq(10,cat.Format,"explicit schema9");Eq(true,PermissionCatalog.IsValid(cat),"valid native coffee bindings");
  var coffees=cat.Sources.Where(s=>s.Coffee!=null).ToArray();Eq(7,coffees.Length,"all seven independent upgrades");Eq(7,coffees.Select(s=>s.Coffee!.CupKey).Distinct().Count(),"unique cups");
  var cases=new (NativeCompletionState? Brew,NativeCompletionState? Cup,SourceStatus Expected,string Name)[]{
   (null,null,SourceStatus.Unknown,"both missing"),(new("PersistentSceneTriggerEvents/PersistentData",false),null,SourceStatus.Remaining,"unbrewed"),
   (new("PersistentSceneTriggerEvents/PersistentData",true),null,SourceStatus.Unknown,"brewed without cup record"),
   (new("PersistentSceneTriggerEvents/PersistentData",true),new("Interactable/PersistentData",false),SourceStatus.Remaining,"brew not drink"),
   (new("PersistentSceneTriggerEvents/PersistentData",true),new("Interactable/PersistentData",true),SourceStatus.Collected,"drink committed"),
   (new("PersistentSceneTriggerEvents/PersistentData",false),new("Interactable/PersistentData",true),SourceStatus.Unknown,"contradiction"),
   (null,new("Interactable/PersistentData",true),SourceStatus.Collected,"independent audited completion"),
   (null,new("Interactable/PersistentData",false),SourceStatus.Remaining,"explicit pending cup"),
   (new("Null"),null,SourceStatus.Unknown,"null brew"),(new("PersistentSceneTriggerEvents/PersistentData",true),new("Null"),SourceStatus.Unknown,"null cup"),
   (new("Wrong",false),new("Interactable/PersistentData",true),SourceStatus.Unknown,"wrong brew type"),
   (new("PersistentSceneTriggerEvents/PersistentData",true),new("Wrong",true),SourceStatus.Unknown,"wrong cup type"),
   (new("PersistentSceneTriggerEvents/PersistentData",false),new("Null"),SourceStatus.Unknown,"null not implicit false"),
   (new("PersistentSceneTriggerEvents/PersistentData",true),new("Conflict"),SourceStatus.Unknown,"duplicate cup conflict")};
  foreach(var s in coffees)
  {
   var w=new World();var c=s.Coffee!;var area=new AreaSpec{Id="a",Audited=true,Sources=new(){s.Id}};var ss=new Dictionary<string,SourceSpec>{{s.Id,s}};
   foreach(var test in cases)
   {
    w.C.Clear();if(test.Brew.HasValue)w.C[c.BrewKey]=test.Brew.Value;if(test.Cup.HasValue)w.C[c.CupKey]=test.Cup.Value;
    Eq(test.Expected,RoomClear.Evaluator.Source(s,w),s.Id+" "+test.Name);
    w.Visited=false;Eq(RoomStatus.Original,RoomClear.Evaluator.Room(area,ss,w).Status,"unvisited "+test.Name);w.Visited=true;
   }
   w.C[c.BrewKey]=new("PersistentSceneTriggerEvents/PersistentData",true);w.C[c.CupKey]=new("Interactable/PersistentData",true);w.Valid=false;
   Eq(SourceStatus.Unknown,RoomClear.Evaluator.Source(s,w),"resource failure revokes coffee certainty");w.Valid=true;
   var other=new SourceSpec{Id="other",Kind="Item",Keys=new(){"item"},Obligation=new(){Version=1,Proof=new(){"synthetic"},OwnershipReliable=true,Acquisition="Collider2D",RewardLifetime="Finite",LifecycleCertain=true}};ss[other.Id]=other;area.Sources.Add(other.Id);w.E["item"]=new(Remaining:1);
   Eq(RoomStatus.Remaining,RoomClear.Evaluator.Room(area,ss,w).Status,"completed coffee cannot erase other reward");
   w.E["item"]=new(Remaining:0);Eq(RoomStatus.Complete,RoomClear.Evaluator.Room(area,ss,w).Status,"all finite obligations complete");
   var original=c.CupKey;c.CupKey="research:coffee-consumed:fake";Eq(false,PermissionCatalog.IsValid(cat),"research projection key rejected");c.CupKey=original;
  }
  var bird=cat.Sources.Single(s=>s.Id=="Outskirts_Shore_Hill/677/Container/0");Eq("EventPickup",bird.Obligation!.Acquisition,"real native shootable entry");var bw=new World();var key=bird.Keys[0];
  foreach(var stage in new[]{"intact","falling","settled"}){bw.E[key]=new(Generated:false,Remaining:0);Eq(SourceStatus.Remaining,RoomClear.Evaluator.Source(bird,bw),stage+" is not depleted");}
  bw.E[key]=new(Generated:true,Remaining:1);Eq(SourceStatus.Remaining,RoomClear.Evaluator.Source(bird,bw),"generated positive");bw.E[key]=new(Generated:true,Remaining:0);Eq(SourceStatus.Collected,RoomClear.Evaluator.Source(bird,bw),"actual loot depletion");bw.E[key]=new(Generated:true,Remaining:-1);Eq(SourceStatus.Unknown,RoomClear.Evaluator.Source(bird,bw),"negative loot");bw.E.Clear();Eq(SourceStatus.Unknown,RoomClear.Evaluator.Source(bird,bw),"missing unobserved loot");
  bw.E[key]=new(Generated:true,Remaining:0);bw.C[key]=new("ItemPickup/PersistentData");Eq(SourceStatus.Unknown,RoomClear.Evaluator.Source(bird,bw),"wrong native container type");bw.C[key]=new("Conflict");Eq(SourceStatus.Unknown,RoomClear.Evaluator.Source(bird,bw),"conflicting container records");bw.C.Clear();
  var special=cat.Sources.Single(s=>s.Id=="Downtown_Market_ST_Alley/2787/Container/0");Eq("Unknown",special.Obligation!.Acquisition,"disabled collision exception retained");bw.E[special.Keys[0]]=new(Generated:false,Remaining:0);Eq(SourceStatus.Unknown,RoomClear.Evaluator.Source(special,bw),"exception pending unknown");bw.E[special.Keys[0]]=new(Generated:true,Remaining:0);Eq(SourceStatus.Collected,RoomClear.Evaluator.Source(special,bw),"exception native depletion retained");
  var ammo=cat.Sources.Single(s=>s.Id=="Outskirts_Shore_Shack/163/Item/-1");Eq(true,ammo.Obligation!.LifecycleCertain,"scoped independent pickup");bw.E[ammo.Keys[0]]=new(Remaining:1);Eq(SourceStatus.Remaining,RoomClear.Evaluator.Source(ammo,bw),"shelf reward pending");bw.E[ammo.Keys[0]]=new(Remaining:0);Eq(SourceStatus.Collected,RoomClear.Evaluator.Source(ammo,bw),"shelf reward depleted");
  Eq(false,cat.Sources.Single(s=>s.Id=="Downtown_Clinic_Basement/369/Item/-1").ActivationUnknown,"2.0.3 audited cage entry closes lifecycle");
  cat.Format=7;Eq(false,PermissionCatalog.IsValid(cat),"old schema cannot certify coffee");cat.Format=10;
 }
 sealed class World:IWorldState
 {
  public bool Valid=true,Visited=true;public Dictionary<string,NativeCompletionState>C=new();public Dictionary<string,EntryState>E=new();
  public NativeCompletionState? ReadCompletion(string k)=>C.TryGetValue(k,out var v)?v:E.TryGetValue(k,out var e)&&e.Generated.HasValue?new("InteractableLootContainerCommand/PersistentData",Remaining:e.Remaining,Generated:e.Generated):null;public bool IsSourceEvidenceValid(string id)=>Valid;public bool IsVisited(string id)=>Visited;public EntryState? Read(string k)=>E.TryGetValue(k,out var v)?v:null;public bool? Variable(string k)=>null;public bool IsCleared(string k)=>false;public bool IsDiscovered(string k)=>false;public bool IsCompleted(string k)=>false;public bool IsLiveRemaining(string k)=>false;
 }
}
