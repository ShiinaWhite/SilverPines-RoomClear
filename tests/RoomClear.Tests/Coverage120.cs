using Evaluator=RoomClear.Evaluator130;
using RoomClear;
using System.Text.Json;

static class Coverage120
{
    static readonly JsonSerializerOptions Json=new(){WriteIndented=true,PropertyNameCaseInsensitive=true};
    static readonly string[] Categories={"container configuration","difficulty-limited candidate","missing persistence","incomplete source inventory","ambiguous region","activation/plot uncertainty","dynamic source","native icon association","unsupported type/area","other"};
    public static void Run(string root)
    {
        T Read<T>(string path)=>JsonSerializer.Deserialize<T>(File.ReadAllText(Path.Combine(root,path)),Json)!;
        if(!File.Exists(Path.Combine(root,"backups/1.2.0/v1.1.0/artifacts/catalog.json")))
        {Console.WriteLine("Private three-version replay skipped: personal baselines are not distributed.");return;}
        var old=Read<Catalog>("backups/1.1.0/v1.0.0/artifacts/catalog.json");
        var previous=Read<Catalog>("backups/1.2.0/v1.1.0/artifacts/catalog.json");
        var current=Read<Catalog>("artifacts/catalog.json");
        var catalogs=new[]{old,previous,current};var names=new[]{"1.0.0","1.1.0","1.2.0"};
        var indexes=catalogs.Select(c=>c.Sources.ToDictionary(s=>s.Id)).ToArray();
        var output=new List<object>();
        foreach(string group in new[]{"fixed","current"})
        foreach(string path in Directory.GetFiles(Path.Combine(root,"artifacts",$"fixtures-{group}-1.2.0"),"*.json").OrderBy(x=>x))
        {
            var f=JsonSerializer.Deserialize<Fixture>(File.ReadAllText(path),Json)!;
            if(group=="fixed")
            {
                using var a=JsonDocument.Parse(File.ReadAllText(path));
                using var b=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"backups/1.1.0/v1.0.0/artifacts/fixtures",Path.GetFileName(path))));
                foreach(var prop in b.RootElement.EnumerateObject())
                    if(a.RootElement.GetProperty(prop.Name).GetRawText()!=prop.Value.GetRawText())throw new Exception("Fixed snapshot altered: "+prop.Name);
            }
            var worlds=new[]{new ReplayWorld(f,current.DifficultyFlags),new ReplayWorld(f,current.DifficultyFlags),new ReplayWorld(f,current.DifficultyFlags,true)};
            var statuses=new Dictionary<string,RoomStatus>[3];var reports=new List<object>();
            for(int version=0;version<3;version++)
            {
                int v=version;var c=catalogs[v];var sources=indexes[v];var w=worlds[v];
                SourceStatus Source(SourceSpec s)=>v==0?LegacyEvaluator.Source(s,w):v==1?Evaluator110.Source(s,w):Evaluator.Source(s,w);
                RoomResult Room(AreaSpec a)=>v==0?LegacyEvaluator.Room(a,sources,w):v==1?Evaluator110.Room(a,sources,w):Evaluator.Room(a,sources,w);
                statuses[v]=c.Areas.ToDictionary(a=>a.Id,a=>Room(a).Status);
                if(c.Areas.Any(a=>!w.IsVisited(a.Id) && statuses[v][a.Id]!=RoomStatus.Original))throw new Exception("Unvisited leak");
                foreach(var a in c.Areas.Where(a=>statuses[v][a.Id]==RoomStatus.Complete))
                    if(!a.Audited || a.Blockers.Count>0 || a.Sources.Any(id=>Source(sources[id]) is not (SourceStatus.Collected or SourceStatus.Dormant)))throw new Exception("Blue proof incomplete");
                var unknown=c.Areas.Where(a=>f.Visited.Contains(a.Id)&&statuses[v][a.Id]==RoomStatus.Original).Select(a=>Explain(a,sources,indexes[2],w,Source,v==0)).ToArray();
                var counts=Enum.GetValues<RoomStatus>().ToDictionary(s=>s,s=>c.Areas.Count(a=>f.Visited.Contains(a.Id)&&statuses[v][a.Id]==s));
                int red=counts[RoomStatus.Remaining],blue=counts[RoomStatus.Complete];
                if(group=="fixed")
                {
                    int n=int.Parse(Path.GetFileNameWithoutExtension(path)[^1..]);
                    int[] oldBlue={96,101,103,106},prevRed={11,11,10,11};
                    if(v==0 && (red!=6 || blue!=oldBlue[n]) || v==1 && (red!=prevRed[n] || blue!=oldBlue[n]))throw new Exception("Historical replay mismatch");
                }
                var categories=Categories.ToDictionary(key=>key,key=>new{Sources=unknown.SelectMany(a=>a.Sources).Where(s=>s.Categories.Contains(key)).Select(s=>s.Source).Distinct().Count(),Areas=unknown.Count(a=>a.Categories.Contains(key))});
                reports.Add(new{Version=names[v],Red=red,Blue=blue,Unknown=counts[RoomStatus.Original],Coverage=100.0*(red+blue)/f.Visited.Count,Categories=categories,UnknownDetails=unknown});
            }
            var changes=new List<object>();var transitions=new Dictionary<string,int>();
            foreach(var a in current.Areas.Where(a=>f.Visited.Contains(a.Id)))
            {
                string transition=statuses[1][a.Id]+"->"+statuses[2][a.Id];transitions[transition]=transitions.GetValueOrDefault(transition)+1;
                if(statuses[0][a.Id]!=statuses[1][a.Id] || statuses[1][a.Id]!=statuses[2][a.Id])
                {
                    object Proof(SourceSpec s,int v)=>SourceProof(s,worlds[v],v);
                    changes.Add(new{Area=a.Id,Status100=statuses[0][a.Id].ToString(),Status110=statuses[1][a.Id].ToString(),Status120=statuses[2][a.Id].ToString(),Blockers=a.Blockers,Before=previous.Areas.Single(z=>z.Id==a.Id).Sources.Select(id=>Proof(indexes[1][id],1)).ToArray(),After=a.Sources.Select(id=>Proof(indexes[2][id],2)).ToArray()});
                }
            }
            var police=new Dictionary<string,object>();
            var policeFile=Path.Combine(root,"artifacts/police-cases-1.2.0.json");
            if(File.Exists(policeFile))
            {
                using var definitions=JsonDocument.Parse(File.ReadAllText(policeFile));
                foreach(var definition in definitions.RootElement.EnumerateObject())
                {
                    string id=definition.Value.GetProperty("Area").GetString()!;
                    var versions=new List<object>();
                    for(int v=0;v<3;v++)
                    {
                        var a=catalogs[v].Areas.Single(a=>a.Id==id);
                        versions.Add(new{Version=names[v],Area=id,Status=statuses[v][id].ToString(),Visited=f.Visited.Contains(id),a.Audited,a.Blockers,Sources=a.Sources.Select(k=>SourceProof(indexes[v][k],worlds[v],v)).ToArray()});
                    }
                    police[definition.Name]=versions;
                    if(group=="fixed" && Path.GetFileNameWithoutExtension(path).EndsWith("Save3") && statuses[2][id]!=RoomStatus.Complete)throw new Exception("Police regression: "+id);
                }
            }
            output.Add(new{Group=group,Save=Path.GetFileName(path),f.SaveSHA256,f.Difficulty,f.GameUnlocks,Visited=f.Visited.Count,Versions=reports,Transitions=transitions,Changes=changes,Police=police});
            Console.WriteLine($"{group}/{Path.GetFileName(path)}: "+string.Join(" | ",reports.Select(r=>JsonSerializer.Serialize(r).Split(",\"Categories\"")[0])));
        }
        File.WriteAllText(TestOutput.File(root,"coverage-1.2.0.json"),JsonSerializer.Serialize(output,Json));
    }
    record SourceDiagnostic(string Source,string Kind,string[] Categories,string[] ActivationReasons);
    record AreaDiagnostic(string Area,string[] Categories,List<string> Blockers,SourceDiagnostic[] Sources);
    static object SourceProof(SourceSpec s,IWorldState w,int version)=>new
    {
        Source=s.Id,s.Name,s.Kind,
        Status=(version==0?LegacyEvaluator.Source(s,w):version==1?Evaluator110.Source(s,w):Evaluator.Source(s,w)).ToString(),
        Reason=version==2?Evaluator.Evidence(s,w):"historical branch; see explicit state and old blockers",
        Records=s.Keys.Select(k=>new{Key=k,State=w.Read(k)}).ToArray(),
        Icons=s.Icons.Select(k=>new{Id=k,Discovered=w.IsDiscovered(k),Cleared=w.IsCleared(k)}).ToArray(),
        s.CompletionId,Completed=w.IsCompleted(s.CompletionId),s.RegionCertain,s.ActivationUnknown,s.ActivationReasons,s.Repeatable,
        s.NativeExact,s.StateStore,s.UnwiredVisual,s.NoCollectibleDefinition,s.InitialPositive,
        s.AcquisitionVerified,s.InspectionProxy,s.InspectionAudited,s.IconCompletionTrusted,
        GateEvidence=s.Gates.Select(g=>new{Gate=g,Value=GateRules.Value(g,w),Records=g.Keys.Select(k=>new{Key=k,State=w.Read(k)}).ToArray()}).ToArray()
    };
    static AreaDiagnostic Explain(AreaSpec a,Dictionary<string,SourceSpec> sources,Dictionary<string,SourceSpec> annotated,IWorldState w,Func<SourceSpec,SourceStatus> status,bool oldest)
    {
        var area=new HashSet<string>();var detail=new List<SourceDiagnostic>();
        if(!a.Audited){area.Add("incomplete source inventory");area.Add("unsupported type/area");}
        foreach(string blocker in a.Blockers)
        {area.Add("incomplete source inventory");area.Add(blocker.Contains("icon")?"native icon association":blocker.Contains("spawn")||blocker.Contains("destructible")?"dynamic source":"other");}
        foreach(string id in a.Sources)
        {
            if(!sources.TryGetValue(id,out var s)){area.Add("incomplete source inventory");continue;}
            if(status(s)!=SourceStatus.Unknown)continue;
            var reasons=new HashSet<string>();bool missing=!s.Keys.Any(k=>w.Read(k).HasValue);
            if(missing)reasons.Add("missing persistence");
            if(!s.RegionCertain)reasons.Add("ambiguous region");
            if(s.ActivationUnknown || s.Gates.Any(g=>!GateRules.Value(g,w).HasValue))reasons.Add("activation/plot uncertainty");
            if(s.Repeatable)reasons.Add("dynamic source");
            if(s.Icons.Count==0 || missing&&!s.Icons.Any(w.IsDiscovered)&&!s.Icons.Any(w.IsCleared))reasons.Add("native icon association");
            if(s.Kind=="Container" && (s.Loot==null?!s.GuaranteedLoot:LootRules.Pending(s.Loot,w)==PendingLoot.Unknown))reasons.Add("container configuration");
            if(oldest && s.Kind=="Container" && !s.GuaranteedLoot && annotated.TryGetValue(s.Id,out var newer) && newer.Loot?.Candidates.Any(c=>c.Flags!=0)==true)reasons.Add("difficulty-limited candidate");
            if(s.Kind is not ("Item" or "Container" or "Lore" or "Money" or "Upgrade"))reasons.Add("unsupported type/area");
            if(reasons.Count==0)reasons.Add("other");
            area.UnionWith(reasons);detail.Add(new(id,s.Kind,reasons.OrderBy(x=>x).ToArray(),s.ActivationReasons.ToArray()));
        }
        return new(a.Id,area.OrderBy(x=>x).ToArray(),a.Blockers,detail.ToArray());
    }
}
