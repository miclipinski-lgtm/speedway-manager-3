using Godot;
using Speedway.Core;
namespace Speedway.Game;

internal static class StadiumScenery
{
    static ImageTexture? foliage;
    static readonly PlaneMesh Fabric = new() {
        Size=new(2.4f,1.42f), Orientation=PlaneMesh.OrientationEnum.Z, SubdivideWidth=17, SubdivideDepth=6
    };

    public static void Flag(Node3D bowl, Vector3 origin, TeamKit kit, int sector)
    {
        var top = origin+Vector3.Up*4.25f;
        Geo.Tube(bowl,origin,top,.035f,Geo.Paint("76858b",.45f,.68f),7);
        var fabric = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/stadium_flags.gdshader") };
        fabric.SetShaderParameter("base",new Color(kit.Primary));
        fabric.SetShaderParameter("stripe",new Color(kit.Secondary));
        fabric.SetShaderParameter("phase",sector*1.63f);
        Geo.Mesh(bowl,Fabric,fabric,top+new Vector3(1.16f,-.79f,.31f),new(0,-.26f,0));
    }

    // Reuse a mipmapped alpha-cutout crown across two staggered tree lines. Each
    // tree has crossed vertical cards, so it remains volumetric from above the track.
    public static void Grow(Node3D bowl, TrackState track, float back)
    {
        var random = new Random((int)track.SurfaceSeed);
        var mesh = new QuadMesh { Size = new(1,1) };
        var material = new StandardMaterial3D { AlbedoTexture=foliage??=Canopy(), VertexColorUseAsAlbedo=true,
            CullMode=BaseMaterial3D.CullModeEnum.Disabled, Transparency=BaseMaterial3D.TransparencyEnum.AlphaScissor,
            AlphaScissorThreshold=.36f, Roughness=.98f, ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded };
        const int count=174;
        var trees = new MultiMesh { TransformFormat=MultiMesh.TransformFormatEnum.Transform3D, Mesh=mesh,
            UseColors=true, InstanceCount=count*2 };
        for(int i=0; i<count; i++)
        {
            double d=(i+random.NextSingle()*.9)*track.Length/count;
            double offset=back+10+random.NextSingle()*13+(i%3)*8;
            var p=track.Position(d,(track.WidthAt(d)+track.Width)*.5+offset,false);
            float h=10+random.NextSingle()*9;
            float w=h*(.55f+random.NextSingle()*.52f);
            float angle=random.NextSingle()*Mathf.Pi;
            var tint = new Color("759056").Lerp(new Color("315345"),random.NextSingle()).SrgbToLinear();
            for(int j=0; j<2; j++)
            {
                var basis=new Basis(Vector3.Up,angle+j*Mathf.Pi/2).ScaledLocal(new(w,h,1));
                trees.SetInstanceTransform(i*2+j,new(basis,new(p.X,h*.5f-.25f,p.Z)));
                trees.SetInstanceColor(i*2+j,tint);
            }
        }
        bowl.AddChild(new MultiMeshInstance3D { Multimesh=trees, MaterialOverride=material,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off });
    }

    static ImageTexture Canopy()
    {
        const int size=384;
        var pixels = new byte[size*size*4];
        var random = new Random(3519);
        void Disc(int x,int y,int radius,byte tone)
        {
            for(int dy=-radius; dy<=radius; dy++)
            {
                int width=(int)Math.Sqrt(radius*radius-dy*dy);
                for(int dx=-width; dx<=width; dx++)
                {
                    if ((uint)(x+dx)>=size || (uint)(y+dy)>=size) continue;
                    int at=((y+dy)*size+x+dx)*4;
                    pixels[at]=pixels[at+1]=pixels[at+2]=tone;
                    pixels[at+3]=255;
                }
            }
        }
        for(int i=136; i<size; i++) Disc(192,i,(i-105)/38+1,60);
        for(int i=0; i<270; i++)
        {
            float angle=random.NextSingle()*Mathf.Tau;
            float radius=MathF.Sqrt(random.NextSingle());
            float x=192+MathF.Cos(angle)*radius*142;
            float y=153+MathF.Sin(angle)*radius*119+.0018f*(x-192)*(x-192);
            int tone=(int)(222-y*.29f)+random.Next(-42,30);
            for (int j=0;j<90;j++)
            {
                float a=random.NextSingle()*Mathf.Tau;
                float r=random.NextSingle()*22;
                float dy=r*MathF.Sin(a);
                Disc((int)(x+r*MathF.Cos(a)),(int)(y+dy),random.Next(1,6),
                    (byte)Math.Clamp(tone-dy*1.3f+random.Next(-16,17),30,255));
            }
        }
        using var img=Image.CreateFromData(size,size,false,Image.Format.Rgba8,pixels);
        img.GenerateMipmaps();
        return ImageTexture.CreateFromImage(img);
    }
}