using Godot;
using Speedway.Core;
namespace Speedway.Game;
public partial class RiderVisor : Control
{
    public Bike? Bike {get;set;}
    public double Rain {get;set;}
    public override void _Draw()
    {
        float dirt=(float)Math.Clamp(Bike?.RoostLoad??0,0,1);
        DrawRect(new Rect2(0,0,Size.X,5),new Color(.025f,.035f,.03f,.65f));
        DrawRect(new Rect2(0,Size.Y-7,Size.X,7),new Color(.025f,.035f,.03f,.8f));
        for(int i=0;i<12;i++)
        {
            var p=new Vector2(Size.X*(.07f+(i*.317f)% .87f),Size.Y*(.12f+(i*.213f)%.73f));
            if(dirt>.04)DrawCircle(p,1.2f+(i%3)*1.3f,new Color(.23f,.16f,.09f,dirt*.42f));
            if(Rain>.12)DrawLine(p,p+new Vector2(-2,6),new Color(.8f,.9f,1,(float)Math.Min(.35,Rain*.15)),1,true);
        }
    }
}
