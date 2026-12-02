// Isolated managed doubles: exercise the real TintRenderer without loading Unity/Interop.
namespace UnityEngine
{
    public class Object
    {
        public bool Destroyed;
        public static bool operator ==(Object? a,Object? b){bool an=ReferenceEquals(a,null)||a.Destroyed,bn=ReferenceEquals(b,null)||b.Destroyed;return an||bn?an==bn:ReferenceEquals(a,b);}
        public static bool operator !=(Object? a,Object? b)=>!(a==b);
        public override bool Equals(object? o)=>ReferenceEquals(this,o);
        public override int GetHashCode()=>System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(this);
    }
    public record struct Color(float r,float g,float b,float a)
    {
        public static Color Lerp(Color x,Color y,float t)=>new(x.r+(y.r-x.r)*t,x.g+(y.g-x.g)*t,x.b+(y.b-x.b)*t,x.a+(y.a-x.a)*t);
    }
    public static class Shader {public static int PropertyToID(string n)=>n=="_BaseColor"?1:2;}
    public class Material:Object
    {
        static int serial;public IntPtr Pointer=new(++serial);public Color Color;
        public Material(Color c){Color=c;}public bool HasProperty(int k)=>true;public Color GetColor(int k)=>Color;
    }
    public class MaterialPropertyBlock
    {
        public Dictionary<int,Color> Colors=new();
        public void SetColor(int k,Color v)=>Colors[k]=v;
        public Color GetColor(int k)=>Colors.GetValueOrDefault(k);
    }
    public class MeshRenderer:Object
    {
        public static int MaterialReads,Writes,Reads;
        static int serial;int id=++serial;private Material[] materials=Array.Empty<Material>();public Material[] sharedMaterials {get{MaterialReads++;return materials;}set=>materials=value;}public Dictionary<int,MaterialPropertyBlock> Blocks=new();
        public int GetInstanceID()=>id;
        public void GetPropertyBlock(MaterialPropertyBlock b,int slot){if(Destroyed)throw new Exception("destroyed renderer read");Reads++;b.Colors=Blocks.TryGetValue(slot,out var v)?new(v.Colors):new();}
        public void SetPropertyBlock(MaterialPropertyBlock b,int slot){if(Destroyed)throw new Exception("destroyed renderer write");Writes++;Blocks[slot]=new(){Colors=new(b.Colors)};}
    }
}
namespace RoomClear
{
    using UnityEngine;
    enum FloorMode {Active,Below}
    class MapArea3D:UnityEngine.Object
    {
        static int serial;int id=++serial;public int m_state=2,m_type=1,m_spacialType=0;public FloorMode m_floorMode;
        public Metadata MapAreaMetadata=new();
        public object? m_shapeRenderer;public MeshRenderer[] m_materialSwapMeshes=Array.Empty<MeshRenderer>();public Map3D? Parent;
        public int GetInstanceID()=>id;public T? GetComponentInParent<T>() where T:class=>Parent as T;
    }
    class Map3D:UnityEngine.Object
    {
        public MapArea3D[] m_mapAreas3D=Array.Empty<MapArea3D>();public Visuals VisualsSettings=new();
    }
    class Visuals
    {
        public Material m_buildingMaterial=new(new(.5f,.45f,.38f,1));
        public Material m_pathMaterial=new(new(.4f,.5f,.6f,1));
        public Material m_regionMaterial=new(new(.38f,.46f,.51f,1));
    }
    class Setting<T> {public T Value;public Setting(T value){Value=value;}}
    class State
    {
        public long Revision;public RoomStatus Status=RoomStatus.Complete;
        public int Evaluations,VisitedReads;
        public bool Visited=true;public bool IsVisited(string id){VisitedReads++;return Visited;}
        public RoomResult Evaluate(MapArea3D area){Evaluations++;return new(Visited?Status:RoomStatus.Original,"fake native world");}
    }
    class Metadata {public string name="area";}
    static class Plugin
    {
        public static State? State=new();public static Setting<bool> Enabled=new(true);
        public static Setting<float> Strength=new(.55f);public static Setting<string> RemainingColor=new("red"),CompleteColor=new("blue");
        public static Color ParseColor(string v,bool rem)=>rem?new(.86f,.46f,.48f,1):new(.43f,.67f,.88f,1);
        public static void Warn(string k,Exception ex)=>throw new Exception(k,ex);
    }
}
