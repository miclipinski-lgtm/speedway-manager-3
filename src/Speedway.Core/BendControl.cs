namespace Speedway.Core;

public sealed partial class RaceSimulation
{
    static double Ramp(double x)
    {
        x=Math.Clamp(x,0,1);
        return x*x*(3-2*x);
    }

    // Centre of the transition lies ahead of the actual tangent to allow for roll inertia.
    double BendDemand(Bike bike,double advance)
    {
        double arc=(Track.Phase(bike.Distance)-Track.Straight+Track.Length*.5)%(Track.Length*.5);
        if(arc>Track.Arc+Track.Straight*.5)arc-=Track.Length*.5;
        double lead=bike.Speed*advance,blend=Math.Max(2,bike.Speed*.21);
        return Ramp(.5+(arc+lead)/(2*blend))*Ramp(.5+(Track.Arc-arc-lead)/(2*blend));
    }

    bool CanCloseInside(Bike bike,Bike threat,Bike[] field)
    {
        if(bike.Speed<13||bike.Lane>5.7||threat.Lane>bike.Lane+.25||threat.Lane>3.6)return false;
        double approach=Track.DistanceToCorner(bike.Distance)/bike.Speed;
        if(approach<.21||approach>1.38)return false;
        foreach(var other in field){
            if(other==bike||!Active(other)||other.Lane>bike.Lane+1.1)continue;
            double gap=RacingSpace.ProgressGap(Track,other,bike);
            if(gap< -7||gap>10)continue;
            // Do not turn across an overlapping front wheel or a faster rider diving under us.
            if(gap<3.65+Math.Max(0,other.Speed-bike.Speed)*.52)return false;
        }
        return true;
    }

    void ReadClosingLine(Bike bike,Bike[] field)
    {
        double threat=0;
        if(Active(bike)&&bike.Speed>10&&bike.Lane<Track.WidthAt(bike.Distance)*.46&&
            (Track.DistanceToCorner(bike.Distance)<bike.Speed*.85)&&BendDemand(bike,-.45)<.95)
        {
            foreach(var front in field)
            {
                if(front==bike||!Active(front)||front.Speed<8)continue;
                double gap=RacingSpace.ProgressGap(Track,bike,front);
                if(gap<1.6||gap>9||front.Lane<bike.Lane-.85||front.Lane>bike.Lane+4.4)continue;
                double closing=-Math.Sin(front.Heading)*front.Speed;
                if(closing<.25&&front.Lean<.24)continue;
                // Estimate the strip swept by the leader, including the sliding rear wheel.
                double ahead=gap+.36*(front.Speed-bike.Speed);
                double nose=front.Lane-.42*Math.Max(0,closing);
                double tail=RacingSpace.LaneBounds(Track,front).Max-.24*Math.Max(0,closing);
                if(nose>bike.Lane+1.65||tail<bike.Lane-.45)continue;
                double blocked=(1-Ramp((nose-bike.Lane-.35)/1.3))*(1-Ramp((nose-1.6)/2.1));
                double folding=Math.Max(Ramp((closing-.25)/2),Ramp((front.Lean-.24)/.54));
                threat=Math.Max(threat,blocked*folding*(1-Ramp((ahead-4.1)/4.2)));
            }
        }
        double rate=threat>bike.ClosingPressure?10:4;
        bike.ClosingPressure+=(threat-bike.ClosingPressure)*rate*StepSeconds;
    }

    double CoverInside(Bike bike,double lean)
    {
        double close=bike.ClosingPressure;
        if(close<.01)return lean;
        // Don't lever the rider into the infield if already committed to the kerb.
        double room=Ramp((bike.Lane+.25*bike.LateralSpeed-.46)/1.4);
        bike.Throttle*=1-.48*close;
        double early=Math.Atan(bike.Speed*bike.Speed/(9.81*Track.LocalRadius(bike.Distance,bike.Lane)));
        return Math.Max(lean,Math.Min(MaxLean,early*close*room));
    }

    double RiderLean(Bike bike,RiderControl input)
    {
        double requested=-Math.Clamp(input.Steering,-1,1)*MaxLean;
        if(Math.Abs(input.Steering)>.001)return requested;
        if(!Track.InCorner(bike.Distance)&&bike.Speed>8&&Track.DistanceToCorner(bike.Distance)>bike.Speed*.52)
        {
            // With the keys released damp the remaining drift; do not steer to a lane.
            requested=Math.Clamp(Math.Atan(.17*bike.Speed*Math.Sin(bike.Heading)),-.27,.27);
        }
        return CoverInside(bike,requested);
    }

    double ComputerLean(Bike bike,Bike[] order,double width,double radius)
    {
        double speed=bike.Speed;
        bike.TargetLane=AiLane(bike,order);
        if(bike.LineFraction==0)bike.LineFraction=bike.Lane/width;
        double error=bike.TargetLane/width-bike.LineFraction;
        bike.LineFraction+=Math.Clamp(error*3.4,-3.9/width,3.9/width)*StepSeconds;
        double lateral=speed*Math.Sin(bike.Heading);
        foreach(var front in order){
            if(front==bike||!Active(front))continue;
            double gap=RacingSpace.ProgressGap(Track,bike,front);
            if(gap<=0||gap>9)continue;
            double next=front.Lane-bike.Lane+.36*(front.LateralSpeed-lateral);
            double closing=Math.Max(0,speed-front.Speed);
            double brake=(1-Ramp((Math.Abs(next)-1.22)/1.13))*(1-Ramp((gap-3.85-.44*closing)/2.35));
            bike.Throttle=Math.Min(bike.Throttle,1-.75*brake);
        }
        double offset=bike.LineFraction*width-bike.Lane;
        double demand=BendDemand(bike,.205);
        double baseAccel=demand*speed*speed/radius;
        // Second-order lateral controller in metres; heading feedback removes roll overshoot.
        double steer=Math.Clamp(2.85*lateral-1.88*offset,-6,6);
        // Retain the defensive turn between tactical decisions, then release it smoothly.
        if(bike.TargetLane<1.6&&offset<0&&!Track.InCorner(bike.Distance))
            steer+=Math.Min(2,-offset)*Ramp(1-Track.DistanceToCorner(bike.Distance)/Math.Max(1,speed*.85));
        double outer=width-RacingSpace.LaneBounds(Track,bike).Max;
        if(lateral>0&&outer<.65+.54*lateral)
        {
            steer=Math.Max(steer,Math.Min(12,3*lateral+2));
            bike.Throttle*=Ramp((outer-.2)/(.8+.55*lateral));
        }
        double look=bike.Distance+speed*.9;
        double lane=Math.Clamp(bike.Lane+lateral*.65,.5,Track.WidthAt(look)-.5);
        if(Track.InCorner(look))bike.Throttle*=1-Ramp((speed-CornerSpeed(bike,look,lane)-.12)/1.25);
        double lean=Math.Clamp(Math.Atan((baseAccel+steer)/9.81),-MaxLean,MaxLean);
        return CoverInside(bike,lean);
    }
}
