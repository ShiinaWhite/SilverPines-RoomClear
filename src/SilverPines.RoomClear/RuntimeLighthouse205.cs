using Il2CppInterop.Runtime;
using UnityEngine;
using UnityEngine.SceneManagement;
using L = RoomClear.Lighthouse205Rules;
namespace RoomClear;

internal sealed partial class RuntimeState : ILighthouseEntrance205
{
    private ItemPickup? lighthouseHost;
    private bool lighthouseDuplicate;
    private int lighthouseHandle, lighthouseSceneCount, lighthouseSlot=-1, lighthouseInteraction=-1;
    private IntPtr lighthouseSession,lighthouseEntryList;
    private LighthouseSignal205? lighthouseLast;
    private static readonly string[] lighthouseAreas = {L.AreaId};

    private void ClearLighthouse205(bool preserve)
    {
        lighthouseLast=null;
        if(preserve && lighthouseSession!=IntPtr.Zero && lighthouseSession==GlobalReferences.Instance?.DataStore?.Data?.Pointer)return;
        lighthouseHost=null;lighthouseSession=lighthouseEntryList=IntPtr.Zero;lighthouseDuplicate=false;
        lighthouseHandle=0;lighthouseSceneCount=0;
    }
    // Called within the already existing scene root walk, before filtering inactive items.
    private void BindLighthouse205(ItemPickup item,Scene active)
    {
        try
        {
            if(item==null || (item.m_persistentData?.GUID!=L.Key &&
                item.gameObject.GetComponent<PersistentDataIdentifier>()?.m_guid!=L.Guid))return;
            if(lighthouseHost!=null){lighthouseDuplicate=true;return;}
            lighthouseHost=item;lighthouseHandle=active.handle;lighthouseSceneCount=SceneManager.sceneCount;
            lighthouseSession=GlobalReferences.Instance?.DataStore?.Data?.Pointer??IntPtr.Zero;
            lighthouseEntryList=GlobalReferences.Instance?.DataStore?.Data?.m_dataEntries?.Pointer??IntPtr.Zero;
            int hits=0;
            for(int i=0;i<lighthouseSceneCount;i++)
            {
                var s=SceneManager.GetSceneAt(i);
                if(!s.IsValid() || !s.isLoaded || s.name=="Nightmare_Apartment_Woods_Lighthouse")lighthouseDuplicate=true;
                if(s.name==L.Scene){hits++;if(s.handle!=active.handle)lighthouseDuplicate=true;}
            }
            if(hits!=1 || SceneManager.sceneCount!=lighthouseSceneCount)lighthouseDuplicate=true;
        }
        catch(Exception ex){Plugin.Warn("read-04",ex);lighthouseDuplicate=true;}
    }
    private bool CurrentLighthouseRecord205(string id,int slot,out PersistentDataObject? record)
    {
        record=null;
        var list=GlobalReferences.Instance?.DataStore?.Data?.m_dataEntries;
        if(list==null || slot<0 || slot>=entryCount || duplicateKeys.Contains(id) ||
           !entries.TryGetValue(id,out var cached) || cached==null)return false;
        record=list[slot];
        return record!=null && record.GUID==id && record.Pointer!=IntPtr.Zero && record.Pointer==cached.Pointer;
    }
    private LighthouseSignal205 InspectLighthouse205(PersistentDataObject saved,
        PersistentDataObject? operation, Interactable.PersistentData? state, bool depleted)
    {
        // Declining to remind (normal play) and rejecting a bad binding (Unknown)
        // are deliberately separate. Neither manufactures a pickup.
        var idle=depleted ? LighthouseSignal205.Depleted : LighthouseSignal205.Unproven;
        const LighthouseSignal205 invalid=LighthouseSignal205.Invalid;
        var active=SceneManager.GetActiveScene();
        if(!active.IsValid() || !active.isLoaded || lighthouseDuplicate || needsBinding)return invalid;
        var item=lighthouseHost;
        if(lighthouseSession==IntPtr.Zero)
        {
            if(item!=null)return invalid;
            // Cleared hosts need not survive the disable-self command.
            return active.name==L.Scene && !depleted ? invalid : idle;
        }
        if(lighthouseSession!=dataPointer || lighthouseEntryList==IntPtr.Zero || lighthouseEntryList!=entriesPointer ||
            SceneManager.sceneCount!=lighthouseSceneCount || active.name!=L.Scene || active.handle!=lighthouseHandle)return invalid;
        if(item==null)return depleted ? idle : invalid;
        var go=item.gameObject;
        if(go==null || go.Pointer==IntPtr.Zero || item.Pointer==IntPtr.Zero ||
            go.layer!=11 || go.scene.handle!=lighthouseHandle || go.scene.name!=L.Scene ||
            go.name!="Item_Injured_Bird" || go.GetComponent<PersistentDataIdentifier>()?.m_guid!=L.Guid ||
            go.GetComponent<ItemPickup>()?.Pointer!=item.Pointer || item.GetComponentInParent<DynamicallySpawnedObject>()!=null ||
            item.m_persistentData?.Pointer!=saved.Pointer || item.ItemAmount is <0 or >1 ||
            item.m_forcePickup || item.m_itemType?.AssetGUID!=L.Asset)return invalid;
        var host=go.GetComponent<Interactable>();var box=go.GetComponent<BoxCollider2D>();
        if(host==null || host.Pointer==IntPtr.Zero || host.gameObject.Pointer!=go.Pointer ||
            host.m_autoInteract || host.m_requiresItemForInteract!=null ||
            box==null || !box.isTrigger || box.gameObject.Pointer!=go.Pointer)return invalid;
        var commands=host.m_interactableCommands;
        if(commands==null || commands.Count!=2 ||
            commands[0]?.TryCast<InteractablePickupItemCommand>()?.m_itemPickup?.Pointer!=item.Pointer ||
            commands[1]?.TryCast<InteractableDisableSelfCommand>()==null)return invalid;
        if(operation==null || state==null || state.Pointer==IntPtr.Zero ||
            host.m_persistentDataObject?.Pointer!=operation.Pointer || host.m_persistentData?.Pointer!=state.Pointer)return invalid;
        if(!depleted && (host.m_isDone || host.m_interactionDone || item.ItemAmount!=1))return invalid;
        if(!go.activeInHierarchy || !item.enabled || !item.PickupAllowed || item.ItemAmount!=1 ||
            !host.enabled || host.m_isDone || host.m_interactionDone || !host.m_interactEnabled || !host.m_isVisible ||
            host.m_activeCommand!=null || !box.enabled || !state.m_interactEnabled || state.m_gameObjectDisabled ||
            state.m_isDone || state.m_maxReachedStep!=0 || LevelManager.LevelTransitionActive)return idle;

        // UI prompts may be hidden. Only a fresh, native character selection with
        // current physical contact can reactivate the ordinary lighthouse obligation.
        var anchors=GlobalReferences.Instance?.Anchors;
        var player=anchors?.Gameplay?.PlayerAnchor?.Item;var selected=anchors?.Generic?.NearbyInteractableAnchor;
        if(selected==null)return invalid;
        if(selected.Item==null || selected.Item.Pointer!=host.Pointer)return idle;
        if(player==null || !player.activeInHierarchy)return invalid;
        var actor=player.GetComponent<CharacterInteractor>();var input=player.GetComponent<CharacterInputPlayer>();
        if(actor==null || actor.BestInteractable?.Pointer!=host.Pointer ||
            actor.m_onNearbyInteractableAnchor?.Pointer!=selected.Pointer ||
            input==null || input.Pointer==IntPtr.Zero || actor.m_input?.Pointer!=input.Pointer)return invalid;
        if(!actor.enabled || !actor.InteractEnabled || actor.IsInteracting || actor.HasQueuedInteractable ||
            actor.ActiveInteractable!=null || !input.enabled || (int)input.InputOverride!=0 || input.IsMovingToInteract)return idle;
        var nearby=actor.m_nearbyInteracatables;
        if(nearby==null || nearby.Count<1 || nearby.Count>32)return invalid;
        int hits=0;
        for(int i=0;i<nearby.Count;i++)if(nearby[i]?.Pointer==host.Pointer)hits++;
        if(hits!=1)return invalid;
        if(!host.CanInteract(actor))return idle;
        var touch=player.transform.Find("AnimRoot/Interact")?.gameObject?.GetComponent<CapsuleCollider2D>();
        if(touch==null || !touch.isTrigger || touch.gameObject.layer!=11)return invalid;
        if(!touch.enabled || !touch.gameObject.activeInHierarchy || !box.IsTouching(touch))return idle;
        var overlap=box.Distance(touch);
        if(!overlap.isValid || !float.IsFinite(overlap.distance) ||
            SceneManager.GetActiveScene().handle!=lighthouseHandle)return invalid;
        if(!overlap.isOverlapped || overlap.distance>=0 || LevelManager.LevelTransitionActive)return idle;
        return depleted ? invalid : LighthouseSignal205.Selectable;
    }
    private LighthouseSignal205 AbsentLighthouse205()
    {
        const LighthouseSignal205 invalid=LighthouseSignal205.Invalid;
        if(lighthouseInteraction!=-1 || lighthouseHost!=null || lighthouseSession!=IntPtr.Zero || lighthouseDuplicate ||
            needsBinding || IsCompleted(L.Guid) || IsCleared(L.Icon) || LevelManager.LevelTransitionActive)return invalid;
        var active=SceneManager.GetActiveScene();int count=SceneManager.sceneCount;bool seen=false;
        if(!active.IsValid() || !active.isLoaded || count<=0)return invalid;
        for(int i=0;i<count;i++)
        {
            var scene=SceneManager.GetSceneAt(i);
            if(!scene.IsValid() || !scene.isLoaded || scene.name==L.Scene ||
               scene.name=="Nightmare_Apartment_Woods_Lighthouse")return invalid;
            if(scene.handle==active.handle)seen=true;
        }
        return seen && SceneManager.sceneCount==count && SceneManager.GetActiveScene().handle==active.handle
            ? LighthouseSignal205.VerifiedAbsent : invalid;
    }
    private LighthouseSignal205 SampleLighthouse205()
    {
        try
        {
            const LighthouseSignal205 invalid=LighthouseSignal205.Invalid;
            var current=GlobalReferences.Instance?.DataStore?.Data;
            if(dirty || !initialItemSnapshotComplete || current==null || current.Pointer==IntPtr.Zero || current.Pointer!=dataPointer ||
                entriesPointer==IntPtr.Zero || current.m_dataEntries?.Pointer!=entriesPointer || current.m_dataEntries?.Count!=entryCount ||
                !Plugin.ResourcePrerequisitesReady || !Plugin.Sources.TryGetValue(L.SourceId,out var source) ||
                !L.Matches(source) || !IsSourceEvidenceValid(L.SourceId))return invalid;
            if(lighthouseSlot<0)return AbsentLighthouse205();
            if(!CurrentLighthouseRecord205(L.Key,lighthouseSlot,out var saved) || saved==null)return invalid;
            bool depleted=false;
            if(saved.Data!=null)
            {
                var typed=saved.Data.TryCast<ItemPickup.PersistentData>();
                if(typed==null || typed.Pointer==IntPtr.Zero || typed.m_itemsRemaining is <0 or >1)return invalid;
                depleted=typed.m_itemsRemaining is 0;
            }
            if(!depleted && (IsCompleted(L.Guid) || IsCleared(L.Icon)))return invalid;
            PersistentDataObject? op=null;Interactable.PersistentData? state=null;
            if(lighthouseInteraction>=0)
            {
                if(!CurrentLighthouseRecord205(L.Interaction,lighthouseInteraction,out op) || op?.Data==null)return invalid;
                state=op.Data.TryCast<Interactable.PersistentData>();
                if(state==null || state.Pointer==IntPtr.Zero || state.m_maxReachedStep<0 ||
                   (!depleted && (state.m_gameObjectDisabled || state.m_isDone || state.m_maxReachedStep!=0)))return invalid;
            }
            return InspectLighthouse205(saved,op,state,depleted);
        }
        catch(Exception ex){Plugin.Warn("read-05",ex);return LighthouseSignal205.Invalid;}
    }
    public LighthouseSignal205 ReadLighthouse205()
    {
        var now=SampleLighthouse205();
        // Evaluation can precede a queued notification. Do not combine a fresh
        // observation with decoded values cached before the last interaction.
        values.Remove(L.Key);objectiveValues.Remove(L.Key);objectiveValues.Remove(L.Interaction);
        lighthouseLast??=now;
        return now;
    }
    private void WatchLighthouse205()
    {
        if(dirty || lighthouseSession==IntPtr.Zero || !lighthouseLast.HasValue)return;
        var now=SampleLighthouse205();
        if(now==lighthouseLast.Value)return;
        lighthouseLast=now;
        values.Remove(L.Key);objectiveValues.Remove(L.Key);objectiveValues.Remove(L.Interaction);
        results.Invalidate(lighthouseAreas);TintRenderer.MarkAreasDirty(lighthouseAreas);Revision++;
    }
}
