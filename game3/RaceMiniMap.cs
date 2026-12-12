using Godot;
using Speedway.Core;
namespace Speedway.Game;

public partial class RaceMiniMap : Control
{
    public bool Compact {get;set;}
    readonly StyleBoxFlat background=new() {
        BgColor=new("09131ed9"),CornerRadiusTopLeft=5,CornerRadiusTopRight=5,
        CornerRadiusBottomLeft=5,CornerRadiusBottomRight=5
    };
    readonly Vector2[] inside=new Vector2[97],outside=new Vector2[97],line=new Vector2[97];
    TrackState? mappedTrack;
    Vector2 mappedSize;
    public MatchSession? Session {get;set;}
    public int? SelectedNumber {get;set;}
    public Action<int>? RiderSelected {get;set;}
    public int VisibleRiders {get;private set;}
    public Vector2[] DotPositions {get;private set;}=[];
    Vector2 Project(double distance,double lane)
    {
        var t=Session!.Track;var p=t.Position(distance,lane,false);
        float ex=(float)(t.Straight/2+t.Radius+Math.Max(t.BendWidth,t.SecondBendWidth)/2+2),ez=(float)(t.Radius+Math.Max(t.BendWidth,t.SecondBendWidth)/2+2);
        float scale=Math.Min((Size.X-20)/(2*ex),(Size.Y-20)/(2*ez));
        return Size/2+new Vector2(p.X,p.Z)*scale;
    }
    public override void _Ready(){CustomMinimumSize=new(220,Compact?109:140);MouseDefaultCursorShape=CursorShape.PointingHand;}
    public override void _Draw()
    {
        DrawStyleBox(background,new Rect2(Vector2.Zero,Size));
        VisibleRiders=0;DotPositions=[];
        if(Session is null||Session.Finished){DrawString(ThemeDB.FallbackFont,new(18,Size.Y/2),"Mapka podczas biegu",HorizontalAlignment.Left,-1,13,new("91a296"));return;}
        var track=Session.Track;
        if(mappedTrack!=track||mappedSize!=Size)
        {
            mappedTrack=track;
            mappedSize=Size;
            for(int i=0;i<inside.Length;i++)
            {
                double d=i*track.Length/(inside.Length-1);
                inside[i]=Project(d,0);
                outside[i]=Project(d,track.WidthAt(d));
                line[i]=(inside[i]+outside[i])*.5f;
            }
        }
        DrawPolyline(line,new("536374"),inside[0].DistanceTo(outside[0]),true);
        DrawPolyline(inside,new("a7b3bd"),1,true);
        DrawPolyline(outside,new("d1dce4"),1,true);
        DrawLine(Project(0,0),Project(0,track.WidthAt(0)),Colors.White,2,true);
        var dots=Session.Race?.Bikes.Where(b=>!b.RemovedFromTrack&&(!b.Excluded||b.Fell)).Select(b=>(b.Starter.Number,b.Starter.Helmet,b.Distance,b.Lane,b.Fell)).ToArray()
            ??Session.Preview(Session.Heat).Select((g,i)=>(g.Number,g.Helmet,0d,track.GridLane(i),false)).ToArray();
        int dotIndex=0;
        foreach(var (number,helmet,distance,lane,fell) in dots)
        {
            var p=Project(distance,lane);Color color=HelmetColor(helmet);
            if(number==SelectedNumber)DrawCircle(p,6,new("d3e378"));
            DrawCircle(p,4.5f,new("0b110e"));DrawCircle(p,3.2f,fell?new("767c78"):color);
            if(Compact)continue;
            var offset=new Vector2(dotIndex%2==0?-13:7,dotIndex<2?-10:17);dotIndex++;
            DrawLine(p+offset*.35f,p+offset*.7f,color,.7f,true);
            DrawString(ThemeDB.FallbackFont,p+offset,number.ToString(),HorizontalAlignment.Left,-1,11,Colors.White);
        }
        VisibleRiders=dots.Length;DotPositions=dots.Select(b=>Project(b.Item3,b.Item4)).ToArray();
    }
    public static Color HelmetColor(string helmet)=>new(helmet switch{"red"=>"ed5546","blue"=>"4d92ef","yellow"=>"f3d148",_=>"f0f1e9"});
    public override void _GuiInput(InputEvent e)
    {
        if(e is not InputEventMouseButton {Pressed:true,ButtonIndex:MouseButton.Left} click||Session?.Race is not {} race)return;
        var nearest=race.Bikes.Where(b=>!b.RemovedFromTrack&&!b.Excluded&&!b.Fell).OrderBy(b=>Project(b.Distance,b.Lane).DistanceTo(click.Position)).FirstOrDefault();
        if(nearest is not null){SelectedNumber=nearest.Starter.Number;RiderSelected?.Invoke(nearest.Starter.Number);QueueRedraw();}
    }
}
