using RoomClear;
using UnityEngine;
int count=0;void E<T>(T expected,T actual,string label){if(!EqualityComparer<T>.Default.Equals(expected,actual))throw new Exception(label+": "+actual);count++;}
var spec=new UnlockSpec{Id="u",EvidenceVersion=1,EntryVerified=true,OwnershipReliable=true,LifecycleCertain=true,EvidenceReferences=new(){"fixture"},AreaRefs=new(){"a","b"},States=new(){new(){Kind="SceneFlag",Keys=new(){"k"}}},ResourceFiles=new(){{"permission","hash"}}};
Plugin.Unlocks.Add("u",spec);Plugin.Catalog.Files=new(){{"scene","hash"},{"permission","hash"}};Plugin.Catalog.AreaUnlockRefs=new(){{"a",new(){"u"}},{"b",new(){"u"}}};
foreach(string id in new[]{"a","b"}){Plugin.Areas[id]=new(){Id=id,Audited=true,Bundle="scene"};GlobalReferences.Instance.MapDynamicData.m_mapAreaVisitedData[id]=new(){m_hasVisited=true};}
var flag=new PersistentSceneTriggerEvents.PersistentData{m_flagSet=false};GlobalReferences.Instance.DataStore.Data!.m_dataEntries.Add(new(){GUID="k",Data=flag});
var runtime=new RuntimeState();RoomStatus R(string id="a")=>runtime.Evaluate(new(){MapAreaMetadata=new(){name=id}}).Status;
E(RoomStatus.Remaining,R(),"real runtime typed flag false");E(RoomStatus.Remaining,R("b"),"both region refs pending");
runtime.PermissionChanged();E(RoomStatus.Remaining,R(),"notification before native write cannot commit completion");flag.m_flagSet=true;E(RoomStatus.Remaining,R(),"cached early snapshot demonstrates need for settle");Time.unscaledTime=0.6f;runtime.Tick();E(RoomStatus.Complete,R(),"deferred one-shot refresh observes late write");E(RoomStatus.Complete,R("b"),"shared references invalidate together");
flag.m_flagSet=false;runtime.RequestBinding();E(RoomStatus.Remaining,R(),"map presentation rechecks missed event");
GlobalReferences.Instance.DataStore.Data.m_dataEntries.Clear();runtime.Invalidate();E(RoomStatus.Original,R(),"no disk or invented initial state");Plugin.IncludePermanentAccessUnlocks.Value=false;runtime.Invalidate();E(RoomStatus.Complete,R(),"configuration false clears permission unknown");Plugin.IncludePermanentAccessUnlocks.Value=true;runtime.Invalidate();E(RoomStatus.Original,R(),"configuration re-enabled unknown");
GlobalReferences.Instance.MapDynamicData.m_mapAreaVisitedData["b"].m_hasVisited=false;E(RoomStatus.Original,R("b"),"unexplored shared reference untouched");
GlobalReferences.Instance.DataStore.Data=new(){Pointer=new(2),m_dataEntries=new(){new(){GUID="k",Data=new PersistentSceneTriggerEvents.PersistentData{m_flagSet=true}}}};runtime.Invalidate();E(RoomStatus.Complete,R(),"new datastore pointer reads new slot");
GlobalReferences.Instance.DataStore.Data=new(){Pointer=new(3),m_dataEntries=new(){new(){GUID="k",Data=new PersistentSceneTriggerEvents.PersistentData{m_flagSet=false}}}};runtime.Reset();E(RoomStatus.Remaining,R(),"death/load rollback resets completion");
spec.States[0].Kind="SideDoor";var side=new NewSideDoor.PersistentData{m_unlocked=true,m_doorState=0};GlobalReferences.Instance.DataStore.Data.m_dataEntries[0].Data=side;runtime.Invalidate();E(RoomStatus.Complete,R(),"actual adapter unlocked closed side door");side.m_unlocked=false;side.m_hasBeenDestroyed=true;runtime.PermissionChanged();E(RoomStatus.Complete,R(),"adapter destroyed side door");side.m_hasBeenDestroyed=false;side.m_doorState=2;runtime.PermissionChanged();E(RoomStatus.Remaining,R(),"visual open without permission remains pending");
spec.States[0].Kind="Door";spec.States[0].SharedVariable="shared";GlobalReferences.Instance.DataStore.Data.m_dataEntries[0].Data=new LevelTransitionDoor.PersistentData{m_unlocked=false};GlobalReferences.Instance.DataStore.m_persistentBoolVariables.Add(new(){Id="shared",Value=true});runtime.Invalidate();E(RoomStatus.Complete,R(),"adapter current shared variable overrides stale local false");GlobalReferences.Instance.DataStore.m_persistentBoolVariables[0].Value=false;runtime.PermissionChanged();E(RoomStatus.Remaining,R(),"shared variable reset rereads native formula");
spec.States[0].Kind="Barrier";spec.States[0].SharedVariable="";GlobalReferences.Instance.DataStore.Data.m_dataEntries[0].Data=new SimpleHealth.PersistentData{m_storedHealth=0};runtime.PermissionChanged();E(RoomStatus.Complete,R(),"actual health adapter");GlobalReferences.Instance.DataStore.Data.m_dataEntries[0].Data=new ItemPickup.PersistentData{m_itemsRemaining=0};runtime.PermissionChanged();E(RoomStatus.Original,R(),"type mismatch never borrows item completion");
GlobalReferences.Instance.DataStore.Data=null;runtime.Invalidate();E(RoomStatus.Original,R(),"cleared datastore drops all previous state");
GlobalReferences.Instance.DataStore.Data=new(){m_dataEntries=new(){new(){GUID="k",Data=new SimpleHealth.PersistentData{m_storedHealth=0}},new(){GUID="k",Data=new SimpleHealth.PersistentData{m_storedHealth=1}}}};runtime.Invalidate();E(RoomStatus.Original,R(),"duplicate native keys with contradictory permissions are unknown");
GlobalReferences.Instance.DataStore.Data=new(){m_dataEntries=new(){new(){GUID="k",Data=new SimpleHealth.PersistentData{m_storedHealth=1}}}};Plugin.ResourceOK=p=>!p.Contains("permission");runtime=new();E(RoomStatus.Original,R(),"permission bundle mismatch degrades safely");Plugin.IncludePermanentAccessUnlocks.Value=false;runtime.Invalidate();E(RoomStatus.Complete,R(),"off mode remains collection-only despite failed permission bundle");
// Format7 obligation owners are independent from the shared refresh scope.
Plugin.ResourceOK=_=>true;Plugin.IncludePermanentAccessUnlocks.Value=true;
spec.AreaRefs=new(){"a"};spec.RefreshAreaRefs=new(){"a","b"};spec.OperationEvidence="ConfirmedNormalOperation";
Plugin.Catalog.AreaUnlockRefs=new(){{"a",new(){"u"}}};GlobalReferences.Instance.MapDynamicData.m_mapAreaVisitedData["b"].m_hasVisited=true;
var barrierHealth=new SimpleHealth.PersistentData{m_storedHealth=18};GlobalReferences.Instance.DataStore.Data=new(){Pointer=new(7),m_dataEntries=new(){new(){GUID="k",Data=barrierHealth}}};runtime=new();
foreach(int stage in new[]{18,12,6}){barrierHealth.m_storedHealth=stage;runtime.PermissionChanged();E(RoomStatus.Remaining,R(),"actual health adapter partial stage "+stage);E(RoomStatus.Complete,R("b"),"refresh side has no obligation "+stage);}
Time.unscaledTime=1f;runtime.Tick();runtime.PermissionChanged();E(RoomStatus.Remaining,R(),"health notification before native final write");barrierHealth.m_storedHealth=0;E(RoomStatus.Remaining,R(),"health early cache before settle");Time.unscaledTime=2f;runtime.Tick();E(RoomStatus.Complete,R(),"health delayed final write rechecked");
barrierHealth.m_storedHealth=6;runtime.Reset();E(RoomStatus.Remaining,R(),"health rollback after death or load");barrierHealth.m_storedHealth=0;runtime.Reset();
var noEntry=new SourceSpec{Id="excluded",Kind="Item",Keys=new(){"item"},Obligation=new(){Version=1,Proof=new(){"closed caller scope"},Acquisition="AuditedNoEntry",RewardLifetime="Finite",LifecycleCertain=true,ResourceFiles=new(){{"caller","hash"}}}};
Plugin.Sources[noEntry.Id]=noEntry;Plugin.Areas["a"].Sources.Add(noEntry.Id);Plugin.Catalog.Files["caller"]="hash";Plugin.ResourceOK=p=>!p.Contains("caller");runtime=new();E(RoomStatus.Original,R(),"failed caller-scope resource revokes exclusion");Plugin.IncludePermanentAccessUnlocks.Value=false;runtime.Invalidate();E(RoomStatus.Original,R(),"collection-only still verifies exclusion evidence");
Plugin.ResourceOK=_=>true;Plugin.IncludePermanentAccessUnlocks.Value=true;runtime=new();E(RoomStatus.Complete,R(),"valid caller scope permits exclusion");GlobalReferences.Instance.DataStore.Data.m_dataEntries.Add(new(){GUID="item",Data=new ItemPickup.PersistentData{m_itemsRemaining=1}});runtime.Invalidate();E(RoomStatus.Original,R(),"native positive contradicts no-entry evidence");
// Compile and execute the real typed coffee adapter and bounded notification schedule.
Plugin.Sources.Clear();Plugin.Unlocks.Clear();Plugin.Areas["a"].Sources.Clear();Plugin.Catalog.AreaUnlockRefs.Clear();Plugin.ResourceOK=_=>true;
var coffee=new SourceSpec{Id="coffee",Kind="Upgrade",Keys=new(){"cup"},Coffee=new(){Version=1,BrewKey="brew",CupKey="cup"},Obligation=new(){Version=1,Proof=new(){"audited cup"},Acquisition="Collider2D",OwnershipReliable=true,RewardLifetime="Finite",LifecycleCertain=true}};
Plugin.Sources[coffee.Id]=coffee;Plugin.Areas["a"].Sources.Add(coffee.Id);
var brewed=new PersistentSceneTriggerEvents.PersistentData{m_flagSet=false};var consumed=new Interactable.PersistentData{m_isDone=false};
GlobalReferences.Instance.DataStore.Data=new(){Pointer=new(20),m_dataEntries=new(){new(){GUID="brew",Data=brewed}}};runtime=new();Time.unscaledTime=10;
E(RoomStatus.Remaining,R(),"native unbrewed upgrade");brewed.m_flagSet=true;runtime.Invalidate();E(RoomStatus.Original,R(),"brewed missing cup does not complete");
GlobalReferences.Instance.DataStore.Data.m_dataEntries.Add(new(){GUID="cup",Data=consumed});runtime.Invalidate();E(RoomStatus.Remaining,R(),"native typed cup pending");
runtime.CoffeeRewardChanged();E(RoomStatus.Remaining,R(),"upgrade notification before final cup write");Time.unscaledTime=10.4f;runtime.Tick();E(RoomStatus.Remaining,R(),"first bounded read still early");
consumed.m_isDone=true;E(RoomStatus.Remaining,R(),"no completion from global notification alone");Time.unscaledTime=11.1f;runtime.Tick();E(RoomStatus.Complete,R(),"second bounded read observes delayed native cup commit");
Time.unscaledTime=12.2f;runtime.Tick();long settledRevision=runtime.Revision;Time.unscaledTime=20;runtime.Tick();E(settledRevision,runtime.Revision,"bounded coffee retry terminates");
consumed.m_isDone=false;runtime.Reset();E(RoomStatus.Remaining,R(),"normal reload rolls coffee back to brewed unconsumed");runtime.CoffeeRewardChanged();Time.unscaledTime=20.4f;runtime.Tick();Time.unscaledTime=21.1f;runtime.Tick();consumed.m_isDone=true;Time.unscaledTime=22.2f;runtime.Tick();E(RoomStatus.Complete,R(),"third bounded read catches later commit");
consumed.m_isDone=false;runtime.Reset();E(RoomStatus.Remaining,R(),"slot reset clears completion cache");runtime.CoffeeRewardChanged();runtime.Reset();Time.unscaledTime=23;runtime.Tick();Time.unscaledTime=24;runtime.Tick();long resetRevision=runtime.Revision;Time.unscaledTime=30;runtime.Tick();E(resetRevision,runtime.Revision,"session reset cancels prior coffee retries");
GlobalReferences.Instance.DataStore.Data.m_dataEntries[1].Data=new ItemPickup.PersistentData{m_itemsRemaining=0};runtime.Invalidate();E(RoomStatus.Original,R(),"wrong cup native type not borrowed");
GlobalReferences.Instance.DataStore.Data.m_dataEntries[1].Data=null;runtime.Invalidate();E(RoomStatus.Original,R(),"initialized null cup not consumed");
GlobalReferences.Instance.DataStore.Data.m_dataEntries[1].Data=consumed;GlobalReferences.Instance.DataStore.Data.m_dataEntries.Add(new(){GUID="cup",Data=new Interactable.PersistentData{m_isDone=true}});runtime.Invalidate();E(RoomStatus.Original,R(),"conflicting native cup duplicates");
GlobalReferences.Instance.DataStore.Data.m_dataEntries.RemoveAt(2);consumed.m_isDone=true;brewed.m_flagSet=false;runtime.Invalidate();E(RoomStatus.Original,R(),"unbrewed and consumed contradiction");brewed.m_flagSet=true;runtime.RequestBinding();E(RoomStatus.Complete,R(),"map presentation reads final completion");
Plugin.IncludePermanentAccessUnlocks.Value=false;runtime.Invalidate();E(RoomStatus.Complete,R(),"coffee works with permission statistics off");Plugin.Enabled.Value=false;E(RoomStatus.Original,R(),"disabled plugin restores coffee area");Plugin.Enabled.Value=true;
// 1.8.0: AuditedNoEntry Item live-suppression, Lore/Money PickedUp contradiction guard, and Replenishable refill safety.
Plugin.Sources.Clear();Plugin.Areas["a"].Sources.Clear();Plugin.Catalog.AreaUnlockRefs.Clear();Plugin.ResourceOK=_=>true;Plugin.IncludePermanentAccessUnlocks.Value=true;
var physItem=new SourceSpec{Id="diner/1871/Item/-1",Scene="scene",Kind="Item",Keys=new(){"phys-item:ItemPickup"},AcquisitionVerified=false,Obligation=new(){Version=1,Proof=new(){"audited barrier"},Acquisition="AuditedNoEntry",RewardLifetime="Finite",LifecycleCertain=true,ResourceFiles=new(){{"scene","hash"}}}};
var bgLore=new SourceSpec{Id="road/4485/Lore/-1",Scene="scene",Kind="Lore",Keys=new(){"bg-lore:LorePickup"},AcquisitionVerified=false,Obligation=new(){Version=1,Proof=new(){"audited bg lore"},Acquisition="AuditedNoEntry",RewardLifetime="Finite",LifecycleCertain=true,ResourceFiles=new(){{"scene","hash"}}}};
var subMoney=new SourceSpec{Id="loomis/3238/Money/0",Scene="scene",Kind="Money",Keys=new(){"sub-money:InteractableCommand:0"},AcquisitionVerified=false,Obligation=new(){Version=1,Proof=new(){"audited subsurface"},Acquisition="AuditedNoEntry",RewardLifetime="Finite",LifecycleCertain=true,ResourceFiles=new(){{"scene","hash"}}}};
var refill=new SourceSpec{Id="alley/2673/Item/-1",Scene="scene",Kind="Item",Keys=new(){"refill:ItemPickup"},AcquisitionVerified=true,Obligation=new(){Version=1,Proof=new(){"audited refill"},Acquisition="Collider2D",RewardLifetime="Replenishable",LifecycleCertain=true,ResourceFiles=new(){{"scene","hash"}}}};
foreach(var s in new[]{physItem,bgLore,subMoney,refill}){Plugin.Sources[s.Id]=s;Plugin.Areas["a"].Sources.Add(s.Id);}
GlobalReferences.Instance.DataStore.Data=new(){Pointer=new(30),m_dataEntries=new(){
 new(){GUID="phys-item:ItemPickup",Data=null},
 new(){GUID="bg-lore:LorePickup",Data=null},
 new(){GUID="sub-money:InteractableCommand:0",Data=null},
 new(){GUID="refill:ItemPickup",Data=new ItemPickup.PersistentData{m_itemsRemaining=1}}
}};
runtime=new();
// Active scene ItemPickup for AuditedNoEntry must NOT enter live set in loaded Unity scene.
runtime.Observe(new ItemPickup{m_persistentData=new(){GUID="phys-item:ItemPickup"},ItemAmount=1,enabled=true,PickupAllowed=true});
E(RoomStatus.Complete,R(),"1.8 AuditedNoEntry active ItemPickup does not enter live; initialized null Lore/Money stay Dormant; Replenishable stays Dormant");
// Explicit LorePickup m_pickedUp==false contradicts AuditedNoEntry -> Original (Unknown).
GlobalReferences.Instance.DataStore.Data.m_dataEntries[1].Data=new LorePickup.PersistentData{m_pickedUp=false};runtime.Invalidate();
E(RoomStatus.Original,R(),"1.8 AuditedNoEntry Lore explicit PickedUp=false contradicts to Unknown");
GlobalReferences.Instance.DataStore.Data.m_dataEntries[1].Data=new LorePickup.PersistentData{m_pickedUp=true};runtime.Invalidate();
E(RoomStatus.Complete,R(),"1.8 AuditedNoEntry Lore explicit PickedUp=true returns to Blue");
// Explicit Money m_pickedUp==false contradicts AuditedNoEntry -> Original (Unknown).
GlobalReferences.Instance.DataStore.Data.m_dataEntries[2].Data=new InteractablePickupMoneyCommand.PersistentData{m_pickedUp=false};runtime.Invalidate();
E(RoomStatus.Original,R(),"1.8 AuditedNoEntry Money explicit PickedUp=false contradicts to Unknown");
GlobalReferences.Instance.DataStore.Data.m_dataEntries[2].Data=new InteractablePickupMoneyCommand.PersistentData{m_pickedUp=true};runtime.Invalidate();
E(RoomStatus.Complete,R(),"1.8 AuditedNoEntry Money explicit PickedUp=true returns to Blue");
// Explicit Item m_itemsRemaining>0 contradicts AuditedNoEntry -> Original (Unknown).
GlobalReferences.Instance.DataStore.Data.m_dataEntries[0].Data=new ItemPickup.PersistentData{m_itemsRemaining=1};runtime.Invalidate();
E(RoomStatus.Original,R(),"1.8 AuditedNoEntry Item explicit Remaining>0 contradicts to Unknown");
GlobalReferences.Instance.DataStore.Data.m_dataEntries[0].Data=null;runtime.Invalidate();
E(RoomStatus.Complete,R(),"1.8 AuditedNoEntry Item restored to null returns to Blue");
// Resource fingerprint mismatch revokes Replenishable/AuditedNoEntry certainty -> Original.
Plugin.ResourceOK=_=>false;runtime=new();
E(RoomStatus.Original,R(),"1.8 resource mismatch degrades AuditedNoEntry/Replenishable to Unknown");
Plugin.ResourceOK=_=>true;

