using Evaluator=RoomClear.Evaluator130;
using RoomClear;
using System.Text.Json;

var checks=new List<string>();
void Equal<T>(T expected,T actual,string name)
{
    if(!EqualityComparer<T>.Default.Equals(expected,actual)) throw new Exception($"FAIL {name}: expected {expected}, actual {actual}");
    checks.Add(name);
}
var source=new SourceSpec { Id="item",Kind="Item",Keys=new(){"key"},Icons=new(){"icon"} };
var area=new AreaSpec { Id="room",Audited=true,Sources=new(){"item"} };
var sources=new Dictionary<string,SourceSpec>{{"item",source}};
var world=new FakeWorld();
RoomStatus Result()=>Evaluator.Room(area,sources,world).Status;
Equal(RoomStatus.Original,Result(),"unvisited is original");
world.Visited=true;
Equal(RoomStatus.Original,Result(),"missing record is unknown");
world.Entries["key"]=new(Remaining:1);
Equal(RoomStatus.Remaining,Result(),"positive remaining is red");
world.Entries["key"]=new(Remaining:0);
Equal(RoomStatus.Complete,Result(),"audited consumed source is blue");
area.Blockers.Add("hidden spawn");
Equal(RoomStatus.Original,Result(),"hidden spawn blocks blue");
world.Entries["key"]=new(Remaining:2);
Equal(RoomStatus.Remaining,Result(),"incomplete audit does not suppress proven red");
area.Blockers.Clear(); source.Kind="Container";
world.Entries["key"]=new(Remaining:0,Generated:false);
Equal(RoomStatus.Original,Result(),"unopened zero container is not empty");
source.GuaranteedLoot=true;
source.Loot=new(){Resolved=true,Forced=true,ForcedValid=true,ForcedAmount=1};
Equal(RoomStatus.Remaining,Result(),"guaranteed unopened loot is red");
source.GuaranteedLoot=false;
source.Loot=null;
world.Entries["key"]=new(Remaining:0,Generated:true);
Equal(RoomStatus.Complete,Result(),"generated depleted container is complete");
world.Entries["key"]=new(Remaining:3,Generated:true); world.Cleared.Add("icon");
Equal(RoomStatus.Remaining,Result(),"positive current loot overrides stale cleared flag");
source.Gates.Add(new GateSpec{Key="unlock",Expected=true,Variable=true});
world.Variables["unlock"]=false;
Equal(RoomStatus.Complete,Result(),"known dormant source is excluded");
world.Variables["unlock"]=true;
Equal(RoomStatus.Remaining,Result(),"story unlock returns blue to red");
world.Cleared.Clear(); world.Variables.Clear();
Equal(RoomStatus.Original,Result(),"unknown activation never invents remaining");
source.Gates.Clear(); source.Kind="Item"; source.Keys.Add("alias");
world.Entries["key"]=new(Remaining:0); world.Entries["alias"]=new(Remaining:1);
Equal(RoomStatus.Original,Result(),"conflicting identity aliases are unknown");
source.Keys.Remove("alias"); source.Repeatable=true;
Equal(RoomStatus.Original,Result(),"repeatable source never certifies blue");
source.Repeatable=false; source.Kind="Lore";
world.Entries["key"]=new(PickedUp:true);
Equal(RoomStatus.Complete,Result(),"native lore completion");
world.Entries["key"]=new(PickedUp:false);
Equal(RoomStatus.Remaining,Result(),"native unread lore");
world.Entries.Clear(); world.Live.Add("dropped-not-catalogued"); source.Kind="Item";
Equal(RoomStatus.Original,Result(),"uncatalogued dropped items cannot affect a source");
world.Visited=false; world.Entries["key"]=new(Remaining:1);
Equal(RoomStatus.Original,Result(),"unexplored remains original even with a remaining item");
world.Visited=true; world.Entries.Clear();
Equal(RoomStatus.Original,Result(),"reload rollback drops completion history");
source.RegionCertain=false; world.Entries["key"]=new(Remaining:1);
Equal(RoomStatus.Original,Result(),"ambiguous source never paints multiple candidate rooms red");
world.Entries["key"]=new(Remaining:0);
Equal(RoomStatus.Complete,Result(),"consumed ambiguous source is harmless in the conservative area superset");
source.Gates.Add(new GateSpec{Key="unlock",Expected=true,Variable=true}); world.Variables["unlock"]=false; world.Live.Add("item");
Equal(RoomStatus.Original,Result(),"ambiguous live source cannot be falsely excluded as dormant");
world.Live.Clear(); source.Gates.Clear(); world.Variables.Clear();
source.RegionCertain=true;
world.Entries["key"]=new(Remaining:1);
source.ActivationUnknown=true; source.Gates.Add(new GateSpec{Key="unlock",Expected=true,Variable=true}); world.Variables["unlock"]=false;
Equal(RoomStatus.Original,Result(),"unmodelled activation controller prevents false dormant exclusion");
source.ActivationUnknown=false; source.Gates.Clear(); world.Variables.Clear(); world.Entries.Clear();
source.ActivationUnknown=true; source.Icons=new(){"icon"}; world.Cleared.Add("icon"); world.Entries["key"]=new(Remaining:2);
Equal(RoomStatus.Original,Result(),"unknown activation plus positive native quantity overrides stale completion");
source.ActivationUnknown=false; source.Kind="Container"; world.Entries["key"]=new(Remaining:0,Generated:false);
Equal(RoomStatus.Original,Result(),"stale cleared flag cannot consume ungenerated container");
world.Entries["key"]=new(Remaining:-1,Generated:true);
Equal(RoomStatus.Original,Result(),"negative sentinel is not consumed");
world.Cleared.Clear(); world.Entries.Clear(); source.Kind="Item";
source.Kind="Upgrade"; world.Entries["key"]=new(Flag:false);
Equal(RoomStatus.Remaining,Result(),"verified upgrade completion flag false");
world.Entries["key"]=new(Flag:true);
Equal(RoomStatus.Complete,Result(),"verified upgrade completion flag true");
source.Kind="Item"; world.Entries.Clear();
source.NativeRemainder=true; source.Icons=new(){"icon"};
Equal(RoomStatus.Original,Result(),"missing record alone cannot prove a remaining item");
world.Discovered.Add("icon");
Equal(RoomStatus.Remaining,Result(),"audited positive source with native discovery is remaining");
source.ActivationUnknown=true;
Equal(RoomStatus.Original,Result(),"native discovery cannot override unknown activation");
source.ActivationUnknown=false; source.NativeRemainder=false; world.Discovered.Clear();
area.Audited=false; area.Sources.Clear();
Equal(RoomStatus.Original,Result(),"unscanned empty area cannot turn blue");
area.Audited=true;
Equal(RoomStatus.Complete,Result(),"certified empty area is clear");

