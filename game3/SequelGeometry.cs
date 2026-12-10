using Godot;
namespace Speedway.Game;

// Authored geometry, in metres. Static pieces are merged by material, not drawn as hundreds of separate primitives.
internal static class Geo
{
    static readonly Dictionary<string,StandardMaterial3D> paints=[];
    public static StandardMaterial3D Paint(string hex,float rough=.65f,float metallic=0)
    {
        string key=hex+rough+"/"+metallic;
        if(!paints.TryGetValue(key,out var m))paints[key]=m=new(){AlbedoColor=new(hex),Roughness=rough,Metallic=metallic};
        return m;
    }
    public static MeshInstance3D Mesh(Node3D p,Mesh mesh,Material material,Vector3 pos=default,Vector3 rotation=default,Vector3? scale=null)
    {var n=new MeshInstance3D{Mesh=mesh,MaterialOverride=material,Position=pos,Rotation=rotation,Scale=scale??Vector3.One};p.AddChild(n);return n;}
    public static MeshInstance3D Box(Node3D p,Vector3 size,Vector3 pos,Material m,float bevel=.025f)
        =>Mesh(p,Rounded(size,Math.Min(bevel,Math.Min(size.X,Math.Min(size.Y,size.Z))*.45f)),m,pos);
    public static MeshInstance3D Sphere(Node3D p,Vector3 size,Vector3 pos,Material m)
        =>Mesh(p,new SphereMesh{Radius=1,Height=2,RadialSegments=40,Rings=24},m,pos,scale:size);
    public static MeshInstance3D Tube(Node3D p,Vector3 a,Vector3 b,float radius,Material m,int sides=16)
    {var n=Mesh(p,new CylinderMesh{TopRadius=radius,BottomRadius=radius,Height=a.DistanceTo(b),RadialSegments=sides},m,(a+b)*.5f);n.Quaternion=new(Vector3.Up,(b-a).Normalized());return n;}
    public static void Curve(Node3D p,Vector3[] points,float radius,Material material)
    {for(int i=1;i<points.Length;i++)Tube(p,points[i-1],points[i],radius,material);}
    public static void Torus(Node3D p,float radius,float tube,Vector3 pos,Material m,Vector3 rotation=default,int segments=72)
        =>Mesh(p,new TorusMesh{InnerRadius=radius-tube,OuterRadius=radius+tube,Rings=segments,RingSegments=12},m,pos,rotation);
    public static ArrayMesh Rounded(Vector3 size,float radius,int resolution=5)
    {
        var st=new SurfaceTool();st.Begin(Godot.Mesh.PrimitiveType.Triangles);var half=size*.5f;var core=half-Vector3.One*radius;
        foreach(var axis in new[]{Vector3.Right,Vector3.Left,Vector3.Up,Vector3.Down,Vector3.Forward,Vector3.Back})
        {
            var u=Math.Abs(axis.Y)>.5f?Vector3.Right:Vector3.Up;var v=axis.Cross(u);
            Vector3 P(float x,float y){var q=axis+u*x+v*y;q*=half;var c=q.Clamp(-core,core);return c+(q-c).Normalized()*radius;}
            for(int i=0;i<resolution;i++)for(int j=0;j<resolution;j++)
            {
                float x=i*2f/resolution-1,y=j*2f/resolution-1,x2=(i+1)*2f/resolution-1,y2=(j+1)*2f/resolution-1;
                var a=P(x,y);var b=P(x2,y);var c=P(x2,y2);var d=P(x,y2);
                foreach(var q in new[]{a,c,b,a,d,c}){var clamped=q.Clamp(-core,core);st.SetNormal((q-clamped).Normalized());st.SetUV(new(x,y));st.AddVertex(q);}
            }
        }
        st.Index();return st.Commit();
    }
    public static MeshInstance3D Loft(Node3D parent,(float Y,float X,float Z,float Shift)[] rings,Material mat,int sides=40)
    {
        var st=new SurfaceTool();st.Begin(Godot.Mesh.PrimitiveType.Triangles);
        Vector3 P(int r,int s){var q=rings[r];float a=Mathf.Tau*s/sides;return new(Mathf.Cos(a)*q.X,q.Y,Mathf.Sin(a)*q.Z+q.Shift);}
        float V(int r)=>(rings[r].Y-rings[0].Y)/(rings[^1].Y-rings[0].Y);
        void Emit(int ring,int slice)
        {
            var q=rings[ring];
            float angle=Mathf.Tau*slice/sides;
            var circumferential=new Vector3(-Mathf.Sin(angle)*q.X,0,Mathf.Cos(angle)*q.Z);
            var vertical=P(Math.Min(ring+1,rings.Length-1),slice)-P(Math.Max(0,ring-1),slice);
            st.SetNormal(vertical.Cross(circumferential).Normalized());
            st.SetUV(new Vector2(slice/(float)sides,V(ring)));
            st.AddVertex(P(ring,slice));
        }
        for(int r=0;r<rings.Length-1;r++)for(int i=0;i<sides;i++){
            Emit(r,i);Emit(r+1,i+1);Emit(r+1,i);
            Emit(r,i);Emit(r,i+1);Emit(r+1,i+1);
        }
        st.Index();return Mesh(parent,st.Commit(),mat);
    }
    public static void Merge(Node3D parent)
    {
        var parts=parent.GetChildren().OfType<MeshInstance3D>().Where(m=>m.Mesh is not null).ToArray();if(parts.Length<2)return;
        var combined=new ArrayMesh();
        foreach(var group in parts.GroupBy(p=>p.MaterialOverride))
        {
            var st=new SurfaceTool();st.Begin(Godot.Mesh.PrimitiveType.Triangles);st.SetMaterial(group.Key);
            foreach(var part in group)for(int s=0;s<part.Mesh.GetSurfaceCount();s++)st.AppendFrom(part.Mesh,s,part.Transform);
            st.Index();st.Commit(combined);
        }
        foreach(var part in parts){parent.RemoveChild(part);part.QueueFree();}
        parent.AddChild(new MeshInstance3D{Mesh=combined});
    }
    public static Label3D Text(Node3D parent,string text,Vector3 pos,float size,Color color,Vector3 rotation=default)
    {var l=new Label3D{Text=text,Position=pos,FontSize=80,PixelSize=size/80,Modulate=color,OutlineSize=0,Shaded=true,Rotation=rotation};parent.AddChild(l);return l;}
    public static void MergeStaticTree(Node3D parent)
    {
        var parts=parent.FindChildren("*","MeshInstance3D",true,false).OfType<MeshInstance3D>().ToArray();
        var surfaces=new List<(MeshInstance3D Part,int Surface,Material? Material)>();
        foreach(var part in parts)for(int s=0;s<part.Mesh.GetSurfaceCount();s++)surfaces.Add((part,s,part.MaterialOverride??part.Mesh.SurfaceGetMaterial(s)));
        var combined=new ArrayMesh();var inverse=parent.GlobalTransform.AffineInverse();
        foreach(var group in surfaces.GroupBy(s=>s.Material))
        {var st=new SurfaceTool();st.Begin(Godot.Mesh.PrimitiveType.Triangles);st.SetMaterial(group.Key);foreach(var s in group)st.AppendFrom(s.Part.Mesh,s.Surface,inverse*s.Part.GlobalTransform);st.Index();st.Commit(combined);}
        foreach(var part in parts){part.GetParent().RemoveChild(part);part.QueueFree();}parent.AddChild(new MeshInstance3D{Mesh=combined});
    }
}
