namespace Speedway.Core;

public record SeasonLine(int Year,string ClubId,string ClubName,RiderSeasonStats Stats);
public readonly record struct RidingStyle(double Outside,double Dry,double Hard,double Venue)
{
    public static RidingStyle For(string id)
    {
        uint h=2166136261;
        foreach(char c in id)h=unchecked((h^c)*16777619);
        double Skill(int shift)=>.18+.68*((h>>shift)&255)/255d;
        return new(Skill(0),Skill(8),Skill(16),0);
    }
    public double Multiplier(double lane,double moisture,double compact)
    {
        double outer=Math.Clamp((lane-.45)/.42,0,1);
        double dry=Math.Clamp((.48-moisture)/.28,0,1);
        double hard=Math.Clamp((compact-.56)/.32,0,1);
        return 1+Math.Min(.024,.009*Outside*outer+.007*Dry*dry+.007*Hard*hard+Venue);
    }
}
public sealed partial class Career
{
    public void ArchiveSeason(Career old)
    {
        if(old.State.Year>=State.Year || State.History.Any(x=>x.Year==old.State.Year))return;
        var rows=old.State.Contracts.Select(c=>new SeasonLine(old.State.Year,c.ClubId,
            old.Club(c.ClubId).Name,old.Stats(c.RiderId))).ToArray();
        State.History.AddRange(rows);
    }
    public int PastSeasons(string id,string venue)=>
        State.History.Where(h=>h.ClubId==venue&&h.Stats.RiderId==id&&h.Stats.Starts>0).Select(h=>h.Year)
        .Concat(State.ReplacementObservations.Where(o=>o.RiderId==id&&o.ClubId==venue&&o.Starts>0&&o.Season<State.Year).Select(o=>o.Season))
        .Distinct().Count();
    public RidingStyle StyleAt(string id,string venue,bool home)
    {
        var s=RidingStyle.For(id);
        var e=Experience(id,venue);
        double improvement=.14*(1-Math.Exp(-(e?.Laps??0)/85));
        int years=PastSeasons(id,venue);
        double venueBonus=years==0?0:home?Math.Min(.008,.003*years):Math.Min(.006,.003+.001*years);
        return new(s.Outside+improvement,s.Dry+improvement,s.Hard+improvement,venueBonus);
    }
}
