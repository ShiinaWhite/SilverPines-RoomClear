using RoomClear;
using System.Text.Json;
using L=RoomClear.Lighthouse205Rules;
using S=RoomClear.SourceStatus;
using E=RoomClear.LighthouseSignal205;

static class State205Tests
{
    private sealed class Observation:IWorldState,ILighthouseEntrance205
    {
        public EntryState? Entry=new(Initialized:true);
        public NativeObjectiveState? Raw=new("Null"), Operation;
        public E Signal;
        public bool Cleared, Completed, ExceptionOnRead, BadHash, Live;
        public E ReadLighthouse205()=>Signal;
        public bool IsSourceEvidenceValid(string s)=>s==L.SourceId&&!BadHash;
        public bool? Variable(string k)=>null;
        public bool IsVisited(string a)=>true;
        public EntryState? Read(string k)=>ExceptionOnRead ? throw new InvalidOperationException() : k==L.Key ? Entry : null;
        public NativeObjectiveState? ReadObjective(string k)=>k==L.Key?Raw:k==L.Interaction?Operation:null;
        public bool IsCleared(string k)=>Cleared;
        public bool IsCompleted(string k)=>Completed;
        public bool IsDiscovered(string k)=>false;
        public bool IsLiveRemaining(string k)=>Live;
    }

    public static void Run(string root,Action<object,object,string> equal)
    {
        var catalog=JsonSerializer.Deserialize<Catalog>(File.ReadAllText(Path.Combine(root,"artifacts/catalog.json")))!;
        var lighthouse=catalog.Sources.Single(s=>s.Id==L.SourceId);
        SourceSpec Copy()=>JsonSerializer.Deserialize<SourceSpec>(JsonSerializer.Serialize(lighthouse))!;
        NativeObjectiveState Item(int n)=>new("ItemPickup/PersistentData",Number:n);
        void Test(string label,Observation capture,S expected=S.Unknown,SourceSpec? source=null)=>
            equal(expected,Evaluator.Source(source??lighthouse,capture),"2.0.5 lighthouse "+label);
        Test("unproven null",new(),S.Dormant);
        Test("generic live is not a path",new(){Live=true},S.Dormant);
        Test("unproven one",new(){Raw=Item(1),Entry=new(Remaining:1)},S.Dormant);
        Test("unproven one + clean host",new(){Raw=Item(1),Entry=new(Remaining:1),Operation=new("Interactable/PersistentData",false,0)},S.Dormant);
        Test("actual entry",new(){Signal=E.Selectable},S.Remaining);
        Test("actual entry and positive",new(){Raw=Item(1),Entry=new(Remaining:1),Signal=E.Selectable},S.Remaining);
        Test("zero and generic stale live",new(){Raw=Item(0),Entry=new(Remaining:0),Live=true},S.Collected);
        Test("zero corroborated",new(){Raw=Item(0),Entry=new(Remaining:0),Signal=E.Depleted},S.Collected);
        Test("zero and actual selection conflict",new(){Raw=Item(0),Entry=new(Remaining:0),Signal=E.Selectable});
        Test("zero and invalid signal",new(){Raw=Item(0),Entry=new(Remaining:0),Signal=E.Invalid});
        Test("zero and operation type mismatch",new(){Raw=Item(0),Entry=new(Remaining:0),Operation=new("Null")});
        Test("entry absent in partial projection",new(){Raw=null,Entry=null});
        Test("verified offsite absence",new(){Raw=null,Entry=null,Signal=E.VerifiedAbsent},S.Dormant);
        Test("verified absent with partial entry",new(){Signal=E.VerifiedAbsent});
        Test("verified absent with orphan operation",new(){Raw=null,Entry=null,Signal=E.VerifiedAbsent,Operation=new("Interactable/PersistentData",false,0)});
        Test("missing despite selection",new(){Raw=null,Entry=null,Signal=E.Selectable});
        Test("contradictory completion",new(){Completed=true});
        Test("contradictory icon",new(){Cleared=true});
        Test("missing counter",new(){Raw=Item(1),Entry=null});
        Test("missing type",new(){Raw=null,Entry=new(Remaining:1)});
        Test("zero versus uninitialized",new(){Entry=new(Remaining:0)});
        Test("beyond finite bound",new(){Raw=Item(2),Entry=new(Remaining:2)});
        Test("negative",new(){Raw=Item(-1),Entry=new(Remaining:-1)});
        Test("wrong type",new(){Raw=new("Other")});
        Test("read failure",new(){ExceptionOnRead=true});
        Test("resource revoked",new(){BadHash=true});
        Test("native disagreement",new(){Signal=E.Depleted});
        Test("invalid native identity",new(){Signal=E.Invalid});
        Test("unrecognized native signal",new(){Signal=(E)99});
        Test("interaction wrong type",new(){Operation=new("Null")});
        Test("interaction progressed",new(){Operation=new("Interactable/PersistentData",false,1)});
        Test("interaction complete but not depleted",new(){Operation=new("Interactable/PersistentData",true,0)});
        foreach(var (name,change) in new (string,Action<SourceSpec>)[]{
            ("key",s=>s.Keys[0]="other"),("store",s=>s.StateStore="other"),("icon",s=>s.Icons[0]="other"),
            ("native remainder",s=>s.NativeRemainder=false),("icon trust",s=>s.IconCompletionTrusted=false),
            ("name",s=>s.Name="other"),("scene",s=>s.Scene="other"),("proxy",s=>s.InspectionProxy=true),
            ("signature",s=>s.Obligation!.StructureSignature="other"),("repeatable",s=>s.Repeatable=true),
            ("resource",s=>s.Obligation!.ResourceFiles.Clear()),("proof",s=>s.Obligation!.Proof.Clear()),
            ("lifetime",s=>s.Obligation!.LifecycleCertain=false),("acquisition",s=>s.AcquisitionVerified=false)})
        {
            var copy=Copy();change(copy);Test("reject "+name,new(),S.Unknown,copy);
        }
        var app=catalog.Sources.Where(s=>L.Matches(s)).Select(s=>s.Id).ToArray();
        equal(1,app.Length,"2.0.5 only the audited lighthouse identity can use the exception");
        equal(L.SourceId,app.Single(),"2.0.5 exception scoped to one ordinary-world host");
        var alley=catalog.Sources.Single(s=>s.Id=="Downtown_Market_ST_Alley/2340/Item/-1");
        foreach(var q in Enum.GetValues<InitialItemQuality>())
        {
            var capture=new InitialItem204World{Record=new(q,q==InitialItemQuality.ItemData?1:null)};
            var expected=q is InitialItemQuality.Missing or InitialItemQuality.InitializedNull or InitialItemQuality.ItemData?S.Remaining:S.Unknown;
            equal(expected,Evaluator.Source(alley,capture),"2.0.5 crossing finite pickup "+q);
        }
        equal(S.Dormant,Evaluator.Source(alley,new InitialItem204World{Night=false}),"2.0.5 crossing inactive");
        equal(S.Collected,Evaluator.Source(alley,new InitialItem204World{Record=new(InitialItemQuality.ItemData,0),Live=true}),"2.0.5 crossing exhausted");
        equal(S.Unknown,Evaluator.Source(alley,new InitialItem204World{Night=null}),"2.0.5 crossing gate unreadable");
    }
}
