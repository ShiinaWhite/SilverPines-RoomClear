using System.IO.Compression;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using Il2CppInterop.Runtime.Injection;
using UnityEngine;

namespace RoomClear;

[BepInPlugin(Id, "SilverPines RoomClear", Version)]
public sealed class Plugin : BasePlugin
{
    public const string Id = "silverpines.roomclear", Version = "2.0.4";
    internal static Plugin? Instance;
    internal static ManualLogSource Logger = null!;
    internal static ConfigEntry<bool> Enabled = null!, DebugLog = null!, IncludePermanentAccessUnlocks = null!, IncludeSpecialExplorationObjectives = null!;
    internal static ConfigEntry<string> RemainingColor = null!, CompleteColor = null!;
    internal static ConfigEntry<float> Strength = null!;
    internal static Catalog Catalog = null!;
    internal static RuntimeState? State;
    internal static readonly Dictionary<string, AreaSpec> Areas = new(StringComparer.Ordinal);
    internal static readonly Dictionary<string, SourceSpec> Sources = new(StringComparer.Ordinal);
    internal static readonly Dictionary<string, UnlockSpec> Unlocks = new(StringComparer.Ordinal);
    internal static readonly Dictionary<string, ObjectiveSpec> Objectives = new(StringComparer.Ordinal);
    internal static readonly HashSet<string> Warned = new();
    internal static string GameRoot = "";
    internal static bool Ready;
    internal static bool ResourcePrerequisitesReady;
    private static ResourceVerifier? verifier;
    private static readonly Dictionary<string,ResourceTicket> resourceTickets=new(StringComparer.Ordinal);
    private static readonly List<ResourceTicket> sharedTickets=new();
    internal static bool? ResourceVerified(string file)
    {
        if(!resourceTickets.TryGetValue(file,out var ticket))return false;
        var status=ticket.Status;
        if(status==ResourceVerificationStatus.Verified)return true;
        if(status is ResourceVerificationStatus.Pending or ResourceVerificationStatus.Running)return null;
        Warn("scene-resource",new InvalidDataException("An audited resource could not be verified; uncertain areas keep native styling"));
        return false;
    }
    internal static void PumpResources()
    {
        var completed=verifier?.PublishCompleted();
        if(completed==null || completed.Count==0)return;
        bool previous=ResourcePrerequisitesReady;
        ResourcePrerequisitesReady=sharedTickets.All(t=>t.Status==ResourceVerificationStatus.Verified);
        if(!ResourcePrerequisitesReady)Warn("shared-resource",new InvalidDataException("A required shared resource could not be verified; the map keeps native styling"));
        State?.ResourcesChanged(completed.Select(t=>t.Descriptor.Name),previous!=ResourcePrerequisitesReady);
    }
    internal static void StopResources()=>verifier?.Dispose();
    private Harmony? harmony;

