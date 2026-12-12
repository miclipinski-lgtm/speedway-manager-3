using Godot;
using Speedway.Core;
namespace Speedway.Game;

internal static class GrandstandDetails
{
    static readonly BoxMesh Unit = new();
    static void Panel(Node3D parent, Vector3 size, Vector3 at, Material material, float tilt=0)
        => Geo.Mesh(parent,Unit,material,at,new(tilt,0,0),size);

    public static void Build(Node3D arena, float length, float edge, float depth, float backHeight, TeamKit kit, bool firstLeague)
    {
        var navy = Geo.Paint("202a31",.61f,.22f);
        var steel = Geo.Paint("7b848b",.48f,.65f);
        var primary = Geo.Paint(kit.Primary,.61f);
        var trim = Geo.Paint(kit.Secondary,.56f);
        var white = Geo.Paint("dbdede",.54f,.24f);
        var glass = Geo.Paint("426576",.17f,.71f);
        for (int side=0; side<(firstLeague?2:1); side++)
        {
            float span=length*(side==0?.97f:.72f);
            float reach=depth+2.7f;
            float underside=backHeight+3.45f;
            var roof = new Node3D { Position=new(0,0,(side==0?-1:1)*(edge+depth+.75f)),
                RotationDegrees=new(0,180*side,0) };
            arena.AddChild(roof);

            // One sloping, cantilevered roof above the upper tier with deep open triangular ribs.
            Panel(roof,new(span,.20f,reach),new(0,underside+.47f,reach*.5f),navy,-.065f);
            Panel(roof,new(span+.25f,.135f,reach+.22f),new(0,underside+.64f,reach*.5f),steel,-.065f);
            float lip=underside+.47f+reach*.0325f;
            Panel(roof,new(span+.28f,1.04f,.25f),new(0,lip-.14f,reach),primary);
            Panel(roof,new(span+.3f,.14f,.27f),new(0,lip-.61f,reach),trim);
            Panel(roof,new(span+.3f,.09f,.27f),new(0,lip+.36f,reach),white);
            for (float z=1; z<reach; z+=2.6f)
                Panel(roof,new(span,.115f,.135f),new(0,lip-(reach-z)*.065f-.18f,z),steel);
            int bays=(int)Math.Ceiling(span/7);
            for (int i=0; i<=bays; i++)
            {
                float x=(i/(float)bays-.5f)*span;
                Panel(roof,new(.27f,underside,.32f),new(x,underside*.5f,0),navy);
                Panel(roof,new(.12f,.135f,reach),new(x,underside-.55f,reach*.5f),steel,-.152f);
                for (int j=0; j<8; j++)
                {
                    Vector3 Rib(int point)
                    {
                        float f=point/8f;
                        return new(x, point%2==0?underside-.55f + reach*(f-.5f)*.152f : lip-(1-f)*reach*.065f-.13f,reach*f);
                    }
                    Geo.Tube(roof,Rib(j),Rib(j+1),.057f,steel,6);
                }
                Panel(roof,new(.12f,.12f,reach),new(x,underside+.78f,reach*.5f),white,-.065f);
            }
            if (side==0)
            {
                var label = Geo.Text(roof,kit.Mark.ToUpperInvariant(),new(0,lip-.10f,reach+.145f),.84f,Colors.White);
                label.Shaded = false;
                float width = span*.55f;
                Panel(roof,new(width,underside,5.2f),new(0,underside*.5f,-2.62f),primary);
                Panel(roof,new(width+.8f,.17f,5.8f),new(0,underside+.19f,-2.5f),trim);
                for(float x=-width*.5f+1.6f; x<width*.5f-1; x+=3.14f)
                {
                    Panel(roof,new(3.13f,1.91f,.18f),new(x,backHeight+1.97f,.06f),navy);
                    Panel(roof,new(2.97f,1.72f,.06f),new(x,backHeight+1.97f,.18f),glass);
                    Panel(roof,new(.055f,1.78f,.06f),new(x,backHeight+1.97f,.225f),white);
                }
                Panel(roof,new(width,.55f,.21f),new(0,backHeight+.8f,.19f),navy);
                Geo.Text(roof,"PARK MASZYN",new(0,backHeight+.8f,.31f),.37f,Colors.White);
            }
        }
    }

    public static void Floodlight(Node3D arena,Vector3 position,float height)
    {
        var tower = new Node3D { Position = position };
        arena.AddChild(tower);
        tower.LookAt(Vector3.Zero,Vector3.Up,true);
        var steel = Geo.Paint("62707a",.48f,.48f);
        var dark = Geo.Paint("242c34",.58f,.39f);
        var lamp = Geo.Paint("dbe7f1",.33f);
        lamp.EmissionEnabled=true;
        lamp.Emission=new("fff3dc");
        lamp.EmissionEnergyMultiplier=1.45f;
        foreach(float side in new[]{-1f,1f})
        {
            Geo.Tube(tower,new(side*.76f,0,0),new(side*.42f,height,0),.095f,steel,8);
            for(int y=0; y<height-1; y+=2)
            {
                float w=.76f-.34f*y/height;
                Geo.Tube(tower,new(-side*w,y,0),new(side*(w-.027f),y+2,0),.036f,steel,6);
            }
        }
        Panel(tower,new(4.5f,.14f,1.8f),new(0,height-.58f,-.2f),dark);
        var rack = new Node3D { Position = new(0,height+.63f,0), RotationDegrees=new(18,0,0) };
        tower.AddChild(rack);
        Panel(rack,new(4.4f,2.1f,.14f),Vector3.Zero,dark);
        for (int row=0; row<3; row++)
        for (int col=0; col<6; col++)
        {
            var p = new Vector3((col-2.5f)*.714f,(row-1)*.674f,.13f);
            Panel(rack,new(.64f,.58f,.27f),p,steel);
            Panel(rack,new(.54f,.48f,.06f),p+Vector3.Back*.15f,lamp);
        }
    }
}