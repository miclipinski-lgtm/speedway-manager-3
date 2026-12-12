using Godot;
namespace Speedway.Game;

// All supporters share one of three low-poly silhouettes. UV.x selects the fabric,
// skin or hair in the shader. UV.y weights arm movement separately from the torso.
internal sealed class StadiumCrowd
{
    readonly Node3D bowl;
    readonly Color home, trim;
    readonly Random random = new(8825);
    readonly record struct Pose(Transform3D Transform, Color Color, Color Details);
    readonly List<Pose>[] groups = Enumerable.Range(0, 4*6).Select(_ => new List<Pose>()).ToArray();
    readonly Color[] shirts = new[] {"203041", "e4e6e3", "303138", "27425c", "787a7c", "a84530", "1f1f20", "406a78" }.Select(hex => new Color(hex)).ToArray();

    public StadiumCrowd(Node3D bowl, Color home, Color trim)
    {
        this.bowl = bowl;
        this.home = home;
        this.trim = trim;
    }

    public void Row(Vector3 a, Vector3 b, int sector, int row)
    {
        int count = Math.Max(1, Mathf.RoundToInt(a.DistanceTo(b)/.57f));
        Vector3 inward = Vector3.Up.Cross(b-a).Normalized();
        var basis = Basis.LookingAt(-inward);
        int start = sector/4*4;
        bool standing = sector % 5 == 2 || row >= 9 && sector % 3 == 1;
        float density = sector % 6 == 3 ? .56f : standing ? .96f : .86f;
        for (int i=0; i<count; i++)
        {
            var point = a.Lerp(b,(i+.5f)/count);
            var team = sector % 3 == 1 ? trim : home;
            groups[start].Add(new(new(basis,point),team.Darkened(.17f).SrgbToLinear(),Colors.Black));
            if (random.NextSingle() > density) continue;
            float size = .87f+random.NextSingle()*.2f;
            float width = .91f+random.NextSingle()*.16f;
            int variant = standing ? (random.NextSingle() < .24f ? 3 : 2) : 1;
            var facing = basis.Rotated(Vector3.Up,(random.NextSingle()-.5f)*.7f);
            var pose = new Transform3D(facing.ScaledLocal(new(width,size,width)),point+inward*(variant==1?.09f:.305f));
            var color = random.NextSingle() < .53f ? shirts[random.Next(shirts.Length)] : random.NextSingle()<.5f ? team : home;
            var details = new Color(random.NextSingle(),random.NextSingle(),random.NextSingle(),random.NextSingle());
            groups[start+variant].Add(new(pose,color.Darkened(random.NextSingle()*.22f).SrgbToLinear(),details));
        }
    }

    public int Finish()
    {
        var material = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/stadium_fans.gdshader") };
        material.SetShaderParameter("trim",trim);
        material.SetShaderParameter("home",home);
        var meshes = Enumerable.Range(0,4).Select(Person).ToArray();
        int seats=0;
        for (int j=0; j<groups.Length; j++)
        {
            var group = groups[j];
            if (group.Count == 0) continue;
            if (j%4 == 0) seats += group.Count;
            var instances = new MultiMesh { TransformFormat=MultiMesh.TransformFormatEnum.Transform3D, UseColors=true,
                UseCustomData=true, Mesh=meshes[j%4], InstanceCount=group.Count };
            for (int i=0; i<group.Count; i++)
            {
                instances.SetInstanceTransform(i,group[i].Transform);
                instances.SetInstanceColor(i,group[i].Color);
                instances.SetInstanceCustomData(i,group[i].Details);
            }
            bowl.AddChild(new MultiMeshInstance3D { Multimesh=instances, MaterialOverride=material,
                CastShadow=GeometryInstance3D.ShadowCastingSetting.Off, ExtraCullMargin=.25f });
        }
        return seats;
    }

    static ArrayMesh Person(int variant)
    {
        var mesh = new SurfaceTool();
        mesh.Begin(Mesh.PrimitiveType.Triangles);
        void Band(Vector3 a, Vector3 b, float bottom, float top, int material, float depth=1, int n=5)
        {
            var axis=(b-a).Normalized();
            var x=axis.Cross(Vector3.Back).Normalized();
            var z=x.Cross(axis);
            void Emit(int i, bool upper)
            {
                float angle = Mathf.Tau*i/n;
                var normal = x*Mathf.Cos(angle)+z*Mathf.Sin(angle)*depth;
                var p = (upper?b:a) + normal*(upper?top:bottom);
                mesh.SetNormal(normal.Normalized());
                mesh.SetUV(new(material,variant==3 ? Mathf.SmoothStep(1.34f,1.93f,p.Y) : 0));
                mesh.AddVertex(p);
            }
            for (int i=0; i<n; i++)
            {
                Emit(i,false); Emit(i+1,false); Emit(i,true);
                Emit(i,true); Emit(i+1,false); Emit(i+1,true);
            }
        }
        if (variant == 0)
        {
            Band(new(0,.35f,0),new(0,.45f,0),.245f,.24f,0,1,6);
            Band(new(0,.4f,-.2f),new(0,.82f,-.26f),.25f,.215f,0,.2f,6);
            Band(new(0,.82f,-.26f),new(0,.845f,-.26f),.215f,0,0,.2f,6);
        }
        else
        {
            float y=variant==1?.43f:.82f;
            Band(new(0,y,0),new(0,y+.275f,.06f),.18f,.185f,1,.77f,6);
            Band(new(0,y+.275f,.06f),new(0,y+.53f,.09f),.185f,.228f,1,.69f,6);
            Band(new(0,y+.53f,.09f),new(0,y+.606f,.1f),.228f,.067f,1,.74f,6);
            Band(new(0,y+.59f,.1f),new(0,y+.715f,.115f),.07f,.115f,2,1.04f,6);
            Band(new(0,y+.715f,.115f),new(0,y+.83f,.1f),.115f,.102f,2,1.04f,6);
            Band(new(0,y+.815f,.1f),new(0,y+.895f,.1f),.115f,.017f,3,1.08f,6);
            foreach (float side in new[]{-1f,1f})
            {
                var elbow = new Vector3(.255f*side,y+(variant==3?.76f:.28f),.13f);
                var wrist = new Vector3((variant==3?.332f:.12f)*side,y+(variant==3?1.00f:.125f),variant==3?.14f:.31f);
                Band(new(.163f*side,y+.502f,.072f),elbow,.083f,.06f,1);
                Band(elbow,wrist,.058f,.034f,2);
                Band(new(.083f*side,y+.09f,0),new(.12f*side,.36f,.25f),.102f,.087f,4);
                Band(new(.12f*side,.36f,.25f),new(.105f*side,.035f,.255f),.082f,.05f,4);
            }
            if (variant==3)
            {
                Band(new(-.42f,1.86f,.14f),new(.42f,1.86f,.14f),.083f,.083f,5,.25f,4);
            }
        }
        mesh.Index();
        return mesh.Commit();
    }
}