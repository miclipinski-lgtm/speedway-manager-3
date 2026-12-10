using Godot;
using Speedway.Core;
namespace Speedway.Game;

// One flat 2D print is sampled by the torso material and follows its actual curved surface.
public partial class SuitMarkings : Node2D
{
    public string Surname="",RaceNumber="",Sponsor="GRAVIX";
    public Color Ink=Colors.White,Accent=new("f0c95a");
    readonly SystemFont font=new(){FontNames=["Bahnschrift","Arial"],FontWeight=700,FontStretch=80};
    public static string FamilyName(string name)=>name.Split(' ',StringSplitOptions.RemoveEmptyEntries).LastOrDefault()?.ToUpperInvariant()??"";
    public static int Fit(Font font,string text,int requested,float width)
    {while(requested>16&&font.GetStringSize(text,fontSize:requested).X>width)requested--;return requested;}
    public static ShaderMaterial CreateMaterial(Node3D scene,Starter rider,TeamKit kit)
    {
        var print=new SubViewport{Name="KevlarPrint_"+rider.Number,Size=new(512,768),Disable3D=true,TransparentBg=true,RenderTargetUpdateMode=SubViewport.UpdateMode.Once};scene.AddChild(print);
        var color=new Color(kit.Primary);bool pale=color.R*.3+color.G*.59+color.B*.11>.55;
        print.AddChild(new SuitMarkings{Surname=FamilyName(rider.Rider.Name),RaceNumber=rider.Number.ToString(),Ink=pale?new("17212a"):new("f1f2eb"),Accent=new(kit.Secondary)});
        var material=new ShaderMaterial{Shader=GD.Load<Shader>("res://Shaders/kevlar.gdshader")};material.SetShaderParameter("primary",color);material.SetShaderParameter("secondary",new Color(kit.Secondary));material.SetShaderParameter("has_back_print",true);material.SetShaderParameter("back_print",print.GetTexture());return material;
    }
    public override void _Draw()
    {
        int nameSize=Fit(font,Surname,55,452),numberSize=Fit(font,RaceNumber,440,390);
        DrawStringOutline(font,new(26,102),Surname,HorizontalAlignment.Center,460,nameSize,2,new Color(.025f,.035f,.04f,.8f));
        DrawString(font,new(26,102),Surname,HorizontalAlignment.Center,460,nameSize,Ink);
        DrawLine(new(78,133),new(434,133),Accent,5,true);
        DrawStringOutline(font,new(28,547),RaceNumber,HorizontalAlignment.Center,456,numberSize,5,new Color(.025f,.035f,.04f,.65f));
        DrawString(font,new(28,547),RaceNumber,HorizontalAlignment.Center,456,numberSize,Ink);
        DrawString(font,new(56,675),Sponsor,HorizontalAlignment.Center,400,43,Accent);
    }
}
