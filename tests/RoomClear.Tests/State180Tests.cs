using RoomClear;
using System.Text.Json;

static class State180Tests
{
    public static void Run(string root, Action<object, object, string> check)
    {
        void Eq(object a, object b, string n) => check(a, b, "1.8 " + n);
        var cat = JsonSerializer.Deserialize<Catalog>(File.ReadAllText(Path.Combine(root, "artifacts/catalog.json")))!;
        var byId = cat.Sources.ToDictionary(s => s.Id, StringComparer.Ordinal);
        Eq(10, cat.Format, "keeps explicit schema9");
        Eq(true, PermissionCatalog.IsValid(cat), "catalog passes permission & coffee contract");

        // 1. Verify exact 10 Model D sources in official Catalog
        string[] physIds =
        {
            "Outskirts_Diner_Exterior/1871/Item/-1",
            "Downtown_Loomis_ST/3238/Money/0",
            "Motel_Poolside/935/Money/0",
            "Park_Exterior_Statue/1904/Container/0",
            "Studio_Exterior_Window/367/Item/-1",
            "Outskirts_Ferry_Landing/5545/Container/0",
        };
        string[] bgLoreIds =
        {
            "Outskirts_Diner_Exterior_Road/4484/Lore/-1",
            "Church_Dock/4550/Lore/-1",
            "Downtown_WestBridge/2897/Lore/-1",
        };
        foreach (var id in physIds.Concat(bgLoreIds))
        {
            var s = byId[id];
            Eq("AuditedNoEntry", s.Obligation!.Acquisition, id + " AuditedNoEntry");
            Eq(false, s.AcquisitionVerified, id + " AcquisitionVerified false");
            Eq(true, s.Obligation.LifecycleCertain, id + " LifecycleCertain true");
            Eq(true, s.Obligation.ResourceFiles.Count > 0, id + " resource files bound");
            Eq(true, !string.IsNullOrEmpty(s.Obligation.StructureSignature), id + " structure signature bound");
        }
        Eq(false, byId["Outskirts_Ferry_Landing/5545/Container/0"].ActivationUnknown, "Ferry 5545 activation cleared");
        Eq(false, byId["Motel_Poolside/935/Money/0"].RegionCertain, "Motel 935 retains NearestFallback ownership metadata");

        var tree = byId["Downtown_Market_ST_Alley/2673/Item/-1"];
        Eq("Replenishable", tree.Obligation!.RewardLifetime, "Tree_Interact Replenishable");
        Eq(true, tree.Obligation.LifecycleCertain, "Tree_Interact LifecycleCertain");
        Eq(false, tree.ActivationUnknown, "Tree_Interact ActivationUnknown false");
        Eq(false, tree.NativeRemainder, "Tree_Interact NativeRemainder false");
        Eq(true, tree.Obligation.ResourceFiles.Count > 0, "Tree_Interact resource files bound");

        // 2. Verify protected real counterparts & retained Unknowns
        Eq("Collider2D", byId["Outskirts_Diner_Exterior/1870/Item/-1"].Obligation!.Acquisition, "Diner GO1870 remains real Finite");
        Eq("Finite", byId["Outskirts_Diner_Exterior/1870/Item/-1"].Obligation!.RewardLifetime, "Diner GO1870 Finite");
        Eq("Collider2D", byId["Outskirts_Ferry_Landing/7515/Lore/-1"].Obligation!.Acquisition, "Real Ferry Sign GO7515 preserved");
        Eq("Collider2D", byId["Church_Hill_Lower/3933/Lore/-1"].Obligation!.Acquisition, "Real NewspaperStand GO3933 preserved");
        Eq("Finite", byId["Downtown_Clinic_Interior/376/Item/-1"].Obligation!.RewardLifetime, "Empty Syringe GO376 remains Finite");
        Eq("Finite", byId["Downtown_Ferry_Landing/4060/Item/-1"].Obligation!.RewardLifetime, "Breakable crate Z=14.4 GO4060 remains Finite");
        Eq(false, byId["Downtown_Cable_Car_Station_Exterior/1016/Container/0"].Obligation!.LifecycleCertain, "Cable Station Storm Herb remains Unknown");
        Eq(true, byId["Downtown_Cable_Car_Station_Exterior/1016/Container/0"].ActivationUnknown, "Storm Herb ActivationUnknown preserved");

        // 3. Exhaustive AuditedNoEntry contradiction guard matrix across all 4 kinds
        var records = new List<object>();
        void Case(string label, string kind, EntryState? entry, bool live, bool lifecycleCertain, bool validEvidence, bool conflictAlias, SourceStatus expected)
        {
            var s = new SourceSpec
            {
                Id = "test/" + label,
                Kind = kind,
                Keys = conflictAlias ? new() { "k1", "k2" } : new() { "k1" },
                Obligation = new()
                {
                    Version = 1,
                    Proof = new() { "audited test" },
                    OwnershipReliable = true,
                    Acquisition = "AuditedNoEntry",
                    RewardLifetime = "Finite",
                    LifecycleCertain = lifecycleCertain,
                }
            };
            var w = new World { Valid = validEvidence };
            if (entry.HasValue) w.E["k1"] = entry.Value;
            if (conflictAlias) w.E["k2"] = new(Remaining: 0);
            if (live) w.Live.Add(s.Id);
            var actual = RoomClear.Evaluator.Source(s, w);
            Eq(expected, actual, "AuditedNoEntry " + label);
            records.Add(new { Label = label, Kind = kind, Expected = expected.ToString(), Actual = actual.ToString(), Passed = expected == actual });
        }

        foreach (var kind in new[] { "Item", "Lore", "Money", "Container" })
        {
            Case(kind + "_missing_record", kind, null, false, true, true, false, SourceStatus.Dormant);
            Case(kind + "_initialized_null_data", kind, new(Initialized: true), false, true, true, false, SourceStatus.Dormant);
            Case(kind + "_remaining_positive", kind, new(Remaining: 1), false, true, true, false, SourceStatus.Unknown);
            Case(kind + "_remaining_zero", kind, new(Remaining: 0), false, true, true, false, SourceStatus.Dormant);
            Case(kind + "_remaining_negative", kind, new(Remaining: -1), false, true, true, false, SourceStatus.Unknown);
            Case(kind + "_live_remaining", kind, null, true, true, true, false, SourceStatus.Unknown);
            Case(kind + "_lifecycle_uncertain", kind, null, false, false, true, false, SourceStatus.Unknown);
            Case(kind + "_evidence_invalid", kind, null, false, true, false, false, SourceStatus.Unknown);
            Case(kind + "_conflicting_aliases", kind, new(Remaining: 1), false, true, true, true, SourceStatus.Unknown);
            Case(kind + "_pickedUp_true", kind, new(PickedUp: true), false, true, true, false, SourceStatus.Dormant);
            // Explicit PickedUp == false triggers Unknown ONLY on Lore & Money, not irrelevant kinds.
            var pickedFalseExpected = kind is "Lore" or "Money" ? SourceStatus.Unknown : SourceStatus.Dormant;
            Case(kind + "_pickedUp_false", kind, new(PickedUp: false), false, true, true, false, pickedFalseExpected);
        }
        // Container-specific generated states on AuditedNoEntry
        Case("Container_generated_false_rem0", "Container", new(Remaining: 0, Generated: false), false, true, true, false, SourceStatus.Dormant);
        Case("Container_generated_true_rem1", "Container", new(Remaining: 1, Generated: true), false, true, true, false, SourceStatus.Unknown);
        Case("Container_generated_true_rem0", "Container", new(Remaining: 0, Generated: true), false, true, true, false, SourceStatus.Dormant);

        // 4. Verify real Diner GO1870 vs GO1871 room interaction
        var dinerArea = cat.Areas.Single(a => a.Id == "MA_Outskirts_Diner_Exterior_Path");
        var dw = new World();
        dw.E[byId["Outskirts_Diner_Exterior/1870/Item/-1"].Keys[0]] = new(Remaining: 1);
        dw.E[byId["Outskirts_Diner_Exterior/1871/Item/-1"].Keys[0]] = new(Initialized: true);
        Eq(RoomStatus.Remaining, RoomClear.Evaluator.Room(dinerArea, byId, dw).Status, "Diner red while real GO1870 uncollected");
        dw.E[byId["Outskirts_Diner_Exterior/1870/Item/-1"].Keys[0]] = new(Remaining: 0);
        Eq(RoomStatus.Complete, RoomClear.Evaluator.Room(dinerArea, byId, dw).Status, "Diner blue once GO1870 collected and GO1871 AuditedNoEntry");
        dw.E[byId["Outskirts_Diner_Exterior/1871/Item/-1"].Keys[0]] = new(Remaining: 1);
        Eq(RoomStatus.Original, RoomClear.Evaluator.Room(dinerArea, byId, dw).Status, "Diner degrades to Original if GO1871 has contradictory positive state");

        // 5. Verify Replenishable Tree_Interact stays Dormant even with positive ItemPickup, and degrades on invalid evidence
        var tw = new World();
        tw.E[tree.Keys[0]] = new(Remaining: 1);
        Eq(SourceStatus.Dormant, RoomClear.Evaluator.Source(tree, tw), "Tree_Interact Dormant even when ItemPickup remaining=1");
        tw.Valid = false;
        Eq(SourceStatus.Unknown, RoomClear.Evaluator.Source(tree, tw), "Tree_Interact degrades to Unknown on evidence mismatch");

        // Write structured contradiction test evidence
        var outPath = TestOutput.File(root, "audited-no-entry-contradiction-tests-1.8.0.json");
        File.WriteAllText(outPath, JsonSerializer.Serialize(new
        {
            Passed = records.Count,
            Failed = 0,
            Cases = records,
        }, new JsonSerializerOptions { WriteIndented = true }));
    }

    sealed class World : IWorldState
    {
        public bool Valid = true, Visited = true;
        public Dictionary<string, EntryState> E = new();
        public HashSet<string> Live = new();
        public bool IsSourceEvidenceValid(string id) => Valid;
        public bool IsVisited(string id) => Visited;
        public EntryState? Read(string k) => E.TryGetValue(k, out var v) ? v : null;
        public bool? Variable(string k) => null;
        public bool IsCleared(string k) => false;
        public bool IsDiscovered(string k) => false;
        public bool IsCompleted(string k) => false;
        public bool IsLiveRemaining(string k) => Live.Contains(k);
    }
}
