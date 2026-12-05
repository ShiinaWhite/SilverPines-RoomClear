using RoomClear;
using UnityEngine;
using UnityEngine.SceneManagement;

internal static class DynamicEntryTests
{
 internal static void Run(Action<bool,string> check)
 {
  void E<T>(T a,T b,string label)=>check(EqualityComparer<T>.Default.Equals(a,b),"2.0.2 "+label);
  var u=new UnlockSpec{Id="dynamic",EvidenceVersion=1,EntryVerified=true,OwnershipReliable=true,LifecycleCertain=true,EvidenceReferences=new(){"native"},DynamicEntry=new(){Scene="clinic",Key="door:NewSideDoor"},States=new(){new(){Kind="SideDoor",Scene="clinic",Keys=new(){"door:NewSideDoor"}}},ApplicabilityGates=new(){new(){Kind="IntegerActivation",Key="phase",Comparison=0,Threshold=0,TrueActive=false,FalseActive=true,Expected=true,ScopeComplete=true}}};
  var world=new EntryWorld();
  UnlockStatus R()=>UnlockRules.Evaluate(u,world);
  world.Phase=0;world.Entry=PermissionEntryStatus.NotLoaded;E(UnlockStatus.Dormant,R(),"unloaded uses audited native inactive branch");
  world.Phase=2;E(UnlockStatus.Locked,R(),"unloaded retains independent locked permission");
  world.Entry=PermissionEntryStatus.Active;world.Phase=0;E(UnlockStatus.Locked,R(),"one-shot live enabled entry beats stale zero phase");
  world.Phase=2;E(UnlockStatus.Locked,R(),"active entry and active branch");
  world.Entry=PermissionEntryStatus.Inactive;E(UnlockStatus.Unknown,R(),"phase advanced before inactive entry refresh");
  world.Phase=0;E(UnlockStatus.Dormant,R(),"inactive entry agrees with inactive branch");
  world.Phase=null;E(UnlockStatus.Unknown,R(),"inactive with missing phase");
  world.Entry=PermissionEntryStatus.Unknown;world.Phase=0;E(UnlockStatus.Unknown,R(),"loaded missing binding does not exclude obligation");
  foreach(var entry in new[]{PermissionEntryStatus.Active,PermissionEntryStatus.Inactive,PermissionEntryStatus.Unknown}){
   world.Entry=entry;world.Permission=new("NewSideDoor/PersistentData",Unlocked:true,Destroyed:false);E(UnlockStatus.Unlocked,R(),"native unlocked terminal wins "+entry);
   world.Permission=new("NewSideDoor/PersistentData",Unlocked:false,Destroyed:true);E(UnlockStatus.Unlocked,R(),"native destroyed terminal wins "+entry);
  }
  world.Permission=new("Conflict");world.Entry=PermissionEntryStatus.Active;E(UnlockStatus.Unknown,R(),"wrong native type");world.Permission=null;E(UnlockStatus.Unknown,R(),"missing record is not initialized locked");
  Plugin.Unlocks.Clear();Plugin.Unlocks[u.Id]=u;Plugin.Sources.Clear();Plugin.Catalog=new();Plugin.ResourceOK=_=>true;
  SceneManager.Scenes.Clear();var runtime=new RuntimeState();E(PermissionEntryStatus.NotLoaded,runtime.ReadPermissionEntry(u.Id),"unloaded adapter");
  var scene=new Scene{name="clinic"};SceneManager.Scenes[scene.name]=scene;SceneManager.Active=scene;
  GlobalReferences.Instance.DataStore.Data=new(){Pointer=new(202)};
  E(PermissionEntryStatus.Unknown,runtime.ReadPermissionEntry(u.Id),"loaded before binding");
  var door=new NewSideDoor{gameObject=new(){scene=scene}};var collider=new BoxCollider2D();door.gameObject.Components[typeof(PersistentDataIdentifier)]=new PersistentDataIdentifier{m_guid="door"};door.gameObject.Components[typeof(BoxCollider2D)]=collider;door.gameObject.Components[typeof(NewSideDoor)]=door;
  runtime.ObservePermissionEntry(door);E(PermissionEntryStatus.Active,runtime.ReadPermissionEntry(u.Id),"native active collider");
  collider.enabled=false;E(PermissionEntryStatus.Inactive,runtime.ReadPermissionEntry(u.Id),"read actual collider without stale cached bool");collider.enabled=true;
  door.enabled=false;E(PermissionEntryStatus.Inactive,runtime.ReadPermissionEntry(u.Id),"disabled component");door.enabled=true;door.gameObject.activeInHierarchy=false;E(PermissionEntryStatus.Inactive,runtime.ReadPermissionEntry(u.Id),"inactive hierarchy");door.gameObject.activeInHierarchy=true;
  runtime.Invalidate();E(PermissionEntryStatus.Active,runtime.ReadPermissionEntry(u.Id),"ordinary snapshot invalidation retains binding");runtime.Reset();E(PermissionEntryStatus.Unknown,runtime.ReadPermissionEntry(u.Id),"session reset revokes binding");
  runtime.ObservePermissionEntry(door);GlobalReferences.Instance.DataStore.Data=new(){Pointer=new(203)};E(PermissionEntryStatus.Unknown,runtime.ReadPermissionEntry(u.Id),"slot generation mismatch revokes old object");
  scene.Roots.Add(door.gameObject);runtime.RequestBinding();runtime.Flush();E(PermissionEntryStatus.Active,runtime.ReadPermissionEntry(u.Id),"existing map binding traversal catches new slot object");
  ((PersistentDataIdentifier)door.gameObject.Components[typeof(PersistentDataIdentifier)]).m_guid="other";E(PermissionEntryStatus.Unknown,runtime.ReadPermissionEntry(u.Id),"revalidate actual identity");
  scene.isLoaded=false;E(PermissionEntryStatus.NotLoaded,runtime.ReadPermissionEntry(u.Id),"unload does not reuse live entry");
 }
 private sealed class EntryWorld:IWorldState
 {
  public PermissionEntryStatus Entry;public int? Phase;public PermissionState? Permission=new("NewSideDoor/PersistentData",Unlocked:false,Destroyed:false);
  public PermissionEntryStatus ReadPermissionEntry(string id)=>Entry;public PermissionState? ReadPermission(string k)=>Permission;public int? Integer(string k)=>Phase;
  public bool IsVisited(string a)=>true;public EntryState? Read(string k)=>null;public bool? Variable(string k)=>null;public bool IsCleared(string k)=>false;public bool IsDiscovered(string k)=>false;public bool IsCompleted(string k)=>false;public bool IsLiveRemaining(string k)=>false;
 }
}
