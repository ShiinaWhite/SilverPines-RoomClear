using RoomClear;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Text.Json;
internal static class Reload204Tests
{
 internal static void Run(Action<bool,string> check)
 {
  int count=0;var rows=new List<object>();
  void E<T>(T expected,T actual,string label){bool pass=EqualityComparer<T>.Default.Equals(expected,actual);rows.Add(new{label,expected,actual,pass});check(pass,"reload204 "+label);count++;}
  var spec=JsonSerializer.Deserialize<SourceSpec>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"source-203.json")))!;
  spec.ReloadContainer204Version=1;
  E(true,ReloadContainer204Rules.Contract(spec),"exact audited opt-in contract");
  Plugin.Catalog=new(){Sources=new(){spec}};Plugin.Sources=new(){{spec.Id,spec}};Plugin.Unlocks.Clear();Plugin.Objectives.Clear();Plugin.ResourceOK=_=>true;Plugin.ResourceStatus=null;Plugin.ResourcePrerequisitesReady=true;Plugin.Enabled.Value=true;
  Plugin.Areas=new(){{"a",new(){Id="a",Audited=true,Bundle="scene",Sources=new(){spec.Id}}}};
  GlobalReferences.Instance=new();GlobalReferences.Instance.MapDynamicData.m_mapAreaVisitedData["a"]=new(){m_hasVisited=true};
  var data=GlobalReferences.Instance.DataStore.Data!;data.Pointer=new(3040);
  var native=new InteractableLootContainerCommand.PersistentData{m_generatedLoot=false,m_loot=new(){m_amount=0}};
  var entry=new PersistentDataObject{GUID=RuntimeState.Container204Key,Data=native};
  var difficulty=new PersistentDataObject{GUID=spec.Obligation!.ApplicabilityGates[0].Keys[0],Data=new DifficultyToggle.PersistentData{m_shouldBeDestroyed=false}};
  data.m_dataEntries.Add(entry);data.m_dataEntries.Add(difficulty);data.m_boolVariables.Add(new(){GUID="PV_StormVOTriggered",Data=true});
  var scene=new Scene{name=RuntimeState.Container204Scene};var outside=new Scene{name="safe-outside"};
  SceneManager.Active=outside;SceneManager.Scenes=new(){{outside.name,outside}};
  var runtime=new RuntimeState();void Refresh(){Time.unscaledTime+=1;runtime.RequestBinding();runtime.Flush();}
  SourceStatus S()=>Evaluator.Source(spec,runtime);RoomStatus R()=>runtime.Evaluate(new(){MapAreaMetadata=new(){name="a"}}).Status;
  E(ContainerQuality204.Unavailable,runtime.ReadContainer204().Quality,"before initialized snapshot");Refresh();
  E(ContainerQuality204.ContainerData,runtime.ReadContainer204().Quality,"native typed placeholder");
  E(ContainerScene204.NotLoaded,runtime.ReadContainerScene204(),"complete stable absent scene inventory");
  E(SourceStatus.Remaining,S(),"storm true typed pending is finite re-entry Remaining");E(RoomStatus.Remaining,R(),"offscene pending visited area red");
  data.m_boolVariables[0].Data=false;Refresh();E(SourceStatus.Dormant,S(),"pre-storm Dormant");data.m_boolVariables[0].Data=true;Refresh();
  ((DifficultyToggle.PersistentData)difficulty.Data!).m_shouldBeDestroyed=true;Refresh();E(SourceStatus.Dormant,S(),"destructive difficulty Dormant");((DifficultyToggle.PersistentData)difficulty.Data!).m_shouldBeDestroyed=false;Refresh();
  data.m_dataEntries.Remove(difficulty);Refresh();E(SourceStatus.Unknown,S(),"missing difficulty not inferred");data.m_dataEntries.Add(difficulty);Refresh();
  data.m_boolVariables.Add(new(){GUID="PV_StormVOTriggered",Data=false});Refresh();E(SourceStatus.Unknown,S(),"conflicting story values");data.m_boolVariables.RemoveAt(1);Refresh();
  data.m_dataEntries.Add(new(){GUID=entry.GUID,Data=native});Refresh();E(ContainerQuality204.Conflict,runtime.ReadContainer204().Quality,"duplicate target key");E(SourceStatus.Unknown,S(),"duplicate target cannot reload-red");data.m_dataEntries.RemoveAt(2);Refresh();
  data.m_dataEntries.Remove(entry);Refresh();E(ContainerQuality204.Missing,runtime.ReadContainer204().Quality,"truly absent record");E(SourceStatus.Unknown,S(),"no generic missing record Remaining");data.m_dataEntries.Add(entry);Refresh();
  entry.Data=null;Refresh();E(ContainerQuality204.InitializedNull,runtime.ReadContainer204().Quality,"null initialization distinguished");E(SourceStatus.Unknown,S(),"null pending not fabricated");entry.Data=new ItemPickup.PersistentData();Refresh();E(ContainerQuality204.InvalidType,runtime.ReadContainer204().Quality,"wrong native type");E(SourceStatus.Unknown,S(),"wrong native type fails closed");entry.Data=native;Refresh();
  native.ThrowOnCast=true;E(ContainerQuality204.ReadFailure,runtime.ReadContainer204().Quality,"read failure distinct");E(SourceStatus.Unknown,S(),"read failure not missing");native.ThrowOnCast=false;
  native.m_loot.m_amount=1;E(SourceStatus.Unknown,S(),"ungenerated contradictory positive");native.m_loot.m_amount=-1;E(SourceStatus.Unknown,S(),"negative amount");native.m_loot.m_amount=0;
  native.m_loot.m_generateRandomAmount=true;E(SourceStatus.Unknown,S(),"random reward forbidden");native.m_loot.m_generateRandomAmount=false;
  native.m_generatedLoot=true;native.m_loot.m_amount=1;native.m_loot.m_lootItemType=1;native.m_loot.m_itemDefinition!.AssetGUID=ReloadContainer204Rules.Herb;Refresh();E(SourceStatus.Remaining,S(),"exact generated herb positive offscene");
  native.m_loot.m_itemDefinition.AssetGUID="wrong";E(SourceStatus.Unknown,S(),"wrong herb GUID");native.m_loot.m_itemDefinition.AssetGUID=ReloadContainer204Rules.Herb;
  native.m_loot.m_amount=2;E(SourceStatus.Unknown,S(),"quantity beyond audited finite one");native.m_loot.m_amount=0;Refresh();E(SourceStatus.Collected,S(),"typed exact depleted before scene validation");E(RoomStatus.Complete,R(),"depleted visited blue");
  SceneManager.Scenes[scene.name]=scene;scene.isLoaded=false;E(SourceStatus.Collected,S(),"reliable depletion survives loading ambiguity");scene.isLoaded=true;
  native.m_generatedLoot=false;native.m_loot.m_lootItemType=0;native.m_loot.m_itemDefinition.AssetGUID="";Refresh();E(ContainerScene204.Loaded,runtime.ReadContainerScene204(),"additive target loaded even inactive activeScene elsewhere");E(SourceStatus.Unknown,S(),"loaded but unbound never uses reload assumption");
  scene.isLoaded=false;E(ContainerScene204.Unknown,runtime.ReadContainerScene204(),"registered unloading scene not absence");E(SourceStatus.Unknown,S(),"unloading stays Unknown");scene.isLoaded=true;
  SceneManager.Scenes["duplicate"]=new(){name=scene.name};E(ContainerScene204.Unknown,runtime.ReadContainerScene204(),"same-name additive ambiguity");SceneManager.Scenes.Remove("duplicate");
  scene.valid=false;E(ContainerScene204.Unknown,runtime.ReadContainerScene204(),"invalid inventory scene");scene.valid=true;SceneManager.Scenes.Remove(scene.name);
  SceneManager.Active=scene;E(ContainerScene204.Unknown,runtime.ReadContainerScene204(),"active scene missing from inventory");SceneManager.Active=outside;
  outside.isLoaded=false;E(ContainerScene204.Unknown,runtime.ReadContainerScene204(),"active scene transitional");outside.isLoaded=true;
  SceneManager.ThrowInventory=true;E(ContainerScene204.Unknown,runtime.ReadContainerScene204(),"actual inventory read exception");E(SourceStatus.Unknown,S(),"inventory failure never inferred absent");SceneManager.ThrowInventory=false;
  SceneManager.Scenes["alias"]=outside;E(ContainerScene204.Unknown,runtime.ReadContainerScene204(),"duplicate native scene handle");SceneManager.Scenes.Remove("alias");
  var oldList=data.m_dataEntries;data.m_dataEntries=new();E(SourceStatus.Unknown,S(),"replaced data list invalidates old snapshot");data.m_dataEntries=oldList;
  data.m_dataEntries.Add(new(){GUID="other"});E(SourceStatus.Unknown,S(),"changed data count invalidates old snapshot");data.m_dataEntries.RemoveAt(2);Refresh();
  GlobalReferences.Instance.DataStore.Data=new(){Pointer=new(3041)};E(SourceStatus.Unknown,S(),"new save generation rejects old snapshot");GlobalReferences.Instance.DataStore.Data=data;runtime.Reset();E(SourceStatus.Unknown,S(),"explicit same-pointer reset requires new snapshot");Refresh();E(SourceStatus.Remaining,S(),"fresh epoch restores audited reload");
  Plugin.ResourceStatus=_=>false;runtime.ResourcesChanged(spec.Obligation.ResourceFiles.Keys,true);Refresh();E(SourceStatus.Unknown,S(),"resource mismatch rejected");Plugin.ResourceStatus=null;runtime.ResourcesChanged(spec.Obligation.ResourceFiles.Keys,true);Refresh();
  var oldAmount=spec.Loot!.Candidates[0].Amount;spec.Loot.Candidates[0].Amount=0;E(SourceStatus.Unknown,S(),"empty catalog reward rejected");spec.Loot.Candidates[0].Amount=oldAmount;
  spec.Obligation.LifecycleCertain=true;E(SourceStatus.Unknown,S(),"global lifecycle relaxation rejected");spec.Obligation.LifecycleCertain=false;
  spec.Id="other";E(SourceStatus.Unknown,S(),"opt-in cannot target another source");spec.Id=ReloadContainer204Rules.Id;
  spec.ReloadContainer204Version=2;E(SourceStatus.Unknown,S(),"unknown opt-in version rejected");spec.ReloadContainer204Version=1;
  // Test the real room-result cache path, not just direct Core calls.
  native.m_generatedLoot=false;native.m_loot.m_amount=0;native.m_loot.m_lootItemType=0;native.m_loot.m_itemDefinition!.AssetGUID="";
  SceneManager.Active=outside;SceneManager.Scenes=new(){{outside.name,outside}};Refresh();TintRenderer.HasVisibleViews=true;
  E(RoomStatus.Remaining,R(),"cache starts with offscene reload Remaining");
  SceneManager.Scenes[scene.name]=scene;scene.isLoaded=false;Time.unscaledTime+=1;runtime.Tick();E(RoomStatus.Original,R(),"cached red revoked during registered loading even no host");
  scene.isLoaded=true;Time.unscaledTime+=1;runtime.Tick();E(RoomStatus.Original,R(),"loaded no binding cannot reuse cached offscene red");
  SceneManager.Scenes.Remove(scene.name);Time.unscaledTime+=1;runtime.Tick();E(RoomStatus.Remaining,R(),"unloaded absent inventory reevaluates without a live host");
  native.m_generatedLoot=true;native.m_loot.m_lootItemType=1;native.m_loot.m_itemDefinition.AssetGUID=ReloadContainer204Rules.Herb;Time.unscaledTime+=1;runtime.Tick();E(RoomStatus.Complete,R(),"offscene native depletion invalidates cached pending red");
  native.m_generatedLoot=false;native.m_loot.m_lootItemType=0;native.m_loot.m_itemDefinition.AssetGUID="";
  SceneManager.Active=scene;SceneManager.Scenes=new(){{scene.name,scene}};
  var host=new Interactable{gameObject=new(){scene=scene}};var collider=new BoxCollider2D();
  host.gameObject.Components[typeof(Interactable)]=host;host.gameObject.Components[typeof(BoxCollider2D)]=collider;
  host.gameObject.Components[typeof(PersistentDataIdentifier)]=new PersistentDataIdentifier{m_guid="6dcfbdd2-baab-4880-9d12-971514941b78"};
  host.m_interactableCommands.Add(new InteractableLootContainerCommand{m_persistentDataObject=entry,m_persistentData=native});scene.Roots.Add(host.gameObject);Refresh();
  E(SourceStatus.Remaining,S(),"new opt-in loaded exact live binding Remaining");E(RoomStatus.Remaining,R(),"loaded active cached red");
  host.gameObject.activeInHierarchy=false;Time.unscaledTime+=1;runtime.Tick();E(RoomStatus.Original,R(),"loaded inactive listener cannot use reload-red");
  host.gameObject.activeInHierarchy=true;Refresh();native.m_generatedLoot=true;native.m_loot.m_lootItemType=1;native.m_loot.m_itemDefinition.AssetGUID=ReloadContainer204Rules.Herb;Time.unscaledTime+=1;runtime.Tick();E(RoomStatus.Complete,R(),"new opt-in loaded depletion defeats stale live and cache");
  SceneManager.Active=outside;SceneManager.Scenes=new(){{outside.name,outside}};Refresh();
  long rev=runtime.Revision;int reads=SceneManager.InventoryReads;var timer=System.Diagnostics.Stopwatch.StartNew();for(int i=0;i<1000;i++){Time.unscaledTime+=0.3f;runtime.Tick();}timer.Stop();
  E(rev,runtime.Revision,"1000 stable reload watches no snapshot rebuild");
  Console.WriteLine($"Reload204 stable 1000 scene+native watches: {timer.Elapsed.TotalMilliseconds:F3} ms; SceneCount={SceneManager.sceneCount}; inventoryReads={SceneManager.InventoryReads-reads}; RevisionUnchanged={rev==runtime.Revision} (managed substitutes only)");
  E(false,spec.Obligation.LifecycleCertain,"general lifecycle remains uncertain");
  File.WriteAllText(Path.Combine(AppContext.BaseDirectory,"reload204-results.json"),JsonSerializer.Serialize(new{count,compiledRuntimeState=true,managedNativeSubstitutes=true,gameExecuted=false,results=rows},new JsonSerializerOptions{WriteIndented=true}));
  Console.WriteLine($"Reload204 PASS {count} actual compiled RuntimeState checks; managed substitutes, not gameplay.");
 }
}
