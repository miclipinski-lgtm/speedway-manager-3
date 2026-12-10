using System.Numerics;

namespace Speedway.Core;

public enum DuelAction { None, Following, AttackInside, AttackOutside, DefendInside, DefendOutside, SqueezedInside, SqueezedOutside, PushedOutside, Contact }

// Original game geometry calibrated visually, 20.10.2026. Not measured rider dimensions.
// One footprint supplies rendering, boundary checks, following distance and contact resolution.
public static class RacingSpace
{
    public const double ModelScale=1.18*1.05;
    public const double NoseOffset=1.28*ModelScale;
    public const double Skin=.035;
    public static double VisualLean(double lean)=>lean*.72;
    public readonly record struct Pose(Vector2 Anchor,Vector2 Forward,Vector2 Right,Vector2 Tangent,Vector2 Outward,Vector2 Root);
    public readonly record struct Box(Vector2 Center,Vector2 Forward,Vector2 Right,double HalfLength,double HalfWidth)
    {
        public double Radius(Vector2 axis)=>HalfLength*Math.Abs(Vector2.Dot(Forward,axis))+HalfWidth*Math.Abs(Vector2.Dot(Right,axis));
        public (double Min,double Max) Project(Vector2 axis)
        {double center=Vector2.Dot(Center,axis),r=Radius(axis);return(center-r,center+r);}
    }
    static Vector2 Xz(Vector3 p)=>new(p.X,p.Z);
    public static Pose GetPose(TrackState track,Bike bike)
    {
        Vector2 anchor=Xz(track.Position(bike.Distance,bike.Lane,false));
        Vector2 tangent=Vector2.Normalize(Xz(track.Position(bike.Distance+.05,bike.Lane,false))-anchor);
        Vector2 outward=new(-tangent.Y,tangent.X);
        double angle=bike.Heading-bike.SlipAngle;
        Vector2 forward=tangent*(float)Math.Cos(angle)+outward*(float)Math.Sin(angle);
        Vector2 right=new(-forward.Y,forward.X);
        return new(anchor,forward,right,tangent,outward,anchor-forward*(float)NoseOffset);
    }
    public static Box Footprint(TrackState track,Bike bike,bool wheelsOnly=false)
    {
        var p=GetPose(track,bike);
        double left=wheelsOnly?.12:Math.Max(.78,1.7*Math.Sin(Math.Max(0,VisualLean(bike.Lean)))+.23);
        double right=wheelsOnly?.12:Math.Max(.36,1.7*Math.Sin(Math.Max(0,-VisualLean(bike.Lean)))+.23);
        left*=ModelScale;right*=ModelScale;
        const double front=1.27,rear=1.16;
        Vector2 center=p.Root+p.Forward*(float)((front-rear)*ModelScale/2)+p.Right*(float)((right-left)/2);
        return new(center,p.Forward,p.Right,(front+rear)*ModelScale/2,(left+right)/2);
    }
    public static (double Min,double Max) LaneBounds(TrackState track,Bike bike)
    {
        var pose=GetPose(track,bike);var body=Footprint(track,bike);
        var projected=body.Project(pose.Outward);double origin=Vector2.Dot(pose.Anchor,pose.Outward);
        return(bike.Lane+projected.Min-origin,bike.Lane+projected.Max-origin);
    }
    public static bool Overlap(TrackState track,Bike a,Bike b,out Vector2 normal,out double depth)
    {
        var aa=Footprint(track,a);var bb=Footprint(track,b);var delta=bb.Center-aa.Center;
        normal=Vector2.Zero;depth=double.MaxValue;
        if(delta.LengthSquared()>49)return false;
        foreach(var axis in new[]{aa.Forward,aa.Right,bb.Forward,bb.Right})
        {
            double d=Vector2.Dot(delta,axis),overlap=aa.Radius(axis)+bb.Radius(axis)+Skin-Math.Abs(d);
            if(overlap<=0){depth=0;return false;}
            if(overlap<depth){depth=overlap;normal=d>=0?axis:-axis;}
        }
        return true;
    }
    public static double ProgressGap(TrackState track,Bike a,Bike b)
    {
        double gap=(b.Distance-a.Distance)%track.Length;
        if(gap>track.Length/2)gap-=track.Length;
        if(gap<-track.Length/2)gap+=track.Length;
        return gap;
    }
    public static Vector2 Velocity(TrackState track,Bike bike)
    {var p=GetPose(track,bike);return p.Tangent*(float)(bike.Speed*Math.Cos(bike.Heading))+p.Outward*(float)(bike.Speed*Math.Sin(bike.Heading));}
    public static void Move(TrackState track,Bike bike,Vector2 correction)
    {
        var p=GetPose(track,bike);
        bike.Distance+=Vector2.Dot(correction,p.Tangent)/track.PathFactor(bike.Distance,bike.Lane);
        bike.Lane+=Vector2.Dot(correction,p.Outward);
    }
    // Tyres stay on the track; the leg can extend over the inside curb. Full silhouette stays inside the fence.
    public static bool ConstrainToTrack(TrackState track,Bike bike)
    {
        var p=GetPose(track,bike);var wheels=Footprint(track,bike,true).Project(p.Outward);
        double origin=Vector2.Dot(p.Anchor,p.Outward);
        var body=Footprint(track,bike).Project(p.Outward);
        double inside=.12-(wheels.Min-origin),outside=track.WidthAt(bike.Distance)-.12-(body.Max-origin);
        double old=bike.Lane;bike.Lane=Math.Clamp(bike.Lane,inside,Math.Max(inside,outside));
        if(Math.Abs(old-bike.Lane)<.00001)return false;
        if((bike.Lane>old&&bike.Heading<0)||(bike.Lane<old&&bike.Heading>0))bike.Heading*=.88;
        bike.LateralSpeed=bike.Speed*Math.Sin(bike.Heading);return true;
    }
    public static Bike? ObstacleAhead(TrackState track,Bike bike,IEnumerable<Bike> others,out double room)
    {
        var p=GetPose(track,bike);var box=Footprint(track,bike);var ownSide=box.Project(p.Outward);var ownLong=box.Project(p.Tangent);
        Bike? selected=null;room=double.MaxValue;
        foreach(var other in others)
        {
            if(other==bike||other.Fell||other.Excluded||other.Retired)continue;
            double gap=ProgressGap(track,bike,other);if(gap<=.15||gap>10)continue;
            var footprint=Footprint(track,other);var side=footprint.Project(p.Outward);
            if(side.Min>ownSide.Max+.18||side.Max<ownSide.Min-.18)continue;
            var longitudinal=footprint.Project(p.Tangent);double available=longitudinal.Min-ownLong.Max;
            if(available<room){room=available;selected=other;}
        }
        return selected;
    }
    public static void Resolve(TrackState track,IReadOnlyList<Bike> bikes,Action<Bike,Bike,double>? forcedFence=null)
    {
        var active=bikes.Where(b=>!b.Fell&&!b.Retired&&!b.Excluded).OrderBy(b=>b.Starter.Number).ToArray();
        foreach(var bike in active)ConstrainToTrack(track,bike);
        for(int iteration=0;iteration<12;iteration++)
        {
            bool any=false;
            for(int i=0;i<active.Length;i++)for(int j=i+1;j<active.Length;j++)
            {
                var a=active[i];var b=active[j];
                if(a.Fell||b.Fell||a.Excluded||b.Excluded)continue;
                if(!Overlap(track,a,b,out var normal,out double depth))continue;
                any=true;
                var pa=GetPose(track,a);var pb=GetPose(track,b);
                double gap=ProgressGap(track,a,b),weightA=gap>.45?.92:gap<-.45?.08:.5;
                var va=Velocity(track,a);var vb=Velocity(track,b);
                double closing=Vector2.Dot(va-vb,normal);
                Move(track,a,-normal*(float)((depth+.002)*weightA));
                Move(track,b,normal*(float)((depth+.002)*(1-weightA)));
                bool edgeA=ConstrainToTrack(track,a),edgeB=ConstrainToTrack(track,b);
                if(edgeA!=edgeB&&Overlap(track,a,b,out var residualNormal,out double residual))
                {
                    // If one rider has no lateral room, the other must leave space instead of pushing through the fence.
                    if(edgeA){Move(track,b,residualNormal*(float)(residual+.004));ConstrainToTrack(track,b);}
                    else{Move(track,a,-residualNormal*(float)(residual+.004));ConstrainToTrack(track,a);}
                }
                if(iteration==0)
                {
                    double side=Vector2.Dot(normal,pa.Outward);
                    double outwardB=Vector2.Dot(va-vb,pb.Outward),outwardA=Vector2.Dot(vb-va,pa.Outward);
                    // A fast catch-up from behind must not be mistaken for a violent sideways push.
                    if(side>.65&&edgeB&&b.Lane>track.WidthAt(b.Distance)/2&&RaceSimulation.HardFenceImpact(b.Speed,outwardB))forcedFence?.Invoke(b,a,outwardB);
                    else if(side<-.65&&edgeA&&a.Lane>track.WidthAt(a.Distance)/2&&RaceSimulation.HardFenceImpact(a.Speed,outwardA))forcedFence?.Invoke(a,b,outwardA);
                    a.ContactSeconds=b.ContactSeconds=.6;
                    a.ContactWith=b.Starter.Number;b.ContactWith=a.Starter.Number;
                    if(closing>.05)
                    {
                        double sidewaysA=Vector2.Dot(normal,pa.Outward),sidewaysB=Vector2.Dot(normal,pb.Outward);
                        // Normal impulse shares lateral motion; it never adds longitudinal engine power.
                        double lateralA=Vector2.Dot(va,pa.Outward)-Math.Max(0,closing)*weightA*sidewaysA;
                        double lateralB=Vector2.Dot(vb,pb.Outward)+Math.Max(0,closing)*(1-weightA)*sidewaysB;
                        a.Heading=Math.Asin(Math.Clamp(lateralA/Math.Max(1,a.Speed),-.6,.6));
                        b.Heading=Math.Asin(Math.Clamp(lateralB/Math.Max(1,b.Speed),-.6,.6));
                        double loss=Math.Min(2.0,closing*.09+.035);
                        a.Speed=Math.Max(0,a.Speed-loss);b.Speed=Math.Max(0,b.Speed-loss);
                        a.ContactSeverity=Math.Max(a.ContactSeverity,closing);b.ContactSeverity=Math.Max(b.ContactSeverity,closing);
                    }
                    if(edgeA||edgeB)
                    {
                        if(edgeA)a.Duel=a.Lane<track.WidthAt(a.Distance)/2?DuelAction.SqueezedInside:DuelAction.SqueezedOutside;
                        if(edgeB)b.Duel=b.Lane<track.WidthAt(b.Distance)/2?DuelAction.SqueezedInside:DuelAction.SqueezedOutside;
                    }
                    else if(Math.Abs(Vector2.Dot(normal,pa.Outward))>.65)
                    {
                        a.Duel=Vector2.Dot(-normal,pa.Outward)>.5?DuelAction.PushedOutside:DuelAction.Contact;
                        b.Duel=Vector2.Dot(normal,pb.Outward)>.5?DuelAction.PushedOutside:DuelAction.Contact;
                    }
                }
                // At an edge, the following bike gives up its longitudinal space instead of tunnelling through a trapped rival.
                if(iteration>=5&&Overlap(track,a,b,out _,out _))
                {
                    var follower=gap>=0?a:b;var leader=gap>=0?b:a;
                    var direction=GetPose(track,follower).Tangent;
                    var trailing=Footprint(track,follower).Project(direction);var leading=Footprint(track,leader).Project(direction);
                    double retreat=trailing.Max-leading.Min+Skin+.01;
                    if(retreat>0&&retreat<7)
                    {
                        Move(track,follower,-direction*(float)retreat);
                        follower.Speed=Math.Min(follower.Speed,Math.Max(0,leader.Speed-.15));
                        follower.BlockedBy=leader.Starter.Number;
                        follower.Duel=follower.Lane<track.WidthAt(follower.Distance)/2?DuelAction.SqueezedInside:DuelAction.SqueezedOutside;
                        ConstrainToTrack(track,follower);
                    }
                }
            }
            if(!any)break;
        }
    }
}
