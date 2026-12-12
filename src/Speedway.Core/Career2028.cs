namespace Speedway.Core;

public sealed partial class Career
{
    void Apply2028Offseason()
    {
        if (!State.CompletedPayments.Contains("winter-recovery-2028"))
        {
            // Older 2028 saves copied injuries from 2027. Fixture IDs repeat each season.
            var currentInjuries=State.Matches.SelectMany(m=>m.Heats.SelectMany(h=>h.Finishes)
                .Where(f=>f.InjuryMatches>0).Select(f=>(m.FixtureId,f.RiderId))).ToHashSet();
            State.RiderInjuries.RemoveAll(i=>!currentInjuries.Contains((i.SinceFixture,i.RiderId)));
            State.CompletedPayments.Add("winter-recovery-2028");
        }
        int index=State.Clubs.FindIndex(c=>c.Id==State.PlayerClubId);
        if(index<0)return;
        var club=State.Clubs[index];
        string name=club.Name.Replace("ż","z",StringComparison.OrdinalIgnoreCase);
        if(!name.Contains("krzyzacy",StringComparison.OrdinalIgnoreCase))return;
        if(!club.Name.StartsWith("CardHorizon ",StringComparison.OrdinalIgnoreCase))
            State.Clubs[index]=club with {Name="CardHorizon "+club.Name};
        if(!State.Incomes.Any(i=>i.Id=="cardhorizon-2028"))
            State.Incomes.Add(new("cardhorizon-2028","CardHorizon • sponsor tytularny Krzyżaków",1_200_000));
    }

    // Two late depth signings. Existing heats retain their recorded lineups.
    void LateFirstLeagueSignings()
    {
        if(State.Year!=2027 || State.CompletedRound<RegularRounds || SeasonFinished ||
           State.CompletedPayments.Contains("m2e-depth-2027"))return;
        foreach(var club in State.Clubs.Where(c=>c.League==League.M2e && c.Id!=Player.Id)
            .OrderBy(c=>Squad(c.Id).Count()).ThenBy(c=>c.Id).Take(2))
        {
            var rider=FreeAgents.Select(p=>p.Rider).Where(r=>r.IsDomestic(club.Country)&&r.Age(2027)>21&&!IsInjured(r.Id))
                .OrderByDescending(r=>r.Ability).FirstOrDefault();
            if(rider is null)continue;
            SignAi(club,rider);State.News.Add(new(State.CompletedRound,rider.Id,club.Id,false));
        }
        State.CompletedPayments.Add("m2e-depth-2027");
    }

    // Build a separate season; the caller commits it only after the market opens successfully.
    public Career Open2028Market()
    {
        if(State.Year!=2027 || !SeasonFinished)throw new InvalidOperationException("Najpierw zakończ play-off 2027.");
        var relegated=Table(League.M2e).Last(c=>c.ClubId!="wlokniarz-czestochowa").ClubId;
        var next=new CareerState {
            Year=2028, Seed=unchecked(State.Seed+1), RosterScenario="2028",RosterAllocation="shared-pool-v1",
            OpeningCash=Cash-State.Loans.Sum(l=>l.Principal-l.Paid), Loans=[..State.Loans],
            Expenses=State.Expenses.Where(e=>e.Cost>e.Paid).Select(e=>e with {Id="2027-"+e.Id,Cost=e.Cost-e.Paid,Paid=0}).ToList(),
            Riders=[..State.Riders],Engines=[..State.Engines],TrackExperiences=[..State.TrackExperiences],
            EngineSelection=new(State.EngineSelection),HomeTrack=State.HomeTrack,LoyalSupporters=State.LoyalSupporters,
            ReplacementObservations=[..State.ReplacementObservations],Contracts=[..State.Contracts],
            Clubs=State.Clubs.Select(c=>c with {League=c.Id switch {
                "player" or "unia-leszno"=>League.M2e,"wlokniarz-czestochowa"=>League.Pgee,
                _ when c.Id==relegated=>League.Klz,_=>c.League}}).ToList()
        };
        var market=new Career(next);market.ArchiveSeason(this);
        next.Incomes.Add(new("media-2028","Prawa TV i sponsor tytularny ligi • scenariusz 2028",1_100_000));
        next.Incomes.Add(new("promotion-2028","Umowa sponsora klubu po awansie • scenariusz",2_500_000));
        var released=new List<Rider>();
        string[] protectedIds=["norick-bloedorn","dominik-barylka","jakub-miskowiak"];
        foreach(var club in next.Clubs.Where(c=>c.League==League.M2e))
        {
            var squad=market.Squad(club.Id).Select(p=>p.Rider).OrderByDescending(r=>club.Id==Player.Id && protectedIds.Contains(r.Id)).ThenByDescending(r=>r.Ability).ThenBy(r=>r.Id).ToList();
            foreach(var rider in squad.Skip(3)){
                next.Contracts.RemoveAll(c=>c.RiderId==rider.Id);
                released.Add(rider);
            }
        }
        // Each elite club exchanges one senior with the incoming M2E pool, matching domestic eligibility.
        foreach(var club in next.Clubs.Where(c=>c.League==League.Pgee).Take(7))
        {
            var outgoing=market.Squad(club.Id).Select(p=>p.Rider).Where(r=>r.Age(2028)>24).OrderBy(r=>r.Ability).First();
            var incoming=released.Where(r=>r.Age(2028)>24 && r.IsDomestic(club.Country)==outgoing.IsDomestic(club.Country)).OrderByDescending(r=>r.Ability).First();
            released.Remove(incoming);next.Contracts.RemoveAll(c=>c.RiderId==outgoing.Id);
            market.SignAi(club,incoming);next.EliteMarketDepartures.Add(outgoing.Id);
            next.News.Add(new(0,incoming.Id,club.Id,false));
        }
        market.DraftLowerLeague(League.Pgee,true);
        foreach(var contract in next.Contracts.Where(c=>c.ClubId==Player.Id).ToArray()){
            var quote=market.Quote(contract.RiderId);
            next.Contracts[next.Contracts.IndexOf(contract)]=contract with {Quote=quote,SignedRound=0};
            market.Expense("sign-"+contract.RiderId,"Przedłużenie: "+market.Profile(contract.RiderId).Rider.Name,quote.Signing,quote.Signing/4);
        }
        return market;
    }

    TransferNews FirstLeaguePicks(string playerPick)
    {
        TransferNews last=new(0,playerPick,Player.Id,true);
        foreach(var club in State.Clubs.Where(c=>c.League==League.M2e && c.Id!=Player.Id)){
            if(Squad(club.Id).Count()>=8)continue;
            var rider=FreeAgents.Where(p=>State.EliteMarketDepartures.Contains(p.Rider.Id)).OrderByDescending(p=>p.Rider.Ability).Select(p=>p.Rider).FirstOrDefault()??DraftCandidate(club);
            if(rider is null)continue;
            SignAi(club,rider);last=new(0,rider.Id,club.Id,false);State.News.Add(last);
        }
        return last;
    }
}
