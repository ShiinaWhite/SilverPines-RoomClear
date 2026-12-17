using Il2CppInterop.Runtime;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace RoomClear;

// One audited finite managed-reference container; not a generic live bypass.
internal sealed partial class RuntimeState
{
    private NativeContainer204? container204LastRecord;
    private ContainerScene204? container204LastScene;
    public NativeContainer204 ReadContainer204()
    {
        var r=ReadContainerNative204();container204LastRecord ??=r;return r;
    }
    private NativeContainer204 ReadContainerNative204()
    {
        try
        {
            var data=GlobalReferences.Instance?.DataStore?.Data;var list=data?.m_dataEntries;
            if(dirty || !initialItemSnapshotComplete || data==null || data.Pointer!=dataPointer ||
               list==null || list.Pointer!=entriesPointer || list.Count!=entryCount)return new(ContainerQuality204.Unavailable);
            if(duplicateKeys.Contains(Container204Key))return new(ContainerQuality204.Conflict);
            if(!entries.TryGetValue(Container204Key,out var entry))return new(ContainerQuality204.Missing);
            if(entry==null || entry.GUID!=Container204Key)return new(ContainerQuality204.ReadFailure);
            if(entry.Data==null)return new(ContainerQuality204.InitializedNull);
            var d=entry.Data.TryCast<InteractableLootContainerCommand.PersistentData>();
            if(d==null)return new(ContainerQuality204.InvalidType);
            return new(ContainerQuality204.ContainerData,d.m_generatedLoot,d.m_loot.m_amount,
                (int)d.m_loot.m_lootItemType,d.m_loot.m_itemDefinition?.AssetGUID??"",d.m_loot.m_generateRandomAmount);
        }
        catch(System.Exception ex){Plugin.Warn("read-02",ex);return new(ContainerQuality204.ReadFailure);}
    }
    public ContainerScene204 ReadContainerScene204()
    {
        var s=ReadContainerSceneInventory204();container204LastScene ??=s;return s;
    }
    private ContainerScene204 ReadContainerSceneInventory204()
    {
        try
        {
            // Do not interpret an unloading/loading Scene or a failed inventory as absent.
            if(ReadContainer204().Quality!=ContainerQuality204.ContainerData)return ContainerScene204.Unknown;
            int count=SceneManager.sceneCount;if(count<=0)return ContainerScene204.Unknown;
            var active=SceneManager.GetActiveScene();
            if(!active.IsValid() || !active.isLoaded)return ContainerScene204.Unknown;
            int matches=0;bool activeSeen=false;var handles=new System.Collections.Generic.HashSet<int>();
            for(int i=0;i<count;i++)
            {
                var scene=SceneManager.GetSceneAt(i);
                if(!scene.IsValid() || !scene.isLoaded || !handles.Add(scene.handle))return ContainerScene204.Unknown;
                if(scene.handle==active.handle)activeSeen=true;
                if(scene.name==Container204Scene)matches++;
            }
            if(!activeSeen || SceneManager.sceneCount!=count || SceneManager.GetActiveScene().handle!=active.handle || matches>1)
                return ContainerScene204.Unknown;
            return matches==1?ContainerScene204.Loaded:ContainerScene204.NotLoaded;
        }
        catch(System.Exception ex){Plugin.Warn("read-03",ex);return ContainerScene204.Unknown;}
    }
    internal const string Container204Id="Downtown_Cable_Car_Station_Exterior/1016/Container/0";
    internal const string Container204Scene="Downtown_Cable_Car_Station_Exterior";
    internal const string Container204Key="Downtown_Cable_Car_Station_Exterior:6dcfbdd2-baab-4880-9d12-971514941b78:InteractableCommand:0";
    private Interactable? container204Host;
    private IntPtr container204Data;
    private bool container204Duplicate;
    private int container204SceneHandle,container204SceneCount;
    internal bool ObserveContainer204Change(InteractableLootContainerCommand command)
    {
        if(command?.m_persistentDataObject?.GUID!=Container204Key)return false;
        RequestBinding();return true;
    }
    private bool? container204LastLive;
    private void WatchContainer204()
    {
        if(dirty)return;
        if(Plugin.Sources.TryGetValue(Container204Id,out var spec) && spec.ReloadContainer204Version==1)
        {
            var record=ReadContainerNative204();var scene=ReadContainerSceneInventory204();
            bool changed=container204LastRecord.HasValue && container204LastRecord.Value!=record ||
                container204LastScene.HasValue && container204LastScene.Value!=scene;
            container204LastRecord=record;container204LastScene=scene;
            if(changed){Invalidate();return;}
        }
        if(container204Host==null)return;
        bool now=ContainerLiveRemaining204();
        if(container204LastLive.HasValue && container204LastLive.Value!=now)Invalidate();
        container204LastLive=now;
    }
    private void ResetContainerBindings(bool preserve)
    {
        var current=preserve ? GlobalReferences.Instance?.DataStore?.Data : null;
        // RefreshSnapshot's initial Reset(true) may follow a binding from the same flush.
        // Explicit session replacement always calls Reset(false), even if pointers are reused.
        if(preserve && current!=null && current.Pointer==container204Data)return;
        container204Host=null;container204Data=IntPtr.Zero;container204Duplicate=false;
        container204LastRecord=null;container204LastScene=null;container204LastLive=null;container204SceneHandle=0;container204SceneCount=-1;
    }
    private void BindContainer204(Scene scene)
    {
        container204Host=null;container204Data=IntPtr.Zero;container204Duplicate=false;
        container204LastRecord=null;container204LastScene=null;container204LastLive=null;container204SceneHandle=0;container204SceneCount=-1;
        var current=GlobalReferences.Instance?.DataStore?.Data;
        if(current==null || scene.name!=Container204Scene || !scene.IsValid() || !scene.isLoaded)return;
        int sameName=0;for(int i=0;i<SceneManager.sceneCount;i++){var candidate=SceneManager.GetSceneAt(i);if(candidate.IsValid() && candidate.isLoaded && candidate.name==Container204Scene)sameName++;}
        if(sameName!=1)return;
        container204SceneHandle=scene.handle;container204SceneCount=SceneManager.sceneCount;
        foreach(var root in scene.GetRootGameObjects())
        foreach(var host in root.GetComponentsInChildren<Interactable>(true))
        {
            if(host==null || host.gameObject.scene.name!=Container204Scene)continue;
            var identity=host.GetComponent<PersistentDataIdentifier>();
            if(identity==null || host.gameObject.scene.name+":"+identity.m_guid+":InteractableCommand:0"!=Container204Key)continue;
            if(container204Host!=null){container204Duplicate=true;continue;}
            container204Host=host;
        }
        container204Data=current.Pointer;
    }
    private bool ContainerLiveRemaining204()
    {
        try
        {
            var host=container204Host;
            var current=GlobalReferences.Instance?.DataStore?.Data;
            var scene=SceneManager.GetSceneByName(Container204Scene);
            if(host==null || container204Duplicate || current==null || current.Pointer!=container204Data ||
                scene.handle!=container204SceneHandle || host.gameObject.scene.handle!=container204SceneHandle || SceneManager.sceneCount!=container204SceneCount ||
                current.Pointer!=dataPointer || current.m_dataEntries?.Pointer!=entriesPointer || current.m_dataEntries?.Count!=entryCount || dirty || !scene.IsValid() || !scene.isLoaded)return false;
            if(!Plugin.ResourcePrerequisitesReady || !Plugin.Sources.TryGetValue(Container204Id,out var spec) ||
               !IsSourceEvidenceValid(spec.Id) || spec.Scene!=Container204Scene || spec.Kind!="Container" ||
               spec.Keys.Count!=1 || spec.Keys[0]!=Container204Key || spec.Obligation is not {} policy ||
               policy.RewardLifetime!="Finite" || policy.HostRepeatable || !policy.OwnershipReliable ||
               policy.OwnershipMethod!="BakedAOM" || policy.Acquisition!="Collider2D")return false;
            if(duplicateKeys.Contains(Container204Key) || !entries.TryGetValue(Container204Key,out var saved) ||
                saved.Data==null)return false;
            var identity=host.GetComponent<PersistentDataIdentifier>();
            var collider=host.GetComponent<BoxCollider2D>();
            if(identity==null || host.gameObject.scene.name+":"+identity.m_guid+":InteractableCommand:0"!=Container204Key ||
               host.gameObject.scene.name!=Container204Scene || !host.gameObject.activeInHierarchy ||
               host.gameObject.layer!=11 || !host.enabled || !host.m_interactEnabled || host.m_isDone || collider==null || !collider.enabled ||
               host.GetComponentInParent<DynamicallySpawnedObject>()!=null)return false;
            var commands=host.m_interactableCommands;
            if(commands==null || commands.Count<1)return false;
            var command=commands[0]?.TryCast<InteractableLootContainerCommand>();
            var native=saved.Data.TryCast<InteractableLootContainerCommand.PersistentData>();
            if(command==null || native==null || command.m_persistentDataObject==null || command.m_persistentData==null ||
               command.m_persistentDataObject.GUID!=Container204Key || command.m_persistentDataObject.Pointer!=saved.Pointer ||
               command.m_persistentData.Pointer!=native.Pointer)return false;
            // Actual current native depletion always defeats stale cached positive observation.
            if(native.m_loot.m_amount<0 || native.m_generatedLoot && native.m_loot.m_amount==0)return false;
            foreach(var gate in policy.ApplicabilityGates)
            {
                if(gate.Keys.Append(gate.Key).Any(objectiveVariableConflicts.Contains) || gate.Keys.Append(gate.Key).Any(duplicateKeys.Contains))return false;
                var value=GateRules.Value(gate,this);
                if(!value.HasValue || value.Value!=gate.Expected)return false;
            }
            if(native.m_generatedLoot)
            {
                bool generatedPositive=native.m_loot.m_amount==1 && (int)native.m_loot.m_lootItemType==1 &&
                    native.m_loot.m_itemDefinition?.AssetGUID=="44cd5a7b4b540c54abe3616d360b1eaa" && !native.m_loot.m_generateRandomAmount;
                container204LastLive ??=generatedPositive;return generatedPositive;
            }
            // The audited table has one guaranteed positive finite reward, never random/empty.
            if(native.m_loot.m_amount!=0 || (int)native.m_loot.m_lootItemType!=0 || !string.IsNullOrEmpty(native.m_loot.m_itemDefinition?.AssetGUID) || native.m_loot.m_generateRandomAmount)return false;
            var loot=spec.Loot;
            if(loot==null || !loot.Resolved || loot.Forced || loot.Table!="LootTable_ContainerHerbGreen" || loot.Candidates.Count!=1)return false;
            var row=loot.Candidates[0];
            bool positive=row.Weight==1 && row.Flags==0 && row.ScoreType==0 && row.Type==1 && row.ItemValid && !row.Random && row.Amount==1;
            container204LastLive ??=positive;return positive;
        }
        catch(Exception ex){Plugin.Warn("container204-live",ex);return false;}
    }
}
