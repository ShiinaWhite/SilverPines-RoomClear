using Il2CppInterop.Runtime;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RoomClear;

internal sealed partial class RuntimeState : IWorldState
{
    private readonly Dictionary<string, PersistentDataObject> entries = new(StringComparer.Ordinal);
    private readonly Dictionary<string, EntryState?> values = new(StringComparer.Ordinal);
    private readonly Dictionary<string, PermissionState?> permissions = new(StringComparer.Ordinal);
    private readonly HashSet<string> permissionConflicts = new(StringComparer.Ordinal);
    private readonly HashSet<string> duplicateKeys=new(StringComparer.Ordinal);
    private readonly Dictionary<string,NativeCompletionState?> completions=new(StringComparer.Ordinal);
    private readonly Dictionary<string,NativeObjectiveState?> objectiveValues=new(StringComparer.Ordinal);
    private readonly HashSet<string> objectiveConflicts=new(StringComparer.Ordinal);
    private readonly HashSet<string> objectiveVariableConflicts=new(StringComparer.Ordinal);
    private int objectiveRechecks;
    private float objectiveRecheckAt;
    private readonly HashSet<string> completionConflicts=new(StringComparer.Ordinal);
    private int coffeeRechecks;
    private float coffeeRecheckAt;
    private readonly Dictionary<string, bool> variables = new(StringComparer.Ordinal);
    private readonly VisitedCache results = new();
    private readonly Dictionary<string,int> integers=new(StringComparer.Ordinal);
    private readonly HashSet<string> live = new(StringComparer.Ordinal);
    private readonly Dictionary<string, bool> verified = new(StringComparer.Ordinal);
    private readonly DependencyIndex dependencies;
    private readonly Func<UnlockSpec,bool> unlockEvidence;
    private readonly Func<ObjectiveSpec,bool> objectiveEvidence;
    private bool renderDirty=true,disabledRestored;
    private float nextSnapshotAttempt;
    private readonly Dictionary<string,List<SourceSpec>> byKey=new(StringComparer.Ordinal);
    private readonly HashSet<string> liveScenes=new(StringComparer.Ordinal);
    private readonly Dictionary<string,NewSideDoor> permissionEntries=new(StringComparer.Ordinal);
    private readonly Dictionary<string,string> permissionEntryScenes=new(StringComparer.Ordinal);
    private readonly HashSet<string> dynamicEntryScenes=new(StringComparer.Ordinal);
    private IntPtr permissionEntriesPointer;
    private IntPtr dataPointer;
    private IntPtr entriesPointer;
    private int entryCount;
    private MapDynamicData? mapData;
    private volatile bool dirty = true;
    private bool needsBinding = true;
    private float nextTick;
    private bool permissionRecheck;
    private float permissionRecheckAt;
    public int? DifficultyFlags { get; private set; }
    public int? GameUnlocks { get; private set; }
    internal long Revision { get; private set; }
    internal RuntimeState()
    {
        dependencies=new DependencyIndex(Plugin.Catalog);
        foreach(var source in Plugin.Sources.Values)if(source.InitialItem is {} initial)initialItemKeys.Add(initial.Key);
        unlockEvidence=u=>FilesVerified(u.ResourceFiles.Keys);
        objectiveEvidence=o=>FilesVerified(o.ResourceFiles.Keys);
        foreach(var spec in Plugin.Unlocks.Values)if(spec.DynamicEntry is { } entry)
        {permissionEntryScenes[entry.Key]=entry.Scene;dynamicEntryScenes.Add(entry.Scene);}
        foreach(var source in Plugin.Sources.Values.Where(s=>s.Kind=="Item" && s.Obligation?.RewardLifetime=="Finite" && s.Obligation?.Acquisition!="AuditedNoEntry" && !s.InspectionProxy && s.AcquisitionVerified))
        foreach(string key in source.Keys)
        {
            liveScenes.Add(source.Scene);
            if(!byKey.TryGetValue(key,out var list)) byKey[key]=list=new();
            list.Add(source);
        }
    }
    internal void Invalidate() { ownershipSnapshots.Clear(); dirty = true; renderDirty=true; nextSnapshotAttempt=0; }
    internal void ResourcesChanged(IEnumerable<string> files,bool globalPrerequisiteChanged=false)
    {
        var affected=new HashSet<string>(StringComparer.Ordinal);
        foreach(string file in files)
        {
            verified.Remove(file);
            if(dependencies.ResourceAreas.TryGetValue(file,out var areas))affected.UnionWith(areas);
        }
        if(globalPrerequisiteChanged){results.Clear();renderDirty=true;}
        else{results.Invalidate(affected);TintRenderer.MarkAreasDirty(affected);}
        Revision++;
        // Resource readiness changes do not rebuild native state snapshots.
    }
    internal void StateKeyChanged(string key)
    {
        if(InvalidateInitialItemKey(key))return;
        if(dirty || !dependencies.StateAreas.TryGetValue(key,out var areas)){Invalidate();return;}
        ownershipSnapshots.Clear();values.Remove(key);permissions.Remove(key);completions.Remove(key);objectiveValues.Remove(key);
        results.Invalidate(areas);Revision++;TintRenderer.MarkAreasDirty(areas);
    }
    internal void ObjectivesChanged()
    {
        Invalidate();
        if(!Plugin.IncludeSpecialExplorationObjectives.Value)return;
        // Native map/variable notifications may precede the final command-state write.
        // Coalesce each event burst into two bounded rereads, never a polling loop.
        objectiveRechecks=2;objectiveRecheckAt=Time.unscaledTime+0.35f;
    }
    internal void ObjectiveConfigurationChanged()
    {
        objectiveValues.Clear();objectiveConflicts.Clear();objectiveVariableConflicts.Clear();
        objectiveRechecks=0;objectiveRecheckAt=0;Invalidate();
    }
    internal void RequestBinding() { needsBinding = true; Invalidate(); }
    internal void CoffeeRewardChanged()
    {
        // This native notification precedes the final cup write. These three rereads are
        // event-triggered and bounded; map presentation and session reload also reread.
        Invalidate();coffeeRechecks=3;coffeeRecheckAt=Time.unscaledTime+0.35f;
    }
    internal void PermissionChanged()
    {
        ObjectivesChanged(); permissionRecheck=true; permissionRecheckAt=Time.unscaledTime+0.35f;
    }
    internal void Reset(bool preservePermissionEntries=false)
    {
        ResetContainerBindings(preservePermissionEntries);
        ClearLighthouse205(preservePermissionEntries);
        initialItemSnapshotComplete=false;
        if(!preservePermissionEntries){permissionEntries.Clear();permissionEntriesPointer=IntPtr.Zero;}
        objectiveValues.Clear();objectiveConflicts.Clear();objectiveVariableConflicts.Clear();objectiveRechecks=0;objectiveRecheckAt=0;
        completions.Clear();completionConflicts.Clear();coffeeRechecks=0;coffeeRecheckAt=0;
        entries.Clear(); values.Clear(); permissions.Clear(); permissionConflicts.Clear(); variables.Clear(); integers.Clear(); results.Clear(); live.Clear();
        duplicateKeys.Clear();ownershipSnapshots.Clear();
        permissionRecheck=false; permissionRecheckAt=0;
        mapData=null; dataPointer=IntPtr.Zero; entriesPointer=IntPtr.Zero;entryCount=0;DifficultyFlags=null; GameUnlocks=null; needsBinding=true; dirty=true; renderDirty=true; disabledRestored=false; nextSnapshotAttempt=0; Revision++;
    }
    internal void Tick(bool flush=true)
    {
        // Only timers and a visible-map visited-bit watch use the 0.25s cadence.
        // The watch protects Quick Map changes that have no persistent-state hook.
        if(Time.unscaledTime>=nextTick)
        {
            nextTick=Time.unscaledTime+0.25f;
            if(objectiveRechecks>0 && Time.unscaledTime>=objectiveRecheckAt)
            {objectiveRechecks--;objectiveRecheckAt=Time.unscaledTime+0.65f;Invalidate();}
            if(coffeeRechecks>0 && Time.unscaledTime>=coffeeRecheckAt)
            {coffeeRechecks--;coffeeRecheckAt=Time.unscaledTime+(coffeeRechecks==2?0.65f:1f);Invalidate();}
            if(permissionRecheck && Time.unscaledTime>=permissionRecheckAt){permissionRecheck=false;Invalidate();}
            if(Plugin.Enabled.Value && TintRenderer.HasVisibleViews){RefreshDifficulty();WatchContainer204();WatchLighthouse205();TintRenderer.WatchVisited();}
        }
        if(flush)Flush();
    }
    internal void Flush()
    {
        if(!Plugin.Enabled.Value)
        {
            if(!disabledRestored){TintRenderer.RestoreAll(false);disabledRestored=true;}
            return;
        }
        disabledRestored=false;
        if(dirty || needsBinding)
        {
            if(Time.unscaledTime<nextSnapshotAttempt)return;
            RefreshDifficulty();
            if(needsBinding)BindLoadedSources();
            if(dirty)RefreshSnapshot();
            if(dirty){nextSnapshotAttempt=Time.unscaledTime+0.25f;return;}
        }
        if(renderDirty){TintRenderer.MarkAllDirty();renderDirty=false;}
        TintRenderer.Reapply();
    }
    private void RefreshDifficulty()
    {
        int? flags=null,unlocks=null;
        try
        {
            // Read the real settings bit mask, not a shift of the difficulty enum.
            if(GlobalReferences.Instance?.DataStore?.Data!=null)
            {
                var settings=GameDifficultyManager.CurrentDifficulty;
                if(settings!=null) flags=(int)settings.Flags;
                unlocks=(int)GlobalReferences.Instance.DataStore.Data.m_gameUnlocksEnabled;
            }
        }
        catch(Exception ex) { Plugin.Warn("difficulty-read",ex); }
        if(flags!=DifficultyFlags || unlocks!=GameUnlocks) { DifficultyFlags=flags; GameUnlocks=unlocks; live.Clear(); needsBinding=true; Invalidate(); }
    }
    private void RefreshSnapshot()
    {
        initialItemSnapshotComplete=false;
        objectiveValues.Clear();objectiveConflicts.Clear();objectiveVariableConflicts.Clear();
        var refs=GlobalReferences.Instance;
        var store=refs?.DataStore;
        if (store?.Data==null || refs?.MapDynamicData==null) { ForgetOwnership();entries.Clear(); values.Clear(); permissions.Clear(); permissionConflicts.Clear(); completions.Clear();completionConflicts.Clear(); variables.Clear(); integers.Clear(); results.Clear(); mapData=null; return; }
        var data=store.Data;
        if (dataPointer!=data.Pointer)
        {
            // Session caches/timers must reset, but preserve values just read and
            // a binding already completed by this flush. Otherwise the next idle
            // tick immediately performs a redundant second snapshot.
            var flags=DifficultyFlags;var unlocks=GameUnlocks;bool binding=needsBinding;
            Reset(true);dataPointer=data.Pointer;DifficultyFlags=flags;GameUnlocks=unlocks;needsBinding=binding;
        }
        mapData=refs.MapDynamicData;
        entries.Clear(); values.Clear(); permissions.Clear(); permissionConflicts.Clear(); variables.Clear(); integers.Clear(); results.Clear();
        duplicateKeys.Clear();
        completions.Clear();completionConflicts.Clear();
        var list=data.m_dataEntries;
        entryCount=list?.Count??0;entriesPointer=list?.Pointer??IntPtr.Zero;
        bool itemEntriesWellFormed=list!=null;
        lighthouseSlot=lighthouseInteraction=-1; lighthouseLast=null;
        if (list!=null) for (int i=0;i<entryCount;i++)
        {
            var e=list[i];
            string key=e?.GUID??"";
            if(e==null || string.IsNullOrEmpty(key))itemEntriesWellFormed=false;
            if (e!=null && !string.IsNullOrEmpty(key))
            {
                if(entries.TryGetValue(key,out var previous) && DecodePermission(previous)!=DecodePermission(e)) permissionConflicts.Add(key);
                if(previous!=null)duplicateKeys.Add(key);
                if(previous!=null && DecodeCompletion(previous)!=DecodeCompletion(e)) completionConflicts.Add(key);
                if(previous!=null && DecodeObjective(previous)!=DecodeObjective(e)) objectiveConflicts.Add(key);
                entries[key]=e;
                if(key==Lighthouse205Rules.Key)lighthouseSlot=i;
                else if(key==Lighthouse205Rules.Interaction)lighthouseInteraction=i;
            }
        }
        var saved=data.m_boolVariables;
        if (saved!=null) for(int i=0;i<saved.Count;i++) { var b=saved[i]; if(b!=null) {if(variables.TryGetValue(b.GUID,out bool old) && old!=b.Data)objectiveVariableConflicts.Add(b.GUID);variables[b.GUID]=b.Data;} }
        var current=store.m_persistentBoolVariables;
        var currentSeen=new Dictionary<string,bool>(StringComparer.Ordinal);
        if (current!=null) for(int i=0;i<current.Count;i++) { var b=current[i]; if(b!=null) {string key=b.GetPersistentID();if(currentSeen.TryGetValue(key,out bool old) && old!=b.Value)objectiveVariableConflicts.Add(key);currentSeen[key]=b.Value;variables[key]=b.Value;} }
        var savedInts=data.m_intVariables;
        if(savedInts!=null) for(int i=0;i<savedInts.Count;i++) {var n=savedInts[i]; if(n!=null) integers[n.GUID]=n.Data;}
        var currentInts=store.m_persistentIntVariables;
        if(currentInts!=null) for(int i=0;i<currentInts.Count;i++) {var n=currentInts[i]; if(n!=null) integers[n.GetPersistentID()]=n.Value;}
        initialItemSnapshotComplete=itemEntriesWellFormed && data.Pointer==store.Data.Pointer && list!=null && list.Pointer==entriesPointer && list.Count==entryCount;
        dirty=false; renderDirty=true; Revision++;
    }
    internal RoomResult Evaluate(MapArea3D view)
    {
        if (!Plugin.Enabled.Value || !Plugin.ResourcePrerequisitesReady || view?.MapAreaMetadata==null) return new(RoomStatus.Original,"disabled/unbound");
        string id=view.MapAreaMetadata.name;
        if(dirty)
        {
            if(Time.unscaledTime<nextSnapshotAttempt)return new(RoomStatus.Original,"native state not ready");
            RefreshDifficulty();RefreshSnapshot();
            if(dirty){nextSnapshotAttempt=Time.unscaledTime+0.25f;return new(RoomStatus.Original,"native state not ready");}
        }
        if (!Plugin.Areas.TryGetValue(id,out var area)) return new(RoomStatus.Original,"unsupported area");
        if(id==Lighthouse205Rules.AreaId)WatchLighthouse205();
        bool visited=IsVisited(id);
        if(!results.TryGet(id,visited,out var result))
        {
            IEnumerable<string> references=Plugin.Catalog.AreaUnlockRefs.TryGetValue(id,out var refs)?refs:Array.Empty<string>();
            IEnumerable<string> objectiveReferences=Plugin.Catalog.AreaObjectiveRefs.TryGetValue(id,out var objectiveRefs)?objectiveRefs:Array.Empty<string>();
            result=ObjectiveEvaluator.Room(area,Plugin.Sources,Plugin.Unlocks,references,Plugin.Objectives,objectiveReferences,this,Plugin.IncludePermanentAccessUnlocks.Value,Plugin.IncludeSpecialExplorationObjectives.Value,unlockEvidence,objectiveEvidence);
            results.Set(id,visited,result);
            if(Plugin.DebugLog.Value)try { Plugin.Logger.LogInfo($"RoomClear debug: status={result.Status}; reason={result.Reason}; revision={Revision}"); } catch(Exception) { }
        }
        if(result.Status!=RoomStatus.Original && (!FileVerified(area.Bundle) || !FilesVerified(area.ResourceFiles.Keys))) return new(RoomStatus.Original,"resource changed");
        return result;
    }
    private bool FilesVerified(IEnumerable<string> files)
    {foreach(string file in files)if(!FileVerified(file))return false;return true;}
    private bool FileVerified(string file)
    {
        if(string.IsNullOrEmpty(file))return false;
        if(verified.TryGetValue(file,out bool cached))return cached;
        bool? status=Plugin.ResourceVerified(file);
        if(status.HasValue)verified[file]=status.Value;
        return status==true;
    }
    public bool IsVisited(string area)
    {
        var d=mapData?.m_mapAreaVisitedData;
        return d!=null && d.ContainsKey(area) && d[area].m_hasVisited;
    }
    public bool IsSourceEvidenceValid(string source)
    {
        return Plugin.Sources.TryGetValue(source,out var spec) &&
            (spec.Obligation==null || FilesVerified(spec.Obligation.ResourceFiles.Keys));
    }
    public EntryState? Read(string key)
    {
        if (values.TryGetValue(key,out var value)) return value;
        value=null;
        if(entries.TryGetValue(key,out var e) && e.Data==null) value=new EntryState(Initialized:true);
        else if(e?.Data!=null)
        {
            var d=e.Data;
            var item=d.TryCast<ItemPickup.PersistentData>();
            if(item!=null) value=new EntryState(Remaining:item.m_itemsRemaining);
            else
            {
                var container=d.TryCast<InteractableLootContainerCommand.PersistentData>();
                if(container!=null) value=new EntryState(Remaining:container.m_loot.m_amount,Generated:container.m_generatedLoot);
                else
                {
                    var lore=d.TryCast<LorePickup.PersistentData>();
                    if(lore!=null) value=new EntryState(PickedUp:lore.m_pickedUp);
                    else
                    {
                        var flag=d.TryCast<PersistentSceneTriggerEvents.PersistentData>();
                        if(flag!=null) value=new EntryState(Flag:flag.m_flagSet);
                        else
                        {
                            var difficulty=d.TryCast<DifficultyToggle.PersistentData>();
                            if(difficulty!=null) value=new EntryState(Flag:difficulty.m_shouldBeDestroyed);
                            else
                            {
                                var money=d.TryCast<InteractablePickupMoneyCommand.PersistentData>();
                                if(money!=null) value=new EntryState(PickedUp:money.m_pickedUp);
                                else
                                {
                                    var range=d.TryCast<ShootingRangeController.PersistentData>();
                                    if(range!=null) value=new EntryState(Flag:range.m_completed);
                                    else {var health=d.TryCast<SimpleHealth.PersistentData>(); if(health!=null) value=new EntryState(Health:health.m_storedHealth);}
                                }
                            }
                        }
                    }
                }
            }
        }
        values[key]=value; return value;
    }
    public PermissionState? ReadPermission(string key)
    {
        if(permissions.TryGetValue(key,out var cached)) return cached;
        PermissionState? value=permissionConflicts.Contains(key)?new("ConflictingNativeEntries"):entries.TryGetValue(key,out var entry)?DecodePermission(entry):null;
        permissions[key]=value;return value;
    }
    public PermissionEntryStatus ReadPermissionEntry(string id)
    {
        if(!Plugin.Unlocks.TryGetValue(id,out var spec) || spec.DynamicEntry is not { } entry)return PermissionEntryStatus.Unknown;
        try
        {
            var scene=SceneManager.GetSceneByName(entry.Scene);
            if(!scene.IsValid() || !scene.isLoaded)return PermissionEntryStatus.NotLoaded;
            var current=GlobalReferences.Instance?.DataStore?.Data;
            if(current==null || current.Pointer!=permissionEntriesPointer || !permissionEntries.TryGetValue(entry.Key,out var door) || door==null)
                return PermissionEntryStatus.Unknown;
            var identity=door.GetComponent<PersistentDataIdentifier>();
            var collider=door.GetComponent<BoxCollider2D>();
            if(identity==null || identity.m_guid+":NewSideDoor"!=entry.Key || collider==null || door.gameObject.scene.name!=entry.Scene)
                return PermissionEntryStatus.Unknown;
            return door.enabled && door.gameObject.activeInHierarchy && collider.enabled?PermissionEntryStatus.Active:PermissionEntryStatus.Inactive;
        }
        catch(Exception ex){Plugin.Warn("permission-entry",ex);return PermissionEntryStatus.Unknown;}
    }
    internal void ObservePermissionEntry(NewSideDoor door)
    {
        if(door==null)return;
        var identity=door.GetComponent<PersistentDataIdentifier>();
        var current=GlobalReferences.Instance?.DataStore?.Data;
        if(identity==null || current==null)return;
        string key=identity.m_guid+":NewSideDoor";
        if(!permissionEntryScenes.TryGetValue(key,out var scene) || scene!=door.gameObject.scene.name)return;
        if(permissionEntriesPointer!=current.Pointer){permissionEntries.Clear();permissionEntriesPointer=current.Pointer;}
        permissionEntries[key]=door;
        StateKeyChanged(key);
    }
    public NativeCompletionState? ReadCompletion(string key)
    {
        if(completions.TryGetValue(key,out var cached)) return cached;
        NativeCompletionState? value=completionConflicts.Contains(key)?new("Conflict"):entries.TryGetValue(key,out var e)?DecodeCompletion(e):null;
        completions[key]=value;return value;
    }
    private static NativeCompletionState DecodeCompletion(PersistentDataObject entry)
    {
        var data=entry.Data;
        if(data==null) return new("Null");
        var brew=data.TryCast<PersistentSceneTriggerEvents.PersistentData>();
        if(brew!=null) return new("PersistentSceneTriggerEvents/PersistentData",brew.m_flagSet);
        var cup=data.TryCast<Interactable.PersistentData>();
        if(cup!=null)return new("Interactable/PersistentData",cup.m_isDone);
        var loot=data.TryCast<InteractableLootContainerCommand.PersistentData>();
        return loot!=null?new("InteractableLootContainerCommand/PersistentData",Remaining:loot.m_loot.m_amount,Generated:loot.m_generatedLoot):new("Unexpected");
    }
    public NativeObjectiveState? ReadObjective(string key)
    {
        if(objectiveValues.TryGetValue(key,out var cached))return cached;
        NativeObjectiveState? value=objectiveConflicts.Contains(key)?new("Conflict"):entries.TryGetValue(key,out var e)?DecodeObjective(e):null;
        objectiveValues[key]=value;return value;
    }
    public bool? ObjectiveVariable(string key)=>objectiveVariableConflicts.Contains(key)?null:Variable(key);
    public bool ObjectiveVariableConflicting(string key)=>objectiveVariableConflicts.Contains(key);
    private static NativeObjectiveState DecodeObjective(PersistentDataObject entry)
    {
        var d=entry.Data;
        if(d==null)return new("Null");
        var flag=d.TryCast<PersistentSceneTriggerEvents.PersistentData>();if(flag!=null)return new("PersistentSceneTriggerEvents/PersistentData",flag.m_flagSet);
        var interact=d.TryCast<Interactable.PersistentData>();if(interact!=null)return new("Interactable/PersistentData",interact.m_isDone,interact.m_maxReachedStep);
        var dialogue=d.TryCast<InteractableDialogueCommand.PersistentData>();if(dialogue!=null)return new("InteractableDialogueCommand/PersistentData",Number:dialogue.m_dialogueIndex);
        var mini=d.TryCast<InteractableMinigameCommand.PersistentData>();if(mini!=null)return new("InteractableMinigameCommand/PersistentData",mini.m_minigameComplete);
        var apply=d.TryCast<InteractableApplyItemCommand.PersistentData>();if(apply!=null)return new("InteractableApplyItemCommand/PersistentData",apply.m_itemApplied);
        var item=d.TryCast<ItemPickup.PersistentData>();if(item!=null)return new("ItemPickup/PersistentData",Number:item.m_itemsRemaining);
        var door=d.TryCast<LevelTransitionDoor.PersistentData>();if(door!=null)return new("LevelTransitionDoor/PersistentData",door.m_unlocked);
        var side=d.TryCast<NewSideDoor.PersistentData>();if(side!=null)return new("NewSideDoor/PersistentData",side.m_unlocked,Secondary:side.m_hasBeenDestroyed);
        return new("Unexpected");
    }
    private static PermissionState DecodePermission(PersistentDataObject entry)
    {
            var data=entry.Data;
            if(data==null) return new PermissionState("Null");
            else
            {
                var door=data.TryCast<LevelTransitionDoor.PersistentData>();
                var side=data.TryCast<NewSideDoor.PersistentData>();
                var flag=data.TryCast<PersistentSceneTriggerEvents.PersistentData>();
                var health=data.TryCast<SimpleHealth.PersistentData>();
                return door!=null?new("LevelTransitionDoor/PersistentData",Unlocked:door.m_unlocked):
                    side!=null?new("NewSideDoor/PersistentData",Unlocked:side.m_unlocked,Destroyed:side.m_hasBeenDestroyed):
                    flag!=null?new("PersistentSceneTriggerEvents/PersistentData",Flag:flag.m_flagSet):
                    health!=null?new("SimpleHealth/PersistentData",Health:health.m_storedHealth):new("Unexpected");
            }
    }
    public int? Integer(string key)=>integers.TryGetValue(key,out int n)?n:null;
    public bool? Variable(string key) => variables.TryGetValue(key,out bool b) ? b : null;
    public bool IsCleared(string icon)
    {
        var states=mapData?.m_mapIconStates;
        return !string.IsNullOrEmpty(icon) && states!=null && states.ContainsKey(icon) && (states[icon]&MapIconState.Cleared)!=0;
    }
    public bool IsCompleted(string id) => !string.IsNullOrEmpty(id) && mapData!=null && mapData.ContainsId(id);
    public bool IsDiscovered(string icon)
    {
        var states=mapData?.m_mapIconStates;
        return !string.IsNullOrEmpty(icon) && states!=null && states.ContainsKey(icon) && (states[icon]&MapIconState.Discovered)!=0;
    }
    public bool IsLiveRemaining(string source) => source==Container204Id ? ContainerLiveRemaining204() :
        source==Lighthouse205Rules.SourceId ? ReadLighthouse205()==LighthouseSignal205.Selectable : live.Contains(source);

