using RoomClear;
using UnityEngine;
static class Performance191Tests
{
    public static void Run(Action<bool,string> e)
    {
        void E(bool value,string label)=>e(value,"1.9.1 "+label);
        var policy=new ObligationSpec{Version=1,Proof=new(){"synthetic contract"},Acquisition="Collider2D",OwnershipReliable=true,RewardLifetime="Finite",LifecycleCertain=true,ResourceFiles=new(){{"proof","hash"}}};
        var s=new SourceSpec{Id="s",Scene="scene",Kind="Item",Keys=new(){"s-key"},AcquisitionVerified=true,Obligation=policy};
        var t=new SourceSpec{Id="t",Scene="scene",Kind="Item",Keys=new(){"t-key"},AcquisitionVerified=true,Obligation=new(){Version=1,Proof=new(){"synthetic"},Acquisition="Collider2D",OwnershipReliable=true,RewardLifetime="Finite",LifecycleCertain=true}};
        var a=new AreaSpec{Id="a",Bundle="scene",Audited=true,Sources=new(){s.Id}};var b=new AreaSpec{Id="b",Bundle="scene",Audited=true,Sources=new(){t.Id}};
        Plugin.Catalog=new(){Areas=new(){a,b},Sources=new(){s,t},Files=new(){{"scene","hash"},{"proof","hash"}}};Plugin.Areas=new(){{a.Id,a},{b.Id,b}};Plugin.Sources=new(){{s.Id,s},{t.Id,t}};Plugin.Unlocks.Clear();Plugin.Objectives.Clear();
        Plugin.Enabled.Value=true;Plugin.ResourcePrerequisitesReady=true;Plugin.ResourceOK=_=>true;Plugin.IncludePermanentAccessUnlocks.Value=true;Plugin.IncludeSpecialExplorationObjectives.Value=true;
        var sd=new ItemPickup.PersistentData{m_itemsRemaining=0};var td=new ItemPickup.PersistentData{m_itemsRemaining=0};var se=new PersistentDataObject{GUID="s-key",Data=sd};var te=new PersistentDataObject{GUID="t-key",Data=td};
        var data=new SaveData{Pointer=new(501),m_dataEntries=new(){se,te}};GlobalReferences.Instance=new(){DataStore=new(){Data=data}};
        foreach(string id in new[]{"a","b"})GlobalReferences.Instance.MapDynamicData.m_mapAreaVisitedData[id]=new(){m_hasVisited=true};
        RuntimeState state=new();RoomResult R(string id="a")=>state.Evaluate(new(){MapAreaMetadata=new(){name=id}});
        E(R().Status==RoomStatus.Complete,"stable verified source complete");var keep=R("b");
        data.m_dataEntries.EntryReads=0;
        for(int i=0;i<100;i++){state.RequestBinding();state.ObjectivesChanged();}
        E(data.m_dataEntries.EntryReads==0,"presentation bursts do not synchronously scan state");state.Flush();E(data.m_dataEntries.EntryReads==2,"one snapshot after coalesced burst");
        data.m_dataEntries.EntryReads=0;state.Flush();E(data.m_dataEntries.EntryReads==0,"no-op flush does not rebuild snapshot");
        // Settle scheduled presentation rereads, then prove idle stays quiescent.
        Time.unscaledTime+=.6f;state.Tick();Time.unscaledTime+=1;state.Tick();data.m_dataEntries.EntryReads=0;
        for(int i=0;i<100;i++){Time.unscaledTime+=.3f;state.Tick();}E(data.m_dataEntries.EntryReads==0,"settled idle has no native snapshots");
        TintRenderer.HasVisibleViews=true;GameDifficultyManager.CurrentDifficulty.Flags=143;Time.unscaledTime+=.3f;state.Tick();E(state.DifficultyFlags==143,"visible lightweight condition watch catches an unnotified difficulty change");GameDifficultyManager.CurrentDifficulty.Flags=141;Time.unscaledTime+=.3f;state.Tick();TintRenderer.HasVisibleViews=false;data.m_dataEntries.EntryReads=0;
        sd.m_itemsRemaining=1;state.Invalidate();sd.m_itemsRemaining=0;state.Invalidate();state.Tick(false);E(data.m_dataEntries.EntryReads==0,"Update stages changes without an early snapshot");state.Flush();E(R().Status==RoomStatus.Complete,"late flush reads the final distinct state change in the burst");
        keep=R("b");sd.m_itemsRemaining=2;data.m_dataEntries.EntryReads=0;state.Observe(new(){m_persistentData=se,ItemAmount=2});
        E(R().Status==RoomStatus.Remaining,"exact observed record invalidates own state");E(ReferenceEquals(keep,R("b")),"unaffected area result retained");E(data.m_dataEntries.EntryReads==0,"exact record update avoids full persistent scan");
        data.m_dataEntries.Add(new(){GUID="s-key",Data=new ItemPickup.PersistentData{m_itemsRemaining=0}});state.Observe(new(){m_persistentData=se,ItemAmount=0});R();E(state.ReadObjective("s-key")?.Type=="Conflict","record-count change falls back and preserves typed duplicate conflict");data.m_dataEntries.RemoveAt(2);state.Invalidate();R();
        var identicalData=new ItemPickup.PersistentData{m_itemsRemaining=sd.m_itemsRemaining};var identical=new PersistentDataObject{GUID="s-key",Data=identicalData};data.m_dataEntries.Add(identical);state.Invalidate();R();identicalData.m_itemsRemaining=0;state.Observe(new(){m_persistentData=identical,ItemAmount=0});R();E(state.ReadObjective("s-key")?.Type=="Conflict","initially identical duplicate keys cannot use the local fast path");data.m_dataEntries.RemoveAt(2);state.Invalidate();R();
        td.m_itemsRemaining=3;state.StateKeyChanged("unknown-scope");data.m_dataEntries.EntryReads=0;E(R("b").Status==RoomStatus.Remaining,"unknown scope safely falls back to full refresh");E(data.m_dataEntries.EntryReads==2,"fallback rebuilt complete snapshot");
        bool? proof=null;Plugin.ResourceStatus=file=>file=="proof"?proof:true;sd.m_itemsRemaining=0;td.m_itemsRemaining=0;state=new();
        E(R().Status==RoomStatus.Original,"pending evidence never caches completion");data.m_dataEntries.EntryReads=0;proof=true;state.ResourcesChanged(new[]{"proof"});E(R().Status==RoomStatus.Complete,"verification success invalidates affected result");E(data.m_dataEntries.EntryReads==0,"resource completion does not reread native DataStore");
        proof=false;state.ResourcesChanged(new[]{"proof"});E(R().Status==RoomStatus.Original,"failed verification revokes affected completion");
        a.Sources.Add(t.Id);td.m_itemsRemaining=1;state.Invalidate();E(R().Status==RoomStatus.Remaining,"verified remaining takes priority over failed neighbour proof");a.Sources.Remove(t.Id);
        proof=null;state.ResourcesChanged(new[]{"proof"});state.Reset();E(R().Status==RoomStatus.Original,"session during verification stays pending");
        GlobalReferences.Instance.DataStore.Data=new(){Pointer=new(502),m_dataEntries=new(){new(){GUID="s-key",Data=new ItemPickup.PersistentData{m_itemsRemaining=1}},te}};state.Reset();proof=true;state.ResourcesChanged(new[]{"proof"});E(R().Status==RoomStatus.Remaining,"late resource result evaluates current slot not previous completion");
        Plugin.ResourcePrerequisitesReady=false;E(R().Status==RoomStatus.Original,"global shared prerequisite gates all colors");Plugin.ResourcePrerequisitesReady=true;
        state.CoffeeRewardChanged();state.ObjectivesChanged();state.Reset();Time.unscaledTime+=10;state.Tick();long revision=state.Revision;Time.unscaledTime+=10;state.Tick();E(state.Revision==revision,"reset cancels all old delayed rereads");
        ((ItemPickup.PersistentData)GlobalReferences.Instance.DataStore.Data!.m_dataEntries[0].Data!).m_itemsRemaining=0;
        var objective=new ObjectiveSpec{Id="191-objective",EvidenceVersion=1,Evidence=new(){"synthetic"},Strategy="Native",IconGUID="191-icon",AreaRefs=new(){"a"},ResourceFiles=new(){{"objective","hash"}},Discovery=new(){Kind="IconDiscovered",Key="191-icon"},Completion=new(){Kind="IconCleared",Key="191-icon"}};
        Plugin.Catalog.Objectives=new(){objective};Plugin.Catalog.AreaObjectiveRefs=new(){{"a",new(){objective.Id}}};Plugin.Objectives=new(){{objective.Id,objective}};GlobalReferences.Instance.MapDynamicData.m_mapIconStates["191-icon"]=MapIconState.Discovered|MapIconState.Cleared;
        bool? objectiveProof=null;Plugin.ResourceStatus=file=>file=="objective"?objectiveProof:true;
        foreach(bool access in new[]{false,true})foreach(bool special in new[]{false,true})
        {
            Plugin.IncludePermanentAccessUnlocks.Value=access;Plugin.IncludeSpecialExplorationObjectives.Value=special;objectiveProof=null;state=new();
            E(R().Status==(special?RoomStatus.Original:RoomStatus.Complete),"four-mode pending resource gate");
            Plugin.IncludeSpecialExplorationObjectives.Value=!special;state.ObjectiveConfigurationChanged();E(R().Status==(!special?RoomStatus.Original:RoomStatus.Complete),"configuration switches safely during verification");
            objectiveProof=true;state.ResourcesChanged(new[]{"objective"});E(R().Status==RoomStatus.Complete,"late resource result follows current configuration");
        }
        Plugin.ResourceStatus=null;
    }
}
