namespace Speedway.Core;

public sealed partial class Career
{
    void ApplyRosterProjection(RosterProjection projection)
    {
        var clubIds=projection.Clubs.Select(x=>x.ClubId).ToHashSet();
        var assigned=projection.Clubs.SelectMany(x=>x.Primary.Concat(x.Reserves)).ToArray();
        if(projection.Clubs.Length!=8||clubIds.Count!=8||assigned.Distinct().Count()!=assigned.Length||projection.Clubs.Any(x=>x.Primary.Length!=7))
            throw new InvalidDataException("Prognoza musi zawierać osiem klubów, po siedmiu podstawowych zawodników i unikalne rezerwy.");
        if(assigned.Any(id=>State.Riders.All(x=>x.Rider.Id!=id))||clubIds.Any(id=>State.Clubs.All(x=>x.Id!=id)))
            throw new InvalidDataException("Prognoza odwołuje się do nieznanego zawodnika lub klubu.");
        foreach(var decision in projection.LeagueDecisions)
        {
            int index=State.Clubs.FindIndex(x=>x.Id==decision.ClubId);
            if(index<0)throw new InvalidDataException("Nieznany klub w zmianie ligi.");
            State.Clubs[index]=State.Clubs[index] with {League=decision.League};
        }
        if(!State.Clubs.Where(x=>x.League==League.Pgee).Select(x=>x.Id).ToHashSet().SetEquals(clubIds))
            throw new InvalidDataException("Obsada PGEE nie zgadza się z prognozą.");
        // Transfer whole identities, never overwrite the historical club or create a duplicate rider.
        State.Contracts.RemoveAll(x=>clubIds.Contains(x.ClubId)||assigned.Contains(x.RiderId));
        foreach(var squad in projection.Clubs)
        {
            var club=Club(squad.ClubId);
            foreach(string id in squad.Primary.Concat(squad.Reserves))SignAi(club,Profile(id).Rider);
            State.ProjectedLineups[club.Id]=squad.Primary.ToArray();
            var lineup=LineupFor(club.Id,true);
            if(!lineup.Entries.Take(7).Select(x=>x.Rider.Id).SequenceEqual(squad.Primary))throw new InvalidDataException("Nie można wystawić prognozowanego składu: "+club.Name);
            foreach(string decision in squad.Decisions)State.Notices.Add(club.Name+": "+decision+" [założenie prognozy 2027]");
        }
        State.RosterScenario=projection.Id;State.RosterProjection=projection;
        foreach(var decision in projection.LeagueDecisions)State.Notices.Add(decision.Reason);
    }
}
