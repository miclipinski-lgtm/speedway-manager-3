namespace Speedway.Core;

public sealed partial class Career
{
    void InitializeAcademyOrigins()
    {
        foreach(var club in State.Clubs.Where(x=>x.Id!=State.PlayerClubId))
        foreach(var local in State.Riders.Where(x=>x.RegisteredClubId==club.Id&&x.Rider.Age(State.Year)<=21&&x.Rider.IsDomestic(club.Country)).OrderByDescending(x=>x.Rider.Ability).Take(2).ToArray())
        {
            int i=State.Riders.FindIndex(x=>x.Rider.Id==local.Rider.Id);
            State.Riders[i]=local with {AcademyClubId=club.Id,AcademyEvidence="Miejscowa grupa juniorska z rejestru 2026; estymacja szkółki gry, bez audytu pierwszej licencji"};
        }
    }
    bool AiCanTake(CareerClub buyer,Rider rider)
    {
        // Leave enough domestic riders for the two foreign clubs to form a legal seven.
        if(rider.Nationality is not ("GER" or "LAT")||rider.IsDomestic(buyer.Country))return true;
        var foreign=State.Clubs.FirstOrDefault(x=>x.Country==rider.Nationality&&x.League==League.Klz);
        if(foreign is null)return true;
        var remaining=Squad(foreign.Id).Concat(FreeAgents).Select(x=>x.Rider).Where(x=>x.Id!=rider.Id&&x.IsDomestic(foreign.Country)).ToArray();
        return remaining.Length>=4&&remaining.Count(x=>x.Age(State.Year)<=21)>=2;
    }
    Rider? DraftCandidate(CareerClub club)
    {
        decimal ceiling=club.League==League.M2e?8_000_000:4_000_000;
        decimal committed=State.Contracts.Where(x=>x.ClubId==club.Id).Sum(x=>x.Quote.Forecast(90,8));
        var affordable=FreeAgents.Where(x=>!IsInjured(x.Rider.Id) && (club.League!=League.Pgee || !State.EliteMarketDepartures.Contains(x.Rider.Id)) && AiCanTake(club,x.Rider)&&QuoteFor(x.Rider.Id,club.Id).Forecast(90,8)<=Math.Max(200_000,ceiling-committed));
        try
        {
            var seven=SelectSeven(Squad(club.Id).Where(p=>!IsInjured(p.Rider.Id)).Concat(affordable).Select(x=>x.Rider),club,true);
            return seven.FirstOrDefault(x=>State.Contracts.All(c=>c.RiderId!=x.Id));
        }
        catch(InvalidOperationException){return null;}
    }
    void DraftLowerLeague(League league,bool reserve)
    {
        var clubs=State.Clubs.Where(x=>x.League==league&&x.Id!=State.PlayerClubId).OrderBy(x=>x.Id).ToArray();
        for(int pass=0;pass<7;pass++)
        foreach(var club in (pass%2==0?clubs:clubs.Reverse()))
        {
            var rider=DraftCandidate(club);if(rider is null)continue;SignAi(club,rider);
        }
        foreach(var club in clubs)
        {
            try{_=LineupFor(club.Id,true);}
            catch(InvalidOperationException)
            {
                // Keep rare shortages playable while exposing generated academy identities explicitly.
                for(int i=0;i<7;i++)
                {
                    var next=DraftCandidate(club)??AcademyRider(club,State.Riders.Count(x=>x.AcademyClubId==club.Id));SignAi(club,next);
                    try{_=LineupFor(club.Id,true);break;}catch(InvalidOperationException){}
                }
                _=LineupFor(club.Id,true);
            }
            if(reserve&&Squad(club.Id).Count()<8)
            {
                var candidate=FreeAgents.Where(x=>(club.League!=League.Pgee || !State.EliteMarketDepartures.Contains(x.Rider.Id)) && x.Rider.Age(State.Year)<=24&&AiCanTake(club,x.Rider)).OrderByDescending(x=>x.Rider.Ability).FirstOrDefault();
                if(candidate is not null)SignAi(club,candidate.Rider);
            }
        }
    }
}
