namespace Speedway.Core;

// PZM 2026 art. 405 supplies the construction reference. Per-venue fractions and response
// coefficients below are explicitly estimates, not samples taken at the real stadiums.
public record SurfaceMaterial(string Id,string Name,double ClayFraction,double Drainage,double Retention,
    string Basis="Estymacja gry; punkt odniesienia: PZM 2026 art. 405; 2026-10-21")
{
    public static SurfaceMaterial Standard {get;}=new("granite-clay","Granit z glinką",.12,.55,.65);
    public static SurfaceMaterial ForHardness(double hardness)=>new("granite-clay","Granit z glinką",
        Math.Clamp(.10+(1-hardness)*.15,.10,.15),Math.Clamp(.85-hardness*.4,.35,.8),Math.Clamp(.4+hardness*.3,.4,.75));
}
public sealed partial class TrackState
{
    public SurfaceMaterial Material {get;init;}=SurfaceMaterial.Standard;
    public double[,] SubsurfaceMoisture {get;}=new double[Sectors,Lanes];
    public RaceWeather? Weather {get;private set;}
    public void ConfigureWeather(uint seed)=>Weather=new(seed);
    public void RestoreWeather(WeatherSnapshot? snapshot)=>Weather=snapshot is {} w?new(w.Seed,w.Seconds):null;
    public double WindDrag(double distance,double lane,double speed)
    {
        if(Weather is null)return 0;
        var w=Weather.Current;var p=Position(distance,lane,false);var next=Position(distance+.1,lane,false);
        double dx=next.X-p.X,dz=next.Z-p.Z,norm=Math.Sqrt(dx*dx+dz*dz);
        double along=w.Wind*(Math.Cos(w.WindDirection)*dx+Math.Sin(w.WindDirection)*dz)/Math.Max(.0001,norm);
        double relative=speed-along;
        return Math.Clamp((relative*Math.Abs(relative)-speed*speed)*.0008,-.35,.55);
    }
    void ExchangeWater(double dt)
    {
        var w=Weather?.Current;double evaporation=w?.Evaporation??1,rain=w?.Rain??0;
        for(int s=0;s<Sectors;s++)for(int l=0;l<Lanes;l++)
        {
            double permeability=(.35+Loose[s,l])*(1.2-Compaction[s,l]*.65);
            double exchange=(Moisture[s,l]-SubsurfaceMoisture[s,l])*permeability*.003*dt;
            double input=rain*.00022*dt*(.75+Material.Retention*.5);
            Moisture[s,l]=Math.Clamp(Moisture[s,l]+input-exchange-dt*DryingRate*evaporation*(1.12-Compaction[s,l]*.24),.08,1);
            SubsurfaceMoisture[s,l]=Math.Clamp(SubsurfaceMoisture[s,l]+exchange*.5-dt*.000008*Material.Drainage,.08,1);
        }
    }
}
