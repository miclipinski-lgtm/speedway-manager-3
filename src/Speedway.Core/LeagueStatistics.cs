namespace Speedway.Core;

public record LeagueRiderStats(string RiderId,string Name,string Clubs,string? CurrentClubId,RiderSeasonStats Stats);
public sealed partial class Career
{
    public LeagueRiderStats[] LeagueStatistics(League league,bool regularOnly=false)
    {
        var clubIds=State.Clubs.Where(c=>c.League==league).Select(c=>c.Id).ToHashSet();
        var fixtures=State.Fixtures.Where(f=>f.League==league&&(!regularOnly||f.Stage=="Liga")).ToDictionary(f=>f.Id);
        var appearances=State.Matches.Where(m=>fixtures.ContainsKey(m.FixtureId)).SelectMany(m=>m.Heats.SelectMany(h=>h.Finishes.Where(f=>f.Status!="medical_withdrawal").Select(f=>(f.RiderId,Club:(f.Number>=9?fixtures[m.FixtureId].HomeId:fixtures[m.FixtureId].AwayId))))).ToArray();
        var ids=State.Contracts.Where(c=>clubIds.Contains(c.ClubId)).Select(c=>c.RiderId).Concat(appearances.Select(a=>a.RiderId)).Distinct();
        return ids.Select(id=>
        {
            string? current=State.Contracts.FirstOrDefault(c=>c.RiderId==id)?.ClubId;
            string[] played=appearances.Where(a=>a.RiderId==id).Select(a=>a.Club).Distinct().ToArray();
            string clubs=string.Join(" / ",played.Select(c=>Club(c).Name));
            if(clubs.Length==0&&current is not null)clubs=Club(current).Name;
            return new LeagueRiderStats(id,Profile(id).Rider.Name,clubs,current,Stats(id,league,regularOnly));
        }).OrderByDescending(r=>r.Stats.Average).ThenByDescending(r=>r.Stats.Starts).ThenBy(r=>r.Name,StringComparer.Ordinal).ToArray();
    }
}
