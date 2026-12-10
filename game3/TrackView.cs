using Godot;
using Speedway.Core;
namespace Speedway.Game;

// The sequel's presentation layer shares the old deterministic simulation, not the old meshes or renderer.
public partial class TrackView : SubViewportContainer
{
    public MatchSession? Session {get;set;}
    public TeamKit HomeKit {get;set;}=TeamKit.Home;
    public TeamKit AwayKit {get;set;}=TeamKit.Away;
    public string? FollowRiderId {get;set;}
    public int? OnboardNumber {get;set;}
    public int CameraMode {get;private set;}=4;
    public string CameraName=>CameraMode switch{0=>"ARENA",1=>"TRANSMISJA",2=>"JAZDA",3=>"PADOK / DETAL",4=>"PRZY BANDZIE",5=>"NAWIERZCHNIA",_=>"KEVLAR / PLECY"};
    public bool UsesStartCamera=>(CameraMode==0||CameraMode==1)&&Session?.Race?.StartPhase!=StartPhase.Racing;
    public bool AllRidersFramed=>Session?.Race is {} r&&r.Bikes.Where(b=>!b.RemovedFromTrack&&!b.Excluded&&!b.Fell).All(b=>!camera.IsPositionBehind(P(Session.Track,b.Distance,b.Lane)+Vector3.Up)&&new Rect2(Vector2.Zero,viewport.Size).HasPoint(camera.UnprojectPosition(P(Session.Track,b.Distance,b.Lane)+Vector3.Up)));
    public World3D? RaceWorld=>viewport?.FindWorld3D();
    public bool MaintenanceActive=>fleet?.Active==true;
    public double MaintenanceProgress=>fleet?.Progress??0;
    public int TerrainTriangles=>ReliefSurface.TriangleCount;
    public int AirModules=>arena?.AirModules??0;
    public event Action? MaintenanceFinished;
    SubViewport viewport=null!;Node3D scene=null!;Camera3D camera=null!;StartGateView gate=null!;
    ReliefSurface surface=null!;TrackServiceFleet fleet=null!;ArenaV2 arena=null!;
    WorldEnvironment atmosphere=null!;DirectionalLight3D sun=null!;
    readonly List<SpeedwayMachine> machines=[];
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<MatchSession,HashSet<int>> presentations=new();
    sealed class SurfaceMemory(TrackSnapshot snapshot,int heat){public TrackSnapshot Last=snapshot;public TrackSnapshot? Pending;public int Heat=heat;}
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<MatchSession,SurfaceMemory> surfaceMemories=new();
    SurfaceMemory memory=null!;
    public bool PendingMaintenanceRelief=>surface?.Previous is not null;
    RaceSimulation? shownRace;int grid=-1,revision=-1,lastHeats;bool initialized,fHeld;double refresh;
    TrackSnapshot? previousSurface;int surfaceHeat;
    readonly RideCamera rideRig=new();
    Vector3 filteredAim;
    string? lastFocusId;
    readonly LiveSoil liveSoil=new();
    double soilClock;
    bool soilActive;
    float orbitYaw,orbitPitch,orbitZoom=1;
    CpuParticles3D rain=null!;
    readonly CameraAttributesPractical lens=new(){ExposureMultiplier=.80f};
    public override void _Ready()
    {
        Stretch=true;MouseFilter=MouseFilterEnum.Ignore;CustomMinimumSize=new(740,390);
        viewport=new SubViewport{OwnWorld3D=true,Size=new(1440,900),RenderTargetUpdateMode=SubViewport.UpdateMode.Always,Msaa3D=Viewport.Msaa.Msaa4X};AddChild(viewport);scene=new Node3D();viewport.AddChild(scene);
        var sky=new PanoramaSkyMaterial{Panorama=RuntimeAssets.Texture("daylight.hdr")};
        atmosphere=new WorldEnvironment{Environment=new Godot.Environment{BackgroundMode=Godot.Environment.BGMode.Sky,Sky=new Sky{SkyMaterial=sky},AmbientLightSource=Godot.Environment.AmbientSource.Sky,AmbientLightEnergy=.65f,ReflectedLightSource=Godot.Environment.ReflectionSource.Sky,TonemapMode=Godot.Environment.ToneMapper.Filmic,SsaoEnabled=true,SsaoRadius=1.0f,SsaoIntensity=1.2f,SsilEnabled=false,SsilIntensity=.5f,GlowEnabled=true,GlowIntensity=.22f,FogEnabled=true,FogLightColor=new("a0b0b6"),FogDensity=.0013f}};scene.AddChild(atmosphere);
        sun=new DirectionalLight3D{RotationDegrees=new(-22,-32,0),LightColor=new("ffe1b1"),LightEnergy=1.5f,ShadowEnabled=true,DirectionalShadowMaxDistance=280,DirectionalShadowMode=DirectionalLight3D.ShadowMode.Parallel4Splits,LightAngularDistance=.7f};scene.AddChild(sun);
        atmosphere.Environment.AmbientLightEnergy=.38f;
        camera=new Camera3D{Current=true,Fov=54,Near=.075f,Far=850,Attributes=lens};scene.AddChild(camera);
        var grass=new ShaderMaterial{Shader=GD.Load<Shader>("res://Shaders/infield.gdshader")};Geo.Mesh(scene,new PlaneMesh{Size=new(2200,2200)},grass,new(0,-.12f,0));
        memory=surfaceMemories.GetValue(Session!,s=>new(s.Track.Snapshot(),s.Results.Count));
        if(memory.Heat<Session!.Results.Count&&new[]{4,7,10,13}.Contains(Session.Results.Count)){memory.Pending=memory.Last;memory.Heat=Session.Results.Count;}
        surface=new(Session.Track);if(memory.Pending is {} pending){surface.Previous=TrackState.Restore(pending);surface.SweepProgress=0;surface.Rebuild();}scene.AddChild(surface.Node);GranularDetail.Build(scene,Session.Track);arena=new(scene,Session.Track,HomeKit,Session.Home.League==League.M2e,Session.Home.Year);fleet=new(scene,Session.Track);
        fleet.Finished+=()=>{surface.Previous=null;surface.SweepProgress=1;surface.Rebuild();previousSurface=Session.Track.Snapshot();memory.Last=previousSurface;memory.Pending=null;memory.Heat=Session.Results.Count;MaintenanceFinished?.Invoke();};
        gate=new();scene.AddChild(gate);gate.Build(Session.Track);revision=Session.Track.Revision;lastHeats=Session.Results.Count;surfaceHeat=lastHeats;previousSurface=memory.Last;
        var drop=new StandardMaterial3D{AlbedoColor=new(.70f,.83f,.90f,.25f),Transparency=BaseMaterial3D.TransparencyEnum.Alpha,ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded};
        rain=new CpuParticles3D{Amount=700,Lifetime=.8,LocalCoords=false,Emitting=false,EmissionShape=CpuParticles3D.EmissionShapeEnum.Box,EmissionBoxExtents=new(20,8,20),Direction=Vector3.Down,Spread=2,InitialVelocityMin=16,InitialVelocityMax=23,Gravity=new(0,-6,0),Mesh=new BoxMesh{Size=new(.008f,.20f,.008f),Material=drop}};scene.AddChild(rain);
    }
    public override void _Input(InputEvent ev)
    {
        if(CameraMode is not(3 or 5 or 6)||!IsVisibleInTree())return;
        if(ev is InputEventMouseMotion motion&&Input.IsMouseButtonPressed(MouseButton.Right)){orbitYaw-=motion.Relative.X*.006f;orbitPitch=Mathf.Clamp(orbitPitch+motion.Relative.Y*.004f,-.12f,.65f);}
        if(ev is InputEventMouseButton {Pressed:true} wheel){if(wheel.ButtonIndex==MouseButton.WheelUp)orbitZoom=Math.Max(.45f,orbitZoom*.9f);else if(wheel.ButtonIndex==MouseButton.WheelDown)orbitZoom=Math.Min(2.8f,orbitZoom*1.1f);}
    }
    public static double VisualLean(double lean)=>RacingSpace.VisualLean(lean);
    internal static StandardMaterial3D Paint(string color,float roughness=1)=>Geo.Paint(color,roughness);
    internal static MeshInstance3D Box(Node3D p,Vector3 size,Vector3 at,Material m)=>Geo.Box(p,size,at,m);
    internal static void Sphere(Node3D p,float radius,Vector3 at,Material m)=>Geo.Sphere(p,Vector3.One*radius,at,m);
    internal static void Tube(Node3D p,Vector3 a,Vector3 b,float r,Material m)=>Geo.Tube(p,a,b,r,m);
    static Vector3 P(TrackState t,double d,double lane)=>ReliefSurface.Position(t,d,lane);
    public void CycleCamera(){CameraMode=(CameraMode+1)%7;initialized=false;}
    public void ChaseCamera(){CameraMode=2;initialized=false;}
    public void WatchCamera(){CameraMode=1;initialized=false;}
    public void ShowLivery(){CameraMode=3;initialized=false;}
    public void ShowStadium(){CameraMode=0;initialized=false;}
    public void ShowSurface(){CameraMode=5;initialized=false;}
    public void ShowSuit(){CameraMode=6;initialized=false;}
    public void ShowTrackside(){CameraMode=4;initialized=false;}
    public void BeginMaintenance(bool demonstration=false)
    {
        if(fleet.Active||Session?.Race is {Complete:false})return;
        if(Session is null)return;var presented=presentations.GetOrCreateValue(Session);
        int heat=Session.Results.Count;if(!demonstration&&(!new[]{4,7,10,13}.Contains(heat)||presented.Contains(heat)))return;
        presented.Add(heat);fleet.Start();CameraMode=4;initialized=false;
    }
    public void SkipMaintenance()=>fleet.Skip();
    public override void _Process(double delta)
    {
        if(Session is null||scene is null)return;
        var size=GetRect().Size;var resolution=new Vector2I(Math.Max(640,(int)size.X),Math.Max(360,(int)size.Y));if(viewport.Size!=resolution)viewport.Size=resolution;
        bool f=Input.IsPhysicalKeyPressed(Key.F);if(f&&!fHeld)CycleCamera();fHeld=f;refresh+=delta;
        var material=(ShaderMaterial)surface.Node.MaterialOverride;
        bool liveRace=Session.Race is {Complete:false} && !fleet.Active;
        soilClock+=delta;
        if(liveRace && (!soilActive || soilClock>=.35)){
            liveSoil.Update(Session.Track,material);
            soilClock=0;soilActive=true;
        }
        if(!liveRace && soilActive){
            material.SetShaderParameter("live_enabled",false);
            soilActive=false;
        }
        if(!liveRace && Session.Track.Revision!=revision&&refresh>.65)
        {
            if(Session.Results.Count>surfaceHeat&&new[]{4,7,10,13}.Contains(Session.Results.Count)&&previousSurface is {} previous){surface.Previous=TrackState.Restore(previous);surface.SweepProgress=0;memory.Pending=previous;}
            surface.Rebuild();revision=Session.Track.Revision;refresh=0;surfaceHeat=Session.Results.Count;memory.Heat=surfaceHeat;if(surface.Previous is null){previousSurface=Session.Track.Snapshot();memory.Last=previousSurface;}
        }
        if(fleet.Active&&surface.Previous is not null&&refresh>.80){surface.SweepProgress=fleet.Progress;surface.Rebuild();refresh=0;}
        if(Session.Results.Count!=lastHeats){lastHeats=Session.Results.Count;}
        fleet.Update(delta);var race=Session.Race;gate.Visible=!fleet.Active;gate.UpdateFrom(race);
        if(machines.Count==0||race!=shownRace||grid!=(race?.GridRevision??0))
        {
            initialized=false;foreach(var m in machines)m.Root.QueueFree();machines.Clear();shownRace=race;grid=race?.GridRevision??0;
            var riders=race?.Bikes.Select(b=>b.Starter).ToArray()??new[]{new Starter(9,Session.Home.At(9),"red"),new Starter(1,Session.Away.At(1),"white"),new Starter(10,Session.Home.At(10),"blue"),new Starter(2,Session.Away.At(2),"yellow")};
            foreach(var s in riders)machines.Add(new(scene,s,s.Number>=9?HomeKit:AwayKit));
        }
        for(int i=0;i<machines.Count;i++){machines[i].Update(Session.Track,race?.Bikes[i],i,delta,CameraMode,OnboardNumber==race?.Bikes[i].Starter.Number);if(fleet.Active)machines[i].Root.Visible=false;}
        var focus=race?.Bikes.FirstOrDefault(b=>b.Starter.Rider.Id==FollowRiderId)??race?.Bikes.FirstOrDefault(b=>b.Starter.Number>=9&&!b.RemovedFromTrack)??race?.Bikes[0];
        double fd=focus?.Distance??0,fl=focus?.Lane??Session.Track.GridLane(0);var pos=P(Session.Track,fd,fl);var tangent=RideCamera.Along(Session.Track,fd,fl);var outside=new Vector3(-tangent.Z,0,tangent.X);
        Vector3 desired,target;
        if(fleet.Active)
        {double distance=fleet.Progress*Session.Track.Length;var p=P(Session.Track,distance,Session.Track.WidthAt(distance)*.55);var t=(P(Session.Track,distance+.1,Session.Track.WidthAt(distance)*.55)-p).Normalized();var outwards=new Vector3(-t.Z,0,t.X);desired=p-outwards*11-t*16+Vector3.Up*3.8f;target=p-t*8+Vector3.Up;}
        else if(CameraMode==0){desired=new(0,95,115);target=new(0,0,0);}
        else if(CameraMode==1)
        {
            var points=race?.Bikes.Where(b=>!b.RemovedFromTrack&&!b.Fell&&!b.Excluded).Select(b=>P(Session.Track,b.Distance,b.Lane)+Vector3.Up).ToArray()??[];if(points.Length==0)points=[pos+Vector3.Up];
            Vector3 min=points[0],max=points[0];foreach(var p in points){min=min.Min(p);max=max.Max(p);}target=(min+max)/2;float radius=Math.Max(9,points.Max(p=>p.DistanceTo(target))+5);float distance=radius/(float)Math.Sin(camera.Fov*Math.PI/360)*1.20f;desired=target+new Vector3(.06f,.86f,.50f).Normalized()*distance;
        }
        else if(CameraMode==2){
            rideRig.Follow(Session.Track,fd,fl,RideCamera.Mount.Chase,delta,!initialized);
            desired=rideRig.Eye;target=rideRig.Aim;
        }
        else if(CameraMode==3){var body=pos-tangent*(float)RacingSpace.NoseOffset;desired=body-tangent*3+outside*2.8f+Vector3.Up*1.35f;target=body+Vector3.Up*.70f;}
        else if(CameraMode==5)
        {var rut=Session.Track.Ruts.FirstOrDefault();double d=rut?.Distance??Session.Track.Length*.18;double lane=(rut?.LaneFraction??.62)*Session.Track.WidthAt(d);var p=P(Session.Track,d,lane);var t=(P(Session.Track,d+.1,lane)-p).Normalized();desired=p-t*.50f+new Vector3(-t.Z,0,t.X)*.85f+Vector3.Up*.24f;target=p+t*.20f;}
        else if(CameraMode==6){var body=pos-tangent*(float)RacingSpace.NoseOffset;desired=body-tangent*2+Vector3.Up*2.65f;target=body+Vector3.Up*1.35f;}
        else{desired=pos+outside*7-tangent*6+Vector3.Up*1.25f;target=pos-tangent*.7f+Vector3.Up*.65f;}
        if(CameraMode is 3 or 5 or 6&&!fleet.Active)
        {var offset=desired-target;offset=offset.Rotated(Vector3.Up,orbitYaw)*orbitZoom;offset.Y+=orbitPitch*orbitZoom;desired=target+offset;}
        camera.Fov=CameraMode is 5 or 6?42:54;
        lens.DofBlurFarEnabled=CameraMode is 3 or 5 or 6&&!fleet.Active;lens.DofBlurFarDistance=CameraMode==5?1.6f:6;lens.DofBlurFarTransition=CameraMode==5?4:8;lens.DofBlurAmount=.025f;
        bool smooth = initialized && lastFocusId == focus?.Starter.Rider.Id && (CameraMode != 2 || fleet.Active);
        float blend = smooth ? (float)(1 - Math.Exp(-delta * 7)) : 1f;
        camera.Position = camera.Position.Lerp(desired, blend);
        filteredAim = filteredAim.Lerp(target, blend);
        camera.LookAt(filteredAim, Vector3.Up);
        lastFocusId = focus?.Starter.Rider.Id;
        initialized = true;
        if(Session.Track.Weather is {} weather){float cloud=(float)weather.Current.Cloud;sun.LightEnergy=1.5f-cloud*.55f;atmosphere.Environment.FogDensity=.0013f+(float)weather.Current.Rain*.0006f;rain.Position=pos+Vector3.Up*10;rain.Emitting=weather.Current.Rain>.1;rain.Direction=new((float)Math.Cos(weather.Current.WindDirection)*.12f,-1,(float)Math.Sin(weather.Current.WindDirection)*.12f);}
    }
}
