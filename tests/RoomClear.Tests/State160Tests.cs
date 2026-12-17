using RoomClear;
using System.Text.Json;
static class State160Tests
{
 public static void Run(string root,Action<object,object,string> check)
 {
  void Eq(object a,object b,string n)=>check(a,b,"1.6 "+n);
  var opts=new JsonSerializerOptions{PropertyNameCaseInsensitive=true};
  var cat=JsonSerializer.Deserialize<Catalog>(File.ReadAllText(Path.Combine(root,"artifacts/catalog.json")),opts)!;
  Eq(10,cat.Format,"current format9 preserves1.6 semantics");Eq(true,PermissionCatalog.IsValid(cat),"complete production catalog");
  var sources=cat.Sources.ToDictionary(s=>s.Id);var unlocks=cat.Unlocks.ToDictionary(u=>u.Id);var w=new World();
  UnlockSpec Clone(UnlockSpec u)=>JsonSerializer.Deserialize<UnlockSpec>(JsonSerializer.Serialize(u),opts)!;
  var store=cat.Unlocks.Single(u=>u.Id.Contains("ddaac58c"));string left="MA_Outskirts_Store_Exterior_Part_2_Path",right="MA_Outskirts_Store_Exterior_Part_3_Path";
  Eq(true,store.AreaRefs.SequenceEqual(new[]{right}),"right action owns obligation");Eq(true,store.RefreshAreaRefs.Contains(left)&&store.RefreshAreaRefs.Contains(right),"both sides refresh one entity");
  var key=store.States[0].Keys[0];w.P[key]=new("NewSideDoor/PersistentData",Unlocked:false,Destroyed:false);
  RoomStatus Room(string area,UnlockSpec u,bool enabled=true,bool valid=true,params string[] items)=>ExplorationEvaluator.Room(new(){Id=area,Audited=true,Sources=items.ToList()},sources,new Dictionary<string,UnlockSpec>{{u.Id,u}},u.AreaRefs.Contains(area)?new[]{u.Id}:Array.Empty<string>(),w,enabled,_=>valid).Status;
  Eq(RoomStatus.Complete,Room(left,store),"unusable left blue");Eq(RoomStatus.Remaining,Room(right,store),"right locked red regardless of missing tool");
  w.P["temporary-padlock-health"]=new("SimpleHealth/PersistentData",Health:1);Eq(RoomStatus.Remaining,Room(right,store),"partial lock damage does not complete native permission");
  w.P[key]=new("NewSideDoor/PersistentData",Unlocked:true,Destroyed:false);Eq(RoomStatus.Complete,Room(right,store),"global permanent completion");
  w.P[key]=new("NewSideDoor/PersistentData",Unlocked:false,Destroyed:false);var opposite=Clone(store);opposite.AreaRefs=new(){left};Eq(RoomStatus.Remaining,Room(left,opposite),"opposite-side ownership supported");Eq(RoomStatus.Complete,Room(right,opposite),"opposite unusable right has no obligation");
  var both=Clone(store);both.AreaRefs=new(){left,right};Eq(RoomStatus.Remaining,Room(left,both),"both legal methods left");Eq(RoomStatus.Remaining,Room(right,both),"both legal methods right");
  var retained=Clone(both);retained.OperationEvidence="RetainedAuditedReferences";Eq(RoomStatus.Remaining,Room(left,retained),"unresolved operation keeps audited prior refs");w.P[key]=new("NewSideDoor/PersistentData",Unlocked:true,Destroyed:false);Eq(RoomStatus.Complete,Room(left,retained),"unresolved operation never erases native completion");
  w.P[key]=new("NewSideDoor/PersistentData",Unlocked:false,Destroyed:false);w.Unvisited.Add(right);Eq(RoomStatus.Original,Room(right,store),"unvisited operation area protected");w.Unvisited.Clear();
  Eq(RoomStatus.Original,Room(right,store,true,false),"operation resource failed");Eq(RoomStatus.Complete,Room(right,store,false,false),"off bypasses permissions and their resource checks");
  var keypad=Clone(store);keypad.States=new(){new(){Kind="Door",Keys=new(){"keypad"}}};w.P["keypad"]=new("LevelTransitionDoor/PersistentData",Unlocked:false);Eq(RoomStatus.Remaining,Room(right,keypad),"one-side password not yet committed");
  var remote=Clone(store);remote.AreaRefs=new(){"controller"};remote.States=new(){new(){Kind="SceneFlag",Keys=new(){"remote"}}};w.P["remote"]=new("PersistentSceneTriggerEvents/PersistentData",Flag:false);Eq(RoomStatus.Remaining,Room("controller",remote),"remote controller owns obligation");Eq(RoomStatus.Complete,Room("destination",remote),"remote destination not misassigned");
  var barrier=cat.Unlocks.Single(u=>u.Id.Contains("e1337580"));key=barrier.States[0].Keys[0];string part1="MA_Outskirts_Trail_Tunnel_SubMap_1_Path",part4="MA_Outskirts_Trail_Tunnel_SubMap_4_Path";
  foreach(int health in new[]{18,12,6,0,6,18,-1}) {w.P[key]=new("SimpleHealth/PersistentData",Health:health);Eq(health<0?RoomStatus.Original:health==0?RoomStatus.Complete:RoomStatus.Remaining,Room(part1,barrier),"persistent barrier stage and rollback "+health);}
  w.P.Remove(key);Eq(RoomStatus.Original,Room(part1,barrier),"missing health not complete");w.P[key]=new("Null");Eq(RoomStatus.Original,Room(part1,barrier),"null health not complete");w.P[key]=new("ItemPickup/PersistentData",Health:0);Eq(RoomStatus.Original,Room(part1,barrier),"wrong native health type");w.P[key]=new("SimpleHealth/PersistentData",Health:6);w.Unvisited.Add(part4);Eq(RoomStatus.Original,Room(part4,barrier),"other unvisited passage side remains native");w.Unvisited.Clear();
  var vent=cat.Unlocks.Single(u=>u.Id.Contains("fc8b7122"));string area="MA_Motel_Interior_Game_Main_Part_2_Path",bag="Motel_Interior_Game_Main/756/Container/0";string bagkey=sources[bag].Keys[0],ventkey=vent.States[0].Keys[0];
  foreach(int health in new[]{5,0})foreach(bool taken in new[]{false,true}) {w.P[ventkey]=new("SimpleHealth/PersistentData",Health:health);w.E[bagkey]=new(Remaining:0,Generated:taken);Eq(health>0||!taken?RoomStatus.Remaining:RoomStatus.Complete,Room(area,vent,true,true,bag),"vent and bag independent "+health+"/"+taken);}
  w.P[ventkey]=new("SimpleHealth/PersistentData",Health:5);w.E[bagkey]=new(Remaining:0,Generated:true);Eq(RoomStatus.Remaining,Room(area,vent,true,true,bag),"reward taken still closed passage");
  string other="Motel_Interior_Game_Main/830/Container/1";w.P[ventkey]=new("SimpleHealth/PersistentData",Health:0);w.E[sources[other].Keys[0]]=new(Remaining:1,Generated:true);Eq(RoomStatus.Remaining,Room(area,vent,true,true,bag,other),"other applicable reward remains");
  foreach(string id in new[]{"Motel_Interior_Game_Main/428/Item/-1","Motel_Interior_Bungalo_1/579/Container/0","Outskirts_Boat/5219/Container/0"}) {
   var s=sources[id];Eq("AuditedNoEntry",s.Obligation!.Acquisition,"audited source exclusion "+id);Eq(true,s.Obligation.ResourceFiles.Count==250,"entire serialized caller scope bound "+id);
   w.E.Clear();Eq(SourceStatus.Dormant,RoomClear.Evaluator.Source(s,w),"closed exclusion "+id);w.E[s.Keys[0]]=new(Remaining:1,Generated:true);Eq(SourceStatus.Unknown,RoomClear.Evaluator.Source(s,w),"positive contradicts no-entry "+id);w.Invalid.Add(id);w.E.Clear();Eq(SourceStatus.Unknown,RoomClear.Evaluator.Source(s,w),"resource revokes no-entry "+id);w.Invalid.Clear();
   var copy=JsonSerializer.Deserialize<SourceSpec>(JsonSerializer.Serialize(s),opts)!;copy.Id="same-name-other-instance";copy.Obligation!.Acquisition="Collider2D";copy.Obligation.OwnershipReliable=true;copy.Obligation.LifecycleCertain=true;w.E[copy.Keys[0]]=new(Remaining:1,Generated:true);Eq(SourceStatus.Remaining,RoomClear.Evaluator.Source(copy,w),"no object-name exclusion "+id);copy.Keys.Add("alias");w.E["alias"]=new(Remaining:0,Generated:true);Eq(SourceStatus.Unknown,RoomClear.Evaluator.Source(copy,w),"conflicting aliases conservative "+id);w.E.Clear();
  }
  var restored=sources["Apartment_Basement/232/Container/0"];w.E[restored.Keys[0]]=new(Remaining:1,Generated:true);Eq(SourceStatus.Remaining,RoomClear.Evaluator.Source(restored,w),"true restored collider container protected");
  var old=cat.Format;cat.Format=6;Eq(false,PermissionCatalog.IsValid(cat),"reject format6 rather than silently reinterpret");cat.Format=old;
  var noEntryPolicy=sources["Motel_Interior_Game_Main/428/Item/-1"].Obligation!;var scope=noEntryPolicy.ResourceFiles;noEntryPolicy.ResourceFiles=new();Eq(false,PermissionCatalog.IsValid(cat),"missing no-entry caller evidence rejected");noEntryPolicy.ResourceFiles=scope;
  string dependency=scope.Keys.First(),expectedHash=scope[dependency];scope[dependency]="changed";Eq(false,PermissionCatalog.IsValid(cat),"caller dependency cannot disagree with resource index");scope[dependency]=expectedHash;
  store.RefreshAreaRefs.Remove(right);Eq(false,PermissionCatalog.IsValid(cat),"missing operation owner in refresh scope rejected");store.RefreshAreaRefs.Add(right);
  const string added202="native:430300f7-fdb9-4ff6-ab3e-ef316d818656:NewSideDoor";
  Eq(124,cat.Unlocks.Count(u=>u.Id!=added202),"original audited124 entities retained");Eq(168,cat.AreaUnlockRefs.Sum(x=>x.Value.Count(id=>id!=added202)),"original audited168 obligation refs retained");
  Eq(125,cat.Unlocks.Count,"2.0.2 independent audited key door");Eq(169,cat.AreaUnlockRefs.Sum(x=>x.Value.Count),"2.0.2 one operation-side obligation added");Eq(746,cat.Sources.Count,"new build census");
  var additions=new[]{"Downtown_Ship_Interior/366/Item/-1","Downtown_Ferry_Landing/1941/Container/1"};
  Eq(744,cat.Sources.Count(s=>!additions.Contains(s.Id)),"pre-existing source count");
  foreach(var identity in additions) Eq(1,cat.Sources.Count(s=>s.Id==identity),"addition "+identity);
 }
 private sealed class World:IWorldState {
  public Dictionary<string,PermissionState>P=new();public Dictionary<string,EntryState>E=new();public HashSet<string>Unvisited=new(),Invalid=new();
  public bool IsSourceEvidenceValid(string id)=>!Invalid.Contains(id);public PermissionState? ReadPermission(string k)=>P.TryGetValue(k,out var v)?v:null;public EntryState? Read(string k)=>E.TryGetValue(k,out var v)?v:null;public bool? Variable(string k)=>null;public bool IsVisited(string a)=>!Unvisited.Contains(a);public bool IsCleared(string k)=>false;public bool IsDiscovered(string k)=>false;public bool IsCompleted(string k)=>false;public bool IsLiveRemaining(string k)=>false;
 }
}
