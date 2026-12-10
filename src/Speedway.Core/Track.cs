using System.Numerics;

namespace Speedway.Core;

public enum TrackWork { Water, Harrow, Compact, Level, Material, Train }
public enum TrackZone { All, Inside, Middle, Outside }
public sealed partial class TrackState
{
    public const int Sectors=96,Lanes=6;
    public double Length { get; init; }=360;
    public double Width { get; init; }=14;
    public double Bank { get; init; }=.06;
    public int Revision { get; private set; }
    public double[,] Moisture { get; }=new double[Sectors,Lanes];
    public double[,] Compaction { get; }=new double[Sectors,Lanes];
    public double[,] Loose { get; }=new double[Sectors,Lanes];
    public double[,] Roughness { get; }=new double[Sectors,Lanes];
    public double[,] MaterialDepth { get; }=new double[Sectors,Lanes];
    public double Radius=>(Length-2*Straight)/(2*Math.PI);
    public TrackState()
    {
        for(int s=0;s<Sectors;s++)for(int l=0;l<Lanes;l++)
        {
            Moisture[s,l]=.23+.025*Math.Sin(s*.18)+l*.004;
            SubsurfaceMoisture[s,l]=Moisture[s,l];
            Compaction[s,l]=.84-l*.045;Loose[s,l]=.08+l*.035;
            Roughness[s,l]=.06+.025*Math.Sin(s*.37+l);
        }
    }
    // Start/finish is halfway down the 90 m home straight, not at its beginning.
    public double Phase(double distance)=>((distance+Straight/2)%Length+Length)%Length;
    public bool InCorner(double distance)
    {double s=Phase(distance);return s>=Straight&&s<Straight+Arc||s>=2*Straight+Arc;}
    public double DistanceToCorner(double distance)
    {double s=Phase(distance);return InCorner(distance)?0:s<Straight?Straight-s:2*Straight+Arc-s;}
    public double CornerPathFactor(double lane)=>(Radius-Width/2+lane)/Radius;
    public double LocalRadius(double distance,double lane)=>Radius-WidthAt(distance)/2+lane;
    public double PathFactor(double distance,double lane)=>InCorner(distance)?LocalRadius(distance,lane)/Radius:1;
    // Frenet coordinates: lane increases outwards; the oval turns left. Metres, Y up.
    public Vector3 Position(double distance,double lane,bool surfaceDetail=true)
    {
        double s=Phase(distance),r=LocalRadius(distance,lane),x,z,h=Straight/2;
        if(s<Straight){x=-h+s;z=-r;}
        else if(s<Straight+Arc){double a=-Math.PI/2+(s-Straight)/Radius;x=h+r*Math.Cos(a);z=r*Math.Sin(a);}
        else if(s<2*Straight+Arc){x=h-(s-Straight-Arc);z=r;}
        else{double a=Math.PI/2+(s-2*Straight-Arc)/Radius;x=-h+r*Math.Cos(a);z=r*Math.Sin(a);}
        double y=lane*Bank+MaterialHeight(distance,lane);
        if(surfaceDetail)y+=Sample(distance,lane).Roughness*.16*Math.Sin(s*1.8+lane*2.7);
        return new((float)-x,(float)y,(float)z);
    }
    public (double Moisture,double Compaction,double Loose,double Roughness) Sample(double distance,double lane)
    {
        double sf=(distance%Length+Length)%Length/Length*Sectors;
        double lf=Math.Clamp(lane/WidthAt(distance)*Lanes-.5,0,Lanes-1);
        int s=(int)sf,s2=(s+1)%Sectors,l=(int)lf,l2=Math.Min(l+1,Lanes-1);
        double Mix(double[,] a)=>(a[s,l]*(1-(lf-l))+a[s,l2]*(lf-l))*(1-(sf-s))+(a[s2,l]*(1-(lf-l))+a[s2,l2]*(lf-l))*(sf-s);
        return(Math.Clamp(Mix(Moisture)+Wetness(distance,lane),0,1),Mix(Compaction),Mix(Loose),Mix(Roughness));
    }
    public double Grip(double distance,double lane)
    {
        var t=Sample(distance,lane);
        // Game hypothesis, not laboratory soil data. Moderate moisture improves traction; flooding reverses it.
        double optimum=.47+(Material.ClayFraction-.12)*.25;
        double polished=Math.Clamp((.16-t.Loose)/.08,0,1)*Math.Clamp((t.Compaction-.60)/.30,0,1)*Math.Exp(-Math.Pow((t.Moisture-.48)/.28,2));
        return Math.Clamp(.36+.10*t.Compaction+.82*Math.Exp(-Math.Pow((t.Moisture-optimum)/.22,2))
            +t.Loose*.20-t.Roughness*.16-Math.Max(0,t.Moisture-.70)*2.4+DriveBite(t)*.65-polished*.30,.18,1.95);
    }
    public double MaterialHeight(double distance,double lane)
    {
        if(!InCorner(distance))return 0;
        double phase=Phase(distance),u=(phase<Straight+Arc?phase-Straight:phase-2*Straight-Arc)/Arc;
        return Depth(distance,lane)*Math.Pow(Math.Sin(Math.PI*u),2);
    }
    double Depth(double distance,double lane)
    {
        double sf=(distance%Length+Length)%Length/Length*Sectors,lf=Math.Clamp(lane/WidthAt(distance)*Lanes-.5,0,Lanes-1);
        int s=(int)sf,s2=(s+1)%Sectors,l=(int)lf,l2=Math.Min(l+1,Lanes-1);
        return (MaterialDepth[s,l]*(1-(lf-l))+MaterialDepth[s,l2]*(lf-l))*(1-(sf-s))+(MaterialDepth[s2,l]*(1-(lf-l))+MaterialDepth[s2,l2]*(lf-l))*(sf-s);
    }
    // A shallow loose berm changes the local surface slope, not the stadium's structural banking.
    public double LocalBank(double distance,double lane)=>Math.Clamp(Bank+(MaterialHeight(distance,lane+.25)-MaterialHeight(distance,lane-.25))/.5,-.04,.20);
    public double RoostMass(double distance,double lane)
    {var t=Sample(distance,lane);return Math.Clamp((.06+t.Loose*2.4)*(.45+t.Moisture*1.9)*(1-t.Compaction*.65),.025,1.6);}
    public double[] Signature()=>[AverageMoisture,Compaction.Cast<double>().Average(),Loose.Cast<double>().Average(),MaterialDepth.Cast<double>().Average()*4];
    public static double Difference(double[] a,double[] b)=>a.Zip(b,(x,y)=>Math.Abs(x-y)).Sum();
    public static decimal Cost(TrackWork work,TrackZone zone=TrackZone.All)
    {
        decimal full=work switch{TrackWork.Water=>1200,TrackWork.Harrow=>2800,TrackWork.Compact=>2200,TrackWork.Level=>1800,TrackWork.Material=>14000,_=>6000};
        return zone==TrackZone.All||work==TrackWork.Train?full:decimal.Round(full*.5m);
    }
    static bool Includes(TrackZone zone,int lane)=>zone==TrackZone.All||(int)zone-1==lane/2;
    public double ZoneMoisture(TrackZone zone)=>Enumerable.Range(0,Lanes).Where(l=>Includes(zone,l)).SelectMany(l=>Enumerable.Range(0,Sectors).Select(s=>Moisture[s,l])).Average();
    public void Prepare(TrackWork work,TrackZone zone=TrackZone.All)
    {
        if(work==TrackWork.Train)return;
        for(int s=0;s<Sectors;s++)for(int l=0;l<Lanes;l++)
        {
            if(!Includes(zone,l))continue;
            switch(work)
            {
                case TrackWork.Water:Moisture[s,l]=Math.Min(1,Moisture[s,l]+.14);break;
                case TrackWork.Harrow:Compaction[s,l]=Math.Max(.25,Compaction[s,l]-.13);Loose[s,l]=Math.Min(.7,Loose[s,l]+.10);Roughness[s,l]*=.8;Moisture[s,l]=Moisture[s,l]*.85+SubsurfaceMoisture[s,l]*.15;break;
                case TrackWork.Compact:Compaction[s,l]=Math.Min(1,Compaction[s,l]+.12);Loose[s,l]*=.86;Roughness[s,l]*=.7;MaterialDepth[s,l]*=.88;break;
                case TrackWork.Level:Roughness[s,l]*=.35;Loose[s,l]=.09+l*.02;MaterialDepth[s,l]*=.75;break;
                case TrackWork.Material:Loose[s,l]=Math.Min(.75,Loose[s,l]+.15);Compaction[s,l]=Math.Max(.25,Compaction[s,l]-.06);Moisture[s,l]*=.94;MaterialDepth[s,l]=Math.Min(.22,MaterialDepth[s,l]+.018+.045*l/(Lanes-1));break;
            }
        }
        if(work==TrackWork.Water&&VariableMoisture)AddWetStrips(zone,2,.085);
        if(work==TrackWork.Level)Ruts.RemoveAll(r=>Includes(zone,Math.Clamp((int)(r.LaneFraction*Lanes),0,Lanes-1)));
        Revision++;
    }
    public void Passage(double distance,double lane)
    {
        int s=((int)(distance/Length*Sectors)%Sectors+Sectors)%Sectors,l=Math.Clamp((int)(lane/WidthAt(distance)*Lanes),0,Lanes-1);
        Loose[s,l]=Math.Max(0,Loose[s,l]-.00018);
        MaterialDepth[s,l]=Math.Max(0,MaterialDepth[s,l]-.000002);
        if(l<Lanes-1)Loose[s,l+1]=Math.Min(.85,Loose[s,l+1]+.00015);
        Roughness[s,l]=Math.Min(.9,Roughness[s,l]+Math.Max(0,Moisture[s,l]-.4)*(1-Compaction[s,l])*.00006);
        Moisture[s,l]=Math.Max(.08,Moisture[s,l]-.00012);
    }
    public double AverageMoisture=>Moisture.Cast<double>().Average();
    public double AverageRoughness=>Roughness.Cast<double>().Average();
}
