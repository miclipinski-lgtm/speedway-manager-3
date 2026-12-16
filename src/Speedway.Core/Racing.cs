namespace Speedway.Core;

public sealed class RaceRandom(uint seed)
{
    private uint state=seed==0?0x9e3779b9:seed;
    public double Next(){state^=state<<13;state^=state>>17;state^=state<<5;return state/4294967296.0;}
}
public record Starter(int Number,Rider Rider,string Helmet);
public sealed class Bike(Starter starter,int gate,double form)
{
    public Starter Starter {get;}=starter;
    public int Gate {get;}=gate;
    public double Form {get;}=form;
    public double Distance {get;set;}
    public double Lane {get;set;}=1.6+gate*3.5;
    public double Speed {get;set;}
    public double Slip {get;set;}
    public double Lean {get;set;}
    public double RollVelocity {get;set;}
    public double Heading {get;set;}
    public double LateralSpeed {get;set;}
    public double SlipAngle {get;set;}
    public double Throttle {get;set;}
    public double SlipDeceleration {get;set;}
    public double CurbScrub {get;set;}
    public double ManualSeconds {get;set;}
    public int? BlockedBy {get;set;}
    public int? ContactWith {get;set;}
    public double ContactSeconds {get;set;}
    public double ContactSeverity {get;set;}
    public DuelAction Duel {get;set;}
    public double TargetLane {get;set;}=1.6+gate*3.5;
    public double NextLineChoice {get;set;}
    public double TargetLaneFraction {get;set;}
    public double? FinishTime {get;set;}
    public bool Fell {get;set;}
    public bool Retired {get;set;}
    public int InjuryDays {get;set;}
    public int InjuryMatches {get;set;}
    public bool Excluded {get;set;}
    public double TrackLaps {get;set;}
    public double SurfaceFamiliarity {get;set;}=starter.Rider.TrackKnowledge;
    public double RoostEmission {get;set;}
    public double Mud {get;set;}
    public double RoostLoad {get;set;}
    public double RoostDeceleration {get;set;}
    public Dictionary<int,int> RutLaps {get;}=[];
    public int RutHits {get;set;}
    public double RutDisturbance {get;set;}
    public bool RemovedFromTrack {get;set;}
}
// Steering is rider lean input: -1 left, +1 right. It never translates the bike directly.
public record RiderControl(double Throttle,double Steering,bool Launch=false);
public sealed class KeyboardSteering
{
    public double Value {get;private set;}
    public void Reset()=>Value=0;
    public double Step(double direction,double seconds)
    {
        direction=Math.Clamp(direction,-1,1);
        double rate=direction==0?4:2.6;
        Value+=Math.Clamp(direction-Value,-rate*seconds,rate*seconds);return Value;
    }
}
public enum StartPhase { Grid, MarshalClearing, GreenLight, Racing }
public record RaceFinish(int Number,string RiderId,int Place,int Points,bool Fell,int InjuryDays,double? Time,string Status="finished",int InjuryMatches=0,double TrackLaps=0,double SurfaceFamiliarity=0,double ManualSeconds=0);