    internal void Observe(ItemPickup item)
    {
        if(item==null) return;
        if(item.m_persistentData?.GUID==Lighthouse205Rules.Key && item.gameObject.scene.name==Lighthouse205Rules.Scene)
        {
            if(lighthouseHost==null)RequestBinding();
            else if(item.Pointer!=lighthouseHost.Pointer)lighthouseDuplicate=true;
        }
        var entry=item.m_persistentData;
        if(entry!=null && byKey.TryGetValue(entry.GUID,out var specs))
        {
            string scene=item.gameObject.scene.name;
            bool remaining=item.enabled && item.gameObject.activeInHierarchy && item.PickupAllowed && item.ItemAmount>0 && item.GetComponentInParent<DynamicallySpawnedObject>()==null;
            foreach(var spec in specs)
                if(spec.Scene==scene && spec.Id!=Lighthouse205Rules.SourceId) { live.Remove(spec.Id); if(remaining && (!spec.UnwiredVisual || item.GetComponent<Interactable>()!=null)) live.Add(spec.Id); }
        }
        var currentData=GlobalReferences.Instance?.DataStore?.Data;
        if(entry!=null && !dirty && dataPointer==currentData?.Pointer && entriesPointer==currentData?.m_dataEntries?.Pointer && entryCount==currentData?.m_dataEntries?.Count && !duplicateKeys.Contains(entry.GUID) && entries.TryGetValue(entry.GUID,out var previousEntry) && previousEntry.Pointer==entry.Pointer && !permissionConflicts.Contains(entry.GUID) && !completionConflicts.Contains(entry.GUID) && !objectiveConflicts.Contains(entry.GUID))
        {entries[entry.GUID]=entry;StateKeyChanged(entry.GUID);}
        else Invalidate();
    }
    internal void ConditionsChanged() { live.Clear(); RequestBinding(); PermissionChanged(); }
    private void BindLoadedSources()
    {
        needsBinding=false;
        ClearLighthouse205(false);
        // Scene root traversal happens once after loads or source events, never in every Update.
        var active=SceneManager.GetActiveScene();
        if(!active.IsValid() || !active.isLoaded) return;
        string scene=active.name;
        live.RemoveWhere(id=>Plugin.Sources.TryGetValue(id,out var source) && source.Scene==scene);
        bool bindPermissions=dynamicEntryScenes.Contains(scene);
        BindContainer204(active);
        if(!liveScenes.Contains(scene) && !bindPermissions) return;
        foreach(var root in active.GetRootGameObjects())
        {
        // Reuse the existing load/event/map-presentation traversal, only in a
        // registered dynamic-entry scene. There is no added Update polling.
        if(bindPermissions)foreach(var door in root.GetComponentsInChildren<NewSideDoor>(true))ObservePermissionEntry(door);
        foreach(var item in root.GetComponentsInChildren<ItemPickup>(true))
        {
            if(scene==Lighthouse205Rules.Scene)BindLighthouse205(item,active);
            if(item==null || !item.enabled || !item.gameObject.activeInHierarchy || !item.PickupAllowed || item.ItemAmount<=0) continue;
            if(item.GetComponentInParent<DynamicallySpawnedObject>()!=null) continue;
            var entry=item.m_persistentData;
            if(entry==null) continue;
            if(byKey.TryGetValue(entry.GUID,out var specs))
                foreach(var s in specs) if(s.Scene==scene && s.Id!=Lighthouse205Rules.SourceId && (!s.UnwiredVisual || item.GetComponent<Interactable>()!=null)) live.Add(s.Id);
        }
        }
        Invalidate();
    }
}
