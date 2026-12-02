using RoomClear;
using UnityEngine;
static class Performance191Tests
{
    public static void Run(Action<bool,string> e)
    {
        void E(bool value,string label)=>e(value,"1.9.1 "+label);
        TintRenderer.RestoreAll();Plugin.Enabled.Value=true;Plugin.State=new();
        var r=new MeshRenderer{sharedMaterials=new[]{new Material(new(.4f,.5f,.6f,.7f))}};
        var a=new MapArea3D{m_materialSwapMeshes=new[]{r},m_type=0};var m=new Map3D{m_mapAreas3D=new[]{a}};a.Parent=m;TintRenderer.Register(m);
        for(int i=0;i<100;i++)TintRenderer.Queue(a,true);
        int calls=Plugin.State.Evaluations;TintRenderer.Reapply();E(Plugin.State.Evaluations-calls==1,"same-frame repeated queue evaluates once");
        int writes=MeshRenderer.Writes,reads=MeshRenderer.MaterialReads;
        for(int i=0;i<100;i++){TintRenderer.WatchVisited();TintRenderer.Reapply();}
        E(MeshRenderer.MaterialReads==reads,"unchanged visible visited watch performs no renderer getter");E(MeshRenderer.Writes==writes,"unchanged visible map performs no writes");
        Plugin.State.Revision++;TintRenderer.MarkAllDirty();TintRenderer.Reapply();E(MeshRenderer.Writes==writes,"revision alone does not rewrite valid same color");
        r.SetPropertyBlock(new(),0);writes=MeshRenderer.Writes;TintRenderer.MarkAllDirty();TintRenderer.Reapply();E(MeshRenderer.Writes==writes+1,"unobserved property overwrite detected on next legitimate render work");
        r.SetPropertyBlock(new(),0);writes=MeshRenderer.Writes;TintRenderer.Queue(a,true);TintRenderer.Reapply();E(MeshRenderer.Writes==writes+1,"native refresh forces repair");
        TintRenderer.Register(m,false);calls=Plugin.State.Evaluations;reads=MeshRenderer.MaterialReads;writes=MeshRenderer.Writes;int visits=Plugin.State.VisitedReads;
        for(int i=0;i<100;i++){TintRenderer.WatchVisited();TintRenderer.MarkAllDirty();TintRenderer.Reapply();}
        E(Plugin.State.Evaluations==calls,"closed map not evaluated");E(MeshRenderer.MaterialReads==reads,"closed map no material getters");E(MeshRenderer.Writes==writes,"closed map no writes");E(Plugin.State.VisitedReads==visits,"closed map no visited polling");
        Plugin.State.Status=RoomStatus.Remaining;TintRenderer.Register(m,true);TintRenderer.Queue(a,true);TintRenderer.Reapply();E(MeshRenderer.Writes==writes+1,"reopen safely reapplies current state");
        Plugin.State.Visited=false;TintRenderer.WatchVisited();TintRenderer.Reapply();E(!r.Blocks[0].Colors.ContainsKey(1),"Quick Map unvisited transition restores native block");
        Plugin.State.Visited=true;TintRenderer.WatchVisited();TintRenderer.Reapply();E(r.Blocks[0].Colors.ContainsKey(1),"Quick Map visit transition renders without full presentation event");
        TintRenderer.RestoreAll(false);E(!r.Blocks[0].Colors.ContainsKey(1),"disable restores without forgetting live views");TintRenderer.MarkAllDirty();TintRenderer.Reapply();E(r.Blocks[0].Colors.ContainsKey(1),"reenable can restore tints without a new map presentation");
        a.m_floorMode=FloorMode.Below;TintRenderer.Queue(a,true);TintRenderer.Reapply();E(!r.Blocks[0].Colors.ContainsKey(1),"floor deactivation restores");
        a.m_floorMode=FloorMode.Active;TintRenderer.Queue(a,true);TintRenderer.Reapply();E(r.Blocks[0].Colors.ContainsKey(1),"floor activation rebinds");
        r.Destroyed=true;var replacement=new MeshRenderer{sharedMaterials=new[]{new Material(new(.4f,.5f,.6f,.7f))}};a.m_materialSwapMeshes=new[]{replacement};
        TintRenderer.Queue(a,true);TintRenderer.Reapply();E(replacement.Blocks[0].Colors.ContainsKey(1),"destroyed renderer replaced safely");
        TintRenderer.Queue(a,true);a.Destroyed=true;TintRenderer.Reapply();TintRenderer.MarkAllDirty();TintRenderer.Reapply();E(true,"destroyed view pruned without native access");
        TintRenderer.RestoreAll();E(!replacement.Blocks[0].Colors.ContainsKey(1),"unload restores alive replacement");
    }
}
