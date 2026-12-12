using Godot;
using Speedway.Core;
namespace Speedway.Game;

// Presentation of the already authorised series work. It never charges, waters or steps a race a second time.
internal sealed class TrackServiceFleet
{
    public readonly Node3D Root=new(){Name="Obsługa toru / dwa ciągniki i polewaczka"};
    readonly Node3D[] machines=new Node3D[3];
    readonly List<(Node3D Wheel,float Radius)> wheels=[];
    readonly CpuParticles3D spray;
    readonly TrackState track;
    public bool Active {get;private set;}
    public double Progress {get;private set;}
    public event Action? Finished;
    public TrackServiceFleet(Node3D world,TrackState t)
    {
        track=t;world.AddChild(Root);
        for(int i=0;i<2;i++){machines[i]=Tractor(i==0?"c65c39":"d2aa48");Root.AddChild(machines[i]);}
        machines[2]=Tanker();Root.AddChild(machines[2]);
        var drop=new StandardMaterial3D{AlbedoColor=new(.77f,.88f,.95f,.56f),Transparency=BaseMaterial3D.TransparencyEnum.Alpha,ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded};
        spray=new CpuParticles3D{Position=new(0,.57f,4.68f),Amount=1900,Lifetime=.46,LocalCoords=true,Emitting=false,EmissionShape=CpuParticles3D.EmissionShapeEnum.Box,EmissionBoxExtents=new(2.4f,.04f,.05f),Direction=new(0,-.2f,1),Spread=26,InitialVelocityMin=2,InitialVelocityMax=4,Gravity=new(0,-7.2f,0),ScaleAmountMin=.007f,ScaleAmountMax=.021f,Mesh=new SphereMesh{Radius=1,Height=2,RadialSegments=4,Rings=2,Material=drop}};machines[2].AddChild(spray);
        spray.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
        var mist=new StandardMaterial3D{Transparency=BaseMaterial3D.TransparencyEnum.Alpha,VertexColorUseAsAlbedo=true,
            CullMode=BaseMaterial3D.CullModeEnum.Disabled,ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded};
        var st=new SurfaceTool();st.Begin(Mesh.PrimitiveType.Triangles);
        for(int i=-5;i<=5;i++)
        {
            float x=i*.45f;
            Geo.Tube(machines[2],new(x,.606f,4.587f),new(x,.544f,4.702f),.032f,Geo.Paint("393d42"),12);
            for(int j=0;j<=12;j++)for(int k=0;k<=8;k++)
            {
                float v=j/12f,u=(k-4)*.25f;
                st.SetColor(new Color(.79f,.88f,.94f,(1-u*u)*(.61f-.54f*v)));
                st.AddVertex(new(x+u*(.012f+.428f*v)+.062f*x*v,.55f-.12f*v-.484f*v*v-.054f*u*u*v,4.70f+v*(1.16f+.065f*Mathf.Cos(i*4.2f))));
                if(j==12||k==8)continue;
                int a=(i+5)*117+j*9+k;
                st.AddIndex(a);st.AddIndex(a+1);st.AddIndex(a+9);
                st.AddIndex(a+1);st.AddIndex(a+10);st.AddIndex(a+9);
            }
        }
        st.GenerateNormals();
        Geo.Mesh(machines[2],st.Commit(),mist).CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
        Root.Visible=false;
    }
    Node3D Tractor(string color)
    {
        var n=new Node3D();var paint=Geo.Paint(color,.45f,.15f);var dark=Geo.Paint("1b252b",.75f);var steel=Geo.Paint("9caab0",.35f,.65f);var glass=Geo.Paint("3f697b",.16f,.35f);
        glass.Transparency=BaseMaterial3D.TransparencyEnum.Alpha;glass.AlbedoColor=new(.24f,.39f,.45f,.23f);
        Geo.Box(n,new(1.25f,.65f,2.2f),new(0,1.15f,0),paint,.10f);Geo.Box(n,new(1.10f,.55f,1.4f),new(0,1.60f,-.65f),paint,.12f);
        Geo.Box(n,new(1.1f,.46f,.14f),new(0,1.53f,-1.4f),dark,.03f);
        for(int slat=0;slat<8;slat++)Geo.Box(n,new(.06f,.38f,.018f),new(-.42f+slat*.12f,1.55f,-1.482f),steel,.005f);
        Geo.Box(n,new(1.4f,1.12f,1.25f),new(0,2.05f,.58f),glass,.06f);Geo.Box(n,new(1.59f,.13f,1.45f),new(0,2.69f,.58f),paint,.05f);
        foreach(float x in new[]{-.68f,.68f})foreach(float z in new[]{.02f,1.15f})Geo.Tube(n,new(x,1.48f,z),new(x,2.62f,z),.038f,dark);
        Geo.Box(n,new(1.47f,.07f,1.37f),new(0,1.65f,.58f),steel);
        // Seat, operator, wheel, handles and glazing seals remain visible through the cab.
        Geo.Box(n,new(.55f,.14f,.50f),new(0,1.72f,.65f),dark,.04f);Geo.Box(n,new(.55f,.52f,.10f),new(0,1.98f,.92f),dark,.05f);
        Geo.Sphere(n,new(.19f,.28f,.14f),new(0,2.02f,.57f),Geo.Paint("5b766d"));Geo.Sphere(n,new(.11f,.14f,.11f),new(0,2.40f,.52f),Geo.Paint("bc9574"));
        Geo.Torus(n,.17f,.014f,new(0,2.0f,.1f),dark,new(.6f,0,0),32);
        Geo.Tube(n,new(0,1.6f,.12f),new(0,2.0f,.1f),.022f,dark);
        foreach(float side in new[]{-1f,1f})
        {
            Geo.Tube(n,new(side*.12f,2.18f,.5f),new(side*.14f,2.05f,.12f),.045f,Geo.Paint("5b766d"));
            Geo.Curve(n,[new(side*.68f,2.4f,.12f),new(side*.98f,2.4f,-.03f),new(side*.98f,2.2f,-.03f)],.016f,dark);
            Geo.Box(n,new(.19f,.27f,.07f),new(side*.99f,2.23f,-.03f),steel,.025f);
            Geo.Tube(n,new(side*.71f,1.7f,.07f),new(side*.71f,2.58f,.07f),.015f,dark);
            Geo.Tube(n,new(side*.72f,1.95f,.16f),new(side*.72f,1.95f,.29f),.012f,steel);
            var light=Geo.Paint("e8f1e7",.22f);light.EmissionEnabled=true;light.Emission=new("fff3cd");light.EmissionEnergyMultiplier=.4f;Geo.Box(n,new(.23f,.16f,.07f),new(side*.40f,1.5f,-1.49f),light,.02f);
        }
        var beacon=Geo.Paint("e4a135",.25f);Geo.Sphere(n,new(.11f,.09f,.11f),new(.50f,2.82f,.78f),beacon);
        foreach(float side in new[]{-1f,1f})
        {VehicleWheel(n,new(side*.91f,.71f,.80f),.72f,.28f);VehicleWheel(n,new(side*.73f,.46f,-.90f),.46f,.19f);Geo.Box(n,new(.44f,.16f,1.5f),new(side*.89f,1.43f,.78f),paint,.045f);}
        Geo.Tube(n,new(.52f,1.43f,-.62f),new(.52f,2.55f,-.62f),.042f,dark);
        Geo.Box(n,new(.15f,.07f,.34f),new(-.78f,1.27f,-.15f),steel);
        Geo.Box(n,new(.15f,.07f,.34f),new(-.78f,1.01f,-.15f),steel);
        Geo.Tube(n,new(0,.65f,1.2f),new(0,.42f,2.2f),.055f,steel);
        Geo.Box(n,new(3.7f,.24f,.26f),new(0,.22f,2.9f),steel,.025f);
        for(int tine=0;tine<15;tine++)Geo.Tube(n,new(-1.75f+tine*.25f,.2f,2.9f),new(-1.75f+tine*.25f,.05f,3.12f),.018f,dark);
        foreach(float x in new[]{-1.7f,1.7f})Geo.Tube(n,new(0,.45f,2.2f),new(x,.24f,2.9f),.035f,steel);
        Geo.Merge(n);return n;
    }
    Node3D Tanker()
    {
        var n=Tractor("e8e7d9");var steel=Geo.Paint("b1c3c6",.35f,.75f);var teal=Geo.Paint("5a8a8b",.5f);
        Geo.Box(n,new(1.3f,.18f,3.4f),new(0,.62f,3.1f),Geo.Paint("27333a"));
        var tank=Geo.Mesh(n,new CapsuleMesh{Radius=.76f,Height=3.1f,RadialSegments=40,Rings=12},steel,new(0,1.45f,3.1f),new(Mathf.Pi/2,0,0));
        foreach(float z in new[]{2.2f,3.1f,4.0f})Geo.Torus(n,.765f,.023f,new(0,1.45f,z),teal,new(Mathf.Pi/2,0,0));
        Geo.Tube(n,new(0,2.05f,3.1f),new(0,2.27f,3.1f),.18f,steel,24);
        foreach(float side in new[]{-1f,1f})VehicleWheel(n,new(side*.82f,.46f,3.3f),.46f,.18f);
        Geo.Tube(n,new(-2.3f,.6f,4.6f),new(2.3f,.6f,4.6f),.034f,teal);
        Geo.Text(n,"WODA / TOR",new(.775f,1.5f,3.1f),.25f,new("172a32"),new(0,Mathf.Pi/2,0));Geo.Merge(n);return n;
    }
    void VehicleWheel(Node3D n,Vector3 p,float radius,float width)
    {
        var wheel=new Node3D{Position=p};n.AddChild(wheel);StandardMaterial3D tyre=Geo.Paint("151b1d",.95f),rim=Geo.Paint("c6cbc9",.4f,.35f);
        var cylinder=Geo.Tube(wheel,new(-width,0,0),new(width,0,0),radius,tyre,40);
        foreach(float x in new[]{-width-.004f,width+.004f})Geo.Tube(wheel,new(x-.01f,0,0),new(x+.01f,0,0),radius*.52f,rim,32);
        foreach(float side in new[]{-1f,1f})
        {
            float x=side*(width+.022f);Geo.Torus(wheel,radius*.48f,.016f,new(x,0,0),Geo.Paint("69777e",.4f,.55f),new(0,0,Mathf.Pi/2),32);
            Geo.Tube(wheel,new(x,0,0),new(x+side*.06f,0,0),radius*.16f,Geo.Paint("6a7477",.35f,.7f),24);
            for(int bolt=0;bolt<8;bolt++){float a=Mathf.Tau*bolt/8;Geo.Sphere(wheel,new(.014f,.014f,.014f),new(x+side*.012f,Mathf.Sin(a)*radius*.30f,Mathf.Cos(a)*radius*.30f),Geo.Paint("818e94",.3f,.8f));}
        }
        for(int block=0;block<24;block++)
        {float a=block*Mathf.Tau/24;var tread=Geo.Box(wheel,new(width*1.9f,.075f,.14f),new(0,Mathf.Sin(a)*radius,Mathf.Cos(a)*radius),tyre,.01f);tread.Rotation=new(-a,0,.2f);}
        Geo.Merge(wheel);wheels.Add((wheel,radius));
    }
    public void Start(){Active=true;Progress=0;Root.Visible=true;spray.Emitting=true;Update(0);}
    public void Skip(){if(!Active)return;Progress=1;End();}
    void End(){Active=false;Root.Visible=false;spray.Emitting=false;Finished?.Invoke();}
    public void Update(double seconds)
    {
        if(!Active)return;Progress=Math.Min(1,Progress+seconds/26);
        for(int i=0;i<3;i++)
        {
            double distance=Progress*track.Length-i*11,lane=track.WidthAt(distance)*(i==0?.70:i==1?.34:.50);
            var p=ReliefSurface.Position(track,distance,lane);var ahead=ReliefSurface.Position(track,distance+.3,lane);machines[i].Position=p;machines[i].LookAt(p+(ahead-p).Normalized());
        }
        foreach(var (wheel,radius) in wheels)wheel.RotateX((float)(seconds*track.Length/26/radius));
        if(Progress>=1)End();
    }
}

