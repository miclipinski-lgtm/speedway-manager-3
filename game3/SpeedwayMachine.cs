using Godot;
using Speedway.Core;
namespace Speedway.Game;

// A new authored mesh/rig, not a subdivision of the prototype figurine.
internal sealed class SpeedwayMachine
{
    public readonly Node3D Root=new(),Lean=new(),Fork=new(),Torso=new();
    readonly Node3D frontWheel,rearWheel,head,leftBoot,kneeGuard;
    readonly List<(Node3D Node,float Radius)> wheels=[];
    readonly Node3D[] arms=new Node3D[4],legs=new Node3D[4];
    readonly Label3D number;
    readonly CpuParticles3D roost;
    readonly Starter starter;
    readonly List<GeometryInstance3D> headParts=[];
    float smoothLean,pitch,suspension;
    public float ShownLean=>smoothLean;
    public SpeedwayMachine(Node3D scene,Starter s,TeamKit kit)
    {
        starter=s;Root.Name="Machine_"+s.Number;Root.Scale=Vector3.One*(float)RacingSpace.ModelScale;scene.AddChild(Root);Root.AddChild(Lean);Lean.AddChild(Fork);Lean.AddChild(Torso);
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
        Geo.Box(Fork,new(.10f,.013f,.34f),new(0,.405f,-.11f),frame,.006f);
        foreach(float side in new[]{-1f,1f})Geo.Tube(Fork,new(side*.065f,0,0),new(side*.065f,.10f,.13f),.016f,alloy);
        // Welded double cradle; no rear suspension, brakes or road-bike fairing.
        foreach(float side in new[]{-.095f,.095f})
        {
            Geo.Curve(Lean,[new(side,.352f,.68f),new(side,.76f,.23f),new(side,.94f,-.45f),new(side,.32f,-.20f),new(side,.30f,.24f),new(side,.352f,.68f)],.016f,frame);
            Geo.Tube(Lean,new(side,.80f,.38f),new(side,.94f,-.45f),.015f,frame);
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
        Geo.Curve(Lean,[new(.10f,.61f,-.29f),new(.17f,.54f,-.36f),new(.21f,.34f,-.20f),new(.22f,.28f,.03f),new(.22f,.30f,.28f)],.025f,Geo.Paint("8e775f",.31f,.78f));
        Geo.Tube(Lean,new(.22f,.30f,.28f),new(.22f,.39f,.72f),.050f,alloy,32);Geo.Tube(Lean,new(.22f,.39f,.72f),new(.22f,.405f,.80f),.033f,dark);
        foreach(float z in new[]{.38f,.63f})Geo.Tube(Lean,new(.165f,.33f,z),new(.278f,.33f,z),.007f,metal);
        // Compact fuel cell and high, narrow saddle follow the speedway frame.
        Geo.Box(Lean,new(.15f,.125f,.22f),new(0,.83f,-.29f),Geo.Paint(kit.Primary,.55f),.035f);Geo.Tube(Lean,new(0,.89f,-.28f),new(0,.91f,-.28f),.022f,gold,24);
        Geo.Sphere(Lean,new(.089f,.024f,.211f),new(0,.845f,.30f),rubber);
        Mudguard(Lean,.68f,SpeedwayWheels.RearAxle.Y,.370f,.060f,accent);
        foreach(float side in new[]{-1f,1f})
        {
            var shroud=new SurfaceTool();shroud.Begin(Mesh.PrimitiveType.Triangles);
            Vector3[] shape=[new(side*.111f,.925f,-.44f),new(side*.115f,.78f,.20f),new(side*.115f,.58f,.09f),new(side*.111f,.67f,-.26f)];
            foreach(int i in new[]{0,1,2,0,2,3})shroud.AddVertex(shape[i]);shroud.GenerateNormals();var fabric=Geo.Paint(kit.Primary,.75f);fabric.CullMode=BaseMaterial3D.CullModeEnum.Disabled;Geo.Mesh(Lean,shroud.Commit(),fabric);
            Geo.Curve(Lean,[..shape,shape[0]],.004f,accent);
        }
        // Thin rear wheel covers: shaped upper panels, not a fat torus around the tyre.
        foreach(float side in new[]{-1f,1f})
        {
            var panel=new SurfaceTool();panel.Begin(Mesh.PrimitiveType.Triangles);
            Vector3[] pts=[new(side*.11f,.78f,.18f),new(side*.12f,.825f,.39f),new(side*.125f,.82f,.47f),new(side*.12f,.75f,.98f),new(side*.11f,.71f,1.02f),new(side*.11f,.57f,.96f),new(side*.12f,.59f,.51f)];
            for(int i=1;i<pts.Length-1;i++)foreach(var q in new[]{pts[0],pts[i],pts[i+1]})panel.AddVertex(q);panel.GenerateNormals();
            var plastic=Geo.Paint(kit.Primary,.50f);plastic.CullMode=BaseMaterial3D.CullModeEnum.Disabled;Geo.Mesh(Lean,panel.Commit(),plastic);
            Geo.Curve(Lean,[..pts,pts[0]],.003f,dark);
            foreach(var q in new[]{pts[0],pts[2],pts[4],pts[5]})Geo.Sphere(Lean,new(.0045f,.0045f,.0045f),q+new Vector3(side*.004f,0,0),metal);
            var stripe=new SurfaceTool();stripe.Begin(Mesh.PrimitiveType.Triangles);
            foreach(var q in new[]{new Vector3(side*.13f,.68f,.35f),new Vector3(side*.13f,.65f,.90f),new Vector3(side*.13f,.58f,.94f)})stripe.AddVertex(q);stripe.GenerateNormals();Geo.Mesh(Lean,stripe.Commit(),accent);
            RiderFinish.Plate(Lean,side,kit);
            Geo.Text(Lean,"GRAVIX",new(side*.134f,.735f,.64f),.072f,new("e9eddf"),new(0,side*Mathf.Pi/2,0));
            Geo.Text(Lean,"TORQ / 500",new(side*.134f,.66f,.65f),.028f,new(kit.Secondary),new(0,side*Mathf.Pi/2,0));
        }
        // Handlebars, left clutch lever, twin throttle cables and kill-switch lanyard.
        Geo.Curve(Lean,[new(-.34f,1.0f,-.47f),new(-.22f,1.01f,-.54f),new(-.08f,.97f,-.49f),new(.08f,.97f,-.49f),new(.22f,1.01f,-.54f),new(.34f,1.0f,-.47f)],.015f,metal);
        foreach(float side in new[]{-1f,1f})Geo.Tube(Lean,new(side*.24f,1.01f,-.51f),new(side*.35f,1.0f,-.46f),.025f,rubber);
        Geo.Tube(Lean,new(-.23f,1.02f,-.54f),new(-.35f,1.02f,-.58f),.007f,metal);
        Geo.Curve(Lean,[new(-.24f,1.0f,-.52f),new(-.12f,.86f,-.42f),new(-.15f,.54f,.10f)],.003f,rubber);
        Geo.Curve(Lean,[new(.28f,1.0f,-.51f),new(.12f,.87f,-.26f),new(.05f,.68f,.03f)],.003f,rubber);
        Geo.Tube(Lean,new(.11f,.36f,.24f),new(.26f,.36f,.24f),.015f,metal);
        // Curved end of the right footrest cups the outside of the boot in a slide.
        Geo.Curve(Lean,[new(.17f,.332f,.29f),new(.23f,.332f,.32f),new(.253f,.35f,.35f),new(.254f,.394f,.36f)],.012f,alloy);
        Geo.Merge(cylinder);Geo.Merge(Lean);Geo.Merge(Fork);
        // Adult anatomy, tailored continuous torso, layered protection and separately animated limbs.
        var cloth=new ShaderMaterial{Shader=GD.Load<Shader>("res://Shaders/kevlar.gdshader")};cloth.SetShaderParameter("primary",new Color(kit.Primary));cloth.SetShaderParameter("secondary",new Color(kit.Secondary));
        Geo.Sphere(Lean,new(.145f,.092f,.154f),new(0,.92f,.17f),cloth);
        Geo.Loft(Torso,[(-.18f,.115f,.10f,0),(-.12f,.128f,.10f,0),(-.01f,.137f,.115f,-.01f),(.16f,.18f,.125f,-.02f),(.23f,.183f,.11f,-.015f),(.30f,.105f,.08f,0),(.32f,.075f,.066f,0)],SuitMarkings.CreateMaterial(Root,s,kit),64);
        head=new Node3D{Position=new(0,.40f,-.025f)};Torso.AddChild(head);
        var helmet=Geo.Paint(s.Helmet switch{"red"=>"da3d36","blue"=>"2668cb","yellow"=>"f0c743",_=>"eff0e6"},.25f);
        RiderFinish.Helmet(head,helmet,kit);
        RiderFinish.Leathers(Torso,kit);
        Geo.Merge(head);headParts.AddRange(head.GetChildren().OfType<GeometryInstance3D>());
        for(int i=0;i<4;i++){arms[i]=Segment(Lean,i%2==0?.061f:.046f,i%2==0?cloth:accent);legs[i]=Segment(Lean,i%2==0?.073f:.057f,cloth);}
        foreach(float side in new[]{-1f,1f})
        {
            Geo.Sphere(Lean,new(.043f,.036f,.055f),new(side*.32f,1.005f,-.47f),dark);
            Geo.Box(Lean,new(.067f,.018f,.06f),new(side*.32f,1.04f,-.47f),accent,.007f);
            for(int finger=0;finger<3;finger++)Geo.Tube(Lean,new(side*(.29f+finger*.014f),.995f,-.50f),new(side*(.29f+finger*.014f),.98f,-.46f),.006f,dark,8);
        }
        kneeGuard=new Node3D();Lean.AddChild(kneeGuard);Geo.Sphere(kneeGuard,new(.077f,.095f,.065f),new(0,0,-.018f),dark);Geo.Sphere(kneeGuard,new(.055f,.060f,.018f),new(0,.01f,-.073f),accent);Geo.Merge(kneeGuard);
        leftBoot=new Node3D();Lean.AddChild(leftBoot);Geo.Box(leftBoot,new(.105f,.09f,.28f),new(0,0,-.05f),rubber,.025f);Geo.Box(leftBoot,new(.115f,.014f,.29f),new(0,-.052f,-.05f),alloy,.005f);Geo.Sphere(leftBoot,new(.057f,.105f,.064f),new(0,.08f,.035f),rubber);foreach(float y in new[]{.03f,.08f,.13f})Geo.Box(leftBoot,new(.115f,.014f,.04f),new(0,y,.005f),accent,.005f);Geo.Merge(leftBoot);
        var boot=new Node3D{Position=new(.19f,.38f,.30f)};Lean.AddChild(boot);Geo.Box(boot,new(.105f,.10f,.24f),Vector3.Zero,rubber);Geo.Merge(boot);
        Geo.Merge(Torso);
        number=new Label3D{Text=s.Number.ToString(),FontSize=56,PixelSize=.010f,Position=new(0,2.0f,0),Billboard=BaseMaterial3D.BillboardModeEnum.Enabled,Modulate=helmet.AlbedoColor,OutlineSize=10,Layers=4};Root.AddChild(number);
        var dirt=new StandardMaterial3D{AlbedoColor=new(.24f,.19f,.14f,.45f),Transparency=BaseMaterial3D.TransparencyEnum.Alpha,ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded};
        roost=new CpuParticles3D{Position=new(0,.23f,.95f),Amount=220,Lifetime=.65,Emitting=false,LocalCoords=false,Direction=new(0,.35f,1),Spread=18,InitialVelocityMin=3,InitialVelocityMax=11,Gravity=new(0,-6,0),ScaleAmountMin=.008f,ScaleAmountMax=.03f,Mesh=new SphereMesh{Radius=1,Height=2,RadialSegments=5,Rings=2,Material=dirt}};Root.AddChild(roost);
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
    static void Mudguard(Node3D parent,float z,float y,float radius,float halfWidth,Material mat)
    {
        var st=new SurfaceTool();st.Begin(Mesh.PrimitiveType.Triangles);
        Vector3 P(float a,float x)=>new(x,y+Mathf.Cos(a)*radius,z+Mathf.Sin(a)*radius);
        for(int i=0;i<40;i++){float a=-.55f+i*2.0f/40,b=a+2.0f/40;foreach(var q in new[]{P(a,-halfWidth),P(b,halfWidth),P(b,-halfWidth),P(a,-halfWidth),P(a,halfWidth),P(b,halfWidth)})st.AddVertex(q);}st.GenerateNormals();Geo.Mesh(parent,st.Commit(),mat);
    }
    static Node3D Segment(Node3D parent,float radius,Material m)
    {
        var n=new Node3D();parent.AddChild(n);
        // Tailored anatomical volumes: fuller muscle, tapered joint and small compression folds.
        Geo.Loft(n,[(-.50f,radius*.95f,radius*.88f,0),(-.42f,radius*1.05f,radius*.98f,0),(-.25f,radius*1.13f,radius*1.04f,-radius*.04f),(0,radius,radius,-radius*.07f),(.20f,radius*.88f,radius*.90f,0),(.34f,radius*.80f,radius*.84f,0),(.40f,radius*.83f,radius*.86f,0),(.45f,radius*.76f,radius*.79f,0),(.50f,radius*.71f,radius*.74f,0)],m,32);
        return n;
    }
    static void Limb(Node3D node,Vector3 a,Vector3 b){node.Position=(a+b)*.5f;node.Quaternion=new(Vector3.Up,(b-a).Normalized());node.Scale=new(1,a.DistanceTo(b),1);}
    public void Update(TrackState t,Bike? bike,int gate,double dt,int cameraMode,bool onboard)
    {
        double d=bike?.Distance??0,lane=bike?.Lane??t.GridLane(gate);var b=bike??new Bike(starter,gate,1){Lane=lane};var pose=RacingSpace.GetPose(t,b);
        var p=ReliefSurface.Position(t,d,lane);
        float front=ReliefSurface.Height(t,d+.75,lane),rear=ReliefSurface.Height(t,d-1.0,lane),targetPitch=Mathf.Clamp(Mathf.Atan2(front-rear,1.75f),-.12f,.12f);
        float rate=(float)(1-Math.Exp(-dt*13));pitch=Mathf.Lerp(pitch,targetPitch,rate);suspension=Mathf.Lerp(suspension,(front+rear)*.5f-p.Y,rate);
        Root.Position=new(pose.Root.X,p.Y+suspension+.012f,pose.Root.Y);var f=new Vector3(pose.Forward.X,0,pose.Forward.Y);Root.LookAt(Root.Position+f);Root.RotateObjectLocal(Vector3.Right,pitch);
        float requested=bike?.Fell==true?1.35f:(float)RacingSpace.VisualLean(bike?.Lean??0);smoothLean=Mathf.Lerp(smoothLean,requested,(float)(1-Math.Exp(-dt*10)));
        Lean.Rotation=new(0,0,smoothLean);Fork.Rotation=new(0,(float)(-(bike?.SlipAngle??0)*.52),0);
        // Independent torso counterbalances; the head stabilises gaze. No procedural sine-wave wobble.
        float bodyCounter=-smoothLean*.30f;Torso.Position=new(-Mathf.Sin(smoothLean)*.025f,1.08f,-.005f);Torso.Rotation=new(-.72f,0,bodyCounter);head.Rotation=new(.30f,-(float)(bike?.SlipAngle??0)*.32f,-smoothLean*.50f-bodyCounter*.50f);
        var shoulderL=Torso.Transform*new Vector3(-.17f,.17f,-.01f);var shoulderR=Torso.Transform*new Vector3(.17f,.17f,-.01f);
        var elbowL=new Vector3(-.28f,1.15f,-.24f);var elbowR=new Vector3(.29f,1.13f,-.23f);var handL=new Vector3(-.32f,1.005f,-.47f);var handR=new Vector3(.32f,1.005f,-.47f);
        Limb(arms[0],shoulderL,elbowL);Limb(arms[1],elbowL,handL);Limb(arms[2],shoulderR,elbowR);Limb(arms[3],elbowR,handR);
        float extension=Mathf.SmoothStep(0,.72f,Math.Abs(smoothLean));
        Vector3 hip=new(-.10f,.94f,.23f);
        Vector3 footL=new Vector3(-.21f,.32f,.19f).Lerp(new(-.47f,.16f,-.27f),extension);
        float clearance=(.07f-footL.X*Mathf.Sin(smoothLean))/Math.Max(.25f,Mathf.Cos(smoothLean));
        footL.Y=Mathf.Clamp(Math.Max(footL.Y,clearance),.12f,.80f);
        // Two equal-length links. Project the forward/outward knee direction onto the plane
        // perpendicular to the hip–ankle line so the knee always bends toward the front wheel.
        const float link=.445f;
        Vector3 axis=(footL-hip).Normalized();
        float reach=Math.Min(hip.DistanceTo(footL),2*link-.012f);
        footL=hip+axis*reach;
        Vector3 pole=new(-.22f,0,-1);
        Vector3 bend=(pole-axis*pole.Dot(axis)).Normalized();
        Vector3 kneeL=hip+axis*(reach*.5f)+bend*Mathf.Sqrt(link*link-reach*reach*.25f);
        Limb(legs[0],hip,kneeL);Limb(legs[1],kneeL,footL);
        Limb(legs[2],new(.10f,.94f,.23f),new(.20f,.64f,.04f));Limb(legs[3],new(.20f,.64f,.04f),new(.19f,.39f,.30f));leftBoot.Position=footL;kneeGuard.Position=kneeL;
        foreach(var (wheel,radius) in wheels)wheel.RotateX((float)((bike?.Speed??0)*dt/radius));
        foreach(var part in headParts)part.Layers=onboard?2u:1u;number.Visible=cameraMode is 0 or 1;
        float mass=(float)(bike?.RoostEmission??0);roost.Emitting=bike is {Speed:>4,Fell:false,Excluded:false,RemovedFromTrack:false,FinishTime:null};roost.InitialVelocityMax=5+mass*8;roost.ScaleAmountMax=.012f+mass*.052f;
        Root.Visible=bike is null||!bike.RemovedFromTrack&&(!bike.Excluded||bike.Fell);
    }
}
