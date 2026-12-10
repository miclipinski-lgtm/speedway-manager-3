using Godot;
using Speedway.Core;
namespace Speedway.Game;

internal static class RiderFinish
{
    // A curved laminate shield with a TPU goggle frame and wraparound strap.
    // The field-coloured shell remains visible from the back of the race pack.
    public static void Helmet(Node3D head, StandardMaterial3D shell, TeamKit kit)
    {
        var liner = Geo.Paint("161c22", .88f);
        var white = Geo.Paint("e7e8de", .41f);
        var lens = Geo.Paint("385665", .14f, .55f);
        var trim = Geo.Paint(kit.Secondary, .42f);
        var rings = new (float,float,float,float)[] {
            (-.107f,.081f,.091f,-.012f),(-.086f,.104f,.119f,.001f),
            (-.046f,.123f,.148f,.006f),(.015f,.131f,.154f,.004f),
            (.073f,.121f,.141f,.012f),(.11f,.096f,.116f,.016f),
            (.137f,.053f,.066f,.016f),(.145f,.005f,.008f,.014f)
        };
        Geo.Loft(head, rings, shell, 48);
        Geo.Loft(head,[(-.079f,.121f,.14f,.003f),(-.070f,.126f,.145f,.003f),
            (-.059f,.126f,.147f,.003f)],white,48);
        for (int side=-1; side<=1; side+=2)
        {
            Geo.Curve(head,[new(side*.115f,.061f,.065f),new(side*.125f,.036f,.002f),
                new(side*.111f,.007f,-.083f)],.009f,liner);
            Geo.Curve(head,[new(side*.064f,-.088f,-.171f),new(side*.106f,-.071f,-.115f),
                new(side*.119f,-.048f,-.053f)],.016f,shell);
            Geo.Curve(head,[new(side*.030f,.130f,.061f),new(side*.057f,.137f,.005f),
                new(side*.072f,.108f,-.071f)],.006f,white);
            Geo.Curve(head,[new(side*.076f,.108f,-.066f),new(side*.084f,.097f,-.080f)],.007f,liner);
        }
        var shield = new SurfaceTool(); shield.Begin(Mesh.PrimitiveType.Triangles);
        var top = new Vector3[25]; var bottom = new Vector3[25];
        for (int i=0; i<top.Length; i++)
        {
            float a = Mathf.Lerp(-1.16f,1.16f,i/24f);
            float x=Mathf.Sin(a)*.131f, z=-Mathf.Cos(a)*.156f-.006f;
            top[i]=new(x,.036f+.006f*Mathf.Cos(a),z);
            bottom[i]=new(x,-.025f+.009f*Mathf.Exp(-Mathf.Abs(a)*5),z);
            if (i==0) continue;
            foreach(var point in new[]{bottom[i-1],top[i-1],top[i],bottom[i-1],top[i],bottom[i]})
                shield.AddVertex(point);
        }
        shield.GenerateNormals();
        lens.CullMode=BaseMaterial3D.CullModeEnum.Disabled;
        Geo.Mesh(head,shield.Commit(),lens);
        Geo.Curve(head,top,.006f,liner); Geo.Curve(head,bottom,.005f,liner);
        Geo.Box(head,new(.132f,.024f,.039f),new(0,-.082f,-.167f),shell,.009f);
        for(int i=-2;i<=2;i++)
            Geo.Box(head,new(.009f,.013f,.002f),new(i*.016f,-.083f,-.187f),liner,.001f);
        for(int side=-1;side<=1;side+=2)
            Geo.Curve(head,[new(side*.113f,.058f,-.054f),new(side*.099f,.081f,-.128f),
                new(side*.077f,.076f,-.193f)],.009f,shell);
        var peak = new SurfaceTool(); peak.Begin(Mesh.PrimitiveType.Triangles);
        Vector3 tip = new(0,.071f,-.201f);
        Vector3 left = new(-.091f,.077f,-.180f), right = new(.091f,.077f,-.180f);
        Vector3 backLeft = new(-.103f,.085f,-.097f), backRight = new(.103f,.085f,-.097f);
        foreach(var p in new[]{left,tip,right,left,right,backRight,left,backRight,backLeft})peak.AddVertex(p);
        peak.GenerateNormals(); var peakMaterial=(StandardMaterial3D)shell.Duplicate();
        peakMaterial.CullMode=BaseMaterial3D.CullModeEnum.Disabled;
        Geo.Mesh(head,peak.Commit(),peakMaterial);
        Geo.Curve(head,[left,tip,right],.003f,trim);
    }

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
