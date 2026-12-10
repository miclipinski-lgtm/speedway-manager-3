namespace Speedway.Core;

public record BikeTelemetry(int Number,double Distance,double Lane,double Speed,double Lean,double Slip,double Throttle,double Roost,double Moisture,bool Active);
public record TelemetryFrame(int Attempt,double Time,WeatherFrame? Weather,BikeTelemetry[] Bikes);
public record PassEvent(int Attempt,double Time,int Attacker,int Defender,int Lap,double Distance,double LaneFraction,string Line,double Speed,double Moisture);
public record ControlSample(int Attempt,int Step,string? RiderId,RiderControl? Control);
public record RaceTelemetryExport(string Version,uint Seed,string Venue,string Method,TrackSnapshot InitialTrack,TelemetryFrame[] Frames,PassEvent[] Passes,Starter?[] Starters,ControlSample[] Controls,RaceIncident[] Incidents);

public sealed partial class RaceSimulation
{
    public List<TelemetryFrame> Telemetry {get;}=[];
    public List<PassEvent> Passes {get;}=[];
    readonly Dictionary<(int,int),int> passLeaders=[];
    TrackSnapshot initialTrack=null!;
    uint telemetrySeed;
    Starter?[] initialStarters=[];
    readonly List<ControlSample> controls=[];
    int controlAttempt=-1,controlStep;
    double lastTelemetry=-1;
    int telemetryAttempt=-1;
    void RecordControl(string? riderId,RiderControl? control)
    {
        if(controlAttempt!=Restarts){controlAttempt=Restarts;controlStep=0;}
        var last=controls.LastOrDefault();
        if(last is null||last.Attempt!=Restarts||last.RiderId!=riderId||last.Control!=control)controls.Add(new(Restarts,controlStep,riderId,control));
        controlStep++;
    }
    // A full motorcycle must clear the rival after the exit of the first bend.
    // Only opponents and active, un-lapped pairs count; finish-line order is already in Results().
    // This game metric is documented separately from GuruStats and league telemetry.
    internal void RecordTelemetry()
    {
        if(telemetryAttempt!=Restarts){passLeaders.Clear();lastTelemetry=-1;telemetryAttempt=Restarts;}
        double firstExit=Track.Straight/2+Track.Arc;
        for(int i=0;i<Bikes.Count;i++)for(int j=i+1;j<Bikes.Count;j++)
        {
            var a=Bikes[i];var b=Bikes[j];var key=(a.Starter.Number,b.Starter.Number);
            if((a.Starter.Number>=9)==(b.Starter.Number>=9)||!Active(a)||!Active(b)||Math.Min(a.Distance,b.Distance)<firstExit||Math.Abs(a.Distance-b.Distance)>Track.Length*.5)
            {passLeaders.Remove(key);continue;}
            double gap=a.Distance-b.Distance;
            if(Math.Abs(gap)<2.43*RacingSpace.ModelScale)continue;
            var leader=gap>0?a:b;var behind=gap>0?b:a;
            if(passLeaders.TryGetValue(key,out int previous)&&previous!=leader.Starter.Number)
                Passes.Add(new(Restarts,Time,leader.Starter.Number,behind.Starter.Number,Math.Min(4,1+(int)(leader.Distance/Track.Length)),
                    leader.Distance%Track.Length,leader.Lane/Track.WidthAt(leader.Distance),leader.Lane<behind.Lane?"wewnętrzna":"zewnętrzna",leader.Speed,Track.Sample(leader.Distance,leader.Lane).Moisture));
            passLeaders[key]=leader.Starter.Number;
        }
        if(Time-lastTelemetry<.25)return;lastTelemetry=Time;
        Telemetry.Add(new(Restarts,Time,Track.Weather?.Current,Bikes.Select(b=>new BikeTelemetry(b.Starter.Number,b.Distance,b.Lane,b.Speed,b.Lean,b.SlipAngle,b.Throttle,b.RoostLoad,Track.Sample(b.Distance,b.Lane).Moisture,Active(b))).ToArray()));
    }
    static bool Active(Bike b)=>!b.Fell&&!b.Excluded&&!b.Retired&&!b.RemovedFromTrack&&b.FinishTime is null;
    public RaceTelemetryExport ExportTelemetry()=>new(Version,telemetrySeed,Track.VenueId,
        "Model gry: pełny obrys po pierwszym łuku, tylko rywale; bez dublowania, upadków i odrębnego wyjątku mety. Jednostki SI. Nie jest to pomiar prawdziwego meczu. Wejścia sterowania są indeksowane krokami 1/60 s, osobno dla każdej próby; zapis nie obejmuje decyzji menedżera w przerwanej próbie.",initialTrack,Telemetry.ToArray(),Passes.ToArray(),initialStarters.ToArray(),controls.ToArray(),Incidents.ToArray());
}
