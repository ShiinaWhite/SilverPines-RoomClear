using RoomClear;
using UnityEngine;
using System.Diagnostics;
using System.Text.Json;

static class Ownership203Tests
{
 public static void Run(Action<bool,string> check)
 {
  void E<T>(T expected,T actual,string name)=>check(EqualityComparer<T>.Default.Equals(expected,actual),"2.0.3 "+name);
  const string lore="11111111111111111111111111111111",artifact="22222222222222222222222222222222";
  Plugin.Sources=new();Plugin.Unlocks=new();Plugin.Objectives=new();Plugin.Areas=new();Plugin.Catalog=new();
  Plugin.ResourceOK=_=>true;Plugin.ResourceStatus=null;Plugin.ResourcePrerequisitesReady=true;Plugin.Enabled.Value=true;Plugin.IncludePermanentAccessUnlocks.Value=false;Plugin.IncludeSpecialExplorationObjectives.Value=true;TintRenderer.HasVisibleViews=false;
  GlobalReferences.Instance=new();var refs=GlobalReferences.Instance;var data=refs.DataStore.Data!;
  foreach(string id in new[]{"poem","inside","basement","unrelated"}){Plugin.Areas[id]=new(){Id=id,Audited=true,Bundle="scene"};refs.MapDynamicData.m_mapAreaVisitedData[id]=new(){m_hasVisited=true};}
  SourceSpec S(string id,string kind,string guid,string? key=null)=>new(){Id=id,Scene="scene",Kind=kind,InitialPositive=true,AcquisitionVerified=true,Keys=key==null?new():new(){key},OwnedReward=new(){Version=1,Kind=kind=="Lore"?"Lore":"Artifact",AssetGUID=guid},Obligation=new(){Version=1,Proof=new(){"synthetic exact identity"},OwnershipReliable=true,Acquisition="Collider2D",LifecycleCertain=true,RewardLifetime="Finite"}};
  foreach(var s in new[]{S("poem","Lore",lore),S("inside","Item",artifact,"inside-key"),S("basement","Item",artifact,"basement-key")}){Plugin.Sources[s.Id]=s;Plugin.Areas[s.Id].Sources.Add(s.Id);}
  Plugin.Catalog.Sources=Plugin.Sources.Values.ToList();Plugin.Catalog.Areas=Plugin.Areas.Values.ToList();
  data.m_dataEntries.Add(new(){GUID="inside-key"});data.m_dataEntries.Add(new(){GUID="basement-key"});
  var r=new RuntimeState();RoomStatus Area(string id)=>r.Evaluate(new(){MapAreaMetadata=new(){name=id}}).Status;
  Area("unrelated");
  E<bool?>(null,r.OwnsAsset("Lore",lore),"root identity alone never initializes inventory");
  refs.LoreInventory.m_collectedLore!.Add(new(){LoreEntryAssetReference=new(){AssetGUID=lore}});
  var foreign=new PersistentDataLoreInventory();
  r.CompleteInventoryRestore(r.BeginInventoryRestore("Lore",refs.LoreInventory.Pointer,foreign.Pointer));Area("unrelated");
  E<bool?>(null,r.OwnsAsset("Lore",lore),"foreign restore payload rejected");
  r.CompleteInventoryRestore(r.BeginInventoryRestore("Lore",new(98765),data.m_loreInventory!.Pointer));Area("unrelated");
  E<bool?>(null,r.OwnsAsset("Lore",lore),"foreign inventory destination rejected");
  var token=r.BeginInventoryRestore("Lore",refs.LoreInventory.Pointer,data.m_loreInventory.Pointer);Area("unrelated");
  E<bool?>(null,r.OwnsAsset("Lore",lore),"prefix leaves incomplete native restoration unknown");
  r.CompleteInventoryRestore(token);E(RoomStatus.Complete,Area("poem"),"correct restored exact lore owned");
  r.BeginInventoryRestore("Lore",refs.LoreInventory.Pointer,data.m_loreInventory.Pointer);E(RoomStatus.Original,Area("poem"),"throwing restore cannot retain previous blue cache");
  token=r.BeginInventoryRestore("Lore",refs.LoreInventory.Pointer,data.m_loreInventory.Pointer);r.ForgetOwnership();r.CompleteInventoryRestore(token);Area("unrelated");
  E<bool?>(null,r.OwnsAsset("Lore",lore),"old callback token rejected after epoch change with reused root");
  token=r.BeginInventoryRestore("Lore",refs.LoreInventory.Pointer,data.m_loreInventory.Pointer);data.m_loreInventory=new();r.CompleteInventoryRestore(token);Area("unrelated");
  E<bool?>(null,r.OwnsAsset("Lore",lore),"child replaced during restore rejected");
  token=r.BeginInventoryRestore("Lore",refs.LoreInventory.Pointer,data.m_loreInventory.Pointer);data.Pointer=new(80);r.CompleteInventoryRestore(token);Area("unrelated");
  E<bool?>(null,r.OwnsAsset("Lore",lore),"root changed during restore rejected");
  r.CompleteInventoryRestore(r.BeginInventoryRestore("Lore",refs.LoreInventory.Pointer,data.m_loreInventory.Pointer));E(RoomStatus.Complete,Area("poem"),"new session restore reattested");
  refs.LoreInventory=new(){Pointer=refs.LoreInventory.Pointer};r.Invalidate();E(RoomStatus.Original,Area("poem"),"reused inventory pointer with new list cannot borrow readiness");
  r.CompleteInventoryRestore(r.BeginInventoryRestore("Lore",refs.LoreInventory.Pointer,data.m_loreInventory.Pointer));E(RoomStatus.Remaining,Area("poem"),"explicit restored empty list proves absence");
  refs.LoreInventory.m_collectedLore!.Add(new(){LoreEntryAssetReference=new(){AssetGUID="malformed"}});r.Invalidate();E(RoomStatus.Original,Area("poem"),"malformed member revokes complete inventory evidence");
  refs.LoreInventory.m_collectedLore.Clear();refs.LoreInventory.m_collectedLore.Add(new(){LoreEntryAssetReference=new(){AssetGUID=lore}});r.Invalidate();E(RoomStatus.Complete,Area("poem"),"pickup committed before changed postfix");
  data.m_loreInventory=new();r.Invalidate();E(RoomStatus.Complete,Area("poem"),"save snapshot child replacement retains attested live list");
  r.ForgetOwnership();r.NewInventorySession();E(RoomStatus.Original,Area("poem"),"new game cannot trust stale positive live inventory");
  refs.LoreInventory.m_collectedLore.Clear();r.NewInventorySession();E(RoomStatus.Remaining,Area("poem"),"new game matching explicitly empty inventories");
  r.ForgetOwnership();data.m_loreInventory=null;r.NewInventorySession();E(RoomStatus.Original,Area("poem"),"uninitialized persistent inventory cannot mean empty");data.m_loreInventory=new();
  refs.MainInventory.ArtifactItems!.Add(new(){m_itemDefinitionAssetReference=new(){AssetGUID=artifact}});
  r.CompleteInventoryRestore(r.BeginInventoryRestore("Artifact",refs.MainInventory.Pointer,data.m_characterInventory!.Pointer));
  E(RoomStatus.Complete,Area("inside"),"unique reward retires first unclaimed host");E(RoomStatus.Complete,Area("basement"),"unique reward retires second unclaimed host");
  data.m_dataEntries[0].Data=new ItemPickup.PersistentData{m_itemsRemaining=1};r.StateKeyChanged("inside-key");
  E(RoomStatus.Remaining,Area("inside"),"positive native remainder outranks inventory");E(RoomStatus.Complete,Area("basement"),"other host remains independently evaluated");
  refs.MainInventory.ArtifactItems.Clear();r.StateKeyChanged("inside-key");
  E(RoomStatus.Remaining,Area("inside"),"first host after ownership rollback");E(RoomStatus.Remaining,Area("basement"),"key invalidation refreshes both reward areas");
  data.m_dataEntries[0].Data=null;refs.MainInventory.ArtifactItems.Add(new(){m_itemDefinitionAssetReference=new(){AssetGUID=artifact}});r.Invalidate();E(RoomStatus.Complete,Area("inside"),"ownership restored");
  r.Observe(new(){m_persistentData=data.m_dataEntries[0],ItemAmount=1,gameObject=new(){scene=new(){name="scene"}}});E(RoomStatus.Remaining,Area("inside"),"live positive outranks unique inventory");
  // A resource result is scoped to its actual owner, never a global prerequisite.
  Plugin.Areas["poem"].ResourceFiles["effect"]="hash";refs.LoreInventory.m_collectedLore.Add(new(){LoreEntryAssetReference=new(){AssetGUID=lore}});
  r=new();r.CompleteInventoryRestore(r.BeginInventoryRestore("Lore",refs.LoreInventory.Pointer,data.m_loreInventory.Pointer));E(RoomStatus.Complete,Area("poem"),"area resource initially verified");
  Plugin.ResourceStatus=f=>f=="effect"?null:true;r.ResourcesChanged(new[]{"effect"});E(RoomStatus.Original,Area("poem"),"pending scoped resource revokes only owner");E(RoomStatus.Complete,Area("unrelated"),"unrelated area retains tint while owner pending");
  Plugin.ResourceStatus=f=>f!="effect";r.ResourcesChanged(new[]{"effect"});E(RoomStatus.Original,Area("poem"),"scoped hash mismatch refuses owner");E(RoomStatus.Complete,Area("unrelated"),"unrelated area unaffected by local mismatch");
  Plugin.ResourceStatus=_=>true;r.ResourcesChanged(new[]{"effect"});E(RoomStatus.Complete,Area("poem"),"scoped resource recovery invalidates owner");
  // Inventory costs: actual production code, 64 valid rows, 10000 cached queries.
  refs.LoreInventory.m_collectedLore.Clear();for(int i=0;i<64;i++)refs.LoreInventory.m_collectedLore.Add(new(){LoreEntryAssetReference=new(){AssetGUID=i.ToString("x32")}});
  r.Invalidate();Area("unrelated");refs.LoreInventory.m_collectedLore.EntryReads=0;var clock=Stopwatch.StartNew();
  for(int i=0;i<10000;i++)r.OwnsAsset("Lore",lore);clock.Stop();
  E(64,refs.LoreInventory.m_collectedLore.EntryReads,"10000 queries enumerate once per unchanged snapshot");
  var cost=new{Queries=10000,InventoryRows=64,EntryReads=refs.LoreInventory.m_collectedLore.EntryReads,ElapsedMilliseconds=clock.Elapsed.TotalMilliseconds,ManagedSubstitutesOnly=true};Console.WriteLine("Runtime203 inventory cost: "+JsonSerializer.Serialize(cost));
  long revision=r.Revision;int reads=refs.LoreInventory.m_collectedLore.EntryReads;for(int i=0;i<20;i++){Time.unscaledTime+=10;r.Tick();}
  E(reads,refs.LoreInventory.m_collectedLore.EntryReads,"idle ticks do not poll inventory");E(revision,r.Revision,"idle does not rebuild snapshots");
  r.Invalidate();Area("unrelated");r.OwnsAsset("Lore",lore);E(reads+64,refs.LoreInventory.m_collectedLore.EntryReads,"native event causes one fresh inventory pass");
  refs.DataStore.Data=null;r.Invalidate();E(RoomStatus.Original,Area("unrelated"),"native datastore unavailable");refs.DataStore.Data=data;Area("unrelated");
  E<bool?>(null,r.OwnsAsset("Lore",lore),"same root restored after unavailable state needs fresh attestation");
  // Real decoder and existing bounded rereads observe world effect after notification.
  Plugin.Areas["poem"].Sources.Clear();Plugin.Areas["poem"].ResourceFiles.Clear();var objective=new ObjectiveSpec{Id="valve",Scene="scene",EvidenceVersion=1,Evidence=new(){"scoped terminal"},Strategy="Independent",Discovery=new(){Kind="IconDiscovered",Key="valve-icon"},Completion=new(){Kind="Record",Key="legacy",Type="Interactable/PersistentData",AllowInitialized=true},ScopedSuccess=new(){Version=1,Variable="flow",CommandKey="mini"},AreaRefs=new(){"poem"}};
  Plugin.Catalog.Objectives=new(){objective};Plugin.Objectives=new(){{objective.Id,objective}};Plugin.Catalog.AreaObjectiveRefs=new(){{"poem",new(){objective.Id}}};refs.MapDynamicData.m_mapIconStates["valve-icon"]=MapIconState.Discovered|MapIconState.Cleared;
  var mini=new InteractableMinigameCommand.PersistentData{m_minigameComplete=false};data.m_dataEntries.Add(new(){GUID="legacy",Data=new Interactable.PersistentData{m_isDone=false}});data.m_dataEntries.Add(new(){GUID="mini",Data=mini});var pv=new ProgressionVariable{Id="flow",Value=false};refs.DataStore.m_persistentBoolVariables.Add(pv);r=new();Time.unscaledTime=0;
  E(RoomStatus.Remaining,Area("poem"),"Cleared is not valve completion");mini.m_minigameComplete=true;r.ObjectivesChanged();E(RoomStatus.Original,Area("poem"),"minigame terminal before world effect remains uncertain");pv.Value=true;
  E(RoomStatus.Original,Area("poem"),"early cached notification cannot observe unwritten commit");Time.unscaledTime=.6f;r.Tick();E(RoomStatus.Complete,Area("poem"),"bounded settle observes committed variable");
  Plugin.IncludeSpecialExplorationObjectives.Value=false;r.ObjectiveConfigurationChanged();pv.Value=false;E(RoomStatus.Complete,Area("poem"),"configuration OFF does not evaluate valve");Plugin.IncludeSpecialExplorationObjectives.Value=true;r.ObjectiveConfigurationChanged();E(RoomStatus.Original,Area("poem"),"re-enabled detects completion contradiction");
 }
}
