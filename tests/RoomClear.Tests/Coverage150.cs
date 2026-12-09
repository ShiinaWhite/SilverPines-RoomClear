using RoomClear;
using System.Text.Json;
static class Coverage150
{
 public static void Run(string root)
 {
  string folder=Path.Combine(root,"research-1.5.0-development/fixtures"),oldpath=Path.Combine(root,"backups/1.5.0/v1.4.0/artifacts/catalog.json");
  if(!Directory.Exists(folder)||!File.Exists(oldpath)||!File.Exists(Path.Combine(root,"backups/1.6.0/v1.5.0/artifacts/catalog.json"))){Console.WriteLine("Private 1.5 paired replays skipped: frozen personal inputs absent.");return;}
  var opts=new JsonSerializerOptions{WriteIndented=true,PropertyNameCaseInsensitive=true};var old=JsonSerializer.Deserialize<Catalog>(File.ReadAllText(oldpath),opts)!;var cat=JsonSerializer.Deserialize<Catalog>(File.ReadAllText(Path.Combine(root,"backups/1.6.0/v1.5.0/artifacts/catalog.json")),opts)!;
  // Collection specifications must be unchanged independently of the permission setting.
  if(JsonSerializer.Serialize(old.Sources)!=JsonSerializer.Serialize(cat.Sources))throw new Exception("1.5 unexpectedly changed collection definitions");
  var oldidx=old.Sources.ToDictionary(s=>s.Id);var idx=cat.Sources.ToDictionary(s=>s.Id);var unlocks=cat.Unlocks.ToDictionary(s=>s.Id);var output=new List<object>();
  foreach(var path in Directory.GetFiles(folder,"*.json",SearchOption.AllDirectories).OrderBy(x=>x))
  {
   var f=JsonSerializer.Deserialize<Fixture>(File.ReadAllText(path),opts)!;var w=new ReplayWorld(f,cat.DifficultyFlags,true);var areas=new List<object>();int visited=0,red=0,blue=0,redOld=0,blueOld=0;
   foreach(var a in cat.Areas)
   {
    var refs=cat.AreaUnlockRefs.TryGetValue(a.Id,out var rr)?rr:new();var before=Evaluator.Room(old.Areas.Single(x=>x.Id==a.Id),oldidx,w);var off=ExplorationEvaluator.Room(a,idx,unlocks,refs,w,false);var on=ExplorationEvaluator.Room(a,idx,unlocks,refs,w,true);
    if(off.Status!=before.Status)throw new Exception("Off mode diverged: "+a.Id);
    if(!w.IsVisited(a.Id) && on.Status!=RoomStatus.Original)throw new Exception("Unvisited permission leak");
    if(on.Status==RoomStatus.Complete && (off.Status!=RoomStatus.Complete || refs.Any(id=>UnlockRules.Evaluate(unlocks[id],w) is not(UnlockStatus.Unlocked or UnlockStatus.Dormant or UnlockStatus.Excluded))))throw new Exception("Incomplete blue proof");
    if(before.Status==RoomStatus.Remaining && on.Status!=RoomStatus.Remaining)throw new Exception("Collection red suppressed");
    if(w.IsVisited(a.Id)){visited++;if(on.Status==RoomStatus.Remaining)red++;if(on.Status==RoomStatus.Complete)blue++;if(before.Status==RoomStatus.Remaining)redOld++;if(before.Status==RoomStatus.Complete)blueOld++;}
    areas.Add(new{Area=a.Id,a.Scene,Visited=w.IsVisited(a.Id),Before=before.Status.ToString(),Off=off.Status.ToString(),On=on.Status.ToString(),CollectionSources=a.Sources.Select(id=>new{Source=id,Status=Evaluator.Source(idx[id],w).ToString(),Reason=Evaluator.Evidence(idx[id],w)}).ToArray(),Unlocks=refs.Select(id=>new{Id=id,Kind=unlocks[id].Kind,Status=UnlockRules.Evaluate(unlocks[id],w).ToString(),States=unlocks[id].States.Select(st=>new{st.Kind,st.Keys,Records=st.Keys.Select(k=>new{Key=k,State=w.ReadPermission(k)}).ToArray(),st.SharedVariable,Variable=st.SharedVariable.Length>0?w.Variable(st.SharedVariable):null}).ToArray()}).ToArray()});
   }
   output.Add(new{Group=Path.GetFileName(Path.GetDirectoryName(path)),Save=Path.GetFileName(path),f.SaveSHA256,f.PermissionRawAvailable,Visited=visited,Before=new{Red=redOld,Blue=blueOld,Unknown=visited-redOld-blueOld},After=new{Red=red,Blue=blue,Unknown=visited-red-blue,Coverage=100.0*(red+blue)/visited},Areas=areas});
   Console.WriteLine($"1.5 {Path.GetFileName(Path.GetDirectoryName(path))}/{Path.GetFileName(path)}: {red} red {blue} blue {visited-red-blue} unknown; off identical");
  }
  File.WriteAllText(TestOutput.File(root,"coverage-comparison-1.5.0.json"),JsonSerializer.Serialize(output,opts));
 }
}
