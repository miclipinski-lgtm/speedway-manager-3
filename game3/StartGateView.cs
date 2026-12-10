using Godot;
using Speedway.Core;

namespace Speedway.Game;

public partial class StartGateView : Node3D
{
    private TrackState track=null!;
    private Node3D tape=null!,marshal=null!,leftArm=null!,rightArm=null!;
    private StandardMaterial3D lamp=null!;
    private OmniLight3D glow=null!;
    private static Vector3 V(System.Numerics.Vector3 p)=>new(p.X,p.Y,p.Z);
    public void Build(TrackState state)
    {
        track=state;
        StandardMaterial3D white=TrackView.Paint("e1e5de"),metal=TrackView.Paint("7b858a",.4f),black=TrackView.Paint("1b252b");
        tape=new Node3D();AddChild(tape);
        foreach(float lane in new[]{-.65f,(float)track.Width+.65f})
        {
            var p=V(track.Position(0,lane,false));
            TrackView.Tube(this,p,p+Vector3.Up*3.5f,.075f,metal);
            TrackView.Box(this,new(.25f,.40f,.28f),p+Vector3.Up*1.0f,black);
        }
        // Two slender bands follow the banking; lifting is driven by the simulation clock.
        foreach(float height in new[]{.58f,.78f})
            TrackView.Tube(tape,V(track.Position(0,-.6,false))+Vector3.Up*height,
                V(track.Position(0,track.Width+.6,false))+Vector3.Up*height,.018f,white);
        // Green lamp faces the riders, above the inside post.
        var signal=V(track.Position(.1,-.75,false))+Vector3.Up*2.6f;
        TrackView.Box(this,new(.18f,.64f,.5f),signal,black);
        lamp=TrackView.Paint("10241b");lamp.EmissionEnabled=true;
        TrackView.Sphere(this,.20f,signal+new Vector3(.14f,0,0),lamp);
        glow=new OmniLight3D{Position=signal,OmniRange=4,LightColor=new("36ff6b"),LightEnergy=0};AddChild(glow);
        marshal=new Node3D();AddChild(marshal);
        StandardMaterial3D jacket=TrackView.Paint("eff04e"),skin=TrackView.Paint("c59a7c"),navy=TrackView.Paint("243645"),stripe=TrackView.Paint("c9d6cf");
        // Local +Z faces the starting riders. The official stands between B and C.
        TrackView.Tube(marshal,new(-.14f,.1f,0),new(-.12f,.88f,0),.085f,navy);
        TrackView.Tube(marshal,new(.14f,.1f,0),new(.12f,.88f,0),.085f,navy);
        TrackView.Box(marshal,new(.19f,.12f,.34f),new(-.14f,.06f,.08f),black);
        TrackView.Box(marshal,new(.19f,.12f,.34f),new(.14f,.06f,.08f),black);
        TrackView.Box(marshal,new(.44f,.63f,.28f),new(0,1.15f,0),jacket);
        TrackView.Box(marshal,new(.46f,.07f,.30f),new(0,1.06f,0),stripe);
        TrackView.Sphere(marshal,.17f,new(0,1.65f,0),skin);
        TrackView.Box(marshal,new(.35f,.08f,.38f),new(0,1.79f,.03f),navy);
        leftArm=new Node3D{Position=new(-.25f,1.40f,0)};rightArm=new Node3D{Position=new(.25f,1.40f,0)};
        marshal.AddChild(leftArm);marshal.AddChild(rightArm);
        foreach(var arm in new[]{leftArm,rightArm})
        {TrackView.Tube(arm,Vector3.Zero,new(0,-.54f,0),.06f,jacket);TrackView.Sphere(arm,.065f,new(0,-.59f,0),skin);}
        UpdateFrom(null);
    }
    public void UpdateFrom(RaceSimulation? race)
    {
        double t=race?.SequenceTime??0;
        tape.Position=Vector3.Up*(float)((race?.TapeLift??0)*2.4);
        bool green=race?.GreenLightOn==true;
        lamp.AlbedoColor=new(green?"24df54":"123320");lamp.Emission=green?new("23e952"):Colors.Black;lamp.EmissionEnergyMultiplier=green?1.4f:0;
        glow.LightEnergy=green?.6f:0;
        float back=(float)Math.Clamp((t-RaceSimulation.MarshalSignalAt)/2.1,0,1);
        float exit=(float)Math.Clamp((t-3.3)/2.0,0,1);
        marshal.Position=V(track.Position(-.20-back*5.5-exit*2.0,track.Width/2-exit*9.0));
        Vector3 direction=(V(track.Position(-1,7))-V(track.Position(0,7))).Normalized();
        marshal.LookAt(marshal.Position-direction,Vector3.Up);
        float arm=t<.5?(float)(t/.5)*1.42f:t<RaceSimulation.MarshalSignalAt?1.42f:Math.Max(0,1.42f-(float)(t-RaceSimulation.MarshalSignalAt)*8);
        leftArm.Rotation=new(0,0,-arm);rightArm.Rotation=new(0,0,arm);
    }
}
