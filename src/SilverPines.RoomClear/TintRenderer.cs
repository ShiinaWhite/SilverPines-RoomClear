using UnityEngine;
using Object=UnityEngine.Object;

namespace RoomClear;

internal static class TintRenderer
{
    private sealed record Binding(int AreaId, MeshRenderer Renderer, MaterialPropertyBlock Original, MaterialPropertyBlock Applied)
    {
        public long Revision=-1;
        public IntPtr Material;
        public RoomStatus Status;
        public Color Mixed;
        public MaterialPropertyBlock? Check;
    }
    private static readonly Dictionary<int,Binding> bindings=new();
    private static readonly Dictionary<int,HashSet<int>> byArea=new();
    private static readonly Dictionary<int,MapArea3D> known=new();
    private static readonly Dictionary<int,string> areaNames=new();
    private static readonly Dictionary<int,bool> visited=new();
    private static readonly HashSet<int> inactive=new(),pending=new(),forced=new(),activeViews=new();
    private static readonly List<int> work=new(),dead=new();
    internal static bool HasVisibleViews=>activeViews.Count>0;
    private static int baseColor, color;
    private static readonly Dictionary<int,Map3D> maps=new();
    internal static void Register(Map3D map,bool active=true)
    {
        if(map?.m_mapAreas3D==null) return;
        foreach(var pair in maps)if(pair.Value==map){if(active){inactive.Remove(pair.Key);if(known.ContainsKey(pair.Key))activeViews.Add(pair.Key);}else{inactive.Add(pair.Key);activeViews.Remove(pair.Key);pending.Remove(pair.Key);forced.Remove(pair.Key);}}
        foreach(var area in map.m_mapAreas3D) if(area!=null)
        {
            int id=area.GetInstanceID();maps[id]=map;
            if(active){inactive.Remove(id);if(known.ContainsKey(id))activeViews.Add(id);}else{inactive.Add(id);activeViews.Remove(id);pending.Remove(id);forced.Remove(id);}
        }
    }
    internal static void Queue(MapArea3D area,bool refreshed=false)
    {
        if(area==null)return;
        int id=area.GetInstanceID();known[id]=area;
        if(refreshed || !areaNames.ContainsKey(id))areaNames[id]=area.MapAreaMetadata?.name??"";
        if(!inactive.Contains(id)){pending.Add(id);activeViews.Add(id);}
        if(refreshed)forced.Add(id);
    }
    internal static void MarkAllDirty()
    {foreach(int id in activeViews)pending.Add(id);}
    internal static void MarkAreasDirty(IEnumerable<string> areas)
    {
        var names=new HashSet<string>(areas,StringComparer.Ordinal);
        foreach(var pair in areaNames)if(activeViews.Contains(pair.Key) && names.Contains(pair.Value))pending.Add(pair.Key);
    }
    internal static void WatchVisited()
    {
        if(Plugin.State==null)return;
        foreach(int id in activeViews)
        {
            if(!areaNames.TryGetValue(id,out string? name))continue;
            bool current=Plugin.State.IsVisited(name);
            if(!visited.TryGetValue(id,out bool old) || old!=current){visited[id]=current;pending.Add(id);}
        }
    }
    internal static void Apply(MapArea3D area,bool refreshed=false)
    {
        if(area==null) return;
        try
        {
            known[area.GetInstanceID()]=area;
            if(!areaNames.ContainsKey(area.GetInstanceID()))areaNames[area.GetInstanceID()]=area.MapAreaMetadata?.name??"";
            if(!inactive.Contains(area.GetInstanceID()))activeViews.Add(area.GetInstanceID());
            var result=Plugin.State?.Evaluate(area);
            if(Plugin.State!=null)visited[area.GetInstanceID()]=Plugin.State.IsVisited(areaNames[area.GetInstanceID()]);
            if(!Plugin.Enabled.Value || !float.IsFinite(Plugin.Strength.Value) || Plugin.Strength.Value<=0 || result==null || result.Status==RoomStatus.Original || area.m_floorMode!=FloorMode.Active)
            { Restore(area); return; }
            if(area.m_shapeRenderer!=null || area.m_materialSwapMeshes==null) { Restore(area); return; }
            if(baseColor==0) { baseColor=Shader.PropertyToID("_BaseColor"); color=Shader.PropertyToID("_Color"); }
            foreach(var renderer in area.m_materialSwapMeshes)
            {
                if(renderer==null) continue;
                int id=renderer.GetInstanceID();
                var materials=renderer.sharedMaterials;
                // The native Refresh assigns the fill to material 0, border to material 1.
                if(materials==null || materials.Length==0 || materials[0]==null) { Restore(area); return; }
                var material=materials[0];
                if(!material.HasProperty(baseColor) && !material.HasProperty(color)) { Restore(area); return; }
                var ordinary=material;
                if((int)area.m_state==3)
                {
                    if(!maps.TryGetValue(area.GetInstanceID(),out var map) || map==null)
                    {map=area.GetComponentInParent<Map3D>();if(map!=null)maps[area.GetInstanceID()]=map;}
                    if(map==null) { Restore(area); return; }
                    var visuals=map.VisualsSettings;
                    // Exact ordinary-visited material selection from native Refresh. Active
                    // swaps only the building/region fill; Path retains its native material.
                    ordinary=(int)area.m_type switch
                    {
                        0=>(int)area.m_spacialType==1?visuals.m_buildingMaterial:visuals.m_pathMaterial,
                        1=>visuals.m_buildingMaterial,
                        3=>visuals.m_regionMaterial,
                        _=>null
                    };
                    if(ordinary==null || !ordinary.HasProperty(baseColor) && !ordinary.HasProperty(color)) { Restore(area); return; }
                }
                if(!bindings.TryGetValue(id,out var b))
                {
                    var original=new MaterialPropertyBlock(); renderer.GetPropertyBlock(original,0);
                    var applied=new MaterialPropertyBlock(); renderer.GetPropertyBlock(applied,0);
                    int areaId=area.GetInstanceID();
                    b=new Binding(areaId,renderer,original,applied); bindings.Add(id,b);
                    if(!byArea.TryGetValue(areaId,out var set)) byArea[areaId]=set=new();
                    set.Add(id);
                }
                long revision=Plugin.State?.Revision??0;
                var originalColor=ordinary.HasProperty(baseColor)?ordinary.GetColor(baseColor):ordinary.GetColor(color);
                var alpha=material.HasProperty(baseColor)?material.GetColor(baseColor).a:material.GetColor(color).a;
                bool remaining=result.Status==RoomStatus.Remaining;
                var tint=Plugin.ParseColor(remaining?Plugin.RemainingColor.Value:Plugin.CompleteColor.Value,remaining);
                var mixed=Color.Lerp(originalColor,tint,Math.Clamp(Plugin.Strength.Value*tint.a,0f,1f));
                mixed.a=alpha;
                if(!refreshed && b.Material==material.Pointer && b.Status==result.Status && b.Mixed==mixed)
                {
                    // Confirm the actual property block is still ours. A changed
                    // revision alone cannot justify rewriting an identical color.
                    b.Check??=new MaterialPropertyBlock();renderer.GetPropertyBlock(b.Check,0);
                    if((!material.HasProperty(baseColor) || b.Check.GetColor(baseColor)==mixed) && (!material.HasProperty(color) || b.Check.GetColor(color)==mixed))continue;
                }
                if(material.HasProperty(baseColor)) b.Applied.SetColor(baseColor,mixed);
                if(material.HasProperty(color)) b.Applied.SetColor(color,mixed);
                renderer.SetPropertyBlock(b.Applied,0);
                b.Revision=revision; b.Material=material.Pointer; b.Status=result.Status; b.Mixed=mixed;
            }
        }
        catch(Exception ex) { Plugin.Warn("map-tint",ex); Restore(area); }
    }
    internal static void Reapply()
    {
        if(pending.Count==0)return;
        work.Clear();work.AddRange(pending);pending.Clear();
        for(int i=0;i<work.Count;i++)
        {
            int id=work[i];bool refresh=forced.Remove(id);
            if(!known.TryGetValue(id,out var area))continue;
            if(area==null){known.Remove(id);maps.Remove(id);areaNames.Remove(id);visited.Remove(id);inactive.Remove(id);activeViews.Remove(id);continue;}
            if(!inactive.Contains(id))Apply(area,refresh);
        }
        dead.Clear();foreach(var pair in bindings)if(pair.Value.Renderer==null)dead.Add(pair.Key);
        foreach(int id in dead)
        {
            var binding=bindings[id];bindings.Remove(id);
            if(byArea.TryGetValue(binding.AreaId,out var set))set.Remove(id);
        }
    }
    internal static void Restore(MapArea3D area)
    {
        int areaId;
        try { areaId=area.GetInstanceID(); }
        catch(Exception ex) { Plugin.Warn("restore-lookup",ex); throw; }
        if(!byArea.TryGetValue(areaId,out var ids)) return;
        foreach(int id in ids)
        {
            if(!bindings.TryGetValue(id,out var binding)) continue;
            try { if(binding.Renderer!=null) binding.Renderer.SetPropertyBlock(binding.Original,0); }
            catch(Exception ex) { Plugin.Warn("restore-area",ex); }
            bindings.Remove(id);
        }
        byArea.Remove(areaId);
    }
    internal static void RestoreAll(bool forgetViews=true)
    {
        foreach(var b in bindings.Values)
            try { if(b.Renderer!=null) b.Renderer.SetPropertyBlock(b.Original,0); }
            catch(Exception ex) { Plugin.Warn("restore-all",ex); }
        bindings.Clear();byArea.Clear();pending.Clear();forced.Clear();work.Clear();dead.Clear();
        if(forgetViews){known.Clear();maps.Clear();areaNames.Clear();visited.Clear();inactive.Clear();activeViews.Clear();}
    }
}
