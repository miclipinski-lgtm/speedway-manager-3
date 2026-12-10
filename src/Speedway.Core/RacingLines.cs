namespace Speedway.Core;

public sealed partial class TrackState
{
    // Game calibration: working loose aggregate needs moisture and a yielding top layer.
    // It is a local material response, never an unconditional outside-lane bonus.
    public double DriveBite(double distance,double lane)
    {
        return DriveBite(Sample(distance,lane));
    }
    static double DriveBite((double Moisture,double Compaction,double Loose,double Roughness) s)
    {
        double working=Math.Clamp((s.Loose-.08)/.18,0,1)*Math.Clamp((.70-s.Loose)/.25,0,1);
        double water=Math.Clamp((s.Moisture-.28)/.14,0,1)*Math.Exp(-Math.Pow((s.Moisture-.47)/.22,2));
        return working*water*Math.Clamp((1.05-s.Compaction)*2.4,.15,1);
    }
}
public sealed partial class RaceSimulation
{
    double LinePace(Bike bike,double fraction)
    {
        double engine=(.83+bike.Starter.Rider.Ability*.0034)*Math.Clamp(bike.Starter.Rider.EnginePerformance,.80,1.08),top=28.2*engine;
        double total=0;
        foreach(double d in new[]{Track.Straight/2+Track.Arc/2,Track.Straight*1.5+Track.Arc*1.5})
        {
            double lane=fraction*Track.WidthAt(d),radius=Track.LocalRadius(d,lane),corner=Math.Min(top,CornerSpeed(bike,d,lane));
            double drive=Math.Max(2,7.8*engine*Track.Grip(d,lane)-.006*corner*corner);
            double accelerate=Math.Min(Track.Straight,Math.Max(0,(top*top-corner*corner)/(2*drive)));
            double outSpeed=Math.Sqrt(corner*corner+2*drive*accelerate);
            total+=Math.PI*radius/Math.Max(5,corner)+(outSpeed-corner)/drive+(Track.Straight-accelerate)/top;
        }
        return Track.Length/total;
    }
}
