using RoomClear;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Text.Json;
internal static class Container204Tests
{
 internal static void Run(Action<bool,string> check)
 {
  int count=0;var rows=new List<object>();
  void E<T>(T a,T b,string label){bool pass=EqualityComparer<T>.Default.Equals(a,b);rows.Add(new{label,expected=a,actual=b,pass});check(pass,"2.0.4 "+label);count++;}
  var spec=JsonSerializer.Deserialize<SourceSpec>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"source-203.json")))!;
  Plugin.Catalog=new(){Sources=new(){spec}};Plugin.Sources=new(){{spec.Id,spec}};Plugin.Unlocks.Clear();Plugin.Objectives.Clear();Plugin.ResourceOK=_=>true;Plugin.ResourceStatus=null;Plugin.ResourcePrerequisitesReady=true;Plugin.Enabled.Value=true;
  Plugin.Areas=new(){{"a",new(){Id="a",Audited=true,Bundle="scene",Sources=new(){spec.Id}}}};
  GlobalReferences.Instance=new();GlobalReferences.Instance.MapDynamicData.m_mapAreaVisitedData["a"]=new(){m_hasVisited=true};
  var data=GlobalReferences.Instance.DataStore.Data!;data.Pointer=new(2040);
  var native=new InteractableLootContainerCommand.PersistentData{m_generatedLoot=false,m_loot=new(){m_amount=0}};
  var entry=new PersistentDataObject{GUID=RuntimeState.Container204Key,Data=native};
  var difficulty=new PersistentDataObject{GUID=spec.Obligation!.ApplicabilityGates[0].Keys[0],Data=new DifficultyToggle.PersistentData{m_shouldBeDestroyed=false}};
  data.m_dataEntries.Add(entry);data.m_dataEntries.Add(difficulty);data.m_boolVariables.Add(new(){GUID="PV_StormVOTriggered",Data=true});
  var scene=new Scene{name=RuntimeState.Container204Scene};SceneManager.Active=scene;SceneManager.Scenes=new(){{scene.name,scene}};
  var host=new Interactable{gameObject=new(){scene=scene}};var collider=new BoxCollider2D();var pid=new PersistentDataIdentifier{m_guid="6dcfbdd2-baab-4880-9d12-971514941b78"};
  host.gameObject.Components[typeof(Interactable)]=host;host.gameObject.Components[typeof(PersistentDataIdentifier)]=pid;host.gameObject.Components[typeof(BoxCollider2D)]=collider;
  var cmd=new InteractableLootContainerCommand{m_persistentDataObject=entry,m_persistentData=native};host.m_interactableCommands.Add(cmd);scene.Roots.Add(host.gameObject);
  var runtime=new RuntimeState();void Refresh(){Time.unscaledTime+=1;runtime.RequestBinding();runtime.Flush();}
  bool L()=>runtime.IsLiveRemaining(spec.Id);SourceStatus S()=>Evaluator.Source(spec,runtime);RoomStatus R()=>runtime.Evaluate(new(){MapAreaMetadata=new(){name="a"}}).Status;
  E(false,L(),"no binding is not positive");E(false,runtime.ObserveContainer204Change(new(){m_persistentDataObject=new(){GUID="unrelated"}}),"unrelated container does not request world binding");E(true,runtime.ObserveContainer204Change(cmd),"only exact target command requests rebind");Refresh();E(true,L(),"first flush same-data binding survives snapshot reset");E(SourceStatus.Remaining,S(),"native managed container produces Remaining");E(RoomStatus.Remaining,R(),"visited audited room is RED");
  native.m_generatedLoot=true;native.m_loot.m_amount=1;native.m_loot.m_lootItemType=1;native.m_loot.m_itemDefinition!.AssetGUID="44cd5a7b4b540c54abe3616d360b1eaa";Refresh();E(true,L(),"generated positive remains positive");
  native.m_loot.m_itemDefinition!.AssetGUID="wrong";E(false,L(),"generated wrong resource identity");native.m_loot.m_itemDefinition.AssetGUID="44cd5a7b4b540c54abe3616d360b1eaa";
  native.m_loot.m_lootItemType=2;E(false,L(),"generated wrong reward type");native.m_loot.m_lootItemType=1;
  native.m_loot.m_amount=2;E(false,L(),"generated quantity exceeds audited single reward");native.m_loot.m_amount=1;
  native.m_loot.m_amount=0;E(false,L(),"actual depleted data defeats previously cached live without event");TintRenderer.HasVisibleViews=true;Time.unscaledTime+=1;runtime.Tick();E(RoomStatus.Complete,R(),"bounded visible-map watch clears stale red result after missed pickup event");Refresh();E(SourceStatus.Collected,S(),"pickup notification rereads depleted native entry");E(RoomStatus.Complete,R(),"depleted visited room is BLUE");
  native.m_generatedLoot=false;native.m_loot.m_lootItemType=0;native.m_loot.m_itemDefinition!.AssetGUID="";Refresh();scene.isLoaded=false;E(false,L(),"scene unload immediately revokes binding");Time.unscaledTime+=1;runtime.Tick();E(RoomStatus.Original,R(),"visible-map watch clears prior red on unload");Refresh();E(SourceStatus.Unknown,S(),"unloaded pending remains Unknown not global-red");E(RoomStatus.Original,R(),"unloaded unproven room remains Original");scene.isLoaded=true;Refresh();E(true,L(),"reload rebinds finite pending");
  host.gameObject.activeInHierarchy=false;E(false,L(),"inactive hierarchy");host.gameObject.activeInHierarchy=true;host.enabled=false;E(false,L(),"disabled host");host.enabled=true;collider.enabled=false;E(false,L(),"disabled collider");collider.enabled=true;host.m_interactEnabled=false;E(false,L(),"interaction disabled");host.m_interactEnabled=true;host.m_isDone=true;E(false,L(),"done host");host.m_isDone=false;
  host.gameObject.layer=0;E(false,L(),"wrong interaction layer");host.gameObject.layer=11;
  native.ThrowOnCast=true;E(false,L(),"native read exception fails closed");native.ThrowOnCast=false;
  pid.m_guid=RuntimeState.Container204Scene+":6dcfbdd2-baab-4880-9d12-971514941b78";E(false,L(),"synthetic prefixed PID rejected; resource PID is bare");pid.m_guid="wrong";E(false,L(),"current identity mismatch");pid.m_guid="6dcfbdd2-baab-4880-9d12-971514941b78";
  host.gameObject.scene=new(){name="other"};E(false,L(),"current scene mismatch");host.gameObject.scene=scene;
  cmd.m_persistentDataObject=new(){GUID=RuntimeState.Container204Key,Data=native};E(false,L(),"same-key different native object rejected");cmd.m_persistentDataObject=entry;
  cmd.m_persistentData=new();E(false,L(),"different typed command data identity rejected");cmd.m_persistentData=native;
  host.m_interactableCommands[0]=new NativeData();E(false,L(),"wrong managed command type");host.m_interactableCommands[0]=cmd;
  data.m_boolVariables[0].Data=false;Refresh();E(false,L(),"storm false rejects positive adapter");E(SourceStatus.Dormant,S(),"storm false preserves audited dormant");data.m_boolVariables[0].Data=true;
  data.m_boolVariables.Add(new(){GUID="PV_StormVOTriggered",Data=false});Refresh();E(false,L(),"conflicting story aliases");data.m_boolVariables.RemoveAt(1);
  ((DifficultyToggle.PersistentData)difficulty.Data!).m_shouldBeDestroyed=true;Refresh();E(false,L(),"difficulty destruction");((DifficultyToggle.PersistentData)difficulty.Data!).m_shouldBeDestroyed=false;
  data.m_dataEntries.Remove(difficulty);Refresh();E(false,L(),"missing difficulty proof");data.m_dataEntries.Add(difficulty);
  data.m_dataEntries.Add(new(){GUID=entry.GUID,Data=native});Refresh();E(false,L(),"duplicate native source keys");data.m_dataEntries.RemoveAt(2);Refresh();
  var second=new Interactable{gameObject=new(){scene=scene}};second.gameObject.Components[typeof(Interactable)]=second;second.gameObject.Components[typeof(PersistentDataIdentifier)]=pid;scene.Roots.Add(second.gameObject);Refresh();E(false,L(),"duplicate same identity instances reject");scene.Roots.RemoveAt(1);Refresh();E(true,L(),"unique instance after full rebind");
  entry.Data=null;Refresh();E(false,L(),"uninitialized null not a typed pending container");entry.Data=new ItemPickup.PersistentData{m_itemsRemaining=1};Refresh();E(false,L(),"wrong persistent type");entry.Data=native;
  native.m_loot.m_amount=-1;Refresh();E(false,L(),"negative native quantity");native.m_loot.m_amount=0;
  Plugin.ResourceStatus=_=>false;runtime.ResourcesChanged(spec.Obligation.ResourceFiles.Keys,true);Refresh();E(false,L(),"resource mismatch");Plugin.ResourceStatus=null;runtime.ResourcesChanged(spec.Obligation.ResourceFiles.Keys,true);Refresh();
  var oldList=data.m_dataEntries;data.m_dataEntries=new();E(false,L(),"list replacement rejects stale snapshot");data.m_dataEntries=oldList;
  data.m_dataEntries.Add(new(){GUID="new unrelated"});E(false,L(),"list structural change rejects stale snapshot");data.m_dataEntries.RemoveAt(2);Refresh();
  GlobalReferences.Instance.DataStore.Data=new(){Pointer=new(2041)};E(false,L(),"new save data pointer rejects old binding");runtime.Reset();E(false,L(),"explicit session reset clears binding");GlobalReferences.Instance.DataStore.Data=data;runtime.Reset();Refresh();E(true,L(),"fresh old-slot binding after reload");runtime.Reset();E(false,L(),"same-pointer reset also revokes previous epoch");Refresh();E(true,L(),"same-pointer reset requires new bind and snapshot");
  var old=spec.Loot!.Candidates[0].Amount;spec.Loot.Candidates[0].Amount=0;E(false,L(),"empty reward metadata cannot infer positive");spec.Loot.Candidates[0].Amount=old;
  SceneManager.Scenes["additive"]=new(){name=RuntimeState.Container204Scene};E(false,L(),"same-name additive scene added invalidates previous scene identity");Refresh();E(false,L(),"duplicate scene names refuse rebind");SceneManager.Scenes.Remove("additive");Refresh();E(true,L(),"unique scene handle restores bind");
  native.m_loot.m_amount=1;E(false,L(),"contradictory ungenerated positive amount rejected");native.m_loot.m_amount=0;Refresh();L();
  long stable=runtime.Revision;for(int i=0;i<1000;i++){Time.unscaledTime+=0.3f;runtime.Tick();}E(stable,runtime.Revision,"1000 visible stable watches cause no snapshot rebuild");
  E(false,spec.Obligation.LifecycleCertain,"candidate does not relax unknown lifetime");
  File.WriteAllText(Path.Combine(AppContext.BaseDirectory,"container204-results.json"),JsonSerializer.Serialize(new{count,compiledRuntimeState=true,managedNativeSubstitutes=true,gameExecuted=false,results=rows},new JsonSerializerOptions{WriteIndented=true}));
  Console.WriteLine($"Container204 PASS {count} actual RuntimeState checks; managed native substitutes, not Unity gameplay.");
 }
}
