using RoomClear;
using UnityEngine;

internal static class Update206Tests
{
    internal static void Run(Action<bool,string> check)
    {
        const string key="Downtown_Ship_Interior:33a6c44a-8ef4-4645-9b97-ca130ce10f1b:InteractableCommand:0";
        var s=new SourceSpec{Id="Downtown_Ship_Interior/300/Container/0",Kind="Container",Keys=new(){key},
            Obligation=new(){Version=1,Proof=new(){"fixture"},Acquisition="Collider2D",OwnershipReliable=true,RewardLifetime="Finite",LifecycleCertain=true}};
        Plugin.Catalog=new(){Sources=new(){s}}; Plugin.Sources=new(){{s.Id,s}};
        Plugin.Unlocks.Clear();Plugin.Objectives.Clear();Plugin.ResourceOK=_=>true;Plugin.ResourceStatus=null;
        Plugin.ResourcePrerequisitesReady=true;Plugin.Enabled.Value=true;
        Plugin.Areas=new(){{"a",new(){Id="a",Audited=true,Bundle="scene",Sources=new(){s.Id}}}};
        GlobalReferences.Instance=new();
        var refs=GlobalReferences.Instance;
        var native=new InteractableLootContainerCommand.PersistentData{m_generatedLoot=true,m_loot=new(){m_amount=1}};
        refs.MapDynamicData.m_mapAreaVisitedData["a"]=new(){m_hasVisited=false};
        refs.DataStore.Data=new(){Pointer=new(206),m_dataEntries=new(){new(){GUID=key,Data=native}}};
        var state=new RuntimeState();
        void Expect(RoomStatus expected,string message)
        {
            Time.unscaledTime+=1;
            check(state.Evaluate(new(){MapAreaMetadata=new(){name="a"}}).Status==expected,"update206 "+message);
        }
        Expect(RoomStatus.Original,"known but unvisited");
        refs.MapDynamicData.m_mapAreaVisitedData["a"].m_hasVisited=true;
        state.RequestBinding();Expect(RoomStatus.Remaining,"visited");
        native.m_loot.m_amount=0;
        state.Invalidate();state.Invalidate();Expect(RoomStatus.Complete,"nested generation and reset invalidations");
        var duplicate=new InteractableLootContainerCommand.PersistentData{m_generatedLoot=true,m_loot=new(){m_amount=2}};
        refs.DataStore.Data.m_dataEntries.Insert(0,new(){GUID=key,Data=duplicate});
        state.Invalidate();Expect(RoomStatus.Original,"duplicate native records zero last");
        refs.DataStore.Data.m_dataEntries.Reverse();
        state.Invalidate();Expect(RoomStatus.Original,"duplicate native records positive last");
        state.Reset();refs.DataStore.Data=new(){Pointer=new(207),m_dataEntries=new(){new(){GUID=key,Data=duplicate}}};
        state.Reset();Expect(RoomStatus.Remaining,"checkpoint populated then reloaded");
        refs.DataStore.Data.m_dataEntries.Clear();state.Reset();Expect(RoomStatus.Original,"missing after rollback");
        refs.DataStore.Data.m_dataEntries.Add(new(){GUID=key,Data=new ItemPickup.PersistentData{m_itemsRemaining=0}});
        state.Invalidate();Expect(RoomStatus.Original,"wrong type");
    }
}
