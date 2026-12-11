using RoomClear;using System.Text.Json;
static class State204Tests {
 public static void Run(string root,Action<object,object,string> equal) {
 var catalog=JsonSerializer.Deserialize<Catalog>(File.ReadAllText(Path.Combine(root,"artifacts/catalog.json")))!;
 var original=catalog.Sources.Single(s=>s.Id=="Downtown_Mess_Hall/613/Item/-1");
 var options=new JsonSerializerOptions();
 void Check(string name,object actual,object expected,string kind="CoreSynthetic")=>equal(expected,actual,"2.0.4 "+name);
SourceSpec Copy()=>JsonSerializer.Deserialize<SourceSpec>(JsonSerializer.Serialize(original,options),options)!;
foreach(var q in Enum.GetValues<InitialItemQuality>()) {
 var w=new InitialItem204World{Record=new(q,q==InitialItemQuality.ItemData?1:null)};
 Check("quality_"+q,Evaluator.Source(original,w),q is InitialItemQuality.Missing or InitialItemQuality.InitializedNull or InitialItemQuality.ItemData?SourceStatus.Remaining:SourceStatus.Unknown);
}
foreach(int? n in new int?[]{null,-1,0,1,2})Check("typed_quantity_"+n,Evaluator.Source(original,new InitialItem204World{Record=new(InitialItemQuality.ItemData,n)}),n==0?SourceStatus.Collected:n==1?SourceStatus.Remaining:SourceStatus.Unknown);
Check("inactive_missing",Evaluator.Source(original,new InitialItem204World{Night=false}),SourceStatus.Dormant);
Check("unknown_applicability",Evaluator.Source(original,new InitialItem204World{Night=null}),SourceStatus.Unknown);
Check("conflicting_applicability",Evaluator.Source(original,new InitialItem204World{VariableConflict=true}),SourceStatus.Unknown);
Check("depleted_unknown_gate",Evaluator.Source(original,new InitialItem204World{Night=null,Record=new(InitialItemQuality.ItemData,0)}),SourceStatus.Collected);
Check("missing_completed_conflict",Evaluator.Source(original,new InitialItem204World{Completed=true}),SourceStatus.Unknown);
Check("missing_cleared_conflict",Evaluator.Source(original,new InitialItem204World{Cleared=true}),SourceStatus.Unknown);
Check("depletion_beats_stale_live",Evaluator.Source(original,new InitialItem204World{Live=true,Record=new(InitialItemQuality.ItemData,0)}),SourceStatus.Collected);
Check("wrong_type_beats_live",Evaluator.Source(original,new InitialItem204World{Live=true,Record=new(InitialItemQuality.InvalidType)}),SourceStatus.Unknown);
Check("resource_hash_invalid",Evaluator.Source(original,new InitialItem204World{Resource=false}),SourceStatus.Unknown);
foreach(string mutation in new[]{"repeatable","uncertain_lifetime","empty_proof","wrong_key","unbound_resource","zero_initial","wrong_version","no_depletion_proof","alternate_mutation","wrong_kind"}) {
 var s=Copy();switch(mutation){case "repeatable":s.Repeatable=true;break;case "uncertain_lifetime":s.Obligation!.LifecycleCertain=false;break;case "empty_proof":s.InitialItem!.Proof.Clear();break;case "wrong_key":s.InitialItem!.Key="other";break;case "unbound_resource":s.Obligation!.ResourceFiles.Clear();break;case "zero_initial":s.InitialItem!.Amount=0;break;case "wrong_version":s.InitialItem!.Version=2;break;case "no_depletion_proof":s.InitialItem!.DepletionRetained=false;break;case "alternate_mutation":s.InitialItem!.NoAlternateMutation=false;break;case "wrong_kind":s.Kind="Container";break;}
 Check("proof_"+mutation,Evaluator.Source(s,new InitialItem204World()),SourceStatus.Unknown);
}
var untargeted=Copy();untargeted.InitialItem=null;Check("unopted_missing_legacy",Evaluator.Source(untargeted,new InitialItem204World()),SourceStatus.Unknown);

 }
}
class InitialItem204World:IWorldState {
 public NativeInitialItem Record=new(InitialItemQuality.Missing); public bool? Night=true;public bool VariableConflict,Completed,Cleared,Live;public bool Resource=true;
 public NativeInitialItem ReadInitialItem(string k)=>Record;public bool IsSourceEvidenceValid(string s)=>Resource;public bool ObjectiveVariableConflicting(string k)=>VariableConflict;
 public bool? Variable(string k)=>Night;public bool IsVisited(string a)=>true;public EntryState? Read(string k)=>null;public bool IsCleared(string k)=>Cleared;public bool IsCompleted(string k)=>Completed;public bool IsDiscovered(string k)=>false;public bool IsLiveRemaining(string k)=>Live;
}