    public override void Load()
    {
        Instance = this; Logger = Log;
        Enabled = Config.Bind("General", "Enabled", true, "Enable room tints. No native save data is written.");
        DebugLog = Config.Bind("General", "DebugLogging", false, "Log aggregate diagnostics; no item locations or story details.");
        IncludePermanentAccessUnlocks = Config.Bind("General", "IncludePermanentAccessUnlocks", true, "Include audited permanent passage unlocks. False restores collection-only evaluation.");
        IncludePermanentAccessUnlocks.SettingChanged+=(_,_)=>Dirty();
        IncludeSpecialExplorationObjectives = Config.Bind("General", "IncludeSpecialExplorationObjectives", true, "Include audited discovered special exploration objectives. False restores the previous collection and passage evaluation.");
        IncludeSpecialExplorationObjectives.SettingChanged+=(_,_)=>{State?.ObjectiveConfigurationChanged();Dirty();};
        RemainingColor = Config.Bind("Colors", "Remaining", "DB757AFF", "Confirmed remaining items, RGBA hex: pale red.");
        CompleteColor = Config.Bind("Colors", "Complete", "6EABE0FF", "Audited and cleared rooms, RGBA hex: pale blue.");
        Strength = Config.Bind("Colors", "Strength", 0.55f, new ConfigDescription("Blend with the game's fill; original material alpha is preserved.", new AcceptableValueRange<float>(0f, 1f)));
        Enabled.SettingChanged+=(_,_)=>Dirty();
        RemainingColor.SettingChanged+=(_,_)=>Dirty();
        CompleteColor.SettingChanged+=(_,_)=>Dirty();
        Strength.SettingChanged+=(_,_)=>Dirty();
        try
        {
            GameRoot = Paths.GameRootPath;
            using var input = Assembly.GetExecutingAssembly().GetManifestResourceStream("RoomClear.catalog.json.gz") ?? throw new InvalidDataException("Missing catalog");
            using var gzip = new GZipStream(input, CompressionMode.Decompress);
            Catalog = JsonSerializer.Deserialize<Catalog>(gzip) ?? throw new InvalidDataException("Empty catalog");
            if(!PermissionCatalog.IsValid(Catalog)) throw new InvalidDataException("Invalid or incomplete permission catalog");
            if (Catalog.Format != 10 || !HashMatches(Path.Combine(GameRoot,"GameAssembly.dll"),Catalog.GameAssemblyHash) ||
                !HashMatches(Path.Combine(GameRoot,"Carpenter_Data","il2cpp_data","Metadata","global-metadata.dat"),Catalog.MetadataHash) ||
                !HashMatches(Path.Combine(GameRoot,"Carpenter_Data","StreamingAssets","aa","catalog.bin"),Catalog.AddressablesHash))
            {
                Log.LogWarning("Unsupported/changed game build or Addressables catalog. RoomClear leaves the map unchanged.");
                return;
            }
            foreach (var a in Catalog.Areas) Areas.Add(a.Id,a);
            foreach (var s in Catalog.Sources) Sources.Add(s.Id,s);
            foreach (var u in Catalog.Unlocks) Unlocks.Add(u.Id,u);
            foreach (var o in Catalog.Objectives) Objectives.Add(o.Id,o);
            foreach(var reference in Catalog.AreaUnlockRefs)
                if(!Areas.ContainsKey(reference.Key) || reference.Value.Distinct().Count()!=reference.Value.Count || reference.Value.Any(id=>!Unlocks.ContainsKey(id) || !Unlocks[id].AreaRefs.Contains(reference.Key)))
                    throw new InvalidDataException("Invalid permission reference graph");
            // One process-wide finite file-only batch. No map callback hashes files.
            verifier=new ResourceVerifier(maximumResources:Catalog.Files.Count+Catalog.SharedFiles.Count);
            resourceTickets.Clear();sharedTickets.Clear();ResourcePrerequisitesReady=false;
            var descriptors=Catalog.SharedFiles.Concat(Catalog.Files).Select(f=>new ResourceDescriptor(f.Key,Path.Combine(GameRoot,"Carpenter_Data","StreamingAssets","aa","StandaloneWindows64",f.Key),f.Value)).ToArray();
            foreach(var ticket in verifier.RequestBatch(descriptors))
            {
                resourceTickets.Add(ticket.Descriptor.Name,ticket);
                if(Catalog.SharedFiles.ContainsKey(ticket.Descriptor.Name))sharedTickets.Add(ticket);
            }
            State = new RuntimeState();
            harmony = new Harmony(Id);
            Hooks.Install(harmony);
            ClassInjector.RegisterTypeInIl2Cpp<RoomClearBehaviour>();
            AddComponent<RoomClearBehaviour>();
            Ready = true;
            Log.LogInfo($"RoomClear {Version} loaded; {Areas.Count} indexed areas, {Sources.Count} collection sources. Event-driven, no save writes.");
        }
        catch (Exception ex) { Warn("startup", ex); Ready = false; verifier?.Dispose(); harmony?.UnpatchSelf(); }
    }
    internal static bool HashMatches(string path, string hash)
    {
        using var stream = File.OpenRead(path); using var sha = SHA256.Create();
        return Convert.ToHexString(sha.ComputeHash(stream)).Equals(hash,StringComparison.OrdinalIgnoreCase);
    }
    internal static void Warn(string key, Exception ex)
    {
        if (Warned.Add(key)) Logger.LogWarning($"{key}: {ex.GetType().Name}: {ex.Message}. Uncertain areas keep original styling.");
    }
    internal static void Dirty() { State?.ObjectivesChanged(); }
    internal static Color ParseColor(string text,bool remaining)
    {
        string value=text.Trim().TrimStart('#');
        if(value.Length==6) value+="FF";
        if(value.Length!=8 || !uint.TryParse(value,System.Globalization.NumberStyles.HexNumber,System.Globalization.CultureInfo.InvariantCulture,out uint rgba))
            rgba=remaining?0xDB757AFFu:0x6EABE0FFu;
        return new Color(((rgba>>24)&255)/255f,((rgba>>16)&255)/255f,((rgba>>8)&255)/255f,(rgba&255)/255f);
    }
    internal static void ResetState() { State?.Reset(); TintRenderer.RestoreAll(); }
    public override bool Unload()
    {
        Ready = false; verifier?.Dispose(); harmony?.UnpatchSelf(); TintRenderer.RestoreAll(); State?.Reset(); return true;
    }
}

// Update only checks a dirty bit/timer and already-bound map renderers, never scans the world per frame.
public sealed class RoomClearBehaviour : MonoBehaviour
{
    public RoomClearBehaviour(IntPtr ptr) : base(ptr) { }
    private void Update()
    {
        if (!Plugin.Ready) return;
        try { Plugin.PumpResources(); Plugin.State?.Tick(false); }
        catch (Exception ex) { Plugin.Warn("update",ex); Plugin.ResetState(); }
    }
    private void LateUpdate()
    {
        if(!Plugin.Ready)return;
        try {Plugin.State?.Flush();}
        catch(Exception ex){Plugin.Warn("late-update",ex);Plugin.ResetState();}
    }
    private void OnDestroy() { Plugin.StopResources();TintRenderer.RestoreAll(); }
}
