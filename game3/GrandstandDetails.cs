using Godot;
namespace Speedway.Game;

internal static class GrandstandDetails
{
    // Box entries and glazing sit behind the covered straight at terrace height.
    public static void Build(Node3D arena, float length, float z, StandardMaterial3D steel, StandardMaterial3D primary, StandardMaterial3D accent)
    {
        var back = new Node3D { Position=new(0,0,z-7.4f) };
        arena.AddChild(back);
        var masonry=primary;
        var frames=Geo.Paint("303b45",.49f,.38f);
        var roof=accent;
        var glass=Geo.Paint("55727a",.22f,.48f);
        float width=Math.Clamp(length*.52f,25,48);
        Geo.Box(back,new(width,3.3f,4.6f),new(0,5.55f,0),masonry,.04f);
        Geo.Box(back,new(width+1.5f,.27f,5.8f),new(0,7.27f,.18f),roof,.035f);
        for(float x=-width/2+1.55f;x<width/2-1.1f;x+=3.15f)
        {
            Geo.Box(back,new(2.91f,1.78f,.09f),new(x,5.98f,2.335f),frames,.02f);
            Geo.Box(back,new(2.73f,1.58f,.08f),new(x,5.99f,2.406f),glass,.02f);
            Geo.Box(back,new(.052f,1.65f,.05f),new(x,5.99f,2.47f),steel,.008f);
        }
        var sign=Geo.Paint("26353b",.74f);
        Geo.Box(back,new(width,.62f,.16f),new(0,4.57f,2.40f),sign,.024f);
        Geo.Text(back,"PARK MASZYN",new(0,4.57f,2.50f),.40f,new Color("ede4d1"));
        for(float x=-length/2+1;x<length/2;x+=4)
        {
            Geo.Tube(back,new(x,7.97f,2.2f),new(x,8.42f,12.1f),.055f,steel,8);
            Geo.Tube(back,new(x,7.45f,8.4f),new(x,8.42f,12.1f),.047f,steel,8);
        }
        Geo.Tube(back,new(-length/2,8.42f,12.1f),new(length/2,8.42f,12.1f),.082f,steel,8);
    }
}
