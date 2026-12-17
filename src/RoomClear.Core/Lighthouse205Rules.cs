namespace RoomClear;

// This is independent of IsLiveRemaining, which only attests amount/activation.
// Runtime signals refer to the current snapshot; no third-party save-file flags.
public enum LighthouseSignal205 { Unproven, Selectable, Depleted, Invalid, VerifiedAbsent }
public interface ILighthouseEntrance205 { LighthouseSignal205 ReadLighthouse205(); }

public static class Lighthouse205Rules
{
    public const string SourceId="Church_Woods_Lighthouse/3252/Item/-1";
    public const string AreaId="MA_Church_Woods_Lighthouse_Part_3_Path";
    public const string Scene="Church_Woods_Lighthouse";
    public const string Guid="40546a4c-f56e-4876-a985-4ba2ffb40435";
    public const string Key=Guid+":ItemPickup";
    public const string Interaction=Guid+":Interactable";
    public const string Icon="5ad117ff-b092-4cae-a386-8cb594024068";
    public const string Asset="ed9f18af137117e48bd0bea7b3a749a5";
    private const string Bundle="scenes-levels_scenes_assets_scenes_levels_church_church_woods_lighthouse.unity.bundle";

    public static bool Matches(SourceSpec s) =>
        s.Id==SourceId && s.Scene==Scene && s.Kind=="Item" && s.Name=="Item_Injured_Bird" &&
        s.Keys.Count==1 && s.Keys[0]==Key && s.CompletionId==Guid && s.Icons.Count==1 && s.Icons[0]==Icon &&
        s.StateStore=="CAB-fbd4fc42781a92691bc3e24ab539fc3c:1684507555500786701" &&
        s.NativeRemainder && s.IconCompletionTrusted && !s.InspectionAudited && !s.GuaranteedLoot &&
        !s.RegionCertain && s.ActivationReasons.Count==0 && s.Audit.Count==0 && s.Loot==null &&
        s.NativeExact && s.InitialPositive && s.AcquisitionVerified && !s.ActivationUnknown && !s.Repeatable &&
        s.Gates.Count==0 && s.RewardKeys.Count==0 && s.ReloadContainer204Version==0 &&
        !s.ShootableEntry && !s.InspectionProxy && !s.UnwiredVisual && !s.NoCollectibleDefinition &&
        s.InitialItem==null && s.Coffee==null && s.OwnedReward==null && s.Access==null &&
        s.Exclusion=="" && s.Ownership=="NearestFallback" &&
        s.Obligation is { Version:1, OwnershipMethod:"AuditedNativeFallback", OwnershipReliable:true,
            Acquisition:"Collider2D", RewardLifetime:"Finite", HostRepeatable:false, LifecycleCertain:true,
            ApplicabilityGates.Count:0, AccessConditions.Count:0, InitialMoneyPositive:false, Proof.Count:4,
            StructureSignature:"36e3a0cfb15cf7e55773469a8ba4ab1e5d558a89bb9fb20e38aef4f6d7fd1a08" } policy &&
        policy.ResourceFiles.Count==3 &&
        policy.ResourceFiles.GetValueOrDefault(Bundle)=="e9ebb21b16d84188eb4d283c482b50780e293beee9c1394bff004547e0d2fd81" &&
        policy.ResourceFiles.GetValueOrDefault("scriptableobjects-static_assets_all.bundle")=="cf15f7f0cba4108c897e2fb1ff91b8471e5e9d28f21b7f38194037149cefd84a" &&
        policy.ResourceFiles.GetValueOrDefault("scriptableobjects-logic_assets_all.bundle")=="0ae20de518f4ccf22d863536a224eb055f443c77d5c5cf43580ccf1ccb08850c";

    // This host lies beyond the automatic scene transition on audited normal routes.
    // Dormant means *not an obligation here*, never that a reward was awarded.
    // The alternate lighthouse shares this key. The stairs use a different one.
    internal static SourceStatus Evaluate(SourceSpec s,IWorldState w)
    {
        try
        {
            if(!Matches(s) || !w.IsSourceEvidenceValid(SourceId))return SourceStatus.Unknown;
            var signal=(w as ILighthouseEntrance205)?.ReadLighthouse205() ?? LighthouseSignal205.Unproven;
            if(signal==LighthouseSignal205.Invalid)return SourceStatus.Unknown;
            var entry=w.Read(Key);var typed=w.ReadObjective(Key);
            var interaction=w.ReadObjective(Interaction);
            if(interaction.HasValue && interaction.Value.Type!="Interactable/PersistentData")return SourceStatus.Unknown;
            if(entry==new EntryState(Remaining:0) && typed==new NativeObjectiveState("ItemPickup/PersistentData",Number:0))
                return signal is LighthouseSignal205.Depleted or LighthouseSignal205.Unproven ? SourceStatus.Collected : SourceStatus.Unknown;
            if(w.IsCompleted(Guid) || w.IsCleared(Icon))return SourceStatus.Unknown;
            if(signal==LighthouseSignal205.VerifiedAbsent)
                return entry==null && typed==null && interaction==null ? SourceStatus.Dormant : SourceStatus.Unknown;

            // Never infer an entry from an amount. Reject missing types, partial writes and
            // mixed projections. A replay without a complete snapshot cannot certify absence.
            bool initialized=entry==new EntryState(Initialized:true) && typed==new NativeObjectiveState("Null");
            bool positive=entry==new EntryState(Remaining:1) && typed==new NativeObjectiveState("ItemPickup/PersistentData",Number:1);
            if((!initialized && !positive) ||
                (interaction.HasValue && interaction!=new NativeObjectiveState("Interactable/PersistentData",false,0)))
                return SourceStatus.Unknown;
            return signal switch
            {
                LighthouseSignal205.Selectable=>SourceStatus.Remaining,
                LighthouseSignal205.Unproven=>SourceStatus.Dormant,
                _=>SourceStatus.Unknown
            };
        }
        catch(Exception){return SourceStatus.Unknown;}
    }
}
