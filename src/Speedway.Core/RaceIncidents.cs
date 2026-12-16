using System.Numerics;
namespace Speedway.Core;

public record RaceIncident(double Time,int Victim,int Culprit,string Cause,double Speed,double Impact,int InjuryMatches,string Decision);
public sealed partial class RaceSimulation
{
    public List<RaceIncident> Incidents {get;}=[];
    // Balance requested 2026-10-21: grazing the fence is recoverable; only a substantial normal impact causes a fall.
    public const double MinFenceCrashSpeed=20;
    public const double MinFenceNormalImpact=9;
    public const double InjuryProbability=.10;
    public static bool HardFenceImpact(double speed,double normalImpact)=>speed>=MinFenceCrashSpeed&&normalImpact>=MinFenceNormalImpact&&normalImpact/Math.Max(1,speed)>=Math.Sin(20*Math.PI/180);
    public bool FenceImpact(Bike bike)=>HardFenceImpact(bike.Speed,bike.LateralSpeed)&&RacingSpace.LaneBounds(Track,bike).Max>=Track.WidthAt(bike.Distance)-.02;
    void RegisterCrash(Bike victim,Bike culprit,double impact,string cause)
    {
        if(victim.Excluded||victim.FinishTime is not null||culprit.FinishTime is not null||culprit.Excluded||NeedsRestart)return;
        bool lastLap=Bikes.Where(x=>!x.Excluded&&!x.Retired&&!x.Fell).Max(x=>x.Distance)>=Track.Length*3;
        double severity=Math.Clamp((victim.Speed-15)/25+impact/12,0,1.5);
        victim.Fell=!lastLap||victim==culprit;culprit.Excluded=true;
        victim.InjuryMatches=random.Next()<InjuryProbability?Math.Clamp(2+(int)(random.Next()*2+severity*1.2),2,5):0;
        victim.InjuryDays=victim.InjuryMatches*7;
        string decision=lastLap?"Ostatnie okrążenie: pozostali jadą do mety":"Powtórka bez sprawcy";
        Incidents.Add(new(Time,victim.Starter.Number,culprit.Starter.Number,cause,victim.Speed,impact,victim.InjuryMatches,decision));
        Incident=$"{cause}: {victim.Starter.Rider.Name}. Wykluczenie: {culprit.Starter.Rider.Name}. {decision}."+(victim.InjuryMatches>0?$" Kontuzja: {victim.InjuryMatches} meczów.":" Bez kontuzji.");
        culprit.RemovedFromTrack=lastLap;
        NeedsRestart=!lastLap;
    }
    void ApplyRoost()
    {
        foreach(var b in Bikes)b.RoostEmission=!b.Fell&&!b.Excluded&&!b.RemovedFromTrack&&b.FinishTime is null?
            Math.Clamp(b.Speed/24,0,1.4)*Math.Max(.045,Track.RoostMass(b.Distance,b.Lane)*(.25+.75*b.Throttle)*(.55+b.Slip)):0;
        foreach(var target in Bikes.Where(x=>!x.Fell&&!x.Excluded&&x.FinishTime is null))
        {
            double exposure=0,deposit=0;var point=RacingSpace.GetPose(Track,target).Anchor;
            foreach(var source in Bikes.Where(x=>x!=target&&x.RoostEmission>0))
            {
                var pose=RacingSpace.GetPose(Track,source);var delta=point-pose.Root;
                double behind=-Vector2.Dot(delta,pose.Forward),side=Math.Abs(Vector2.Dot(delta,pose.Right));
                double width=.45+Math.Max(0,behind)*.20;
                if(behind is >.6 and <11&&side<width){
                    double amount=source.RoostEmission*Math.Exp(-behind/5)*(1-side/width);
                    double wet=Math.Clamp((Track.Sample(source.Distance,source.Lane).Moisture-.20)/.46,0,1);
                    exposure+=amount;
                    deposit+=amount*(.12+wet*1.72);
                }
            }
            target.Mud=1-(1-target.Mud)*Math.Exp(-StepSeconds*deposit);
            target.RoostLoad+=(Math.Min(1.5,exposure)-target.RoostLoad)*Math.Min(1,StepSeconds*4);
            target.RoostDeceleration=target.RoostLoad*1.7;
        }
    }
}
