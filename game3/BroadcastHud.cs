using Godot;
using Speedway.Core;
namespace Speedway.Game;

public partial class BroadcastHud : Control
{
    internal static readonly Color Gold=new("ffcb41");
    internal static readonly SystemFont UiFont=new(){FontNames=["Bahnschrift","Segoe UI"],FontWeight=600};
    static readonly SystemFont Headline=new(){FontNames=["Bahnschrift","Arial"],FontWeight=800,FontStretch=82,FontItalic=true};
    static readonly Color Plate=new("09131ef0"),Muted=new("c8d3dd"),Ink=new("0a1119");
    readonly GradientTexture2D shade=new(){
        Gradient=new Gradient {Colors=[new Color("060c1500"),new Color("060c15de")]},
        FillFrom=new(.5f,0),FillTo=new(.5f,1)
    };
    MatchSession session=null!;
    TrackView view=null!;
    Bike? focus;
    bool active,moving,manual,throttle;
    string tip="";

    public void Refresh(MatchSession current,TrackView track,Bike? rider,bool live,bool running,bool driving,bool gas,string hint)
    {
        session=current;view=track;focus=rider;active=live;moving=running;manual=driving;throttle=gas;tip=hint;
        QueueRedraw();
    }

    void PrintAt(float x,float baseline,string text,int size,Color color,float width=-1,bool bold=false,HorizontalAlignment align=HorizontalAlignment.Left)
    {
        Font font=bold?Headline:UiFont;
        DrawString(font,new(x,baseline),text,align,width,size,color);
    }

    void Banner(float x,float y,float width,float height,Color color,float slant=10)
    {
        DrawColoredPolygon([new(x+slant,y),new(x+width,y),new(x+width-slant,y+height),new(x,y+height)],color);
    }

    public override void _Draw()
    {
        if(session is null)return;
        float h=Size.Y,w=Size.X;
        DrawTextureRect(shade,new(0,h-(moving?175:270),w,moving?175:270),false);
        if(session.Finished || view.MaintenanceActive || !active)
        {
            Banner(27,25,176,35,Gold);
            PrintAt(42,49,"ŻUŻELEK",20,Ink,-1,true);
            Banner(196,25,199,35,Plate);
            PrintAt(214,49,$"BIEG {Math.Min(15,session.Heat):00}    {session.HomeScore}  :  {session.AwayScore}",19,Colors.White,-1,true);
            var race=session.Race;
            string title=view.MaintenanceActive?$"Równanie toru    {view.MaintenanceProgress:P0}":
                session.Finished?"Koniec meczu":race?.NeedsRestart==true?"Powtórka biegu":view.CameraName;
            PrintAt(30,h-135,title.ToUpperInvariant(),39,Colors.White,-1,true);
            var t=session.Track;
            string info=$"{t.Length:0.#} m     /     {t.Material.Name}     /     Wilgotność {t.ZoneMoisture(TrackZone.Middle):P0}";
            if(view.CameraMode==5 && t.Ruts.FirstOrDefault() is {} rut)info+=$"     /     Koleina {rut.Depth*1000:0} mm";
            PrintAt(32,h-107,info,16,Muted);
            if(view.CameraMode is 3 or 5 or 6 && !view.MaintenanceActive)
                PrintAt(w-460,h-106,"V  Kask      /      Obrót  PPM      /      Zbliżenie  rolka",15,Muted,430,false,HorizontalAlignment.Right);
            return;
        }
        DrawScoreboard();
        if(!moving)
        {
            PrintAt(32,h-125,"PAUZA",38,Colors.White,-1,true);
            PrintAt(33,h-100,"Spacja    Wznów bieg",16,Muted);
            return;
        }
        if(focus is null)return;
        DrawMeter();
        var r=session.Race!;
        string legend=manual?"↑  Gaz       ← →  Złożenie       V  Kask       F  Kamera       M  Dźwięk":"V  Kask       F  Kamera       M  Dźwięk";
        PrintAt(30,h-30,legend,16,Muted);
        if(r.StartPhase!=StartPhase.Racing)
        {
            string signal=r.StartPhase switch {StartPhase.Grid=>"POD TAŚMĄ",StartPhase.MarshalClearing=>"GOTOWOŚĆ",_=>"CZEKAJ NA TAŚMĘ"};
            string instruction=manual?r.ClutchStart?"Trzymaj ↑   /   W dopiero po podniesieniu taśmy":"Trzymaj ↑ lub W, aby ruszyć":""; 
            StartSignal(signal,instruction,r.GreenLightOn?new("57e3a1"):Gold);
        }
        else if(manual && r.ClutchStart && focus.Distance<.01 && !focus.Excluded)
            StartSignal("START","W    Puść sprzęgło",new("57e3a1"));
        else if(manual && (focus.Excluded || focus.Fell || focus.Retired || focus.FinishTime.HasValue))
            StartSignal(focus.Excluded?"WYKLUCZENIE":focus.Fell?"UPADEK":focus.Retired?"DEFEKT":"META","",Gold);
        else if(manual && !string.IsNullOrEmpty(tip))
        {
            int stop=tip.IndexOf('•');
            string message=stop<0?tip:tip[..stop].Trim();
            PrintAt(30,h-61,message,19,Colors.White,600,true);
        }
    }