public sealed partial class RaceSimulation
{
    public const string Version="0.13.1-lines-and-playoffs";
    public const double StepSeconds=1.0/60;
    public const double MaxLean=1.15;
    private readonly RaceRandom random;
    private readonly Dictionary<string,double> reaction=[];
    public TrackState Track {get;}
    public List<Bike> Bikes {get;}
    public double Time {get;private set;}
    public const double MarshalSignalAt=1.2,GreenLightAt=3.6;
    public double SequenceTime {get;private set;}
    public double TapeReleaseAt {get;private set;}
    public StartPhase StartPhase=>SequenceTime<MarshalSignalAt?StartPhase.Grid:SequenceTime<GreenLightAt?StartPhase.MarshalClearing:SequenceTime<TapeReleaseAt?StartPhase.GreenLight:StartPhase.Racing;
    public bool GreenLightOn=>SequenceTime>=GreenLightAt&&Time<10;
    public double TapeLift=>Math.Clamp((SequenceTime-TapeReleaseAt)/.18,0,1);
    public int Restarts {get;private set;}
    public int GridRevision {get;private set;}
    public List<Bike> MedicalWithdrawals {get;}=[];
    public bool NeedsRestart {get;private set;}
    public string? Incident {get;private set;}
    public bool Complete=>!NeedsRestart&&Bikes.All(b=>b.Fell||b.Excluded||b.Retired||b.FinishTime is not null);
    public long ContactFrames {get;private set;}
    public int Overtakes {get;private set;}
    public bool ClutchStart {get;init;}
    readonly HashSet<string> launched=[];
    public double ReactionFor(string riderId)=>reaction[riderId];
    public RaceSimulation(TrackState track,IReadOnlyList<Starter?> starters,uint seed)
    {
        Track=track;random=new(seed);Bikes=[];TapeReleaseAt=GreenLightAt+1.4+random.Next()*1.4;
        initialTrack=track.Snapshot();telemetrySeed=seed;initialStarters=starters.ToArray();
        for(int i=0;i<starters.Count;i++)if(starters[i] is Starter starter)
        {
            Bikes.Add(new(starter,i,.97+random.Next()*.06){Lane=track.GridLane(i),TargetLane=track.GridLane(i)});
            reaction[starter.Rider.Id]=.12+(100-starter.Rider.StartSkill)*.004+random.Next()*.10;
        }
    }
    public double CornerSpeed(Bike bike,double distance,double lane)
    {
        double radius=Track.LocalRadius(distance,lane);
        double lateral=Math.Min(1.42*Track.Grip(distance,lane)+Track.LocalBank(distance,lane),Math.Tan(MaxLean)*.87);
        double style=1;
        if(bike.Starter.Rider.Style is {} traits){
            var surface=Track.Sample(distance,lane);
            style=traits.Multiplier(lane/Track.WidthAt(distance),surface.Moisture,surface.Compaction);
        }
        return style*Math.Sqrt(9.81*radius*lateral)*(.93+bike.Starter.Rider.DistanceSkill*.0012)*(.98+.025*bike.SurfaceFamiliarity);
    }
    public void Step(string? controlledId=null,RiderControl? control=null)
    {
        if(Complete||NeedsRestart)return;
        RecordControl(controlledId,control);
        if(ClutchStart && StartPhase!=StartPhase.Racing)
        {
            foreach(var bike in Bikes.Where(b=>!b.Excluded&&!b.RemovedFromTrack&&!b.Fell))
            {
                bool isPlayer=bike.Starter.Rider.Id==controlledId && control!=null;
                bool early=isPlayer ? control!.Launch : StartPhase==StartPhase.GreenLight && random.Next()<StepSeconds*.002;
                if(!early)continue;
                bike.Excluded=true;bike.RemovedFromTrack=true;
                Incident="Taśma: "+bike.Starter.Rider.Name+". Wykluczenie z biegu.";
                Incidents.Add(new(0,bike.Starter.Number,bike.Starter.Number,"Taśma",0,0,0,"Wykluczenie za falstart"));
                NeedsRestart=Bikes.Any(b=>!b.Excluded&&!b.RemovedFromTrack&&!b.Fell);
                return;
            }
        }
        SequenceTime+=StepSeconds;
        if(StartPhase!=StartPhase.Racing)return;
        Time+=StepSeconds;
        Track.Advance(StepSeconds);
        var order=Bikes.OrderByDescending(b=>b.Distance).ToArray();
        var previousDistances=Bikes.ToDictionary(b=>b.Starter.Number,b=>b.Distance);
        ApplyRoost();
        foreach(var bike in order)
        {
            bike.ContactSeconds=Math.Max(0,bike.ContactSeconds-StepSeconds);
            bike.ContactSeverity=0;bike.BlockedBy=null;
            if(bike.ContactSeconds==0){bike.Duel=DuelAction.None;bike.ContactWith=null;}
            bool manual=controlledId==bike.Starter.Rider.Id&&control is not null&&bike.FinishTime is null;
            bike.Throttle=manual?Math.Clamp(control!.Throttle,0,1):1;
            if(bike.Fell||bike.Excluded||bike.Retired||(!(ClutchStart&&manual)&&Time<reaction[bike.Starter.Rider.Id]))continue;
            if(ClutchStart && manual && !launched.Contains(bike.Starter.Rider.Id)){
                if(!control!.Launch)continue;
                launched.Add(bike.Starter.Rider.Id);
            }
            if(manual)bike.ManualSeconds+=StepSeconds;
            var rider=bike.Starter.Rider;
            var soil=Track.Sample(bike.Distance,bike.Lane);
            double grip=Track.Grip(bike.Distance,bike.Lane);
            double radius=Track.LocalRadius(bike.Distance,bike.Lane),width=Track.WidthAt(bike.Distance);
            double referenceYaw=Track.InCorner(bike.Distance)?bike.Speed/radius:0;
            double targetLean;
            if(manual)targetLean=-Math.Clamp(control!.Steering,-1,1)*MaxLean;
            else
            {
                bike.TargetLane=AiLane(bike,order);
                double desiredHeading=Math.Clamp((bike.TargetLane-bike.Lane)*.13,-.32,.32);
                if(desiredHeading>0)desiredHeading*=Math.Clamp((width-RacingSpace.LaneBounds(Track,bike).Max)/1.6,0,1);
                double outerRoom=width-RacingSpace.LaneBounds(Track,bike).Max;
                if(bike.Speed*Math.Max(0,Math.Sin(bike.Heading))*1.4>Math.Max(0,outerRoom-1.1))
                {desiredHeading=Math.Min(desiredHeading,-.26);bike.Throttle=0;}
                double lookDistance=bike.Distance+bike.Speed*.9,lookLane=Math.Clamp(bike.Lane+bike.Speed*Math.Sin(bike.Heading)*.9,.5,Track.WidthAt(bike.Distance+bike.Speed*.9)-.5);
                if(Track.InCorner(lookDistance)&&bike.Speed>CornerSpeed(bike,lookDistance,lookLane)+.5)bike.Throttle=0;
                double yaw=referenceYaw-(desiredHeading-bike.Heading)*2.8;
                if(!Track.InCorner(bike.Distance)&&Track.InCorner(bike.Distance+bike.Speed*.18))yaw+=bike.Speed/radius*.55;
                targetLean=Math.Clamp(Math.Atan(yaw*Math.Max(4,bike.Speed)/9.81),-MaxLean,MaxLean);
            }
            bike.RollVelocity+=(targetLean-bike.Lean)*58*StepSeconds-bike.RollVelocity*13*StepSeconds;
            bike.Lean=Math.Clamp(bike.Lean+bike.RollVelocity*StepSeconds,-MaxLean,MaxLean);
            double requestedLateral=9.81*Math.Tan(bike.Lean);
            double lateralCapacity=9.81*(1.6*grip+Track.LocalBank(bike.Distance,bike.Lane));
            double actualYaw=Math.Clamp(requestedLateral,-lateralCapacity,lateralCapacity)/Math.Max(bike.Speed,4);
            bike.Heading=Math.Clamp(bike.Heading+(referenceYaw-actualYaw)*StepSeconds,-.65,.65);
            double throttle=bike.Throttle;
            double engine=(.83+rider.Ability*.0034)*Math.Clamp(rider.EnginePerformance,.80,1.08);
            double topSpeed=28.2*engine;
            double cornerSpeed=CornerSpeed(bike,bike.Distance,bike.Lane);
            double toCorner=Track.DistanceToCorner(bike.Distance);
            topSpeed=Math.Min(topSpeed,Math.Sqrt(cornerSpeed*cornerSpeed+2*7.5*toCorner));
            double knowledgeError=(1-bike.SurfaceFamiliarity)*(Math.Abs(soil.Moisture-.42)*.12+.025);
            topSpeed*=bike.Form*(1-knowledgeError-soil.Roughness*.09);
            double overload=Math.Max(0,Math.Abs(requestedLateral)/lateralCapacity-1);
            double requiredLateral=Track.InCorner(bike.Distance)?bike.Speed*bike.Speed/radius:0;
            double scrub=Math.Max(0,(Math.Abs(requestedLateral)-requiredLateral)/lateralCapacity-.25);
            double turn=Math.Clamp(Math.Abs(requestedLateral)/14,0,1);
            double slipTarget=Math.Sign(requestedLateral)*Math.Min(.88,
                (turn*(.10+.14*throttle)+.22*scrub+.22*overload+.20*Math.Abs(bike.Heading))
                *Math.Clamp(bike.Speed/10,0,1));
            bike.SlipAngle+=(slipTarget-bike.SlipAngle)*5*StepSeconds;
            bike.Slip=Math.Clamp(Math.Abs(bike.SlipAngle)/.88,0,1);
            double traction=1/(1+4*Math.Pow(Math.Max(0,Math.Abs(bike.SlipAngle)-.30),2));
            double drive=7.8*engine*grip*throttle;
            // Same tyre scrub and traction loss for human and AI. Units: m/s².
            bike.SlipDeceleration=.055*bike.Speed*bike.Speed*Math.Pow(Math.Sin(bike.SlipAngle),2)+drive*(1-traction);
            double acceleration=drive-.006*bike.Speed*bike.Speed-(1-throttle)*2.8-bike.SlipDeceleration-bike.RoostDeceleration-soil.Loose*.35-3*Math.Pow(Math.Max(0,soil.Loose-.35),2)-Track.WindDrag(bike.Distance,bike.Lane,bike.Speed);
            double previousSpeed=bike.Speed;
            bike.Speed=Math.Max(0,bike.Speed+acceleration*StepSeconds);
            if(bike.Speed>topSpeed)bike.Speed=previousSpeed<=topSpeed?topSpeed:Math.Max(topSpeed,Math.Min(bike.Speed,previousSpeed)-9*StepSeconds);
            var obstacle=RacingSpace.ObstacleAhead(Track,bike,order,out double room);
            if(obstacle is not null&&room<Math.Max(.4,bike.Speed*.22))
            {
                double limit=obstacle.Speed+Math.Max(0,room-.15)/.30;
                if(bike.Speed>limit)bike.Speed=Math.Max(limit,bike.Speed-12*StepSeconds);
                bike.BlockedBy=obstacle.Starter.Number;
                if(bike.ContactSeconds==0)bike.Duel=DuelAction.Following;
            }
            bike.LateralSpeed=bike.Speed*Math.Sin(bike.Heading);
            bike.Lane+=bike.LateralSpeed*StepSeconds;
            if(bike.FinishTime is null&&FenceImpact(bike)){RegisterCrash(bike,bike,Math.Abs(bike.LateralSpeed),"Uderzenie w bandę");return;}
            double beforeBoundary=bike.Lane;bike.CurbScrub=0;
            if(RacingSpace.ConstrainToTrack(Track,bike))
            {
                // Tiny boundary corrections must not brake harder than the available drive on wet soil.
                // Glancing contact loses energy in proportion to lateral speed; hard fence impacts are handled above.
                bike.Speed=Math.Max(0,bike.Speed-Math.Min(12,.35+Math.Abs(bike.LateralSpeed)*2.4)*StepSeconds);bike.Heading*=.94;
                if(bike.Lane>beforeBoundary)
                {bike.CurbScrub=Math.Min(bike.Speed*.08,(bike.Lane-beforeBoundary)*(.7+bike.Speed*.35));bike.Speed=Math.Max(0,bike.Speed-bike.CurbScrub);}
            }
            // Shared surface risk; explicit tuning parameters, not observed injury statistics.
            double risk=soil.Roughness*soil.Roughness*.00035+Math.Pow(Math.Max(0,soil.Moisture-.7),2)*.008+overload*overload*.0003;
            if(random.Next()<risk*StepSeconds&&bike.Speed>12&&bike.FinishTime is null)
            {
                RegisterCrash(bike,bike,2+soil.Roughness*6,"Utrata przyczepności");return;
            }
            double travel=bike.Speed*Math.Cos(bike.Heading)*StepSeconds/Track.PathFactor(bike.Distance,bike.Lane);
            double oldWidth=Track.WidthAt(bike.Distance);
            bike.Distance+=travel;bike.Lane*=Track.WidthAt(bike.Distance)/oldWidth;bike.TrackLaps+=travel/Track.Length;
            if(ApplyRuts(bike))return;
            double learning=.008+.035*bike.Starter.Rider.TrackKnowledge;
            bike.SurfaceFamiliarity=Math.Min(.98,bike.SurfaceFamiliarity+(1-bike.SurfaceFamiliarity)*learning*travel/Track.Length);
        }
        RacingSpace.Resolve(Track,Bikes,(victim,culprit,impact)=>{if(!NeedsRestart)RegisterCrash(victim,culprit,impact,"Brutalne wywiezienie na bandę");});
        if(NeedsRestart)return;
        if(Bikes.Any(b=>b.ContactSeverity>0))ContactFrames++;
        foreach(var bike in Bikes.Where(b=>!b.Fell&&!b.Excluded&&!b.Retired&&b.FinishTime is null))
        {
            Track.Passage(bike.Distance,bike.Lane);
            double previous=previousDistances[bike.Starter.Number];
            if(bike.Distance>=Track.Length*4)bike.FinishTime=Time-StepSeconds+StepSeconds*(Track.Length*4-previous)/Math.Max(.0001,bike.Distance-previous);
        }
        for(int i=0;i<Bikes.Count;i++)for(int j=i+1;j<Bikes.Count;j++)
        {
            var a=Bikes[i];var b=Bikes[j];
            if(a.Fell||b.Fell||a.Excluded||b.Excluded||a.Retired||b.Retired)continue;
            double before=previousDistances[a.Starter.Number]-previousDistances[b.Starter.Number];
            double after=a.Distance-b.Distance;
            if(before*after<0&&Time>1)Overtakes++;
        }
        RecordTelemetry();
        if(Time>180)foreach(var bike in Bikes.Where(b=>!b.Fell&&!b.Excluded&&b.FinishTime is null))bike.Retired=true;
    }
    double AiLane(Bike bike,Bike[] order)
    {
        if(bike.Distance<8)return Track.GridLane(bike.Gate);
        if(Time<bike.NextLineChoice)return bike.TargetLaneFraction*Track.WidthAt(bike.Distance);
        var threat=order.Where(b=>b!=bike&&!b.Fell&&!b.Excluded&&!b.Retired&&
            (b.Starter.Number>=9)!=(bike.Starter.Number>=9)&&RacingSpace.ProgressGap(Track,b,bike) is >.5 and <7)
            .OrderBy(b=>RacingSpace.ProgressGap(Track,b,bike)).FirstOrDefault();
        double best=bike.Lane,bestValue=double.MinValue;
        foreach(double fraction in new[]{.13,.29,.49,.69,.84})
        {
            double preview=bike.Distance+24,lane=1+fraction*(Track.WidthAt(bike.Distance)-2),aheadLane=lane/Track.WidthAt(bike.Distance)*Track.WidthAt(preview);
            double value=LinePace(bike,lane/Track.WidthAt(bike.Distance))-Math.Abs(lane-bike.Lane)*.08;
            foreach(var other in order.Where(b=>b!=bike&&!b.Fell&&!b.Excluded&&!b.Retired))
            {
                double gap=RacingSpace.ProgressGap(Track,bike,other);
                var bounds=RacingSpace.LaneBounds(Track,other);
                if(gap is >0 and <10&&lane>bounds.Min-.75&&lane<bounds.Max+.75)value-=4.2*(1-gap/15);
                if(Math.Abs(gap)<2.3&&lane>bounds.Min-.8&&lane<bounds.Max+.8)value-=4;
            }
            if(threat is not null&&Math.Abs(threat.Lane-bike.Lane)<4.5)
                value+=1.65*Math.Exp(-Math.Pow((lane-threat.Lane)/2.1,2));
            value+=.20*Math.Sin(bike.Distance*.015+bike.Gate*1.5+lane);
            if(value>bestValue){bestValue=value;best=lane;}
        }
        if(bike.ContactSeconds==0)
        {
            if(threat is not null&&Math.Abs(best-threat.Lane)<2.1)
                bike.Duel=best<Track.WidthAt(bike.Distance)/2?DuelAction.DefendInside:DuelAction.DefendOutside;
            else if(order.Any(b=>b!=bike&&RacingSpace.ProgressGap(Track,bike,b) is >0 and <9))
                bike.Duel=best<Track.WidthAt(bike.Distance)/2?DuelAction.AttackInside:DuelAction.AttackOutside;
        }
        bike.NextLineChoice=Time+.18;bike.TargetLaneFraction=best/Track.WidthAt(bike.Distance);return best;
    }
    public void Restart()
    {
        if(!NeedsRestart)throw new InvalidOperationException("Bieg nie wymaga powtórzenia.");
        foreach(var bike in Bikes.Where(b=>b.Excluded||b.InjuryMatches>0))
        {bike.RemovedFromTrack=true;bike.Speed=0;bike.RoostEmission=0;bike.RoostLoad=0;}
        foreach(var bike in Bikes.Where(b=>!b.Excluded&&b.InjuryMatches==0))
        {bike.Distance=0;bike.Speed=0;bike.Lane=Track.GridLane(bike.Gate);bike.RutLaps.Clear();bike.Lean=0;bike.RollVelocity=0;bike.Heading=0;bike.SlipAngle=0;bike.Slip=0;bike.SlipDeceleration=0;bike.Throttle=0;bike.LateralSpeed=0;bike.BlockedBy=null;bike.ContactWith=null;bike.ContactSeconds=0;bike.Duel=DuelAction.None;bike.FinishTime=null;}
        foreach(var bike in Bikes.Where(b=>!b.Excluded&&b.InjuryMatches==0)){bike.Fell=false;bike.RoostLoad=0;bike.RemovedFromTrack=false;}
        foreach(var bike in Bikes)bike.NextLineChoice=0;
        launched.Clear();
        Time=0;SequenceTime=0;TapeReleaseAt=GreenLightAt+1.4+random.Next()*1.4;NeedsRestart=false;Restarts++;
    }
    public RaceFinish[] Results()
    {
        if(!Complete)throw new InvalidOperationException("Bieg jeszcze trwa.");
        var finished=Bikes.Where(b=>!b.Excluded&&!b.Fell&&!b.Retired).OrderBy(b=>b.FinishTime??double.MaxValue).ThenByDescending(b=>b.Distance).ToArray();
        return finished.Select((b,i)=>new RaceFinish(b.Starter.Number,b.Starter.Rider.Id,i+1,3-i,false,b.InjuryDays,b.FinishTime,"finished",b.InjuryMatches,b.TrackLaps,b.SurfaceFamiliarity,b.ManualSeconds))
            .Concat(Bikes.Except(finished).Select(b=>new RaceFinish(b.Starter.Number,b.Starter.Rider.Id,0,0,b.Fell,b.InjuryDays,null,b.Excluded?"W":b.Fell?"U":"limit_czasu",b.InjuryMatches,b.TrackLaps,b.SurfaceFamiliarity,b.ManualSeconds)))
            .Concat(MedicalWithdrawals.Select(b=>new RaceFinish(b.Starter.Number,b.Starter.Rider.Id,0,0,true,b.InjuryDays,null,"medical_withdrawal",b.InjuryMatches,b.TrackLaps,b.SurfaceFamiliarity,b.ManualSeconds))).ToArray();
    }
    public void ReplaceInjuredForRestart(int number,Starter replacement)
    {
        if(!NeedsRestart)throw new InvalidOperationException("Nie ma przerwanego biegu.");
        int index=Bikes.FindIndex(b=>b.Starter.Number==number);if(index<0)throw new InvalidOperationException("Brak zawodnika.");
        var old=Bikes[index];
        if(old.Excluded||old.InjuryMatches==0)throw new InvalidOperationException("Zastąpienie medyczne w powtórce wymaga niewykluczonego, kontuzjowanego zawodnika.");
        if(Bikes.Any(b=>b.Starter.Number==replacement.Number))throw new InvalidOperationException("Rezerwa już startuje w tym biegu.");
        old.RemovedFromTrack=true;MedicalWithdrawals.Add(old);
        Bikes[index]=new(replacement,old.Gate,.97+random.Next()*.06){Lane=Track.GridLane(old.Gate),TargetLane=Track.GridLane(old.Gate)};
        reaction[replacement.Rider.Id]=.12+(100-replacement.Rider.StartSkill)*.004+random.Next()*.10;GridRevision++;
    }
}
