namespace Speedway.Core;

public record WetStrip(double Distance,double LaneFraction,double Length,double HalfWidth,double Strength,double Wave);
public record TrackRut(int Id,double Distance,double LaneFraction,double Length,double HalfWidth,double Depth);

public sealed partial class TrackState
{
    public string VenueId {get;init;}="prototype";
    public double Straight {get;init;}=90;
    public double BendWidth {get;init;}=14;
    public double SecondBendWidth {get;init;}=14;
    public double Arc=>Math.PI*Radius;
    public double DryingRate {get;init;}=.00022;
    public bool VariableMoisture {get;init;}
    public uint SurfaceSeed {get;init;}=2027;
    public double Elapsed {get;private set;}
    public int WateringCount {get;private set;}
    public List<WetStrip> WetStrips {get;}=[];
    public List<TrackRut> Ruts {get;}=[];
    double dryingClock;
    public const double MaxPrematchMoisture=.50;
    double[]? serviceMoisture;
    public void CaptureServiceMoisture(double maximum=1)=>serviceMoisture=Moisture.Cast<double>().Select(x=>Math.Min(maximum,x)).ToArray();
    public void EnsureServiceMoisture(){if(serviceMoisture is null)CaptureServiceMoisture();}
    public void ResetMeetingMoisture(double target,bool patches=true)
    {
        if(!double.IsFinite(target)||target is <.18 or >MaxPrematchMoisture)throw new InvalidOperationException("Wilgotność przygotowania: 18–50%.");
        for(int s=0;s<Sectors;s++)for(int l=0;l<Lanes;l++){Moisture[s,l]=Math.Clamp(target+.018*Math.Sin(s*.23+l),.08,MaxPrematchMoisture);SubsurfaceMoisture[s,l]=target;}
        WetStrips.Clear();Elapsed=0;dryingClock=0;WateringCount=0;Weather=null;
        if(patches&&VariableMoisture)AddWetStrips(TrackZone.All,3,.10);
        LimitPrematchMoisture();
    }
    public void LimitPrematchMoisture(bool refreshReference=true)
    {
        for(int s=0;s<Sectors;s++)for(int l=0;l<Lanes;l++){Moisture[s,l]=Math.Min(MaxPrematchMoisture,Moisture[s,l]);SubsurfaceMoisture[s,l]=Math.Min(MaxPrematchMoisture,SubsurfaceMoisture[s,l]);}
        // Even overlapping wet strips must stay below the preparation ceiling after interpolation.
        double allowance=Math.Max(0,MaxPrematchMoisture-Moisture.Cast<double>().Max());
        double film=WetStrips.Sum(x=>x.Strength);
        if(film>allowance)for(int i=0;i<WetStrips.Count;i++)WetStrips[i]=WetStrips[i] with {Strength=WetStrips[i].Strength*allowance/film};
        WetStrips.RemoveAll(x=>x.Strength<=0);
        if(refreshReference||serviceMoisture is null)CaptureServiceMoisture();
        else for(int i=0;i<serviceMoisture.Length;i++)serviceMoisture[i]=Math.Min(MaxPrematchMoisture,serviceMoisture[i]);
        Revision++;
    }
    public void ServiceWater()
    {
        EnsureServiceMoisture();
        for(int s=0;s<Sectors;s++)for(int l=0;l<Lanes;l++)Moisture[s,l]=Math.Max(Moisture[s,l],serviceMoisture![s*Lanes+l]);
        // Grading and standard watering renew a small film, rather than stacking all old wet strips.
        WetStrips.Clear();if(VariableMoisture)AddWetStrips(TrackZone.All,2,.06);Revision++;
    }
    public double WidthAt(double distance)
    {
        double s=Phase(distance);
        if(!InCorner(distance))return Width;
        double u=(s<Straight+Arc?s-Straight:s-2*Straight-Arc)/Arc;
        // Smooth joins: start grid and straights retain their own width; bends open gradually.
        double blend=Math.Pow(Math.Sin(Math.PI*u),2);
        return Width+((s<Straight+Arc?BendWidth:SecondBendWidth)-Width)*blend;
    }
    public double GridLane(int gate)=>1.6+gate*(WidthAt(0)-3.5)/3;
    public double Gap(double a,double b)=>((a-b+Length/2)%Length+Length)%Length-Length/2;
    public double Wetness(double distance,double lane)
    {
        double water=0;
        foreach(var strip in WetStrips)
        {
            double along=Gap(distance,strip.Distance)/(strip.Length/2);
            if(Math.Abs(along)>=1)continue;
            double centre=strip.LaneFraction*WidthAt(distance)+Math.Sin(distance*.21+strip.Wave)*.42;
            double across=(lane-centre)/strip.HalfWidth;
            if(Math.Abs(across)>=1)continue;
            water+=strip.Strength*(1-along*along)*(1-across*across);
        }
        return water;
    }
    public void AddWetStrips(TrackZone zone,int count,double strength)
    {
        var random=new RaceRandom(unchecked(SurfaceSeed+(uint)++WateringCount*65537));
        for(int i=0;i<count;i++)
        {
            double fraction=zone==TrackZone.All?.16+random.Next()*.68:((int)zone-1)/3.0+.08+random.Next()*.17;
            WetStrips.Add(new(random.Next()*Length,fraction,20+random.Next()*42,.65+random.Next()*.65,strength,random.Next()*6.28));
        }
        if(WetStrips.Count>18)WetStrips.RemoveRange(0,WetStrips.Count-18);
        Revision++;
    }
    public void Advance(double seconds)
    {
        if(seconds<0||!double.IsFinite(seconds))throw new ArgumentOutOfRangeException(nameof(seconds));
        Weather?.Advance(seconds);Elapsed+=seconds;dryingClock+=seconds;
        if(dryingClock<1)return;
        double dt=dryingClock;dryingClock=0;
        ExchangeWater(dt);
        double decay=Math.Exp(-dt*(Weather?.Current.Evaporation??1)/(230+(.00028-DryingRate)*600000));
        for(int i=0;i<WetStrips.Count;i++)WetStrips[i]=WetStrips[i] with {Strength=WetStrips[i].Strength*decay};
        WetStrips.RemoveAll(x=>x.Strength<.005);
        if((int)(Elapsed-dt)/3!=(int)Elapsed/3)Revision++;
    }
    // Uniform 0..4 gives a mean of two ruts. Positions vary by stadium and season seed.
    public void SeedRuts(uint? meetingSeed=null)
    {
        Ruts.Clear();var random=new RaceRandom((meetingSeed??SurfaceSeed)^0x49be15a9);int count=(int)(random.Next()*5);
        for(int i=0;i<count;i++)Ruts.Add(new(i,Length*(.12+random.Next()*.80),.15+random.Next()*.65,2.4+random.Next()*3.6,.18+random.Next()*.13,.018+random.Next()*.018));
    }
    public bool HitsRut(TrackRut rut,double distance,double lane)=>Math.Abs(Gap(distance,rut.Distance))<rut.Length/2&&Math.Abs(lane-rut.LaneFraction*WidthAt(distance))<rut.HalfWidth;
    public TrackSnapshot Snapshot()=>new(Moisture.Cast<double>().ToArray(),Compaction.Cast<double>().ToArray(),Loose.Cast<double>().ToArray(),Roughness.Cast<double>().ToArray(),MaterialDepth.Cast<double>().ToArray(),
        VenueId,Length,Width,Bank,Straight,BendWidth,SecondBendWidth,DryingRate,VariableMoisture,SurfaceSeed,Elapsed,WateringCount,WetStrips.ToArray(),Ruts.ToArray(),dryingClock,serviceMoisture?.ToArray(),SubsurfaceMoisture.Cast<double>().ToArray(),Material,Weather?.Snapshot());
    public static TrackState Restore(TrackSnapshot s)
    {
        var t=new TrackState{VenueId=s.VenueId,Length=s.Length,Width=s.Width,Bank=s.Bank,Straight=s.Straight,BendWidth=s.BendWidth,SecondBendWidth=s.SecondBendWidth,DryingRate=s.DryingRate,VariableMoisture=s.VariableMoisture,SurfaceSeed=s.SurfaceSeed,Material=s.Material??SurfaceMaterial.Standard};
        void Copy(double[] a,double[,] b){if(a.Length!=Sectors*Lanes)throw new InvalidDataException("Uszkodzony zapis toru.");for(int i=0;i<a.Length;i++)b[i/Lanes,i%Lanes]=a[i];}
        Copy(s.Moisture,t.Moisture);Copy(s.Compaction,t.Compaction);Copy(s.Loose,t.Loose);Copy(s.Roughness,t.Roughness);if(s.MaterialDepth is {} depth)Copy(depth,t.MaterialDepth);
        Copy(s.SubsurfaceMoisture??s.Moisture,t.SubsurfaceMoisture);t.RestoreWeather(s.Weather);
        if(s.ServiceMoisture is {} reference&&reference.Length!=Sectors*Lanes)throw new InvalidDataException("Uszkodzony wzorzec polewania.");
        t.serviceMoisture=s.ServiceMoisture?.ToArray();t.Elapsed=s.Elapsed;t.WateringCount=s.WateringCount;t.dryingClock=s.DryingClock;t.WetStrips.AddRange(s.WetStrips??[]);t.Ruts.AddRange(s.Ruts??[]);return t;
    }
}
