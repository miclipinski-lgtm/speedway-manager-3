namespace Speedway.Core;

public record TrackExperience(string RiderId,string TrackId,double Laps,double Familiarity,double[] Conditions,string Evidence="Doświadczenie z przejazdów gry, model 2026-10-21");
public record TrackVisit(string FixtureId,int Heat,string RiderId,double Laps);
public record CareerInjury(string RiderId,string ClubId,int RemainingMatches,string SinceFixture,string Cause);

public sealed partial class Career
{
    public void InitializeExperience(World world)
    {
        if(State.TrackExperiences.Count>0)return;
        SeedHistoricalExperience(world);
        foreach(var (id,known) in State.HomeFamiliarity.Where(x=>x.Value>0))LearnTrack(id,Player.Id,HomeTrackState(),Math.Max(8,known*40),known,"Migracja zapisanych treningów 0.7, 2026-10-21");
    }
    public TrackExperience? Experience(string riderId,string trackId)=>State.TrackExperiences.FirstOrDefault(x=>x.RiderId==riderId&&x.TrackId==trackId);
    public int InjuryRemaining(string id)=>State.RiderInjuries.FirstOrDefault(x=>x.RiderId==id)?.RemainingMatches??Math.Max(0,State.InjuredUntilRound.GetValueOrDefault(id)-State.CompletedRound);
    public bool IsInjured(string id)=>InjuryRemaining(id)>0;
    public double TrackKnowledge(string id,string trackId,TrackState track)
    {
        var e=Experience(id,trackId);if(e is null)return 0;
        double geometry=1-Math.Exp(-e.Laps/32),condition=e.Familiarity*Math.Clamp(1-TrackState.Difference(e.Conditions,track.Signature())*1.4,.25,1);
        return Math.Clamp(geometry*.35+condition*.65,0,.95);
    }
    void LearnTrack(string id,string trackId,TrackState track,double laps,double? familiarity=null,string? evidence=null)
    {
        var previous=Experience(id,trackId);double known=TrackKnowledge(id,trackId,track),total=(previous?.Laps??0)+laps;
        double next=familiarity??Math.Min(.95,known+(1-known)*(1-Math.Exp(-laps/20)));
        var updated=new TrackExperience(id,trackId,total,next,track.Signature(),evidence??"Przejazdy / trening gry; 2026-10-21");
        if(previous is null)State.TrackExperiences.Add(updated);else State.TrackExperiences[State.TrackExperiences.IndexOf(previous)]=updated;
    }
    void SeedHistoricalExperience(World world)
    {
        foreach(var p in State.Riders.Where(x=>x.RegisteredClubId is not null&&!x.Rider.Generated))
        {
            var rows=world.Observations.Where(x=>x.RiderId==p.Rider.Id&&x.Season==2026).ToArray();double laps=rows.Sum(x=>x.Starts)*2;
            if(laps>0)LearnTrack(p.Rider.Id,p.RegisteredClubId!,ClubVenues.Track(p.RegisteredClubId!,State.Seed),laps,.65,"Estymacja gry 2026-10-21: połowa startów 2026 na torze klubu rejestracji, 4 okrążenia/start; brak historycznej telemetrii torowej");
        }
    }
    Lineup TrackLineup(Lineup lineup,string trackId,TrackState track)=>lineup with {Entries=lineup.Entries.Select(e=>e with {Rider=e.Rider with {TrackKnowledge=TrackKnowledge(e.Rider.Id,trackId,track),Style=StyleAt(e.Rider.Id,trackId,lineup.Home)}}).ToArray()};
    void SettleTrackVisits(CareerFixture fixture,MatchSession match)
    {
        var settled=State.TrackVisits.Where(x=>x.FixtureId==fixture.Id).Select(x=>(x.Heat,x.RiderId)).ToHashSet();
        foreach(var heat in match.Results)foreach(var finish in heat.Finishes)
        {
            if(!settled.Add((heat.Number,finish.RiderId)))continue;
            double laps=finish.TrackLaps;if(laps<=0)continue;
            LearnTrack(finish.RiderId,fixture.HomeId,match.Track,laps,finish.SurfaceFamiliarity);
            State.TrackVisits.Add(new(fixture.Id,heat.Number,finish.RiderId,laps));
        }
    }
    void SettleInjuries(CareerFixture fixture,MatchSession match)
    {
        for(int i=0;i<State.RiderInjuries.Count;i++)
        {var injury=State.RiderInjuries[i];if(injury.RemainingMatches>0&&(injury.ClubId==fixture.HomeId||injury.ClubId==fixture.AwayId))State.RiderInjuries[i]=injury with {RemainingMatches=injury.RemainingMatches-1};}
        foreach(var (number,matches) in match.Injuries)
        {
            string id=(number>=9?match.Home:match.Away).At(number).Id,club=number>=9?fixture.HomeId:fixture.AwayId;
            State.RiderInjuries.RemoveAll(x=>x.RiderId==id);State.InjuredUntilRound.Remove(id);
            State.RiderInjuries.Add(new(id,club,Math.Clamp(matches,2,5),fixture.Id,"Uraz po upadku; model gry"));
        }
    }
}