// Format9: the production decoder, bounded event rereads, and session/config isolation.
Plugin.Sources.Clear();Plugin.Unlocks.Clear();Plugin.Catalog.AreaUnlockRefs.Clear();Plugin.IncludePermanentAccessUnlocks.Value=false;
Plugin.Areas["a"].Sources.Clear();Plugin.Areas["a"].Blockers.Clear();Plugin.Areas["b"].Sources.Clear();Plugin.Areas["b"].Blockers.Clear();
var objective=new ObjectiveSpec{Id="o",Scene="scene",Component=1,IconGUID="shared",SharedIcon=true,Strategy="Independent",EvidenceVersion=1,Evidence=new(){"native contract"},AreaRefs=new(){"a","b"},ResourceFiles=new(){{"objective","hash"}},Discovery=new(){Kind="Record",Key="seen",Type="PersistentSceneTriggerEvents/PersistentData",MissingIsFalse=true,AllowInitialized=true},Completion=new(){Kind="Variable",Key="done"}};
Plugin.Objectives["o"]=objective;Plugin.Catalog.AreaObjectiveRefs=new(){{"a",new(){"o"}},{"b",new(){"o"}}};Plugin.Catalog.Files["objective"]="hash";GlobalReferences.Instance.MapDynamicData.m_mapAreaVisitedData["b"].m_hasVisited=true;
GlobalReferences.Instance.DataStore=new(){Data=new(){Pointer=new(101),m_dataEntries=new(){new(){GUID="seen",Data=new PersistentSceneTriggerEvents.PersistentData{m_flagSet=true}}},m_boolVariables=new(){new(){GUID="done",Data=false}}}};
runtime=new();E(RoomStatus.Remaining,R(),"1.9 independent target pending");E(RoomStatus.Remaining,R("b"),"1.9 explicit multi-area reference");
GlobalReferences.Instance.MapDynamicData.m_mapIconStates["shared"]=MapIconState.Discovered|MapIconState.Cleared;runtime.ObjectivesChanged();E(RoomStatus.Remaining,R(),"1.9 shared clear cannot finish own objective");
GlobalReferences.Instance.DataStore.Data!.m_boolVariables[0].Data=true;runtime.Invalidate();E(RoomStatus.Complete,R(),"1.9 own variable true despite lingering native icon");
GlobalReferences.Instance.DataStore.Data.m_boolVariables[0].Data=false;runtime.ObjectivesChanged();E(RoomStatus.Remaining,R(),"1.9 event before late write snapshots false");
GlobalReferences.Instance.DataStore.Data.m_boolVariables[0].Data=true;E(RoomStatus.Remaining,R(),"1.9 cached early snapshot awaits bounded reread");
Time.unscaledTime+=0.6f;runtime.Tick();E(RoomStatus.Complete,R(),"1.9 first bounded reread sees native variable write");
Time.unscaledTime+=1f;runtime.Tick();long settled=runtime.Revision;Time.unscaledTime+=10f;runtime.Tick();E(settled,runtime.Revision,"1.9 bounded rereads terminate");
GlobalReferences.Instance.DataStore.Data.m_boolVariables.Clear();runtime.Invalidate();E(RoomStatus.Original,R(),"1.9 missing required variable");
Plugin.IncludeSpecialExplorationObjectives.Value=false;runtime.ObjectiveConfigurationChanged();E(RoomStatus.Complete,R(),"1.9 OFF removes special Unknown");
Plugin.IncludeSpecialExplorationObjectives.Value=true;runtime.ObjectiveConfigurationChanged();E(RoomStatus.Original,R(),"1.9 reenable reevaluates state");
GlobalReferences.Instance.DataStore.Data.m_boolVariables.Add(new(){GUID="done",Data=false});GlobalReferences.Instance.DataStore.Data.m_boolVariables.Add(new(){GUID="done",Data=true});runtime.Invalidate();E(RoomStatus.Original,R(),"1.9 duplicate bool conflict is Unknown");
GlobalReferences.Instance.DataStore.Data.m_boolVariables.RemoveAt(1);GlobalReferences.Instance.DataStore.m_persistentBoolVariables.Add(new(){Id="done",Value=true});runtime.Invalidate();E(RoomStatus.Complete,R(),"1.9 live bool overrides stale saved bool without false conflict");
GlobalReferences.Instance.DataStore.m_persistentBoolVariables.Add(new(){Id="done",Value=false});runtime.Invalidate();E(RoomStatus.Original,R(),"1.9 duplicate live bool conflict");GlobalReferences.Instance.DataStore.m_persistentBoolVariables.Clear();
GlobalReferences.Instance.DataStore.Data.m_dataEntries.Add(new(){GUID="seen",Data=new PersistentSceneTriggerEvents.PersistentData{m_flagSet=false}});runtime.Invalidate();E(RoomStatus.Original,R(),"1.9 duplicate typed discovery conflict");
GlobalReferences.Instance.DataStore.Data.m_dataEntries.RemoveAt(1);GlobalReferences.Instance.DataStore.Data.m_dataEntries[0].Data=new SimpleHealth.PersistentData{m_storedHealth=1};runtime.Invalidate();E(RoomStatus.Original,R(),"1.9 wrong discovery type");
GlobalReferences.Instance.DataStore.Data.m_dataEntries[0].Data=null;runtime.Invalidate();E(RoomStatus.Complete,R(),"1.9 audited null discovery means no engagement");
GlobalReferences.Instance.DataStore.Data.m_dataEntries[0].Data=new PersistentSceneTriggerEvents.PersistentData{m_flagSet=true};runtime.Invalidate();E(RoomStatus.Remaining,R(),"1.9 initialized target becomes remaining on actual engagement");
GlobalReferences.Instance.DataStore.Data.m_dataEntries.Add(new(){GUID="dialogue",Data=new InteractableDialogueCommand.PersistentData{m_dialogueIndex=2}});
GlobalReferences.Instance.DataStore.Data.m_dataEntries.Add(new(){GUID="mini",Data=new InteractableMinigameCommand.PersistentData{m_minigameComplete=true}});
GlobalReferences.Instance.DataStore.Data.m_dataEntries.Add(new(){GUID="apply",Data=new InteractableApplyItemCommand.PersistentData{m_itemApplied=false}});
GlobalReferences.Instance.DataStore.Data.m_dataEntries.Add(new(){GUID="interact",Data=new Interactable.PersistentData{m_isDone=false,m_maxReachedStep=3}});runtime.Invalidate();R();
E(2,runtime.ReadObjective("dialogue")!.Value.Number,"1.9 native dialogue index decoded");E(true,runtime.ReadObjective("mini")!.Value.Value,"1.9 native minigame completion decoded");E(false,runtime.ReadObjective("apply")!.Value.Value,"1.9 native apply item decoded");E(3,runtime.ReadObjective("interact")!.Value.Number,"1.9 native maximum execution step decoded");
GlobalReferences.Instance.DataStore.Data.m_dataEntries.Add(new(){GUID="interact",Data=new Interactable.PersistentData{m_isDone=false,m_maxReachedStep=4}});runtime.Invalidate();R();E("Conflict",runtime.ReadObjective("interact")!.Value.Type,"1.9 same done flag but different steps conflicts");
GlobalReferences.Instance.DataStore.Data=new(){Pointer=new(102),m_dataEntries=new(){new(){GUID="seen",Data=new PersistentSceneTriggerEvents.PersistentData{m_flagSet=true}}},m_boolVariables=new(){new(){GUID="done",Data=true}}};runtime.Invalidate();E(RoomStatus.Complete,R(),"1.9 slot completion read from new pointer");
GlobalReferences.Instance.DataStore.Data=new(){Pointer=new(103),m_dataEntries=new(){new(){GUID="seen",Data=new PersistentSceneTriggerEvents.PersistentData{m_flagSet=true}}},m_boolVariables=new(){new(){GUID="done",Data=false}}};runtime.Reset();E(RoomStatus.Remaining,R(),"1.9 rollback and cross-slot isolation");
GlobalReferences.Instance.MapDynamicData.m_mapAreaVisitedData["a"].m_hasVisited=false;E(RoomStatus.Original,R(),"1.9 unvisited target gated before color");GlobalReferences.Instance.MapDynamicData.m_mapAreaVisitedData["a"].m_hasVisited=true;
Plugin.ResourceOK=p=>!p.EndsWith("objective");runtime=new();E(RoomStatus.Original,R(),"1.9 objective fingerprint mismatch");Plugin.IncludeSpecialExplorationObjectives.Value=false;runtime.ObjectiveConfigurationChanged();E(RoomStatus.Complete,R(),"1.9 OFF bypasses objective fingerprint mismatch");Plugin.ResourceOK=_=>true;

Performance191Tests.Run((pass,label)=>E(true,pass,label));
DynamicEntryTests.Run((pass,label)=>E(true,pass,label));
Ownership203Tests.Run((pass,label)=>E(true,pass,label));
Container204Tests.Run((pass,label)=>E(true,pass,label));
InitialItem204Tests.Run((pass,label)=>E(true,pass,label));
Reload204Tests.Run((pass,label)=>E(true,pass,label));
Lighthouse205Tests.Run((pass,label)=>E(true,pass,label));
Update206Tests.Run((pass,label)=>E(true,pass,label));
Console.WriteLine($"PASS {count} checks linking production RuntimeState.cs; managed native substitutes only.");
