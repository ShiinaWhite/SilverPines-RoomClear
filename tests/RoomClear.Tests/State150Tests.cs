using RoomClear;
static class State150Tests
{
 public static void Run(Action<object,object,string> check)
 {
  void Eq(object e,object a,string n)=>check(e,a,"1.5 "+n);
  var w=new World();
  UnlockSpec Spec(string kind="Door")=>new(){Id="u",EvidenceVersion=1,EntryVerified=true,OwnershipReliable=true,LifecycleCertain=true,EvidenceReferences=new(){"audited native structure"},AreaRefs=new(){"a","b"},RefreshAreaRefs=new(){"a","b"},OperationEvidence="ConfirmedNormalOperation",States=new(){new(){Kind=kind,Keys=new(){"k"}}}};
  var u=Spec();UnlockStatus S()=>UnlockRules.Evaluate(u,w);
  Eq(UnlockStatus.Unknown,S(),"missing permission remains unknown");w.P["k"]=new("Null");Eq(UnlockStatus.Unknown,S(),"null initialization remains unknown");
  w.P["k"]=new("Interactable/PersistentData",Unlocked:true);Eq(UnlockStatus.Unknown,S(),"interaction done is not door unlocked");
  w.P["k"]=new("LevelTransitionDoor/PersistentData",Unlocked:false);Eq(UnlockStatus.Locked,S(),"wrong password cancellation held key and pending animation keep false");
  w.P["k"]=new("LevelTransitionDoor/PersistentData",Unlocked:true);Eq(UnlockStatus.Unlocked,S(),"only native permission commits completion");
  u.States[0].SharedVariable="v";
  foreach(bool local in new[]{false,true})foreach(bool shared in new[]{false,true})
  {w.P["k"]=new("LevelTransitionDoor/PersistentData",Unlocked:local);w.V["v"]=shared;Eq(local||shared?UnlockStatus.Unlocked:UnlockStatus.Locked,S(),"native OR local/shared "+local+"/"+shared);}
  w.P.Clear();w.V["v"]=true;Eq(UnlockStatus.Unlocked,S(),"shared true alone sufficient");w.V["v"]=false;Eq(UnlockStatus.Unknown,S(),"missing local plus shared false is unknown");
  w.P["k"]=new("LevelTransitionDoor/PersistentData",Unlocked:false);w.V.Clear();Eq(UnlockStatus.Unknown,S(),"missing shared plus local false is unknown");w.P["k"]=new("LevelTransitionDoor/PersistentData",Unlocked:true);Eq(UnlockStatus.Unlocked,S(),"local true plus missing shared is sufficient");
  u.States[0].SharedVariable="";u.States[0].Keys.Add("alias");w.P["alias"]=new("LevelTransitionDoor/PersistentData",Unlocked:false);Eq(UnlockStatus.Unknown,S(),"same-semantic aliases conflict before completion");u.States[0].Keys.Remove("alias");
  u=Spec("SideDoor");foreach(bool unlocked in new[]{false,true})foreach(bool destroyed in new[]{false,true})
  {w.P["k"]=new("NewSideDoor/PersistentData",Unlocked:unlocked,Destroyed:destroyed);Eq(unlocked||destroyed?UnlockStatus.Unlocked:UnlockStatus.Locked,S(),"side door ignores visual open/closed "+unlocked+"/"+destroyed);}
  w.P["k"]=new("NewSideDoor/PersistentData",Unlocked:false);Eq(UnlockStatus.Unknown,S(),"partial side schema cannot prove false");
  u=Spec("SceneFlag");foreach(bool flag in new[]{false,true}){w.P["k"]=new("PersistentSceneTriggerEvents/PersistentData",Flag:flag);Eq(flag?UnlockStatus.Unlocked:UnlockStatus.Locked,S(),"manhole permanent flag "+flag);}
  u=Spec("Barrier");foreach(int health in new[]{-1,0,1,20}){w.P["k"]=new("SimpleHealth/PersistentData",Health:health);Eq(health<0?UnlockStatus.Unknown:health==0?UnlockStatus.Unlocked:UnlockStatus.Locked,S(),"audited route barrier "+health);}
  u=Spec();w.P["k"]=new("LevelTransitionDoor/PersistentData",Unlocked:false);u.ApplicabilityGates.Add(new(){Key="plot",Variable=true,ScopeComplete=true,Expected=true});w.V["plot"]=false;Eq(UnlockStatus.Dormant,S(),"proven future inapplicable");w.V["plot"]=true;Eq(UnlockStatus.Locked,S(),"applicable lack of access remains pending");w.V.Clear();Eq(UnlockStatus.Unknown,S(),"unknown phase");u.ApplicabilityGates.Clear();
  u.LifecycleCertain=false;Eq(UnlockStatus.Unknown,S(),"unproven reset lifecycle");u.LifecycleCertain=true;u.EntryVerified=false;Eq(UnlockStatus.Unknown,S(),"no normal action cannot invent red");u.EntryVerified=true;u.EvidenceVersion=0;Eq(UnlockStatus.Unknown,S(),"unversioned proof rejected");u.EvidenceVersion=1;
  // All nine aggregate combinations, plus disabled mode and unexplored/multi-region safety.
  var source=new SourceSpec{Id="s",Kind="Item",Keys=new(){"item"},Obligation=new(){Version=1,Proof=new(){"finite real entry"},OwnershipReliable=true,Acquisition="Collider2D",RewardLifetime="Finite",LifecycleCertain=true}};
  var sources=new Dictionary<string,SourceSpec>{{"s",source}};var us=new Dictionary<string,UnlockSpec>{{"u",u}};var a=new AreaSpec{Id="a",Audited=true,Sources=new(){"s"}};
  RoomStatus R(bool on=true)=>ExplorationEvaluator.Room(a,sources,us,new[]{"u"},w,on).Status;
  foreach(int item in new[]{-1,0,1})foreach(int permission in new[]{-1,0,1})
  {
   w.Items.Clear();w.P.Clear();if(item>=0)w.Items["item"]=new(Remaining:item);if(permission>=0)w.P["k"]=new("LevelTransitionDoor/PersistentData",Unlocked:permission==0);
   var expected=item==1||permission==1?RoomStatus.Remaining:item<0||permission<0?RoomStatus.Original:RoomStatus.Complete;
   Eq(expected,R(),"collection/permission matrix "+item+"/"+permission);Eq(Evaluator.Room(a,sources,w).Status,R(false),"off is exact collection evaluator "+item+"/"+permission);
  }
  w.Items["item"]=new(Remaining:0);w.P["k"]=new("LevelTransitionDoor/PersistentData",Unlocked:false);Eq(RoomStatus.Remaining,R(),"blue item becomes red for unlock");
  var b=new AreaSpec{Id="b",Audited=true};Eq(RoomStatus.Remaining,ExplorationEvaluator.Room(b,sources,us,new[]{"u"},w).Status,"one entity referenced in another region");
  w.P["k"]=new("LevelTransitionDoor/PersistentData",Unlocked:true);Eq(RoomStatus.Complete,R(),"shared revision clears a");Eq(RoomStatus.Complete,ExplorationEvaluator.Room(b,sources,us,new[]{"u"},w).Status,"shared revision clears b");
  w.Visited=false;Eq(RoomStatus.Original,R(),"unexplored never leaks");w.Visited=true;w.P.Clear();Eq(RoomStatus.Original,R(),"load slot death new game dropping records never inherits complete");
  w.P["k"]=new("LevelTransitionDoor/PersistentData",Unlocked:false);Eq(RoomStatus.Remaining,R(),"false reset reverses prior unlock");
  var cache=new VisitedCache();Eq(RoomStatus.Remaining,cache.Get("a",true,()=>new(R(),"test")).Status,"cache on");cache.Clear();Eq(RoomStatus.Complete,cache.Get("a",true,()=>new(R(false),"test")).Status,"config event invalidates cache");cache.Clear();Eq(RoomStatus.Remaining,cache.Get("a",true,()=>new(R(),"test")).Status,"config re-enable");
  Eq(RoomStatus.Original,ExplorationEvaluator.Room(a,sources,us,new[]{"u"},w,true,_=>false).Status,"changed permission bundle blocks unverified red");
  Eq(RoomStatus.Complete,ExplorationEvaluator.Room(a,sources,us,new[]{"u"},w,false,_=>throw new Exception("off read permission resource")).Status,"off mode bypasses permission fingerprints");
  u.States[0].Keys=new(){"other-scope:k"};Eq(UnlockStatus.Unknown,S(),"different scope cannot borrow a completion");
  Eq(RoomStatus.Original,ExplorationEvaluator.Room(a,sources,us,new[]{"missing"},w).Status,"dangling reference is conservative");
  var catalog=new Catalog{Format=10,Objectives=new(){new(){Id="excluded-test",Scene="scene",Component=1,IconGUID="icon",EvidenceVersion=1,Strategy="Excluded",ExclusionReason="test",Evidence=new(){"test"}}},Areas=new(){a,b},Unlocks=new(){u},AreaUnlockRefs=new(){{"a",new(){"u"}},{"b",new(){"u"}}},Files=new(){{"bundle","hash"}}};u.ResourceFiles["bundle"]="hash";
  Eq(true,PermissionCatalog.IsValid(catalog),"complete symmetric catalog");catalog.AreaUnlockRefs.Remove("b");Eq(false,PermissionCatalog.IsValid(catalog),"lost reverse references cannot silently certify blue");catalog.AreaUnlockRefs["b"]=new(){"u"};catalog.Unlocks.Add(u);Eq(false,PermissionCatalog.IsValid(catalog),"duplicate entity rejected");catalog.Unlocks.RemoveAt(1);u.ResourceFiles["bundle"]="different";Eq(false,PermissionCatalog.IsValid(catalog),"permission hash cannot disagree with resource index");Eq(false,PermissionCatalog.IsValid(new()),"missing format and permission graph rejected");
 }
 private sealed class World:IWorldState
 {
  public bool Visited=true;public Dictionary<string,PermissionState>P=new();public Dictionary<string,EntryState>Items=new();public Dictionary<string,bool>V=new();
  public PermissionState? ReadPermission(string k)=>P.TryGetValue(k,out var v)?v:null;public EntryState? Read(string k)=>Items.TryGetValue(k,out var v)?v:null;public bool? Variable(string k)=>V.TryGetValue(k,out var v)?v:null;
  public bool IsVisited(string a)=>Visited;public bool IsCleared(string k)=>false;public bool IsDiscovered(string k)=>false;public bool IsCompleted(string k)=>false;public bool IsLiveRemaining(string k)=>false;
 }
}