// Exhaustive state matrix verifies the crucial blue implication independently of branches above.
for(int rem=-1;rem<=3;rem++) for(int generated=-1;generated<=1;generated++) for(int visited=0;visited<=1;visited++) for(int blocked=0;blocked<=1;blocked++)
{
    source.Kind="Container"; source.Keys=new(){"key"}; source.Icons.Clear(); source.CompletionId="";
    area.Sources=new(){"item"}; area.Blockers=blocked==1?new(){"unresolved"}:new();
    world.Visited=visited==1; world.Entries["key"]=new(Remaining:rem<0?null:rem,Generated:generated<0?null:generated==1);
    bool blue=Result()==RoomStatus.Complete;
    bool expected=visited==1 && blocked==0 && generated==1 && rem==0;
    Equal(expected,blue,$"container matrix {rem}/{generated}/{visited}/{blocked}");
}

string root=args.Length>0?Path.GetFullPath(args[0]):Path.GetFullPath(".");
LootTests.Run(root,(expected,actual,name)=>Equal(expected,actual,name));
State120Tests.Run((expected,actual,name)=>Equal(expected,actual,name));
State130Tests.Run((expected,actual,name)=>Equal(expected,actual,name));
Coverage130.Run(root);
State140Tests.Run(root,(a,b,n)=>Equal(a,b,n));
State150Tests.Run((a,b,n)=>Equal(a,b,n));
State160Tests.Run(root,(a,b,n)=>Equal(a,b,n));
State170Tests.Run(root,(a,b,n)=>Equal(a,b,n));
State180Tests.Run(root,(a,b,n)=>Equal(a,b,n));
State190Tests.Run(root,(a,b,n)=>Equal(a,b,n));
State191Tests.Run(root,(a,b,n)=>Equal(a,b,n));
State204Tests.Run(root,(a,b,n)=>Equal(a,b,n));
State205Tests.Run(root,(a,b,n)=>Equal(a,b,n));
State206Tests.Run(root,(a,b,n)=>Equal(a,b,n));
Coverage150.Run(root);
Coverage140.Run(root);
var options=new JsonSerializerOptions{PropertyNameCaseInsensitive=true,WriteIndented=true};
var catalogPath=Path.Combine(root,"artifacts","catalog.json");
var replay=new List<object>();
if(File.Exists(catalogPath))
{
    var catalog=JsonSerializer.Deserialize<Catalog>(File.ReadAllText(catalogPath),options)!;
    var sourceIndex=catalog.Sources.ToDictionary(s=>s.Id,StringComparer.Ordinal);
    Equal(catalog.Sources.Count,sourceIndex.Count,"unique source identities");
    Equal(catalog.Areas.Count,catalog.Areas.Select(a=>a.Id).Distinct().Count(),"unique area identities");
    foreach(var a in catalog.Areas) foreach(var id in a.Sources) if(!sourceIndex.ContainsKey(id)) throw new Exception("Dangling source "+id);
    checks.Add("catalog has no dangling source references");
    var fixtureDir=Path.Combine(root,"artifacts","fixtures-fixed-1.3.0");
    if(Directory.Exists(fixtureDir)) foreach(var p in Directory.GetFiles(fixtureDir,"*.json"))
    {
        var fixture=JsonSerializer.Deserialize<Fixture>(File.ReadAllText(p),options)!;
        var w=new ReplayWorld(fixture,catalog.DifficultyFlags,true);
        var statuses=catalog.Areas.Select(a=>(a.Id,Result:Evaluator.Room(a,sourceIndex,w))).ToArray();
        replay.Add(new{Save=Path.GetFileName(p),Visited=fixture.Visited.Count,Original=statuses.Count(x=>x.Result.Status==RoomStatus.Original),Red=statuses.Count(x=>x.Result.Status==RoomStatus.Remaining),Blue=statuses.Count(x=>x.Result.Status==RoomStatus.Complete),CertifiedVisited=catalog.Areas.Count(a=>a.Audited && a.Blockers.Count==0 && fixture.Visited.Contains(a.Id)),Sources=catalog.Sources.GroupBy(s=>s.Kind).ToDictionary(g=>g.Key,g=>g.GroupBy(s=>Evaluator.Source(s,w)).ToDictionary(z=>z.Key.ToString(),z=>z.Count()))});
        Equal(true,statuses.Where(x=>x.Result.Status!=RoomStatus.Original).All(x=>fixture.Visited.Contains(x.Id)),"replay does not reveal unexplored "+Path.GetFileName(p));
        Equal(true,statuses.Where(x=>x.Result.Status==RoomStatus.Complete).All(x=>{var a=catalog.Areas.Single(a=>a.Id==x.Id); return a.Audited && a.Blockers.Count==0 && a.Sources.All(s=>Evaluator.Source(sourceIndex[s],w) is SourceStatus.Collected or SourceStatus.Dormant);}),"replay blue has complete evidence "+Path.GetFileName(p));
    }
}
Directory.CreateDirectory(Path.Combine(root,"artifacts"));
File.WriteAllText(TestOutput.File(root,"offline-tests.json"),JsonSerializer.Serialize(new{Passed=checks.Count,Failed=0,Checks=checks,SaveReplays=replay},options));
Console.WriteLine($"PASS {checks.Count} checks; {replay.Count} original-save replays; no native game code executed.");
foreach(var r in replay) Console.WriteLine(JsonSerializer.Serialize(r));

