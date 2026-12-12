using Godot;
using Speedway.Core;
namespace Speedway.Game;

// A second camera in the same rendered world; it never steps or modifies physics.
public partial class RiderOnboard : SubViewportContainer
{
    public TrackView? Source {get;set;}
    public int? RiderNumber {get;set;}
    public bool Rear {get;set;}
    public int? ShownNumber {get;private set;}
    public Vector3 EyePosition=>camera?.GlobalPosition??Vector3.Zero;
    SubViewport viewport=null!;Camera3D camera=null!;
    readonly RideCamera riderCamera=new();
    RaceSimulation? lastRace;
    int lastGrid=-1;
    bool lastRear;
    bool initialized;TrackView? previousSource;
    public override void _Ready()
    {
        CustomMinimumSize=new(220,136);Stretch=true;MouseFilter=MouseFilterEnum.Ignore;
        viewport=new SubViewport{Size=new(440,272),OwnWorld3D=false,RenderTargetUpdateMode=SubViewport.UpdateMode.Disabled,Msaa3D=Viewport.Msaa.Msaa2X};AddChild(viewport);
        camera=new Camera3D{Current=true,Fov=86,Near=.055f,Far=600,CullMask=1};viewport.AddChild(camera);
    }
    public override void _Process(double delta)
    {
        if(!IsVisibleInTree()||Source?.CameraMode==7||Source?.RaceWorld is not {} world||Source.Session is not {} session){viewport.RenderTargetUpdateMode=SubViewport.UpdateMode.Disabled;ShownNumber=null;initialized=false;return;}
        if(previousSource!=Source){viewport.World3D=world;previousSource=Source;initialized=false;}
        viewport.RenderTargetUpdateMode=SubViewport.UpdateMode.Always;
        var bike=session.Race?.Bikes.FirstOrDefault(b=>b.Starter.Number==RiderNumber&&!b.RemovedFromTrack&&!b.Excluded&&!b.Fell)
            ??session.Race?.Bikes.FirstOrDefault(b=>!b.RemovedFromTrack&&!b.Excluded&&!b.Fell);
        if(bike is null){ShownNumber=null;initialized=false;Source.OnboardNumber=null;return;}
        var race=session.Race!;
        bool cut=!initialized || lastRace!=race || lastGrid!=race.GridRevision ||
            Rear!=lastRear || ShownNumber!=bike.Starter.Number;
        lastRace=race;lastGrid=race.GridRevision;lastRear=Rear;
        ShownNumber=bike.Starter.Number;Source.OnboardNumber=ShownNumber;
        var track=session.Track;
        var pose=RacingSpace.GetPose(track,bike);
        var origin=new Vector3(pose.Root.X,track.Position(bike.Distance,bike.Lane,false).Y,pose.Root.Y);
        var mount=Rear?RideCamera.Mount.Rear:RideCamera.Mount.Front;
        riderCamera.Follow(track,bike.Distance,bike.Lane,mount,delta,cut,origin);
        camera.Position=riderCamera.Eye;
        camera.LookAt(riderCamera.Aim,Vector3.Up);
        initialized=true;
    }
}
