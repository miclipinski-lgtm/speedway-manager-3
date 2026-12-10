namespace Speedway.Core;

public record PlayoffPair(string Id,string Stage,string HigherId,string LowerId,int FirstRound,int SecondRound,int CompletedLegs,int HigherPoints,int LowerPoints,string? WinnerId);
public sealed partial class Career
{
    public PlayoffPair[] PlayoffPairs(League league)
    {
        var table=Table(league);var groups=State.Fixtures.Where(f=>f.League==league&&f.TieId is not null).GroupBy(f=>f.TieId!);
        return groups.Select(g=>
        {
            var fs=g.OrderBy(f=>f.Round).ToArray();var first=fs[0];string high=first.AwayId,low=first.HomeId;
            int completed=0,hp=0,lp=0,hm=0,lm=0;
            foreach(var f in fs)
            {
                var match=State.Matches.FirstOrDefault(m=>m.FixtureId==f.Id);if(match is null)continue;completed++;
                int a=match.Heats.Sum(h=>f.HomeId==high?h.Home:h.Away),b=match.Heats.Sum(h=>f.HomeId==high?h.Away:h.Home);
                hp+=a;lp+=b;hm+=a>b?2:a==b?1:0;lm+=b>a?2:a==b?1:0;
            }
            string? winner=completed==2?(hm!=lm?hm>lm?high:low:hp!=lp?hp>lp?high:low:Array.FindIndex(table,x=>x.ClubId==high)<Array.FindIndex(table,x=>x.ClubId==low)?high:low):null;
            return new PlayoffPair(g.Key,first.Stage,high,low,first.Round,first.Round+1,completed,hp,lp,winner);
        }).OrderBy(p=>p.FirstRound).ThenBy(p=>p.Id).ToArray();
    }
    public void EnsurePostseasonSchedule()
    {
        if(!State.Started||RegularRounds==0)return;
        if(State.CompletedRound>=RegularRounds&&State.Fixtures.Where(f=>f.Stage=="Liga").All(f=>State.Matches.Any(m=>m.FixtureId==f.Id)))MakePlayoffs();
        if(State.CompletedRound>=RegularRounds+2)MakeFinals();
    }
}
