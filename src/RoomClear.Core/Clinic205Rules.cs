namespace RoomClear;

// The duplicate host is not a second reward. Never manufacture a pickup record:
// retain ordinary behavior unless all three independent observations agree.
internal static class Clinic205Rules
{
    internal const string Interior = "Downtown_Clinic_Interior/387/Item/-1";
    private const string Basement = "Downtown_Clinic_Basement/369/Item/-1";
    private const string LocalKey = "7930c35b-58ae-4043-8be5-377c4fe1e064:ItemPickup";
    private const string OtherKey = "fd2ed8a9-8680-4034-995f-2f2fcbdae5e4:ItemPickup";
    private const string Collar = "2beb856b17eebc14e95c0f93254cbf47";

    internal static bool DuplicateReward(SourceSpec s, IWorldState world, EntryState? local)
    {
        if (s.Id != Interior || s.Scene != "Downtown_Clinic_Interior" || s.Kind != "Item" ||
            s.Keys.Count != 1 || s.Keys[0] != LocalKey || s.RewardKeys.Count != 0 ||
            !s.InitialPositive || !s.AcquisitionVerified || !s.RegionCertain || !s.NativeExact ||
            s.Repeatable || s.ActivationUnknown || s.Gates.Count != 0 ||
            s.OwnedReward is not { Version: 1, Kind: "Artifact", AssetGUID: Collar } ||
            s.Obligation is not { Version: 1, OwnershipReliable: true, Acquisition: "Collider2D",
                RewardLifetime: "Finite", HostRepeatable: false, LifecycleCertain: true,
                ApplicabilityGates.Count: 0, AccessConditions.Count: 0,
                StructureSignature: "4f1e391d1e526d97fc562a537790cb0d38e42fb971192329081b6ffb498133b9" })
            return false;

        // A physical amount on load is the prefab's initial amount, not an additional
        // award. A positive *persisted* local remainder is deliberately not retired.
        try
        {
            return local == new EntryState(Initialized: true) &&
                world.ReadObjective(LocalKey) is { Type: "Null" } &&
                world.IsSourceEvidenceValid(Basement) &&
                world.ReadObjective(OtherKey) is { Type: "ItemPickup/PersistentData", Number: 0 } &&
                world.Read(OtherKey) == new EntryState(Remaining: 0) &&
                world.OwnsAsset("Artifact", Collar) == true;
        }
        catch (Exception)
        {
            // This optional cross-host check cannot retire an obligation on a failed
            // native read. Fall back to the existing verified live path.
            return false;
        }
    }
}

