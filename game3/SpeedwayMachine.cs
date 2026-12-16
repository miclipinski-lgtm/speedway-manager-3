using Godot;
using Speedway.Core;
namespace Speedway.Game;

// A new authored mesh/rig, not a subdivision of the prototype figurine.
internal sealed class SpeedwayMachine
{
    public readonly Node3D Root=new(),Lean=new(),Fork=new(),Torso=new();
    readonly Node3D frontWheel,rearWheel,head,handlebars=new();
    readonly List<(Node3D Node,float Radius)> wheels=[];
    readonly RacingKit rider;
    readonly Label3D number;
    readonly CpuParticles3D dust;
    readonly ShalePlume plume;
    public void Release()=>plume.Release();
    static ImageTexture? puff;
    readonly Starter starter;
    readonly List<GeometryInstance3D> headParts=[];
    readonly Node3D body=new();
    public float FallAge {get;private set;}
    public const float FallDuration=2.1f;
    float smoothLean,pitch,plumeAge;
    readonly StandardMaterial3D haze;
    public float ShownLean=>smoothLean;
    public SpeedwayMachine(Node3D scene,Starter s,TeamKit kit)
    {
        starter=s;Root.Name="Machine_"+s.Number;Root.Scale=Vector3.One*(float)RacingSpace.ModelScale;scene.AddChild(Root);Root.AddChild(Lean);Lean.AddChild(Fork);Lean.AddChild(body);body.AddChild(Torso);
        StandardMaterial3D frame=Geo.Paint(kit.Primary,.33f,.35f),accent=Geo.Paint(kit.Secondary,.46f),dark=Geo.Paint("192028",.73f),rubber=Geo.Paint("10151a",.92f),metal=Geo.Paint("a7b3bb",.28f,.82f),alloy=Geo.Paint("687782",.46f,.76f),gold=Geo.Paint("b49b63",.35f,.72f);
        accent.CullMode=BaseMaterial3D.CullModeEnum.Disabled;
        rearWheel=Wheel(Lean,SpeedwayWheels.RearAxle,false);
        Fork.Position=SpeedwayWheels.FrontAxle;frontWheel=Wheel(Fork,Vector3.Zero,true);
        foreach(float side in new[]{-.060f,.060f})
        {
            Geo.Tube(Fork,new(side,0,0),new(side,.54f,.16f),.016f,metal);
            Geo.Tube(Fork,new(side,.32f,.095f),new(side,.64f,.19f),.021f,alloy);
            for(int rib=0;rib<7;rib++)Geo.Torus(Fork,.026f,.003f,new(side,.34f+rib*.022f,.105f+rib*.006f),rubber,segments:24);
        }
        Geo.Box(Fork,new(.22f,.026f,.12f),new(0,.54f,.16f),alloy,.008f);Geo.Box(Fork,new(.23f,.026f,.12f),new(0,.64f,.19f),metal,.008f);
        Geo.Box(Fork,new(.17f,.23f,.018f),new(0,.48f,-.04f),accent,.025f);
        foreach(float side in new[]{-1f,1f})Geo.Tube(Fork,new(side*.065f,0,0),new(side*.065f,.10f,.13f),.016f,alloy);
        // Welded double cradle; no rear suspension, brakes or road-bike fairing.
        foreach(float side in new[]{-.095f,.095f})
        {
            Geo.Curve(Lean,[new(side,.352f,.68f),new(side,.625f,.325f),new(side,.94f,-.45f),new(side,.32f,-.20f),new(side,.30f,.24f),new(side,.352f,.68f)],.016f,frame);
            Geo.Tube(Lean,new(side,.625f,.325f),new(side,.94f,-.45f),.015f,frame);
            Geo.Tube(Lean,new(side,.89f,-.47f),new(side,1.00f,-.44f),.025f,alloy);
            foreach(float z in new[]{-.22f,.15f,.39f})Geo.Torus(Lean,.025f,.003f,new(side,.33f,z),alloy,new(0,0,Mathf.Pi/2),24);
        }
        Geo.Tube(Lean,new(-.11f,.33f,.20f),new(.11f,.33f,.20f),.025f,alloy);
        // Laydown single-cylinder with individual fins, crankcase, head bolts, carburettor and oiled filter.
        Geo.Sphere(Lean,new(.125f,.118f,.17f),new(0,.45f,.03f),alloy);
        var cylinder=new Node3D{Position=new(0,.50f,-.06f),RotationDegrees=new(-53,0,0)};Lean.AddChild(cylinder);
        Geo.Tube(cylinder,Vector3.Zero,new(0,.30f,0),.081f,alloy,32);
        for(int fin=0;fin<12;fin++)Geo.Box(cylinder,new(.211f,.009f,.183f),new(0,.042f+fin*.019f,0),fin%2==0?metal:alloy,.003f);
        Geo.Box(cylinder,new(.19f,.048f,.16f),new(0,.30f,0),metal,.009f);
        foreach(float x in new[]{-.07f,.07f})foreach(float z in new[]{-.055f,.055f})Geo.Tube(cylinder,new(x,.32f,z),new(x,.33f,z),.010f,gold,6);
        Geo.Curve(Lean,[new(.02f,.67f,-.28f),new(.05f,.72f,-.15f),new(.08f,.73f,.01f)],.007f,rubber);
        Geo.Tube(Lean,new(0,.65f,-.06f),new(0,.68f,.10f),.052f,metal);Geo.Sphere(Lean,new(.092f,.076f,.090f),new(0,.68f,.18f),dark);
        for(int i=0;i<9;i++)Geo.Tube(Lean,new(-.082f,.62f+i*.014f,.19f),new(.082f,.62f+i*.014f,.19f),.003f,alloy);
        // Primary and final drive, exposed dry clutch and narrow chain.
        Sprocket(Lean,new(-.15f,.44f,.10f),.092f,metal,20);Sprocket(Lean,new(-.10f,.348f,.67f),.075f,gold,28);
        for(int run=0;run<2;run++)for(int link=0;link<30;link++)
        {float z=.12f+link*.018f,y=run==0?.49f-(z-.12f)*.12f:.36f-(z-.12f)*.05f;Geo.Box(Lean,new(.013f,.012f,.014f),new(-.117f,y,z),link%2==0?metal:dark,.002f);}
        // Heat-coloured exhaust curves into a slender right-side silencer.
        Geo.Curve(Lean,[new(.10f,.61f,-.29f),new(.17f,.54f,-.36f),new(.21f,.34f,-.20f),new(.22f,.28f,.03f),new(.177f,.221f,.31f)],.028f,Geo.Paint("8e775f",.31f,.78f));
        var casing=Geo.Paint("9aa3a7",.35f,.83f);
        Geo.Tube(Lean,new(.177f,.221f,.31f),new(.167f,.23f,.799f),.057f,casing,36);
        Geo.Tube(Lean,new(.167f,.23f,.796f),new(.167f,.238f,.869f),.032f,metal,30);
        Geo.Tube(Lean,new(.167f,.238f,.868f),new(.167f,.238f,.871f),.026f,rubber,30);
        foreach(float z in new[]{.335f,.375f,.731f,.786f}){
            float k=(z-.31f)/.489f;
            Geo.Torus(Lean,.057f,.0045f,new(.177f-.01f*k,.221f+.009f*k,z),dark,new(Mathf.Pi/2,0,0),36);
        }
        Geo.Tube(Lean,new(.16f,.277f,.63f),new(.096f,.36f,.61f),.011f,alloy);
        Geo.Tube(Lean,new(.093f,.451f,.047f),new(.141f,.451f,.047f),.094f,metal,44);
        Geo.Tube(Lean,new(.141f,.451f,.047f),new(.146f,.451f,.047f),.064f,alloy,36);
        for(int i=0;i<8;i++){
            float a=Mathf.Tau*i/8;
            var point=new Vector3(.14f,.451f+.079f*Mathf.Sin(a),.047f+.079f*Mathf.Cos(a));
            Geo.Tube(Lean,point,point+Vector3.Right*.007f,.009f,dark,6);
        }
        // Compact fuel cell and high, narrow saddle follow the speedway frame.
        Geo.Box(Lean,new(.15f,.113f,.195f),new(0,.832f,-.278f),Geo.Paint(kit.Primary,.55f),.035f);Geo.Tube(Lean,new(0,.89f,-.28f),new(0,.91f,-.28f),.022f,gold,24);
        Lean.AddChild(handlebars);
        FactoryBodywork.Build(Lean,handlebars,Fork,kit,s);
        // Handlebars, left clutch lever, twin throttle cables and kill-switch lanyard.
        Geo.Curve(handlebars,[new(-.34f,1.0f,-.47f),new(-.22f,1.01f,-.54f),new(-.08f,.97f,-.49f),new(.08f,.97f,-.49f),new(.22f,1.01f,-.54f),new(.34f,1.0f,-.47f)],.015f,metal);
        
        Geo.Curve(handlebars,[new(-.24f,1.0f,-.52f),new(-.12f,.86f,-.42f),new(-.15f,.54f,.10f)],.003f,rubber);
        Geo.Curve(handlebars,[new(.28f,1.0f,-.51f),new(.12f,.87f,-.26f),new(.05f,.68f,.03f)],.003f,rubber);
        Geo.Tube(Lean,new(.11f,.36f,.24f),new(.26f,.36f,.24f),.015f,metal);
        // Curved end of the right footrest cups the outside of the boot in a slide.
        Geo.Curve(Lean,[new(.17f,.332f,.29f),new(.23f,.332f,.32f),new(.253f,.35f,.35f),new(.254f,.394f,.36f)],.012f,alloy);
        Geo.Merge(handlebars);Geo.Merge(cylinder);Geo.Merge(Lean);Geo.Merge(Fork);
        head=new Node3D();Torso.AddChild(head);
        rider=new RacingKit(body,Torso,head,s,kit);
        var helmet=Geo.Paint(s.Helmet switch{"red"=>"da3d36","blue"=>"2668cb","yellow"=>"f0c743",_=>"eff0e6"},.25f);
        RiderFinish.Helmet(head,helmet,kit);

        Geo.Merge(head);headParts.AddRange(Torso.GetChildren().OfType<GeometryInstance3D>());headParts.AddRange(head.GetChildren().OfType<GeometryInstance3D>());
        number=new Label3D{Text=s.Number.ToString(),FontSize=56,PixelSize=.010f,Position=new(0,2.0f,0),Billboard=BaseMaterial3D.BillboardModeEnum.Enabled,Modulate=helmet.AlbedoColor,OutlineSize=10,Layers=4};Root.AddChild(number);
        plume=new ShalePlume(scene,s.Number);
        if(puff==null)
        {
            using var image=Image.CreateEmpty(64,64,false,Image.Format.Rgba8);
            for(int y=0;y<64;y++)for(int x=0;x<64;x++)
            {
                float t=Math.Max(0,1-new Vector2(x-31.5f,y-31.5f).LengthSquared()/992);
                image.SetPixel(x,y,new(1,1,1,t*t));
            }
            image.GenerateMipmaps();
            puff=ImageTexture.CreateFromImage(image);
        }
        haze=new StandardMaterial3D{AlbedoTexture=puff,AlbedoColor=new Color("bd946d00"),
            BillboardMode=BaseMaterial3D.BillboardModeEnum.Particles,VertexColorUseAsAlbedo=true,
            ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,Transparency=BaseMaterial3D.TransparencyEnum.Alpha};
        dust=new CpuParticles3D{Position=new(0,.17f,.91f),Amount=60,Lifetime=.58,Emitting=false,LocalCoords=false,
            Direction=new(0,.24f,1),Spread=21,InitialVelocityMin=1.5f,InitialVelocityMax=6,
            Gravity=new(0,-.8f,0),ScaleAmountMin=.38f,ScaleAmountMax=1.48f,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,
            ColorRamp=new Gradient{Offsets=[0,.16f,.6f,1],Colors=[new(1,1,1,0),new(1,1,1,.25f),new(1,1,1,.085f),new(1,1,1,0)]},
            Mesh=new QuadMesh{Size=new(1.55f,.81f),Material=haze}};
        Root.AddChild(dust);
    }
    Node3D Wheel(Node3D parent,Vector3 pos,bool front)
    {
        float radius=front?SpeedwayWheels.FrontRadius:SpeedwayWheels.RearRadius,halfWidth=(front?SpeedwayWheels.FrontWidth:SpeedwayWheels.RearWidth)*.5f,rim=front?SpeedwayWheels.FrontRim:SpeedwayWheels.RearRim;
        var wheel=new Node3D{Position=pos};parent.AddChild(wheel);StandardMaterial3D tyre=Geo.Paint("111518",.93f),alloy=Geo.Paint("b8c2c8",.25f,.85f),hub=Geo.Paint("566772",.4f,.7f);
        Geo.Mesh(wheel,SpeedwayWheels.Tyre(front),tyre);
        var block=Geo.Rounded(new(front?.016f:.025f,front?.004f:.008f,front?.017f:.026f),.001f,3);
        for(int i=0;i<(front?80:64);i++)for(int row=0;row<3;row++)
        {float a=Mathf.Tau*(i+(row%2)*.25f)/(front?80:64),x=(row-1)*(front?.021f:.029f),r=radius-(front?.0025f:.004f)-Math.Abs(row-1)*.002f;var p=new Vector3(x,Mathf.Sin(a)*r,Mathf.Cos(a)*r);var tread=Geo.Mesh(wheel,block,tyre,p);tread.Rotation=new(Mathf.Pi/2-a,0,0);}
        foreach(float x in new[]{-.018f,.018f})
        {
            Geo.Torus(wheel,rim,.005f,new(x,0,0),alloy,new(0,0,Mathf.Pi/2),80);
            if(!front)
            {
                var silver=Geo.Paint("868e94",.49f,.65f);
                Geo.Tube(wheel,new(x-.003f,0,0),new(x+.003f,0,0),rim-.004f,silver,72);
                Geo.Torus(wheel,rim-.019f,.004f,new(x*1.16f,0,0),hub,new(0,0,Mathf.Pi/2),80);
                continue;
            }
            for(int spoke=0;spoke<32;spoke++){float a=Mathf.Tau*spoke/32,shift=a+.12f;Geo.Tube(wheel,new(x*.9f,Mathf.Sin(shift)*.035f,Mathf.Cos(shift)*.035f),new(x,Mathf.Sin(a)*(rim-.006f),Mathf.Cos(a)*(rim-.006f)),.0019f,alloy,6);}
        }
        foreach(float side in new[]{-1f,1f})Geo.Torus(wheel,rim+(radius-rim)*.45f,.0015f,new(side*halfWidth*.985f,0,0),Geo.Paint("272c2f",.88f),new(0,0,Mathf.Pi/2),96);
        Geo.Tube(wheel,new(-halfWidth,0,0),new(halfWidth,0,0),front?.025f:.038f,hub,32);Geo.Merge(wheel);wheels.Add((wheel,radius));return wheel;
    }
    static void Sprocket(Node3D p,Vector3 centre,float radius,Material mat,int teeth)
    {
        Geo.Tube(p,centre-new Vector3(.014f,0,0),centre+new Vector3(.014f,0,0),radius,mat,48);
        for(int t=0;t<teeth;t++){float a=Mathf.Tau*t/teeth;Geo.Sphere(p,new(.016f,.008f,.008f),centre+new Vector3(0,Mathf.Sin(a)*radius,Mathf.Cos(a)*radius),mat);}
    }
    // Physics tracks the nose. On a bank the sliding rear wheel can be over
    // two metres across the track from the nose, well below its elevation.
    static float Ground(TrackState t, RacingSpace.Pose pose, double distance, double lane, float axleZ,out double d,out double l)
    {
        var point=pose.Root-pose.Forward*((float)RacingSpace.ModelScale*axleZ);
        for(int i=0;i<2;i++)
        {
            var start=t.Position(distance,lane,false);
            var along=t.Position(distance+.1,lane,false)-start;
            var across=t.Position(distance,lane+.1,false)-start;
            double dx=point.X-start.X,dz=point.Y-start.Z;
            double det=along.X*across.Z-along.Z*across.X;
            if(Math.Abs(det)<.00001)break;
            distance+=.1*(dx*across.Z-dz*across.X)/det;
            lane+=.1*(dz*along.X-dx*along.Z)/det;
        }
        d=distance;l=lane;return ReliefSurface.Height(t,distance,lane);
    }
    void Slide(TrackState t,Bike b,float dt)
    {
        float age=FallAge, u=age/FallDuration;
        float drop=Mathf.SmoothStep(0,.52f,age),split=Mathf.SmoothStep(.07f,.88f,age);
        float speed=Mathf.Clamp((float)b.Speed,0,34);
        // Follow the curved banking with a decelerating visual proxy. Physics stays at the incident.
        double d=b.Distance-1.54+speed*.43*(2*u-u*u)/t.PathFactor(b.Distance,b.Lane);
        double lane=Math.Clamp(b.Lane-.85*drop,1.3,t.WidthAt(d)-1.12);
        var ground=t.Position(d,lane,false);
        Root.Position=new(ground.X,ReliefSurface.Height(t,d,lane)+.01f,ground.Z);
        var forward=RideCamera.Along(t,d,lane);
        Root.LookAt(Root.Position+forward);
        float hit=Mathf.Max(0,age-.45f);
        float bounce=Mathf.Abs(Mathf.Sin(hit*16))*Mathf.Exp(-hit*5);
        Lean.Position=Vector3.Up*(.27f*drop+.16f*bounce);
        Lean.Rotation=new(.08f*bounce,(float)-b.SlipAngle*(1-drop)+.68f*split,Mathf.Lerp((float)RacingSpace.VisualLean(b.Lean),1.53f,drop)-.24f*bounce);
        Fork.Rotation=new(0,-.55f*drop,0);
        foreach(var (wheel,radius) in wheels)wheel.RotateX(-speed*dt*(1-u)/radius);
        // Interpolate from the seated rig to a separate, rolling body in track space.
        float roll=Mathf.SmoothStep(.38f,1.42f,age);
        var basis=new Basis(Vector3.Up,-.42f+.79f*split)*new Basis(Vector3.Right,-1.47f)*new Basis(Vector3.Up,roll*Mathf.Tau);
        var hips=new Vector3(-1.47f*split,.19f+.18f*bounce+.11f*Mathf.Sin(roll*Mathf.Pi),.17f+1.6f*split);
        var pose=new Transform3D(basis,hips);
        body.Transform=Lean.Transform.AffineInverse()*Lean.Transform.InterpolateWith(pose,Mathf.SmoothStep(.03f,.59f,age));
        rider.Pose(b,smoothLean,dt,0,false);
        rider.Fall(Mathf.SmoothStep(.02f,.58f,age),roll);
        foreach(var part in headParts)part.Layers=1;
        number.Visible=false;
        dust.Emitting=u<.8f;dust.Color=new Color(.69f,.5f,.34f,.78f*(1-u));
        haze.AlbedoColor=new Color(.74f,.59f,.42f,.9f);
        Root.Visible=!b.RemovedFromTrack||age<FallDuration;
    }
    public void Update(TrackState t,Bike? bike,int gate,double dt,int cameraMode,TrackImprints marks,bool onboard)
    {
        if(bike is {Fell:true}){
            FallAge=Math.Min(FallDuration,FallAge+(float)dt);
            Slide(t,bike,(float)dt);
            return;
        }
        double d=bike?.Distance??0,lane=bike?.Lane??t.GridLane(gate);var b=bike??new Bike(starter,gate,1){Lane=lane};var pose=RacingSpace.GetPose(t,b);
        float front=Ground(t,pose,d,lane,SpeedwayWheels.FrontAxle.Z,out _,out _),rear=Ground(t,pose,d,lane,SpeedwayWheels.RearAxle.Z,out double rd,out double rl);
        float targetPitch=Mathf.Clamp(Mathf.Atan2(front-rear,1.33f*(float)RacingSpace.ModelScale),-.12f,.12f);
        pitch=Mathf.Lerp(pitch,targetPitch,1-Mathf.Exp(-(float)dt*28));
        Root.Position=new(pose.Root.X,(front+rear)*.5f+.003f,pose.Root.Y);var f=new Vector3(pose.Forward.X,0,pose.Forward.Y);Root.LookAt(Root.Position+f);Root.RotateObjectLocal(Vector3.Right,pitch);
        float requested=bike?.Fell==true?1.35f:(float)RacingSpace.VisualLean(bike?.Lean??0);smoothLean=Mathf.Lerp(smoothLean,requested,(float)(1-Math.Exp(-dt*10)));
        Lean.Rotation=new(0,0,smoothLean);Fork.Rotation=new(0,(float)(-(bike?.SlipAngle??0)*.52),0);
        float steering=Fork.Rotation.Y*.47f;
        handlebars.Rotation=new(0,steering,0);
        rider.Pose(bike,smoothLean,(float)dt,steering,onboard && cameraMode==7);
        foreach(var (wheel,radius) in wheels)wheel.RotateX((float)(-(bike?.Speed??0)*dt/radius));
        foreach(var part in headParts)part.Layers=onboard?2u:1u;number.Visible=cameraMode is 0 or 1;
        float mass=(float)(bike?.RoostEmission??0);
        float wet=Mathf.SmoothStep(.23f,.65f,(float)t.Sample(rd,rl).Moisture);
        var foot=t.Position(rd,rl,false);
        if(bike is {Speed:>4,Fell:false,RemovedFromTrack:false,Excluded:false,FinishTime:null})marks.Wheel(bike,t,rd,rl);
        plume.Step(t,bike,new(foot.X,rear+.047f,foot.Z),-f,(float)dt,wet,marks);
        rider.Soil((float)b.Mud);
        dust.Emitting=mass>.02f&&wet<.86f;
        // Don't display the particle buffer until every initial slot has
        // spawned at a real position on the circuit.
        plumeAge=dust.Emitting?plumeAge+(float)dt:0;
        if(plumeAge<.94f || haze.AlbedoColor.A<1)
            haze.AlbedoColor=new Color(.741f,.58f,.427f,Mathf.SmoothStep(.61f,.9f,plumeAge));
        float load=Mathf.Clamp(.18f+mass*1.1f+.24f*(float)Math.Abs(bike?.SlipAngle??0),0,1);
        dust.Color=new(1,1,1,load*.64f*(1-wet)*(1-wet)*(1-.86f*(float)(t.Weather?.Current.Rain??0)));
        Root.Visible=bike is null||!bike.RemovedFromTrack&&(!bike.Excluded||bike.Fell);
    }
}



