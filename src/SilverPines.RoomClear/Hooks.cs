using System.Reflection;
using HarmonyLib;

namespace RoomClear;

internal static class Hooks
{
    private static MethodInfo Callback(string name)=>typeof(Hooks).GetMethod(name,BindingFlags.NonPublic|BindingFlags.Static)!;
    private static void Post(Harmony harmony,Type type,string name,Type[] args,string callback,bool required=false, [System.Runtime.CompilerServices.CallerLineNumber] int site=0)
    {
        try
        {
            var method=AccessTools.DeclaredMethod(type,name,args)??throw new MissingMethodException(type.Name,name);
            harmony.Patch(method,postfix:new HarmonyMethod(Callback(callback)));
        }
        catch(Exception ex) { if(required) throw; Plugin.Warn("hook",ex,site); }
    }
    internal static void Install(Harmony h)
    {
        foreach(var method in new[]{AccessTools.DeclaredMethod(typeof(PersistentDataStore),"PopulateFromLoadedPersistentData",new[]{typeof(PersistentData)}),AccessTools.DeclaredMethod(typeof(PersistentDataStore),"StartNewGame",new[]{typeof(NewGameStartConfiguration)}),AccessTools.DeclaredMethod(typeof(PersistentDataStore),"ClearDataStore",Type.EmptyTypes)})
            h.Patch(method??throw new MissingMethodException("Required ownership lifecycle entry"),prefix:new HarmonyMethod(Callback(nameof(SessionReplacing))));
        h.Patch(AccessTools.DeclaredMethod(typeof(LoreInventory),"ReadFromPersistentData",new[]{typeof(PersistentDataLoreInventory)})??throw new MissingMethodException("Lore restore"),prefix:new HarmonyMethod(Callback(nameof(LoreRestoring))));
        h.Patch(AccessTools.DeclaredMethod(typeof(PlayerMainInventory),"ReadFromPersistentData",new[]{typeof(PersistentDataMainInventory)})??throw new MissingMethodException("Artifact restore"),prefix:new HarmonyMethod(Callback(nameof(ArtifactsRestoring))));
        Post(h,typeof(MapArea3D),"Refresh",new[]{typeof(BaseMapAreaMetadata)},nameof(AreaRefreshed),true);
        Post(h,typeof(Map3D),"SetMapActive",new[]{typeof(bool)},nameof(MapActivated));
        Post(h,typeof(UIMap3DPanel),"PopulateMap",new[]{typeof(bool),typeof(bool)},nameof(MapPresented));
        Post(h,typeof(MapArea3D),"SetFloorMode",new[]{typeof(FloorMode)},nameof(AreaRefreshed));
        Post(h,typeof(MapDynamicData),"SetMapIconStateBit",new[]{typeof(string),typeof(MapIconState)},nameof(Changed));
        Post(h,typeof(MapDynamicData),"ClearMapIconStateBit",new[]{typeof(string),typeof(MapIconState)},nameof(Changed));
        Post(h,typeof(MapDynamicData),"AddCompletedItemID",new[]{typeof(string)},nameof(Changed));
        Post(h,typeof(ItemPickup),"set_ItemAmount",new[]{typeof(int)},nameof(ItemChanged));
        Post(h,typeof(ItemPickup),"PickupItem",Type.EmptyTypes,nameof(ItemChanged));
        Post(h,typeof(ItemPickup),"ReplaceItem",Type.EmptyTypes,nameof(ItemChanged));
        Post(h,typeof(ItemPickup),"ReceiveDataStoreEntry",new[]{typeof(PersistentDataObject)},nameof(ItemChanged));
        Post(h,typeof(ItemPickup),"SetEnabledIfNotPickedup",new[]{typeof(bool)},nameof(ItemChanged));
        Post(h,typeof(LorePickup),"PickupItem",Type.EmptyTypes,nameof(Changed));
        Post(h,typeof(LorePickup),"ReceiveDataStoreEntry",new[]{typeof(PersistentDataObject)},nameof(Changed));
        Post(h,typeof(LoreInventory),"ReadFromPersistentData",new[]{typeof(PersistentDataLoreInventory)},nameof(LoreRestored));
        Post(h,typeof(PlayerMainInventory),"ReadFromPersistentData",new[]{typeof(PersistentDataMainInventory)},nameof(ArtifactsRestored));
        Post(h,typeof(InteractableLootContainerCommand),"set_ItemAmount",new[]{typeof(int)},nameof(ContainerChanged));
        Post(h,typeof(InteractableLootContainerCommand),"GenerateLoot",Type.EmptyTypes,nameof(ContainerChanged));
        Post(h,typeof(InteractableLootContainerCommand),"ReceiveDataStoreEntry",new[]{typeof(PersistentDataObject)},nameof(ContainerChanged));
        // 27470357 Reset calls GenerateLoot. Keep both invalidations for independent entry points.
        Post(h,typeof(InteractableLootContainerCommand),"Reset",Type.EmptyTypes,nameof(ContainerChanged));
        Post(h,typeof(GameDifficultyManager),"OnDifficultyChanged",Type.EmptyTypes,nameof(ConditionsChanged));
        Post(h,typeof(DifficultyToggle),"ReceiveDataStoreEntry",new[]{typeof(PersistentDataObject)},nameof(Changed));
        Post(h,typeof(InteractablePickupMoneyCommand),"ReceiveDataStoreEntry",new[]{typeof(PersistentDataObject)},nameof(Changed));
        Post(h,typeof(InteractablePickupMoneyCommand),"set_ItemAmount",new[]{typeof(int)},nameof(Changed));
        Post(h,typeof(SimpleHealth),"SetHealth",new[]{typeof(int),typeof(bool)},nameof(ConditionsChanged));
        Post(h,typeof(SimpleHealth),"ReceiveDataStoreEntry",new[]{typeof(PersistentDataObject)},nameof(Changed));
        Post(h,typeof(ShootingRangeController),"GameOver",Type.EmptyTypes,nameof(ConditionsChanged));
        Post(h,typeof(ShootingRangeController),"ReceiveDataStoreEntry",new[]{typeof(PersistentDataObject)},nameof(Changed));
        Post(h,typeof(ProgressionVariableEvents),"OnValueChanged",new[]{typeof(bool)},nameof(ConditionsChanged));
        Post(h,typeof(ProgressionVariableEvents),"OnValueChanged",new[]{typeof(int)},nameof(ConditionsChanged));
        Post(h,typeof(PersistentDataStore),"PopulateFromLoadedPersistentData",new[]{typeof(PersistentData)},nameof(Loaded),true);
        Post(h,typeof(PersistentDataStore),"StartNewGame",new[]{typeof(NewGameStartConfiguration)},nameof(NewGameStarted),true);
        Post(h,typeof(PersistentDataStore),"ClearDataStore",Type.EmptyTypes,nameof(Loaded),true);
        Post(h,typeof(MapDynamicData),"Clear",Type.EmptyTypes,nameof(Loaded));
        Post(h,typeof(SaveDataManager),"ReloadState",new[]{typeof(bool)},nameof(Loaded),true);
        Post(h,typeof(LevelManager),"SetupLoadedScene",new[]{typeof(UnityEngine.SceneManagement.Scene),typeof(bool),typeof(LevelTransitionEventData),typeof(LevelTransition.ArrivalDirection),typeof(LevelTransition.ArrivalState)},nameof(SceneReady));
        Post(h,typeof(ProgressionVariable),"OnValueChanged",new[]{typeof(bool)},nameof(ConditionsChanged));
        Post(h,typeof(ProgressionVariableInt),"OnValueChanged",new[]{typeof(int)},nameof(ConditionsChanged));
        Post(h,typeof(CharacterStamina),"UpgradeMaxStamina",Type.EmptyTypes,nameof(CoffeeRewardChanged));
        Post(h,typeof(PersistentSceneTriggerEvents),"SetState",new[]{typeof(bool)},nameof(ConditionsChanged));
        Post(h,typeof(PersistentSceneTriggerEvents),"ReceiveDataStoreEntry",new[]{typeof(PersistentDataObject)},nameof(PermissionChanged));
        Post(h,typeof(LevelTransitionDoor),"UnlockDoor",Type.EmptyTypes,nameof(PermissionChanged));
        Post(h,typeof(LevelTransitionDoor),"FinishedInteract",Type.EmptyTypes,nameof(PermissionChanged));
        Post(h,typeof(LevelTransitionDoor),"ReceiveDataStoreEntry",new[]{typeof(PersistentDataObject)},nameof(PermissionChanged));
        Post(h,typeof(NewSideDoor),"UnlockDoor",new[]{typeof(bool)},nameof(SideDoorChanged));
        Post(h,typeof(NewSideDoor),"ReceiveDataStoreEntry",new[]{typeof(PersistentDataObject)},nameof(SideDoorChanged));
        Post(h,typeof(DynamicallySpawnedObject),"SpawnAsNewPersistentObject",new[]{typeof(UnityEngine.AddressableAssets.AssetReference),typeof(bool)},nameof(Changed));
        // No generic setters, short getters or compiler-generated MoveNext detours.
    }
    private static void AreaRefreshed(MapArea3D __instance) { Guard(()=>TintRenderer.Queue(__instance,true)); }
    private static void MapActivated(Map3D __instance,bool __0) { Guard(()=>{TintRenderer.Register(__instance,__0);if(__0)MapPresented();}); }
    private static void Changed() { if(Plugin.Ready) Plugin.Dirty(); }
    private static void Loaded() { Guard(Plugin.ResetState); }
    private static void SessionReplacing() { Guard(()=>{Plugin.State?.ForgetOwnership();Plugin.ResetState();}); }
    private static void NewGameStarted() { Guard(()=>{Plugin.ResetState();Plugin.State?.NewInventorySession();}); }
    private static void LoreRestoring(LoreInventory __instance,PersistentDataLoreInventory __0,out RuntimeState.InventoryRestore __state)
    {RuntimeState.InventoryRestore token=default;Guard(()=>token=Plugin.State?.BeginInventoryRestore("Lore",__instance.Pointer,__0?.Pointer??IntPtr.Zero)??default);__state=token;}
    private static void ArtifactsRestoring(PlayerMainInventory __instance,PersistentDataMainInventory __0,out RuntimeState.InventoryRestore __state)
    {RuntimeState.InventoryRestore token=default;Guard(()=>token=Plugin.State?.BeginInventoryRestore("Artifact",__instance.Pointer,__0?.Pointer??IntPtr.Zero)??default);__state=token;}
    private static void LoreRestored(RuntimeState.InventoryRestore __state) { Guard(()=>Plugin.State?.CompleteInventoryRestore(__state)); }
    private static void ArtifactsRestored(RuntimeState.InventoryRestore __state) { Guard(()=>Plugin.State?.CompleteInventoryRestore(__state)); }
    private static void ContainerChanged(InteractableLootContainerCommand __instance) { Guard(()=>{if(Plugin.State?.ObserveContainer204Change(__instance)!=true)Changed();}); }
    private static void ItemChanged(ItemPickup __instance) { Guard(()=>Plugin.State?.Observe(__instance)); }
    private static void SceneReady() { Guard(()=>Plugin.State?.ConditionsChanged()); }
    private static void ConditionsChanged() { Guard(()=>Plugin.State?.ConditionsChanged()); }
    private static void PermissionChanged() { Guard(()=>Plugin.State?.PermissionChanged()); }
    private static void SideDoorChanged(NewSideDoor __instance) { Guard(()=>{Plugin.State?.ObservePermissionEntry(__instance);Plugin.State?.PermissionChanged();}); }
    private static void CoffeeRewardChanged() { Guard(()=>Plugin.State?.CoffeeRewardChanged()); }
    private static void MapPresented() { Guard(()=>{Plugin.State?.RequestBinding(); Plugin.Dirty(); TintRenderer.MarkAllDirty();}); }
    private static void Guard(Action action)
    {
        if(!Plugin.Ready) return;
        try { action(); } catch(Exception ex) { Plugin.Warn("event-callback",ex); Plugin.State?.Invalidate(); }
    }
}