    void StartSignal(string title,string subtitle,Color color)
    {
        float x=Size.X/2-195,y=Size.Y-145;
        Banner(x,y,390,subtitle.Length>0?75:48,Plate);
        Banner(x+4,y,6,subtitle.Length>0?75:48,color,4);
        PrintAt(x,y+33,title,26,color,390,true,HorizontalAlignment.Center);
        PrintAt(x,y+58,subtitle,16,Colors.White,390,false,HorizontalAlignment.Center);
    }

    void DrawScoreboard()
    {
        var race=session.Race!;
        int lap=Math.Clamp(1+(int)((focus?.Distance??0)/session.Track.Length),1,4);
        Banner(24,24,106,38,Gold);
        PrintAt(40,50,$"BIEG {session.Heat:00}",19,Ink,-1,true);
        Banner(121,24,145,38,Plate);
        PrintAt(140,50,$"OKR.   {lap} / 4",19,Colors.White,-1,true);
        Banner(257,24,106,38,Plate);
        PrintAt(273,50,$"{race.Time:00.00} s",18,Muted);
        int row=0;
        foreach(var bike in race.Bikes.OrderBy(b=>b.Fell||b.Excluded||b.Retired).ThenBy(b=>b.FinishTime??double.PositiveInfinity).ThenByDescending(b=>b.Distance))
        {
            float y=66+row*32;
            bool selected=bike==focus;
            bool outOfRace=bike.Excluded||bike.Fell||bike.Retired;
            Banner(25,y,212,30,selected?new Color("f5f7f9"):new Color("09131ed6"),6);
            Color ink=selected?Ink:Colors.White;
            PrintAt(36,y+21,outOfRace?"–":(row+1).ToString(),17,ink,-1,true);
            DrawCircle(new(63,y+15),8,selected?Ink:Colors.White,true,-1,true);
            DrawCircle(new(63,y+15),6.5f,RaceMiniMap.HelmetColor(bike.Starter.Helmet),true,-1,true);
            string name=SuitMarkings.FamilyName(bike.Starter.Rider.Name);
            PrintAt(82,y+21,name,SuitMarkings.Fit(UiFont,name,16,140),ink,140);
            row++;
        }
        Banner(25,70+row*32,209,26,Plate,6);
        PrintAt(37,89+row*32,$"GOSP.   {session.HomeScore}  :  {session.AwayScore}   GOŚCIE",14,Muted);
    }

    void DrawMeter()
    {
        var bike=focus!;
        Vector2 center=new(Size.X-125,Size.Y-100);
        float speed=(float)(bike.Speed*3.6);
        float start=Mathf.DegToRad(155),end=Mathf.DegToRad(385);
        float fraction=Math.Clamp(speed/130f,0,1);
        DrawCircle(center,89,new("06131c9c"),true,-1,true);
        DrawArc(center,87,start,end,96,new("cddce466"),5,true);
        if(fraction>0)DrawArc(center,87,start,Mathf.Lerp(start,end,fraction),96,Gold,6,true);
        for(int i=0;i<=26;i++)
        {
            Vector2 ray=Vector2.FromAngle(Mathf.Lerp(start,end,i/26f));
            DrawLine(center+ray*77,center+ray*(i%2==0?67:73),Colors.White,1.5f,true);
        }
        PrintAt(center.X-85,center.Y+15,$"{speed:0}",59,Colors.White,170,true,HorizontalAlignment.Center);
        PrintAt(center.X-85,center.Y+37,"KM/H",14,Muted,170,false,HorizontalAlignment.Center);
        float amount=manual&&session.Race!.StartPhase!=StartPhase.Racing?throttle?1:0:(float)bike.Throttle;
        for(int i=0;i<12;i++)
            Banner(center.X-48+i*8,center.Y+50,8,7,i/12f<amount?Gold:new("ffffff4c"),2);
    }
}
