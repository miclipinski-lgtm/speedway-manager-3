namespace Speedway.Core;

// Seeded, continuous game weather; not an historical forecast or measured meteorology.
public record WeatherFrame(double Temperature,double Cloud,double Rain,double Wind,double WindDirection,double Humidity)
{
    public string Description=>Rain>.8?"przelotny deszcz":Rain>.12?"mżawka":Cloud>.65?"pochmurno":Cloud>.3?"przejaśnienia":"słonecznie";
    public double Evaporation=>Math.Clamp((.65+Temperature/40)*(1.25-Cloud*.65)*(1.3-Humidity*.6)*(1+Wind*.035),.3,1.9);
}
public record WeatherSnapshot(uint Seed,double Seconds);
public sealed class RaceWeather(uint seed,double seconds=0)
{
    public uint Seed {get;}=seed;
    public double Seconds {get;private set;}=seconds;
    public WeatherFrame Current=>At(Seconds);
    public void Advance(double dt){if(dt<0||!double.IsFinite(dt))throw new ArgumentOutOfRangeException(nameof(dt));Seconds+=dt;}
    WeatherFrame Key(int index)
    {
        var r=new RaceRandom(unchecked(Seed*1664525+(uint)index*1013904223)^0x57ea7e12);
        double cloud=r.Next(),rain=cloud>.72?r.Next()*1.8:0;
        return new(12+r.Next()*17,cloud,rain,1+r.Next()*7,r.Next()*Math.PI*2,.35+cloud*.4);
    }
    public WeatherFrame At(double time)
    {
        double phase=Math.Max(0,time)/120;int i=(int)phase;double u=phase-i;u=u*u*(3-2*u);
        var a=Key(i);var b=Key(i+1);double Mix(double x,double y)=>x+(y-x)*u;
        double turn=Math.Atan2(Math.Sin(b.WindDirection-a.WindDirection),Math.Cos(b.WindDirection-a.WindDirection));
        return new(Mix(a.Temperature,b.Temperature),Mix(a.Cloud,b.Cloud),Mix(a.Rain,b.Rain),Mix(a.Wind,b.Wind),a.WindDirection+turn*u,Mix(a.Humidity,b.Humidity));
    }
    public WeatherSnapshot Snapshot()=>new(Seed,Seconds);
}
