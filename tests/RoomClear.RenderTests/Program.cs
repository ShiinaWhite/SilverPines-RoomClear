using RoomClear;
using UnityEngine;
int checks=0;
void E(bool pass,string label){if(!pass)throw new Exception(label);checks++;}
var map=new Map3D();var native=new Material(new(.5f,.45f,.38f,.7f));var yellow=new Material(new(.925f,.804f,.1f,.7f));
var renderer=new MeshRenderer{sharedMaterials=new[]{native,new Material(new(0,0,0,1))}};
var initial=new MaterialPropertyBlock();initial.SetColor(99,new(.1f,.2f,.3f,.4f));renderer.SetPropertyBlock(initial,0);
var border=new MaterialPropertyBlock();border.SetColor(2,new(1,1,0,1));renderer.SetPropertyBlock(border,1);
var area=new MapArea3D{m_materialSwapMeshes=new[]{renderer},Parent=map};map.m_mapAreas3D=new[]{area};TintRenderer.Register(map);
Color Fill()=>renderer.Blocks[0].Colors[1];
foreach(var status in new[]{RoomStatus.Complete,RoomStatus.Remaining})
foreach(int type in new[]{0,1,3})
{
    Plugin.State!.Status=status;Plugin.State.Revision++;area.m_type=type;
    var normal=type==0?map.VisualsSettings.m_pathMaterial:type==1?map.VisualsSettings.m_buildingMaterial:map.VisualsSettings.m_regionMaterial;
    native.Color=normal.Color with{a=.7f};area.m_state=2;renderer.sharedMaterials[0]=native;TintRenderer.Apply(area,true);var outside=Fill();
    area.m_state=3;renderer.sharedMaterials[0]=yellow;TintRenderer.Apply(area,true);
    E(Fill()==outside,$"Active/visited consistent for {status} type {type}");
    E(Fill().a==.7f,"preserved selected native material alpha");
    var expected=Color.Lerp(normal.Color,Plugin.ParseColor("",status==RoomStatus.Remaining),.55f) with{a=.7f};
    E(Fill()==expected,"yellow Active material never contaminates tint");
    for(int i=0;i<5;i++){Plugin.State.Revision++;TintRenderer.Apply(area);E(Fill()==expected,"no cumulative blending");}
    // Native Refresh may clear the block while keeping the same material pointer.
    renderer.SetPropertyBlock(new(),0);TintRenderer.Apply(area,true);E(Fill()==expected,"native same-material refresh reapplies fill");
    E(renderer.Blocks[0].Colors[99]==initial.Colors[99],"unrelated original fill block property preserved");
    E(renderer.Blocks[1].Colors[2]==border.Colors[2],"border slot never changed");
    E(yellow.Color==new Color(.925f,.804f,.1f,.7f),"shared Active material unchanged");
}
Plugin.State!.Status=RoomStatus.Original;TintRenderer.Apply(area);E(!renderer.Blocks[0].Colors.ContainsKey(1),"unknown restores native fill");
Plugin.State.Status=RoomStatus.Complete;area.m_floorMode=FloorMode.Below;TintRenderer.Apply(area);E(!renderer.Blocks[0].Colors.ContainsKey(1),"other floors protected");
area.m_floorMode=FloorMode.Active;area.m_shapeRenderer=new();TintRenderer.Apply(area);E(!renderer.Blocks[0].Colors.ContainsKey(1),"unsupported shape protected");
area.m_shapeRenderer=null;TintRenderer.Apply(area);Plugin.Enabled.Value=false;TintRenderer.Apply(area);E(!renderer.Blocks[0].Colors.ContainsKey(1),"disable restores block");
Plugin.Enabled.Value=true;TintRenderer.Apply(area);TintRenderer.RestoreAll();E(!renderer.Blocks[0].Colors.ContainsKey(1),"reload/unload restores block");
Performance191Tests.Run(E);
Console.WriteLine($"PASS {checks} real TintRenderer checks using managed Unity doubles; no game code executed.");
