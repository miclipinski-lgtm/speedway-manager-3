namespace Speedway.Core;

public sealed partial class RaceSimulation
{
    public const double RutFallProbability=.03;
    bool ApplyRuts(Bike bike)
    {
        bike.RutDisturbance*=.97;
        if(bike.FinishTime is not null||bike.Speed<1)return false;
        foreach(var rut in Track.Ruts)
        {
            if(!Track.HitsRut(rut,bike.Distance,bike.Lane))continue;
            int lap=(int)Math.Floor((bike.Distance-rut.Distance+Track.Length/2)/Track.Length);
            if(bike.RutLaps.TryGetValue(rut.Id,out int seen)&&seen==lap)continue;
            bike.RutLaps[rut.Id]=lap;bike.RutHits++;
            bike.Speed=Math.Max(0,bike.Speed-(.40+rut.Depth*16));
            bike.RutDisturbance=(rut.Id%2==0?1:-1)*(.018+rut.Depth*.65);
            bike.Heading+=bike.RutDisturbance;bike.RollVelocity+=bike.RutDisturbance*.9;
            // One draw per encounter, shared by player and AI, independent of the rendering frequency.
            if(random.Next()<RutFallProbability)
            {RegisterCrash(bike,bike,2+rut.Depth*45,"Upadek po najechaniu na koleinę");return true;}
        }
        return false;
    }
}
