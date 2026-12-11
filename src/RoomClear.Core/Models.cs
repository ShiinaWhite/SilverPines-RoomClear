namespace RoomClear;

public enum RoomStatus { Original, Remaining, Complete }
public enum SourceStatus { Unknown, Remaining, Collected, Dormant }
public sealed class Catalog
{
    public int Format { get; set; }
    public Dictionary<int,int> DifficultyFlags { get; set; } = new();
    public string GameAssemblyHash { get; set; } = "";
    public string MetadataHash { get; set; } = "";
    public string AddressablesHash { get; set; } = "";
    public Dictionary<string, string> Files { get; set; } = new();
    public Dictionary<string, string> SharedFiles { get; set; } = new();
    public List<AreaSpec> Areas { get; set; } = new();
    public List<SourceSpec> Sources { get; set; } = new();
    public List<UnlockSpec> Unlocks { get; set; } = new();
    public Dictionary<string,List<string>> AreaUnlockRefs { get; set; } = new();
    public List<ObjectiveSpec> Objectives { get; set; } = new();
    public Dictionary<string,List<string>> AreaObjectiveRefs { get; set; } = new();
}
public sealed class AreaSpec
{
    public Dictionary<string,string> ResourceFiles { get; set; } = new();
    public string Id { get; set; } = "";
    public string Scene { get; set; } = "";
    public string Bundle { get; set; } = "";
    public List<string> Sources { get; set; } = new();
    public List<string> Blockers { get; set; } = new();
    public bool Audited { get; set; }
}
public sealed class GateSpec
{
    public bool ScopeComplete { get; set; }
    public int Comparison { get; set; }
    public int Threshold { get; set; }
    public string Kind { get; set; } = "";
    public List<string> Keys { get; set; } = new();
    public int Mask { get; set; }
    public bool Destructive { get; set; }
    public bool? TrueActive { get; set; }
    public bool? FalseActive { get; set; }
    public string Key { get; set; } = "";
    public bool Expected { get; set; }
    public bool Variable { get; set; }
}
public sealed class SourceSpec
{
    public int ReloadContainer204Version { get; set; }
    public InitialItemSpec? InitialItem { get; set; }
    public OwnedRewardSpec? OwnedReward { get; set; }
    public CoffeeCompletionSpec? Coffee { get; set; }
    public bool ShootableEntry { get; set; }
    public ObligationSpec? Obligation { get; set; }
    public string Ownership { get; set; } = "";
    public string Exclusion { get; set; } = "";
    public List<string> Audit { get; set; } = new();
    public List<string> RewardKeys { get; set; } = new();
    public AccessSpec? Access { get; set; }
    public string Name { get; set; } = "";
    public bool InitialPositive { get; set; }
    public bool UnwiredVisual { get; set; }
    public bool NoCollectibleDefinition { get; set; }
    public bool NativeExact { get; set; }
    public string StateStore { get; set; } = "";
    public bool AcquisitionVerified { get; set; }
    public bool InspectionProxy { get; set; }
    public bool InspectionAudited { get; set; }
    public bool IconCompletionTrusted { get; set; }
    public string Id { get; set; } = "";
    public string Scene { get; set; } = "";
    public string Kind { get; set; } = "";
    public List<string> Keys { get; set; } = new();
    public List<string> Icons { get; set; } = new();
    public string CompletionId { get; set; } = "";
    public List<GateSpec> Gates { get; set; } = new();
    public bool ActivationUnknown { get; set; }
    public bool Repeatable { get; set; }
    public bool GuaranteedLoot { get; set; }
    public bool RegionCertain { get; set; } = true;
    public bool NativeRemainder { get; set; }
    public LootSpec? Loot { get; set; }
    public List<string> ActivationReasons { get; set; } = new();
}
// Brewed is preparation; only the separately audited drinking interaction depletes the reward.
public sealed class CoffeeCompletionSpec
{
    public int Version { get; set; }
    public string BrewKey { get; set; } = "";
    public string CupKey { get; set; } = "";
}
public readonly record struct NativeCompletionState(string Type, bool? Value = null, int? Remaining = null, bool? Generated = null);
// Versioned offline evidence. Absent/older evidence is deliberately untrusted.
// Access describes how to obtain an applicable reward; false access is not dormancy.
public sealed class ObligationSpec
{
    public int Version { get; set; }
    public string OwnershipMethod { get; set; } = "Unknown";
    public bool OwnershipReliable { get; set; }
    public string Acquisition { get; set; } = "Unknown";
    public string RewardLifetime { get; set; } = "Unknown";
    public bool HostRepeatable { get; set; }
    public bool LifecycleCertain { get; set; }
    public bool InitialMoneyPositive { get; set; }
    public List<GateSpec> ApplicabilityGates { get; set; } = new();
    public List<GateSpec> AccessConditions { get; set; } = new();
    public List<string> Proof { get; set; } = new();
    public string StructureSignature { get; set; } = "";
    // Negative acquisition evidence depends on the audited caller scope, not just this prop.
    public Dictionary<string,string> ResourceFiles { get; set; } = new();
}
public sealed class AccessSpec
{
    public List<string> Keys { get; set; } = new();
    public List<int> Thresholds { get; set; } = new();
    public int ChildState { get; set; }
}
public sealed class LootSpec
{
    public bool Resolved { get; set; }
    public bool Forced { get; set; }
    public bool ForcedValid { get; set; }
    public int ForcedAmount { get; set; }
    public string Table { get; set; } = "";
    public bool EmptyExcludable { get; set; }
    public List<LootCandidate> Candidates { get; set; } = new();
}
public sealed class LootCandidate
{
    public float Weight { get; set; }
    public int Flags { get; set; }
    public int ScoreType { get; set; }
    public int RequiredLevel { get; set; }
    public int Type { get; set; }
    public bool ItemValid { get; set; }
    public bool Random { get; set; }
    public int Amount { get; set; }
    public int Min { get; set; }
    public int Max { get; set; }
}
public readonly record struct EntryState(int? Remaining = null, bool? Generated = null, bool? PickedUp = null, bool? Flag = null, bool Initialized = false, int? Health = null);
public interface IWorldState
{
    NativeContainer204 ReadContainer204() => new(ContainerQuality204.Unavailable);
    ContainerScene204 ReadContainerScene204() => ContainerScene204.Unknown;
    NativeInitialItem ReadInitialItem(string key) => new(InitialItemQuality.Unavailable);
    bool? OwnsAsset(string kind,string assetGuid) => null;
    // Offline/unloaded scenes use the audited reload policy. A loaded scene must
    // report its actual entry, including an unknown binding, instead of guessing
    // from a progression variable whose listener may have already run once.
    PermissionEntryStatus ReadPermissionEntry(string id) => PermissionEntryStatus.NotLoaded;
    NativeObjectiveState? ReadObjective(string key) => null;
    bool? ObjectiveVariable(string key) => Variable(key);
    bool ObjectiveVariableConflicting(string key) => false;
    NativeCompletionState? ReadCompletion(string key) => null;
    bool IsSourceEvidenceValid(string source) => true;
    PermissionState? ReadPermission(string key) => null;
    int? DifficultyFlags => null;
    int? GameUnlocks => null;
    // A missing score cannot be treated as a failed predicate.
    int? ResourceLevel(int type) => null;
    bool IsVisited(string area);
    EntryState? Read(string key);
    bool? Variable(string key);
    int? Integer(string key) => null;
    bool IsCleared(string icon);
    bool IsDiscovered(string icon);
    bool IsCompleted(string id);
    // Positive observations are restricted to catalogued, non-dynamic sources in a loaded scene.
    bool IsLiveRemaining(string source);
}
public sealed record RoomResult(RoomStatus Status, string Reason);
public sealed class OwnedRewardSpec
{
    public int Version {get;set;}
    public string Kind {get;set;}="";
    public string AssetGUID {get;set;}="";
}
