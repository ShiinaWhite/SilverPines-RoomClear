using Evaluator=RoomClear.Evaluator130;
using System.Text.Json;
using RoomClear;

static class Coverage
{
    static readonly JsonSerializerOptions Json=new(){WriteIndented=true,PropertyNameCaseInsensitive=true};
    public static void Run(string root)
    {
        T Read<T>(string p)=>JsonSerializer.Deserialize<T>(File.ReadAllText(Path.Combine(root,p)),Json)!;
        if(!File.Exists(Path.Combine(root,"backups/1.1.0/v1.0.0/artifacts/catalog.json")))
        { Console.WriteLine("Personal-save comparative replay skipped: private baselines are not distributed."); return; }
        var old=Read<Catalog>("backups/1.1.0/v1.0.0/artifacts/catalog.json");
        var current=Read<Catalog>("artifacts/catalog.json");
        var before=old.Sources.ToDictionary(s=>s.Id);var after=current.Sources.ToDictionary(s=>s.Id);
        if(!before.Keys.OrderBy(x=>x).SequenceEqual(after.Keys.OrderBy(x=>x))) throw new Exception("Source inventory changed unexpectedly");
        var result=new List<object>();
        foreach(string group in new[]{"old","latest"})
        {
            string dir=Path.Combine(root,"artifacts",group=="old"?"fixtures-old-enriched":"fixtures-latest");
            if(!Directory.Exists(dir)) throw new Exception("Missing read-only fixtures: "+dir);
            foreach(string p in Directory.GetFiles(dir,"*.json").OrderBy(x=>x))
            {
                var f=JsonSerializer.Deserialize<Fixture>(File.ReadAllText(p),Json)!;
                if(group=="old")
                {
                    using var a=JsonDocument.Parse(File.ReadAllText(p));
                    using var b=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"backups/1.1.0/v1.0.0/artifacts/fixtures",Path.GetFileName(p))));
                    foreach(var prop in b.RootElement.EnumerateObject())
                        if(prop.Value.GetRawText()!=a.RootElement.GetProperty(prop.Name).GetRawText()) throw new Exception("Old fixture semantics changed: "+prop.Name);
                }
                var w=new ReplayWorld(f,current.DifficultyFlags);
                var changes=new List<object>();var transitions=new Dictionary<string,int>();
                var unknownBefore=new List<object>();var unknownAfter=new List<object>();
                var redBefore=new List<object>();
                var oldCounts=new Dictionary<RoomStatus,int>();var newCounts=new Dictionary<RoomStatus,int>();
                foreach(var a in current.Areas.Where(a=>f.Visited.Contains(a.Id)))
                {
                    var oa=old.Areas.Single(z=>z.Id==a.Id);
                    var x=LegacyEvaluator.Room(oa,before,w).Status;var y=Evaluator.Room(a,after,w).Status;
                    oldCounts[x]=oldCounts.GetValueOrDefault(x)+1;newCounts[y]=newCounts.GetValueOrDefault(y)+1;
                    string transition=$"{x}->{y}";transitions[transition]=transitions.GetValueOrDefault(transition)+1;
                    object Proof(SourceSpec s)=>new{Source=s.Id,Kind=s.Kind,Status=Evaluator.Source(s,w).ToString(),Reason=Evaluator.Evidence(s,w),Loot= s.Kind=="Container"?LootRules.Pending(s.Loot,w).ToString():null};
                    if(x!=y) changes.Add(new{Area=a.Id,Before=x.ToString(),After=y.ToString(),Blockers=a.Blockers,Sources=a.Sources.Select(id=>Proof(after[id])).ToArray()});
                    if(x==RoomStatus.Remaining) redBefore.Add(new{Area=a.Id,Sources=oa.Sources.Where(id=>LegacyEvaluator.Source(before[id],w)==SourceStatus.Remaining).Select(id=>new{Source=id,Kind=before[id].Kind,HasRecord=before[id].Keys.Any(k=>w.Read(k).HasValue),Discovered=before[id].Icons.Any(w.IsDiscovered),GuaranteedLoot=before[id].GuaranteedLoot}).ToArray()});
                    if(x==RoomStatus.Original) unknownBefore.Add(Explain(oa,before,after,w,true));
                    if(y==RoomStatus.Original) unknownAfter.Add(Explain(a,after,after,w,false));
                    if(y==RoomStatus.Complete && (!a.Audited || a.Blockers.Count>0 || a.Sources.Any(id=>Evaluator.Source(after[id],w) is not (SourceStatus.Collected or SourceStatus.Dormant)))) throw new Exception("Incomplete blue proof");
                }
                if(group=="old")
                {
                    int index=int.Parse(Path.GetFileNameWithoutExtension(p)[^1..]);
                    int[] blues={96,101,103,106},unknowns={94,95,95,97};
                    if(oldCounts.GetValueOrDefault(RoomStatus.Remaining)!=6 || oldCounts.GetValueOrDefault(RoomStatus.Complete)!=blues[index] || oldCounts.GetValueOrDefault(RoomStatus.Original)!=unknowns[index]) throw new Exception("Legacy baseline mismatch");
                    if(transitions.Keys.Any(k=>k.StartsWith("Complete->") && k!="Complete->Complete" || k.StartsWith("Remaining->") && k!="Remaining->Remaining")) throw new Exception("Previously coloured area changed; review required");
                }
                object Counts(Dictionary<RoomStatus,int> c)=>new{Red=c.GetValueOrDefault(RoomStatus.Remaining),Blue=c.GetValueOrDefault(RoomStatus.Complete),Unknown=c.GetValueOrDefault(RoomStatus.Original),Coverage=100.0*(c.GetValueOrDefault(RoomStatus.Remaining)+c.GetValueOrDefault(RoomStatus.Complete))/f.Visited.Count};
                result.Add(new{Group=group,Save=Path.GetFileName(p),f.SaveSHA256,f.Difficulty,w.DifficultyFlags,Visited=f.Visited.Count,Before=Counts(oldCounts),After=Counts(newCounts),Transitions=transitions,Changes=changes,LegacyRed=redBefore,UnknownBefore=unknownBefore,UnknownAfter=unknownAfter});
                Console.WriteLine($"Coverage {group}/{Path.GetFileName(p)}: {JsonSerializer.Serialize(Counts(oldCounts))} -> {JsonSerializer.Serialize(Counts(newCounts))}");
            }
        }
        File.WriteAllText(TestOutput.File(root,"coverage-1.1.0.json"),JsonSerializer.Serialize(result,Json));
    }
    static object Explain(AreaSpec a,Dictionary<string,SourceSpec> sources,Dictionary<string,SourceSpec> annotated,IWorldState w,bool legacy)
    {
        var reasons=new HashSet<string>();
        foreach(var b in a.Blockers)
        {
            reasons.Add("incomplete source inventory");
            reasons.Add(b.Contains("icon")?"native icon association":b.Contains("spawn")||b.Contains("destructible")?"dynamic source":"other");
        }
        if(!a.Audited) {reasons.Add("incomplete source inventory");reasons.Add("unsupported type/area");}
        var srcs=new List<object>();
        foreach(string id in a.Sources)
        {
            if(!sources.TryGetValue(id,out var s)) {reasons.Add("incomplete source inventory");continue;}
            if((legacy?LegacyEvaluator.Source(s,w):Evaluator.Source(s,w))!=SourceStatus.Unknown) continue;
            var r=new HashSet<string>();var n=annotated[id];
            bool missing=!s.Keys.Any(k=>w.Read(k).HasValue);
            if(missing) r.Add("missing persistence");
            if(!s.RegionCertain) r.Add("ambiguous region");
            if(s.ActivationUnknown || s.Gates.Any(g=>!(g.Variable?w.Variable(g.Key):w.Read(g.Key)?.Flag).HasValue)) r.Add("activation/plot uncertainty");
            if(s.Repeatable) r.Add("dynamic source");
            if(s.Icons.Count==0 || missing && !s.Icons.Any(w.IsDiscovered) && !s.Icons.Any(w.IsCleared)) r.Add("native icon association");
            if(s.Kind=="Container" && (legacy?!s.GuaranteedLoot:LootRules.Pending(s.Loot,w)==PendingLoot.Unknown)) r.Add("container configuration");
            if(s.Kind=="Container" && legacy && !s.GuaranteedLoot && n.Loot?.Candidates.Any(c=>c.Flags!=0)==true) r.Add("difficulty-limited candidate");
            if(s.Kind is not ("Item" or "Container" or "Lore" or "Money" or "Upgrade")) r.Add("unsupported type/area");
            if(r.Count==0) r.Add("other");
            reasons.UnionWith(r);
            srcs.Add(new{Source=id,Kind=s.Kind,Categories=r.OrderBy(x=>x).ToArray(),ActivationReasons=n.ActivationReasons,Detail=legacy?"legacy Unknown":Evaluator.Evidence(s,w)});
        }
        return new{Area=a.Id,Categories=reasons.OrderBy(x=>x).ToArray(),Blockers=a.Blockers,Sources=srcs};
    }
}