class FakeWorld:IWorldState
{
    public bool Visited;
    public Dictionary<string,EntryState> Entries=new();
    public Dictionary<string,bool> Variables=new();
    public HashSet<string> Cleared=new(),Live=new();
    public HashSet<string> Discovered=new();
    public bool IsVisited(string area)=>Visited;
    public EntryState? Read(string key)=>Entries.TryGetValue(key,out var e)?e:null;
    public bool? Variable(string key)=>Variables.TryGetValue(key,out bool b)?b:null;
    public bool IsCleared(string key)=>Cleared.Contains(key);
    public bool IsDiscovered(string key)=>Discovered.Contains(key);
    public bool IsCompleted(string key)=>false;
    public bool IsLiveRemaining(string key)=>Live.Contains(key);
}
class Fixture
{
    public Dictionary<string,PermissionState> PermissionEntries {get;set;}=new();
    public bool PermissionRawAvailable {get;set;}
    public int? GameUnlocks {get;set;}
    public Dictionary<string,EntryState> ExtraEntries {get;set;}=new();
    public int? Difficulty {get;set;}
    public string SaveSHA256 {get;set;}="";
    public HashSet<string> Visited {get;set;}=new();
    public HashSet<string> Cleared {get;set;}=new();
    public HashSet<string> Discovered {get;set;}=new();
    public HashSet<string> Completed {get;set;}=new();
    public Dictionary<string,bool> Variables {get;set;}=new();
    public Dictionary<string,int> Integers {get;set;}=new();
    public Dictionary<string,EntryState> Entries {get;set;}=new();
}
class ReplayWorld:IWorldState
{
    public PermissionState? ReadPermission(string k)=>fixture.PermissionEntries.TryGetValue(k,out var state)?state:null;
    private readonly Fixture fixture;
    private readonly IReadOnlyDictionary<int,int> flags;
    private readonly bool enhanced;
    public ReplayWorld(Fixture f,IReadOnlyDictionary<int,int>? flags=null,bool enhanced=false) {fixture=f;this.flags=flags??new Dictionary<int,int>();this.enhanced=enhanced;}
    public int? DifficultyFlags => fixture.Difficulty.HasValue && flags.TryGetValue(fixture.Difficulty.Value,out var v)?v:null;
    public int? GameUnlocks => enhanced?fixture.GameUnlocks:null;
    public bool IsVisited(string a)=>fixture.Visited.Contains(a);
    public EntryState? Read(string k)=>fixture.Entries.TryGetValue(k,out var e)?e:enhanced && fixture.ExtraEntries.TryGetValue(k,out e)?e:null;
    public int? Integer(string k)=>enhanced && fixture.Integers.TryGetValue(k,out int n)?n:null;
    public bool? Variable(string k)=>fixture.Variables.TryGetValue(k,out bool b)?b:null;
    public bool IsCleared(string k)=>fixture.Cleared.Contains(k);
    public bool IsDiscovered(string k)=>fixture.Discovered.Contains(k);
    public bool IsCompleted(string k)=>fixture.Completed.Contains(k);
    public bool IsLiveRemaining(string k)=>false;
}
