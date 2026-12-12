using Godot;
using Speedway.Core;
namespace Speedway.Game;

internal static class RiderFinish
{
    public static void Helmet(Node3D head, StandardMaterial3D shell, TeamKit kit)
        => new RaceHelmet(head, shell, kit).Build();

    public static void Leathers(Node3D torso, TeamKit kit)
    {
        var lining=Geo.Paint("24282b",.84f);
        var binding=Geo.Paint(kit.Secondary,.63f);
        Geo.Loft(torso,[(.275f,.099f,.086f,0),(.3f,.091f,.078f,0),
            (.323f,.073f,.065f,0)],lining,40);
        for(int side=-1;side<=1;side+=2)
        {
            var cap=Geo.Sphere(torso,new(.058f,.049f,.096f),new(side*.153f,.197f,-.015f),lining);
            cap.Rotation=new Vector3(0,0,side*.28f);
            Geo.Curve(torso,[new(side*.10f,.251f,.077f),new(side*.144f,.229f,.066f),
                new(side*.174f,.202f,.043f)],.0035f,binding);
        }
    }

    public static void Plate(Node3D parent,float side,TeamKit kit)
    {
        // Layered race graphics printed on the rear mudguard, just above the shell.
        var ivory=Geo.Paint("f0ede2",.54f);
        var ink=Geo.Paint("222832",.65f);
        float x=side*.132f;
        foreach(var (y,z,h,length,material) in new[]{
            (.626f,.61f,.037f,.33f,ink),(.639f,.61f,.024f,.31f,ivory),
            (.608f,.80f,.028f,.18f,Geo.Paint(kit.Secondary,.57f))})
        {
            var mesh=new SurfaceTool(); mesh.Begin(Mesh.PrimitiveType.Triangles);
            Vector3 a=new(x,y,z-length/2), b=new(x,y+h,z-length/2+.066f);
            Vector3 c=new(x,y+h,z+length/2), d=new(x,y,z+length/2-.066f);
            foreach(var v in new[]{a,b,c,a,c,d})mesh.AddVertex(v);
            mesh.GenerateNormals();
            var decal=(StandardMaterial3D)material.Duplicate();
            decal.CullMode=BaseMaterial3D.CullModeEnum.Disabled;
            Geo.Mesh(parent,mesh.Commit(),decal); x+=side*.0008f;
        }
    }
}
