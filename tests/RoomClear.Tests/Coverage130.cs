using Evaluator=RoomClear.Evaluator130;
using RoomClear;
using System.Text.Json;

static class Coverage130
{
    public static void Run(string root)
    {
        var json=new JsonSerializerOptions{WriteIndented=true,PropertyNameCaseInsensitive=true};
        T Read<T>(string p)=>JsonSerializer.Deserialize<T>(File.ReadAllText(Path.Combine(root,p)),json)!;
        if(!File.Exists(Path.Combine(root,"backups/1.3.0/v1.2.0/artifacts/catalog.json")))
        {Console.WriteLine("Four-version personal replay skipped: private snapshots are not distributed.");return;}
        var catalogs=new[]{Read<Catalog>("backups/1.1.0/v1.0.0/artifacts/catalog.json"),Read<Catalog>("backups/1.2.0/v1.1.0/artifacts/catalog.json"),Read<Catalog>("backups/1.3.0/v1.2.0/artifacts/catalog.json"),Read<Catalog>("artifacts/catalog.json")};
        var indexes=catalogs.Select(c=>c.Sources.ToDictionary(s=>s.Id)).ToArray();
        var output=new List<object>();
        foreach(string group in new[]{"fixed","investigation","current"})
        foreach(string path in Directory.GetFiles(Path.Combine(root,"artifacts",$"fixtures-{group}-1.3.0"),"*.json").OrderBy(x=>x))
        {
            var f=JsonSerializer.Deserialize<Fixture>(File.ReadAllText(path),json)!;
            var worlds=Enumerable.Range(0,4).Select(v=>new ReplayWorld(f,catalogs[3].DifficultyFlags,v>=2)).ToArray();
            SourceStatus Source(SourceSpec s,int v)=>v switch{0=>LegacyEvaluator.Source(s,worlds[v]),1=>Evaluator110.Source(s,worlds[v]),2=>Evaluator120.Source(s,worlds[v]),_=>Evaluator.Source(s,worlds[v])};
            RoomResult Room(AreaSpec a,int v)=>v switch{0=>LegacyEvaluator.Room(a,indexes[v],worlds[v]),1=>Evaluator110.Room(a,indexes[v],worlds[v]),2=>Evaluator120.Room(a,indexes[v],worlds[v]),_=>Evaluator.Room(a,indexes[v],worlds[v])};
            var statuses=Enumerable.Range(0,4).Select(v=>catalogs[v].Areas.ToDictionary(a=>a.Id,a=>Room(a,v).Status)).ToArray();
            object Proof(SourceSpec s,int v)=>new{Source=s.Id,s.Name,s.Kind,Status=Source(s,v).ToString(),Reason=v==3?Evaluator.Evidence(s,worlds[v]):"frozen historical evaluator",Records=s.Keys.Select(k=>new{Key=k,State=worlds[v].Read(k)}),s.Ownership,s.RegionCertain,s.ActivationUnknown,s.ActivationReasons,s.Repeatable,s.Exclusion,s.Audit,s.Access,Health=s.Access?.Keys.Select(k=>new{Key=k,State=worlds[v].Read(k)}),Reward=s.RewardKeys.Select(k=>new{Key=k,State=worlds[v].Read(k)}),Gates=s.Gates.Select(g=>new{Gate=g,Value=(v==2?GateRules120.Value(g,worlds[v]):GateRules.Value(g,worlds[v])),Integer=worlds[v].Integer(g.Key)}),Icons=s.Icons.Select(k=>new{Id=k,Discovered=worlds[v].IsDiscovered(k),Cleared=worlds[v].IsCleared(k)})};
            var versions=new List<object>();
            for(int v=0;v<4;v++)
            {
                foreach(var a in catalogs[v].Areas)
                {
                    if(!f.Visited.Contains(a.Id) && statuses[v][a.Id]!=RoomStatus.Original)throw new Exception("Unvisited disclosure");
                    if(statuses[v][a.Id]==RoomStatus.Complete && (!a.Audited || a.Blockers.Count>0 || a.Sources.Any(k=>Source(indexes[v][k],v) is not (SourceStatus.Collected or SourceStatus.Dormant))))throw new Exception("Blue lacks complete source proof");
                }
                int red=statuses[v].Count(x=>f.Visited.Contains(x.Key)&&x.Value==RoomStatus.Remaining),blue=statuses[v].Count(x=>f.Visited.Contains(x.Key)&&x.Value==RoomStatus.Complete);
                if(group=="fixed")
                {
                    int slot=int.Parse(Path.GetFileNameWithoutExtension(path)[^1..]);
                    int[] blue100={96,101,103,106},red110={11,11,10,11},red120={20,20,19,21},blue120={165,170,173,176};
                    if(v==0&&(red!=6||blue!=blue100[slot]) || v==1&&(red!=red110[slot]||blue!=blue100[slot]) || v==2&&(red!=red120[slot]||blue!=blue120[slot]))throw new Exception("Historical baseline mismatch");
                }
                versions.Add(new{Version=$"1.{v}.0",Red=red,Blue=blue,Unknown=f.Visited.Count-red-blue,Coverage=100.0*(red+blue)/f.Visited.Count});
            }
            var changes=catalogs[3].Areas.Where(a=>f.Visited.Contains(a.Id)&&Enumerable.Range(0,3).Any(v=>statuses[v][a.Id]!=statuses[v+1][a.Id])).Select(a=>new{Area=a.Id,Statuses=Enumerable.Range(0,4).Select(v=>statuses[v][a.Id].ToString()).ToArray(),BlockersBefore=catalogs[2].Areas.Single(b=>b.Id==a.Id).Blockers,BlockersAfter=a.Blockers,Before=catalogs[2].Areas.Single(b=>b.Id==a.Id).Sources.Select(k=>Proof(indexes[2][k],2)).ToArray(),After=a.Sources.Select(k=>Proof(indexes[3][k],3)).ToArray()}).ToArray();
            var unknown=catalogs[3].Areas.Where(a=>f.Visited.Contains(a.Id)&&statuses[3][a.Id]==RoomStatus.Original).Select(a=>new{Area=a.Id,a.Blockers,Sources=a.Sources.Where(k=>Source(indexes[3][k],3)==SourceStatus.Unknown).Select(k=>Proof(indexes[3][k],3)).ToArray()}).ToArray();
            var police=Read<Dictionary<string,JsonElement>>("artifacts/police-cases-1.2.0.json").ToDictionary(x=>x.Key,x=>statuses[3][x.Value.GetProperty("Area").GetString()!].ToString());
            if(group=="fixed" && path.Contains("Save3") && police.Values.Any(s=>s!="Complete"))throw new Exception("Police five-room regression");
            output.Add(new{Group=group,Save=Path.GetFileName(path),f.SaveSHA256,f.Difficulty,f.GameUnlocks,Visited=f.Visited.Count,Versions=versions,Changes=changes,Unknown=unknown,Police=police});
            Console.WriteLine($"{group}/{Path.GetFileName(path)}: "+JsonSerializer.Serialize(versions));
        }
        File.WriteAllText(TestOutput.File(root,"coverage-1.3.0-recheck-1.4.0.json"),JsonSerializer.Serialize(output,json));
    }
}
