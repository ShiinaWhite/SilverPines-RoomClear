namespace RoomClear;

public sealed partial class Plugin
{
    // Only fixed call sites, numeric hook IDs and allowlisted categories survive the call.
    private const int GroupLimit=64;
    internal static readonly Dictionary<(string Operation,string Reason,int Site),int> Warned=new();
    private static int overflow;

    private static void WriteWarning(string line)
    {
        try { Logger.LogWarning(line); }
        catch(Exception) { /* A listener must never interrupt cleanup. */ }
    }
    private static string Impact(string op)=>op switch
    {
        "restore-area" or "restore-all" => "restore failed, result unconfirmed, previous tint may remain",
        "restore-lookup" => "restore lookup failed, result unconfirmed",
        "map-tint" => "tint application failed, restoration unconfirmed",
        "update" or "late-update" => "reset requested, restoration unconfirmed, area refresh may be needed",
        "startup" => "plugin unavailable, check installation and restart",
        "shared-resource" or "scene-resource" => "dependent evidence unavailable, check installation and restart",
        _ => "operation failed"
    };
    private static void Emit(string op,string reason,int site,int count)
    {
        string point=site==0?"":$" site={site}";
        if(reason=="ticket-missing")
        {
            var files=op=="shared-resource"?Catalog.SharedFiles:Catalog.Files;
            string expected=site>0 ? Digest(files.Values.ElementAt(site-1)) : "unavailable";
            point=$" stage=lookup id={site} expected={expected} actual=unavailable";
        }
        WriteWarning($"{op}: RoomClear {Version}{point} reason={reason} count={count} impact={Impact(op)}");
    }
    private static bool Threshold(int n)=>n is 1 or 10 or 100 or 1000 or 10000;
    private static void Count(string op,string reason,int site=0)
    {
        lock(Warned)
        {
            var key=(op,reason,site);
            if(!Warned.TryGetValue(key,out int n) && Warned.Count>=GroupLimit)
            {
                if(overflow<int.MaxValue && Threshold(++overflow))Emit("overflow","group-limit",0,overflow);
                return;
            }
            if(n==int.MaxValue)return;
            Warned[key]=++n;
            if(Threshold(n))Emit(op,reason,site,n);
        }
    }
    internal static void Warn(string key,Exception ex,int site=0)
    {
        try
        {
            string op=key switch
            {
                "startup" or "hook" or "event-callback" or "update" or "late-update" or
                "map-tint" or "restore-area" or "restore-all" or "restore-lookup" or
                "read-01" or "read-02" or "read-03" or "read-04" or "read-05" or
                "difficulty-read" or "permission-entry" or "owned-reward-read" or "container204-live" => key,
                _ => "other"
            };
            Count(op,ResourceFailure.Category(ex),op=="hook"?site:0);
        }
        catch(Exception) { }
    }
    internal static void FlushWarnings()
    {
        try
        {
            lock(Warned)
            {
                foreach(var (key,n) in Warned)
                    if(!Threshold(n))Emit(key.Operation,key.Reason,key.Site,n);
                if(overflow>0 && !Threshold(overflow))Emit("overflow","group-limit",0,overflow);
                Warned.Clear();
                overflow=0;
            }
        }
        catch(Exception) { }
    }
    private static string Digest(string? s)=>s is {Length:64} && s.All(Uri.IsHexDigit)?s:"unavailable";
    private static void StartupFailure(string id,string stage,string reason,string? expected=null,string? actual=null)
    {
        try
        {
            int checkedInGroup=id switch { "global-metadata.dat"=>2, "catalog.bin"=>3, _=>1 };
            WriteWarning($"startup-resource: RoomClear {Version} group=startup id={id} stage={stage} reason={reason} expected={Digest(expected)} actual={Digest(actual)} failed=1/{checkedInGroup} (stopped at first failure) impact=tinting disabled, check build and files then restart");
        }
        catch(Exception) { }
    }
    private static int Index(Dictionary<string,string> files,string name)
    {
        int i=0;
        foreach(string key in files.Keys){i++;if(key==name)return i;}
        return 0;
    }
    private static void MissingTicket(string file)
    {
        try
        {
            bool shared=Catalog.SharedFiles.ContainsKey(file);
            Count(shared?"shared-resource":"scene-resource","ticket-missing",Index(shared?Catalog.SharedFiles:Catalog.Files,file));
        }
        catch(Exception) { }
    }
    private static void ReportBatch(IReadOnlyList<ResourceTicket> batch)
    {
        try
        {
            int shared=0,scene=0;
            foreach(var t in batch)
                if(t.Status is ResourceVerificationStatus.ReadError or ResourceVerificationStatus.HashMismatch)
                {
                    if(Catalog.SharedFiles.ContainsKey(t.Descriptor.Name))shared++;
                    else scene++;
                }
            int failed=shared+scene;
            if(failed==0)return;
            string impact=shared>0?"whole map blocked":"dependent evidence unavailable";
            WriteWarning($"resource-batch: RoomClear {Version} failed={failed}/{batch.Count} shared-resource={shared}/{Catalog.SharedFiles.Count} scene-resource={scene}/{Catalog.Files.Count} omitted={Math.Max(0,failed-3)} impact={impact}, verify files and access then restart");
            int shown=0;
            foreach(var t in batch)
            {
                if(t.Status is not (ResourceVerificationStatus.ReadError or ResourceVerificationStatus.HashMismatch))continue;
                var d=t.Descriptor;
                bool global=Catalog.SharedFiles.ContainsKey(d.Name);
                string group=global?"shared-resource":"scene-resource";
                int id=Index(global?Catalog.SharedFiles:Catalog.Files,d.Name);
                var f=t.Failure??new ResourceFailure("verify","unexpected");
                WriteWarning($"{group}: RoomClear {Version} id={id} stage={f.Stage} reason={f.Reason} expected={Digest(d.ExpectedSHA256)} actual={Digest(f.ActualSHA256)}");
                if(++shown==3)break;
            }
        }
        catch(Exception) { }
    }
}
