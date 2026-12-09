using RoomClear;
using System.Text.Json;
static class State140Tests
{
 public static void Run(string root,Action<object,object,string> check)
 {
  int count=0;
  void Eq(object expected,object actual,string name){count++;check(expected,actual,"1.4 "+name);}
  SourceSpec Item()=>new(){Id="s",Kind="Item",Keys=new(){"k"},InitialPositive=true,Obligation=new(){Version=1,OwnershipReliable=true,OwnershipMethod="InsideBounds",Acquisition="Collider2D",RewardLifetime="Finite",LifecycleCertain=true,Proof=new(){"test audited evidence"}}};
  var w=new World140();var s=Item();
  SourceStatus Status()=>Evaluator.Source(s,w);
  s.Obligation=null;w.Entries["k"]=new(Remaining:0);Eq(SourceStatus.Unknown,Status(),"missing old-catalog evidence is untrusted");s=Item();
  foreach(var entry in new[]{new EntryState(Remaining:0),new EntryState(Remaining:1),new EntryState(Initialized:true)})
  {w.Entries["k"]=entry;s.Obligation!.Acquisition="Unknown";Eq(entry.Remaining==0?SourceStatus.Collected:SourceStatus.Unknown,Status(),"unknown entry cannot invent red; independent zero remains useful");}
  foreach(string acquisition in new[]{"Collider2D","ForcePickup","EventPickup","Inspection"}){s.Obligation!.Acquisition=acquisition;w.Entries["k"]=new(Remaining:2);Eq(SourceStatus.Remaining,Status(),"audited alternate entry "+acquisition);}
  s.Obligation!.Acquisition="AuditedNoEntry";w.Entries.Clear();Eq(SourceStatus.Dormant,Status(),"closed no-entry exclusion");w.Entries["k"]=new(Remaining:2);Eq(SourceStatus.Unknown,Status(),"contradictory positive does not exclude no-entry source");
  s=Item();s.Keys.Add("alias");w.Entries["k"]=new(Remaining:0);w.Entries["alias"]=new(Remaining:1);w.Live.Add("s");Eq(SourceStatus.Unknown,Status(),"alias conflict precedes live positive");w.Live.Clear();s.Keys.Remove("alias");w.Entries.Remove("alias");
  s.Obligation!.Acquisition="AuditedNoEntry";s.Obligation.LifecycleCertain=false;w.Entries.Clear();Eq(SourceStatus.Unknown,Status(),"unresolved restoration invalidates no-entry exclusion");s=Item();
  w.Entries["k"]=new(Remaining:-1);w.Completed.Add("done");s.CompletionId="done";Eq(SourceStatus.Unknown,Status(),"negative sentinel precedes completion");w.Entries["k"]=new(Remaining:1);Eq(SourceStatus.Remaining,Status(),"positive quantity precedes stale completed ID");
  s.Repeatable=true;s.Obligation!.HostRepeatable=true;w.Entries["k"]=new(Remaining:0);Eq(SourceStatus.Collected,Status(),"unique exhausted reward in repeatable host");s.Obligation.RewardLifetime="Unknown";Eq(SourceStatus.Unknown,Status(),"unproven repeating reward zero cannot certify completion");s.Obligation.RewardLifetime="Replenishable";Eq(SourceStatus.Dormant,Status(),"audited repeat supply excluded independently");
  s=Item();s.Obligation!.AccessConditions.Add(new(){Kind="PersistentFlag",Key="door",Expected=true});
  foreach(bool flag in new[]{false,true}){w.Entries["door"]=new(Flag:flag);w.Entries.Remove("k");Eq(SourceStatus.Remaining,Status(),"known access flag retains finite obligation "+flag);}
  s.Obligation.ApplicabilityGates.Add(new(){Key="plot",Variable=true,Expected=true,ScopeComplete=true});w.Variables["plot"]=false;Eq(SourceStatus.Dormant,Status(),"future stage inapplicable");w.Variables["plot"]=true;Eq(SourceStatus.Remaining,Status(),"stage activation adds applicable obligation");s.Obligation.ApplicabilityGates.Clear();
  s.Obligation.ApplicabilityGates.Add(new(){Key="plot",Variable=true,Expected=true,ScopeComplete=true});s.Obligation.RewardLifetime="Unknown";w.Variables["plot"]=false;Eq(SourceStatus.Dormant,Status(),"closed inapplicable stage can exclude an unaudited future reward");w.Variables["plot"]=true;Eq(SourceStatus.Unknown,Status(),"future lifetime remains unknown after activation");s.Obligation.RewardLifetime="Finite";s.Obligation.ApplicabilityGates.Clear();
  s.Kind="Container";s.Loot=new(){Resolved=true,Forced=true,ForcedValid=true,ForcedAmount=1};w.Entries["k"]=new(Remaining:0,Generated:false);Eq(SourceStatus.Remaining,Status(),"ungenerated zero is pending even if access false");w.Entries["k"]=new(Remaining:1,Generated:true);Eq(SourceStatus.Remaining,Status(),"generated reward not taken");w.Entries["k"]=new(Remaining:0,Generated:true);Eq(SourceStatus.Collected,Status(),"generated exhausted complete");
  w.Entries["k"]=new(Remaining:2,Generated:true);Eq(SourceStatus.Remaining,Status(),"reset regenerated positive overrides former completion");s.Obligation.OwnershipReliable=false;Eq(SourceStatus.Unknown,Status(),"failed supplemental ownership blocks red");w.Entries["k"]=new(Remaining:0,Generated:true);Eq(SourceStatus.Collected,Status(),"failed supplemental ownership keeps independent depletion");
  var area=new AreaSpec{Id="room",Audited=true,Sources=new(){"s"}};w.Visited=false;Eq(RoomStatus.Original,Evaluator.Room(area,new Dictionary<string,SourceSpec>{{"s",s}},w).Status,"unvisited never leaks");
  w.Visited=true;s=Item();s.Kind="Money";s.Obligation!.InitialMoneyPositive=true;w.Entries["k"]=new(Initialized:true);Eq(SourceStatus.Remaining,Status(),"finite money initialized null differs from absent");w.Entries.Remove("k");Eq(SourceStatus.Unknown,Status(),"missing money key alone is not remaining");w.Entries["k"]=new(PickedUp:true);Eq(SourceStatus.Collected,Status(),"money independent pickedUp true");w.Entries["k"]=new(PickedUp:false);Eq(SourceStatus.Remaining,Status(),"money independent pickedUp false");
  var opts=new JsonSerializerOptions{PropertyNameCaseInsensitive=true};var path=Path.Combine(root,"artifacts/catalog.json");
  s=Item();s.RewardKeys.Add("first-win");s.Obligation!.RewardLifetime="FirstWin";w.Entries["k"]=new(Remaining:0);w.Entries["first-win"]=new(Flag:false);Eq(SourceStatus.Remaining,Status(),"zero pre-win placeholder is not collected");w.Entries["first-win"]=new(Flag:true);Eq(SourceStatus.Collected,Status(),"first-win flag plus actual exhausted prize");w.Entries["k"]=new(Remaining:1);Eq(SourceStatus.Remaining,Status(),"won prize still needs actual pickup");
  if(File.Exists(path))
  {
   var cat=JsonSerializer.Deserialize<Catalog>(File.ReadAllText(path),opts)!;Eq(10,cat.Format,"catalog schema");Eq(true,cat.Sources.All(x=>x.Obligation?.Version==1&&x.Obligation.Proof.Count>0),"every source versioned evidence");
   string fixture=Path.Combine(root,"research-1.4.0/fixtures/latest/2_PersistentData0Save0.json");
   if(File.Exists(fixture))
   {
    var f=JsonSerializer.Deserialize<Fixture>(File.ReadAllText(fixture),opts)!;var rw=new ReplayWorld(f,cat.DifficultyFlags,true);var idx=cat.Sources.ToDictionary(x=>x.Id);
    SourceSpec Clone(string id)=>JsonSerializer.Deserialize<SourceSpec>(JsonSerializer.Serialize(idx[id]),opts)!;
    var gas=cat.Areas.Single(a=>a.Id=="MA_Riverside_Gasstation_Exterior_Part_1_Path");
    var b=idx["Riverside_Gasstation_Exterior/1273/Container/1"];var scrap=idx["Riverside_Gasstation_Exterior/836/Item/-1"];
    foreach(bool backpack in new[]{false,true})foreach(bool taken in new[]{false,true})
    {f.Entries[b.Keys[0]]=new(Remaining:0,Generated:backpack);f.Entries[scrap.Keys[0]]=taken?new(Remaining:0):new(Initialized:true);Eq(backpack&&taken?RoomStatus.Complete:RoomStatus.Remaining,Evaluator.Room(gas,idx,rw).Status,"real gas four partial states "+backpack+"/"+taken);}
    var cold=cat.Areas.Single(a=>a.Id=="MA_Sheriff_Cold_Storage_Path");var jacket=idx["Sheriff_Cold_Storage/303/Container/1"];
    foreach(string state in new[]{"no handle","handle held","installed","tray pulled","key generated","key picked"})
    {f.Entries[jacket.Keys[0]]=new(Remaining:state=="key generated"?1:0,Generated:state is "key generated" or "key picked");foreach(var g in jacket.Obligation!.AccessConditions)f.ExtraEntries[g.Key]=new(Flag:state is not("no handle" or "handle held"));Eq(state=="key picked"?RoomStatus.Complete:RoomStatus.Remaining,Evaluator.Room(cold,idx,rw).Status,"real cold access matrix "+state);}
    foreach(string id in new[]{b.Id,scrap.Id}){var x=Clone(id);x.Obligation!.OwnershipReliable=false;f.Entries[x.Keys[0]]=x.Kind=="Container"?new(Remaining:0,Generated:false):new(Remaining:1);Eq(SourceStatus.Unknown,Evaluator.Source(x,rw),"invalid hidden relation incomplete "+id);f.Entries[x.Keys[0]]=x.Kind=="Container"?new(Remaining:0,Generated:true):new(Remaining:0);Eq(SourceStatus.Collected,Evaluator.Source(x,rw),"invalid hidden relation depleted "+id);}
   }
  }
  Console.WriteLine($"1.4 evidence model: {count} checks");
 }
 sealed class World140:IWorldState
 {
  public Dictionary<string,EntryState> Entries=new();public Dictionary<string,bool> Variables=new();public HashSet<string> Completed=new(),Live=new();public bool Visited=true;
  public bool IsVisited(string a)=>Visited;public EntryState? Read(string k)=>Entries.TryGetValue(k,out var e)?e:null;public bool? Variable(string k)=>Variables.TryGetValue(k,out bool b)?b:null;public bool IsCompleted(string k)=>Completed.Contains(k);public bool IsCleared(string k)=>false;public bool IsDiscovered(string k)=>false;public bool IsLiveRemaining(string k)=>Live.Contains(k);
 }
}
