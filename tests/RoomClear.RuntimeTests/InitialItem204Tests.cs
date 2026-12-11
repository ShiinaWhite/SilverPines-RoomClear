using RoomClear;using UnityEngine;using UnityEngine.SceneManagement;using System.Text.Json;
internal static class InitialItem204Tests
{
 internal static void Run(Action<bool,string> check)
 {
  var rows=new List<object>();int count=0;void E<T>(T a,T b,string label){bool pass=EqualityComparer<T>.Default.Equals(a,b);rows.Add(new{label,expected=a,actual=b,pass});check(pass,"cafe204 "+label);count++;}
  var s=JsonSerializer.Deserialize<SourceSpec>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"source-cafe204.json")))!;string key=s.InitialItem!.Key;
  Plugin.Catalog=new(){Sources=new(){s}};Plugin.Sources=new(){{s.Id,s}};Plugin.Unlocks.Clear();Plugin.Objectives.Clear();Plugin.ResourceOK=_=>true;Plugin.ResourceStatus=null;Plugin.ResourcePrerequisitesReady=true;Plugin.Enabled.Value=true;
  Plugin.Areas=new(){{"cafe",new(){Id="cafe",Audited=true,Bundle="scene",Sources=new(){s.Id}}}};
  GlobalReferences.Instance=new();GlobalReferences.Instance.MapDynamicData.m_mapAreaVisitedData["cafe"]=new(){m_hasVisited=true};
  var data=GlobalReferences.Instance.DataStore.Data!;data.Pointer=new(613);data.m_boolVariables.Add(new(){GUID="PV_NightTimeSwitch",Data=true});SceneManager.Scenes.Clear();
  var r=new RuntimeState();void Refresh(){Time.unscaledTime+=1;r.Invalidate();r.Flush();}RoomStatus R()=>r.Evaluate(new(){MapAreaMetadata=new(){name="cafe"}}).Status;
  E(InitialItemQuality.Unavailable,r.ReadInitialItem(key).Quality,"before snapshot not missing");Refresh();E(InitialItemQuality.Missing,r.ReadInitialItem(key).Quality,"complete snapshot missing");E(RoomStatus.Remaining,R(),"unloaded finite obligation red");
  var entry=new PersistentDataObject{GUID=key,Data=new ItemPickup.PersistentData{m_itemsRemaining=0}};data.m_dataEntries.Add(entry);r.StateKeyChanged(key);E(InitialItemQuality.Unavailable,r.ReadInitialItem(key).Quality,"key notification revokes missing fastpath");E(RoomStatus.Complete,R(),"newly inserted zero becomes blue");
  entry.Data=null;Refresh();E(InitialItemQuality.InitializedNull,r.ReadInitialItem(key).Quality,"initialized not absent");E(RoomStatus.Remaining,R(),"initialized fixed reward red");
  entry.Data=new LorePickup.PersistentData{m_pickedUp=false};Refresh();E(InitialItemQuality.InvalidType,r.ReadInitialItem(key).Quality,"wrong native type");E(RoomStatus.Original,R(),"wrong type protected");
  entry.Data=new ItemPickup.PersistentData{m_itemsRemaining=0};data.m_dataEntries.Add(new(){GUID=key,Data=entry.Data});Refresh();E(InitialItemQuality.Conflict,r.ReadInitialItem(key).Quality,"equal duplicate rejected");E(RoomStatus.Original,R(),"duplicate protected");data.m_dataEntries.RemoveAt(1);
  data.m_dataEntries.Add(null!);Refresh();E(InitialItemQuality.Unavailable,r.ReadInitialItem(key).Quality,"null row invalidates complete snapshot");E(RoomStatus.Original,R(),"malformed unrelated row cannot support absence");data.m_dataEntries.RemoveAt(1);
  data.m_dataEntries.Add(new(){GUID=""});Refresh();E(InitialItemQuality.Unavailable,r.ReadInitialItem(key).Quality,"empty identity invalidates snapshot");data.m_dataEntries.RemoveAt(1);
  entry.Data=new ItemPickup.PersistentData{m_itemsRemaining=-1};Refresh();E(RoomStatus.Original,R(),"negative quantity rejected");entry.Data=new ItemPickup.PersistentData{m_itemsRemaining=2};Refresh();E(RoomStatus.Original,R(),"unexpected quantity rejected");
  entry.Data=new ItemPickup.PersistentData{m_itemsRemaining=0,ThrowOnCast=true};Refresh();E(InitialItemQuality.ReadFailure,r.ReadInitialItem(key).Quality,"native read fault");E(RoomStatus.Original,R(),"read fault not zero");
  data.m_dataEntries.Clear();data.m_boolVariables[0].Data=false;Refresh();E(RoomStatus.Complete,R(),"inactive missing no red");data.m_boolVariables[0].Data=true;data.m_boolVariables.Add(new(){GUID="PV_NightTimeSwitch",Data=false});Refresh();E(RoomStatus.Original,R(),"conflicting activation fails closed");data.m_boolVariables.RemoveAt(1);Refresh();E(RoomStatus.Remaining,R(),"valid activation recovers");
  r.Reset();E(InitialItemQuality.Unavailable,r.ReadInitialItem(key).Quality,"same pointer reset epoch invalidated");Refresh();E(RoomStatus.Remaining,R(),"same pointer new snapshot fresh");GlobalReferences.Instance.DataStore.Data=new(){Pointer=new(614)};E(InitialItemQuality.Unavailable,r.ReadInitialItem(key).Quality,"new slot pointer invalidated");GlobalReferences.Instance.DataStore.Data=data;r.Reset();Refresh();
  var old=data.m_dataEntries;data.m_dataEntries=new();E(InitialItemQuality.Unavailable,r.ReadInitialItem(key).Quality,"list identity change invalidated");data.m_dataEntries=old;Refresh();
  Plugin.ResourceStatus=_=>false;r.ResourcesChanged(s.Obligation!.ResourceFiles.Keys,true);E(RoomStatus.Original,R(),"changed source resource rejected");Plugin.ResourceStatus=null;r.ResourcesChanged(s.Obligation.ResourceFiles.Keys,true);Refresh();
  long rev=r.Revision;for(int i=0;i<1000;i++){Time.unscaledTime+=0.3f;r.Tick();}E(rev,r.Revision,"stable snapshots not repeatedly rebuilt");
  File.WriteAllText(Path.Combine(AppContext.BaseDirectory,"initial-item204-runtime-results.json"),JsonSerializer.Serialize(new{count,compiledFullRuntimeState=true,managedNativeSubstitutes=true,gameExecuted=false,results=rows},new JsonSerializerOptions{WriteIndented=true}));Console.WriteLine($"InitialItem204 PASS {count} full RuntimeState checks (native substitutes)");
 }
}
