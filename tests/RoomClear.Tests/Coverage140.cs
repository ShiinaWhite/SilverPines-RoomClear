using RoomClear;
using System.Text.Json;
static class Coverage140
{
 public static void Run(string root)
 {
  string frozen=Path.Combine(root,"backups/1.4.0/v1.3.0/artifacts/catalog.json"),folder=Path.Combine(root,"research-1.4.0/fixtures");
  if(!File.Exists(frozen)||!Directory.Exists(folder)||!File.Exists(Path.Combine(root,"backups/1.6.0/v1.5.0/artifacts/catalog.json"))){Console.WriteLine("Private 1.3/1.4 paired save replay skipped in source-only package.");return;}
  var json=new JsonSerializerOptions{WriteIndented=true,PropertyNameCaseInsensitive=true};
  var old=JsonSerializer.Deserialize<Catalog>(File.ReadAllText(frozen),json)!;var current=JsonSerializer.Deserialize<Catalog>(File.ReadAllText(Path.Combine(root,"backups/1.6.0/v1.5.0/artifacts/catalog.json")),json)!;
  var indexes=new[]{old.Sources.ToDictionary(s=>s.Id),current.Sources.ToDictionary(s=>s.Id)};var catalogs=new[]{old,current};var results=new List<object>();
  foreach(var group in Directory.GetDirectories(folder).OrderBy(x=>x))foreach(var file in Directory.GetFiles(group,"*.json").OrderBy(x=>x))
  {
   var f=JsonSerializer.Deserialize<Fixture>(File.ReadAllText(file),json)!;var worlds=new[]{new ReplayWorld(f,old.DifficultyFlags,true),new ReplayWorld(f,current.DifficultyFlags,true)};var versions=new List<object>();
   for(int v=0;v<2;v++)
   {
    SourceStatus S(SourceSpec s)=>v==0?Evaluator130.Source(s,worlds[v]):Evaluator.Source(s,worlds[v]);
    RoomResult R(AreaSpec a)=>v==0?Evaluator130.Room(a,indexes[v],worlds[v]):Evaluator.Room(a,indexes[v],worlds[v]);
    object Proof(SourceSpec s)=>new{Source=s.Id,s.Name,s.Kind,Status=S(s).ToString(),Reason=v==0?Evaluator130.Evidence(s,worlds[v]):Evaluator.Evidence(s,worlds[v]),s.Obligation,Records=s.Keys.Select(k=>new{Key=k,State=worlds[v].Read(k)}).ToArray(),s.CompletionId,Completed=worlds[v].IsCompleted(s.CompletionId),Icons=s.Icons.Select(k=>new{Id=k,Discovered=worlds[v].IsDiscovered(k),Cleared=worlds[v].IsCleared(k)}).ToArray(),s.ActivationReasons};
    var areas=catalogs[v].Areas.Select(a=>new{Area=a.Id,a.Scene,Visited=worlds[v].IsVisited(a.Id),Status=R(a).Status.ToString(),a.Audited,a.Blockers,Sources=a.Sources.Select(id=>Proof(indexes[v][id])).ToArray()}).ToArray();
    foreach(var a in catalogs[v].Areas){var state=R(a).Status;if(!worlds[v].IsVisited(a.Id)&&state!=RoomStatus.Original)throw new Exception("Unvisited leak");if(state==RoomStatus.Complete&&(!a.Audited||a.Blockers.Count>0||a.Sources.Any(k=>S(indexes[v][k]) is not(SourceStatus.Collected or SourceStatus.Dormant))))throw new Exception("Blue proof incomplete");}
    int visited=areas.Count(a=>a.Visited),red=areas.Count(a=>a.Visited&&a.Status=="Remaining"),blue=areas.Count(a=>a.Visited&&a.Status=="Complete");
    versions.Add(new{Version=v==0?"1.3.0":"1.4.0",Visited=visited,Red=red,Blue=blue,Unknown=visited-red-blue,Coverage=100.0*(red+blue)/visited,Areas=areas});
    Console.WriteLine($"1.{v+3} {Path.GetFileName(group)}/{Path.GetFileName(file)}: {red} red {blue} blue {visited-red-blue} unknown");
   }
   results.Add(new{Group=Path.GetFileName(group),Save=Path.GetFileName(file),f.SaveSHA256,f.Difficulty,Versions=versions});
  }
  File.WriteAllText(TestOutput.File(root,"coverage-1.4.0.json"),JsonSerializer.Serialize(results,json));
 }
}
