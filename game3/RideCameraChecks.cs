using Godot;
namespace Speedway.Game;

public partial class Main
{
    void CheckRideCamera()
    {
        var track=session.Track;
        foreach(int frequency in new[]{30,60,144})
        foreach(var mount in Enum.GetValues<RideCamera.Mount>())
        {
            var rig=new RideCamera();
            double dt=1.0/frequency;
            for(int i=0;i<frequency*18;i++)
            {
                double d=track.Length*.94+i*dt*28;
                double lane=track.WidthAt(d)*.48;
                Vector3 lastEye=rig.Eye;
                rig.Follow(track,d,lane,mount,dt,i==0);
                var direction=(rig.Aim-rig.Eye).Normalized();
                if(!direction.IsFinite()||!rig.Eye.IsFinite()||direction.Y>0||direction.Y<-.38f)
                    throw new InvalidOperationException("Skok pochylenia kamery: "+mount);
                if(i>0 && rig.Eye.DistanceTo(lastEye)>56*dt+.08)
                    throw new InvalidOperationException("Skok pozycji kamery: "+mount);
            }
        }
        GD.Print("SM3_CAMERA_OK chase/front/rear, lap seam, 30/60/144 Hz");
    }
}
