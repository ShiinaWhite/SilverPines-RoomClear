// Managed substitutes only. The production RuntimeState.cs is compiled without any
// game or interop assembly, so these tests cannot execute a native game initializer.
namespace Il2CppInterop.Runtime { }
namespace UnityEngine {
 public static class Time {public static float unscaledTime;}
 public class BoxCollider2D {public bool enabled=true,isTrigger=true,touching=true;public GameObject gameObject=new();public bool IsTouching(CapsuleCollider2D t)=>touching && t!=null;public DistanceResult distance=new();public DistanceResult Distance(CapsuleCollider2D c)=>distance;}
 public class DistanceResult {public bool isValid=true,isOverlapped=true;public float distance=-0.05f;}
 public class CapsuleCollider2D {public bool enabled=true,isTrigger=true;public GameObject gameObject=new();}
 public class Transform {public GameObject? gameObject;public Transform? touch;public Transform? Find(string path)=>path=="AnimRoot/Interact"?touch:null;}
 public class GameObject : NativeIdentity {public string name="";public Transform transform=new();public int layer=11;public Dictionary<Type,object> Components=new();public List<GameObject> Children=new();public bool activeInHierarchy=true;public SceneManagement.Scene scene=new();public T? GetComponent<T>() where T:class=>Components.TryGetValue(typeof(T),out var v)?v as T:null;public IEnumerable<T> GetComponentsInChildren<T>(bool all)=>Components.Values.OfType<T>().Concat(Children.SelectMany(c=>c.GetComponentsInChildren<T>(all)));}
}
namespace UnityEngine.SceneManagement {
 public class Scene {static int serial;public int handle=++serial;public string name="scene";public bool isLoaded=true;public bool valid=true;public List<UnityEngine.GameObject> Roots=new();public bool IsValid()=>valid;public IEnumerable<UnityEngine.GameObject> GetRootGameObjects()=>Roots;}
 public static class SceneManager {public static int sceneCount=>Scenes.Count;public static bool ThrowInventory;public static int InventoryReads;public static Scene GetSceneAt(int i){InventoryReads++;if(ThrowInventory)throw new InvalidOperationException("synthetic inventory failure");return Scenes.Values.ElementAt(i);}public static Scene Active=new();public static Dictionary<string,Scene> Scenes=new();public static Scene GetActiveScene()=>Active;public static Scene GetSceneByName(string name)=>Scenes.TryGetValue(name,out var s)?s:new(){valid=false,isLoaded=false};}
}
public class NativeData {static long serial;public IntPtr Pointer=new(++serial);public bool ThrowOnCast;public T? TryCast<T>() where T:class=>ThrowOnCast?throw new InvalidOperationException("synthetic read failure"):this as T;}
public class PersistentDataObject {static int serial;public IntPtr Pointer=new(++serial);public string GUID="";public NativeData? Data;}
public class LevelTransitionDoor {public class PersistentData:NativeData {public bool m_unlocked;}}
public class PersistentDataIdentifier {public string m_guid="";}
public class NewSideDoor {public bool enabled=true;public UnityEngine.GameObject gameObject=new();public T? GetComponent<T>() where T:class=>gameObject.GetComponent<T>();public class PersistentData:NativeData {public bool m_unlocked,m_hasBeenDestroyed;public int m_doorState;}}
public class PersistentSceneTriggerEvents {public class PersistentData:NativeData {public bool m_flagSet;}}
public class SimpleHealth {public class PersistentData:NativeData {public int m_storedHealth;}}
public class DifficultyToggle {public class PersistentData:NativeData {public bool m_shouldBeDestroyed;}}
public class InteractablePickupMoneyCommand {public class PersistentData:NativeData {public bool m_pickedUp;}}
public class ShootingRangeController {public class PersistentData:NativeData {public bool m_completed;}}
public class LorePickup {public class PersistentData:NativeData {public bool m_pickedUp;}}
public class ItemPickup : NativeIdentity {public bool m_forcePickup;public AssetReference? m_itemType;public DynamicallySpawnedObject? proxy;
 public class PersistentData:NativeData {public int m_itemsRemaining;}
 public PersistentDataObject? m_persistentData;public bool enabled=true,PickupAllowed=true;public int ItemAmount=1;public UnityEngine.GameObject gameObject=new();
 public T? GetComponentInParent<T>() where T:class=>proxy as T;public T? GetComponent<T>() where T:class=>null;
}
public class InteractableLootContainerCommand:NativeData { public PersistentDataObject? m_persistentDataObject; public PersistentData? m_persistentData;public class PersistentData:NativeData {public Loot m_loot=new();public bool m_generatedLoot;}public class Loot {public int m_amount,m_lootItemType;public bool m_generateRandomAmount;public AssetReference? m_itemDefinition=new();}}
public class InteractablePickupItemCommand:NativeData {public ItemPickup? m_itemPickup;}
public class InteractableDisableSelfCommand:NativeData {}
public class Interactable:NativeIdentity { public bool m_interactionDone,m_isVisible=true,m_autoInteract,allowed=true;public object? m_requiresItemForInteract,m_activeCommand;public PersistentDataObject? m_persistentDataObject;public PersistentData? m_persistentData;public bool CanInteract(CharacterInteractor c)=>allowed;public bool enabled=true,m_interactEnabled=true,m_isDone;public UnityEngine.GameObject gameObject=new();public List<NativeData> m_interactableCommands=new();public T? GetComponent<T>() where T:class=>gameObject.GetComponent<T>();public T? GetComponentInParent<T>() where T:class=>null; public class PersistentData:NativeData {public bool m_isDone,m_gameObjectDisabled,m_interactEnabled=true;public int m_maxReachedStep;} }
public class InteractableDialogueCommand {public class PersistentData:NativeData {public int m_dialogueIndex;}}
public class InteractableMinigameCommand {public class PersistentData:NativeData {public bool m_minigameComplete;}}
public class InteractableApplyItemCommand {public class PersistentData:NativeData {public bool m_itemApplied;}}
public class DynamicallySpawnedObject { }
public class Variable<T> {public string GUID="";public T Data=default!;}
public class ProgressionVariable {public string Id="";public bool Value;public string GetPersistentID()=>Id;}
public class ProgressionVariableInt {public string Id="";public int Value;public string GetPersistentID()=>Id;}
public class CountingList<T>:List<T> {static int serial;public IntPtr Pointer=new(++serial);public int EntryReads;public new T this[int i]{get{EntryReads++;return base[i];}set=>base[i]=value;}}
public class NativeIdentity {static int serial=10000;public IntPtr Pointer=new(++serial);}
public class AssetReference {public string AssetGUID="";}
public class CollectedLoreInstance {public AssetReference? LoreEntryAssetReference=new();}
public class ArtifactItemInstance {public AssetReference? m_itemDefinitionAssetReference=new();}
public class PersistentDataLoreInventory:NativeIdentity {public CountingList<CollectedLoreInstance>? m_lore=new();}
public class PersistentDataMainInventory:NativeIdentity {public CountingList<ArtifactItemInstance>? m_artifactItems=new();}
public class LoreInventory:NativeIdentity {public CountingList<CollectedLoreInstance>? m_collectedLore=new();}
public class PlayerMainInventory:NativeIdentity {public CountingList<ArtifactItemInstance>? ArtifactItems=new();}
public class SaveData {public IntPtr Pointer=new(1);public PersistentDataLoreInventory? m_loreInventory=new();public PersistentDataMainInventory? m_characterInventory=new();public int m_gameUnlocksEnabled;public CountingList<PersistentDataObject>m_dataEntries=new();public List<Variable<bool>>m_boolVariables=new();public List<Variable<int>>m_intVariables=new();}
public class Store {public SaveData? Data=new();public List<ProgressionVariable>m_persistentBoolVariables=new();public List<ProgressionVariableInt>m_persistentIntVariables=new();}
public static class LevelManager {public static bool LevelTransitionActive;}
public class CharacterInputPlayer:NativeIdentity {public bool enabled=true,IsMovingToInteract;public int InputOverride;}
public class CharacterInteractor {public bool enabled=true,InteractEnabled=true,IsInteracting,HasQueuedInteractable;public Interactable? ActiveInteractable,BestInteractable;public InteractableAnchor? m_onNearbyInteractableAnchor;public CharacterInputPlayer? m_input;public List<Interactable>? m_nearbyInteracatables=new();}
public class InteractableAnchor:NativeIdentity {public Interactable? Item;}
public class PlayerAnchor {public UnityEngine.GameObject? Item;}
public class Gameplay {public PlayerAnchor PlayerAnchor=new();}
public class Generic {public InteractableAnchor NearbyInteractableAnchor=new();}
public class AnchorSet {public Generic Generic=new();public Gameplay Gameplay=new();}
public class GlobalReferences {public AnchorSet Anchors=new();public static GlobalReferences Instance=new();public Store DataStore=new();public MapDynamicData MapDynamicData=new();public LoreInventory LoreInventory=new();public PlayerMainInventory MainInventory=new();}
public class GameDifficultyManager {public class Settings{public int Flags=141;}public static Settings CurrentDifficulty=new();}
[Flags]public enum MapIconState {Discovered=1,Cleared=16}
public class MapDynamicData {public class Visited {public bool m_hasVisited;}public Dictionary<string,Visited>m_mapAreaVisitedData=new();public Dictionary<string,MapIconState>m_mapIconStates=new();public bool ContainsId(string id)=>false;}
public class Metadata {public string name="a";}
public class MapArea3D {public Metadata MapAreaMetadata=new();}
namespace RoomClear {
 internal static class Plugin {
  internal class Setting<T>{public T Value=default!;}
  internal static Setting<bool>Enabled=new(){Value=true},IncludePermanentAccessUnlocks=new(){Value=true},IncludeSpecialExplorationObjectives=new(){Value=true},DebugLog=new(){Value=false};
  internal static bool ResourcePrerequisitesReady=true;
  internal static bool? ResourceVerified(string file)=>ResourceStatus!=null?ResourceStatus(file):ResourceOK(System.IO.Path.Combine(GameRoot,"Carpenter_Data","StreamingAssets","aa","StandaloneWindows64",file));
  internal static Func<string,bool?>? ResourceStatus;
  internal static Catalog Catalog=new();internal static Dictionary<string,AreaSpec>Areas=new();internal static Dictionary<string,SourceSpec>Sources=new();internal static Dictionary<string,UnlockSpec>Unlocks=new();internal static Dictionary<string,ObjectiveSpec>Objectives=new();internal static string GameRoot="/test";internal static Func<string,bool>ResourceOK=_=>true;
  internal class Log {public void LogInfo(string s){}}internal static Log Logger=new();internal static void Warn(string key,Exception e){}internal static bool HashMatches(string path,string hash){return ResourceOK(path);}
 }
 internal static class TintRenderer {public static bool HasVisibleViews;public static int Reapplies,DirtyRequests;public static void RestoreAll(bool forgetViews=true){}public static void Reapply(){Reapplies++;}public static void WatchVisited(){}public static void MarkAllDirty(){DirtyRequests++;}public static void MarkAreasDirty(IEnumerable<string> areas){DirtyRequests++;}}
}
