namespace Speedway.Core;

public sealed partial class Career
{
    public CareerState State {get;}
    public Career(CareerState state)
    {
        State=state;
        if (state.Year == 2028) Apply2028Offseason();
        for(int i=0;i<state.Clubs.Count;i++)if(state.Clubs[i].Id!=state.PlayerClubId&&ClubVenues.Find(state.Clubs[i].Id) is {} venue)
            state.Clubs[i]=state.Clubs[i] with {Primary=venue.Primary,Secondary=venue.Secondary};
        foreach(var contract in State.Contracts.ToArray())EnsureEngines(contract.RiderId);
        EnsurePostseasonSchedule();
    }
    public CareerClub Player=>State.Clubs.Single(x=>x.Id==State.PlayerClubId);
    public decimal Cash=>State.Loans.Sum(l=>l.Principal-l.Paid)+State.OpeningCash+State.Incomes.Sum(x=>x.Amount)-State.Expenses.Sum(x=>x.Paid);
    public decimal Costs=>State.Loans.Sum(l=>l.Interest)+State.Expenses.Sum(x=>x.Cost);
    public decimal Liabilities=>LoanBalance+State.Expenses.Sum(x=>x.Cost-x.Paid);
    public decimal AvailableBudget=>Cash-State.Expenses.Sum(e=>e.Cost-e.Paid);
    public const decimal SeasonLoanRate = .10m;
    public decimal LoanBalance => State.Loans.Sum(l=>l.Principal+l.Interest-l.Paid);
    public static decimal LoanInterest(decimal principal) => decimal.Round(principal*SeasonLoanRate,2,MidpointRounding.AwayFromZero);
    public void BorrowForSeason(decimal principal)
    {
        if (SeasonFinished || principal <= 0 || decimal.Truncate(principal) != principal)
            throw new InvalidOperationException("Podaj dodatnią kwotę w pełnych złotych przed końcem sezonu.");
        State.Loans.Add(new(principal,LoanInterest(principal),State.Year));
    }
    void SettleSeasonLoans()
    {
        for(int i=0;i<State.Loans.Count;i++)
        {
            var loan=State.Loans[i];
            decimal payment=Math.Min(Math.Max(0,Cash),loan.Principal+loan.Interest-loan.Paid);
            State.Loans[i]=loan with {Paid=loan.Paid+payment};
        }
    }
    public bool WindowOpen=>!State.Started||State.ActiveFixtureId is null&&State.LastWindowClosedRound!=State.CompletedRound&&State.CompletedRound is 3 or 6 or 9;
    public CareerRider Profile(string id)=>State.Riders.Single(x=>x.Rider.Id==id);
    public CareerClub Club(string id)=>State.Clubs.Single(x=>x.Id==id);
    public CareerContract Contract(string id)=>State.Contracts.Single(x=>x.RiderId==id);
    public IEnumerable<CareerRider> Squad(string clubId)=>State.Contracts.Where(x=>x.ClubId==clubId).Select(x=>Profile(x.RiderId));
    public IEnumerable<CareerRider> FreeAgents=>State.Riders.Where(x=>State.Contracts.All(c=>c.RiderId!=x.Rider.Id));
    public IEnumerable<CareerRider> TransferMarket=>State.Year==2028&&!State.Started?FreeAgents:State.Riders.Where(x=>State.Contracts.All(c=>c.RiderId!=x.Rider.Id)||State.Contracts.Any(c=>c.RiderId==x.Rider.Id&&c.ClubId!=Player.Id&&Club(c.ClubId).League!=League.Pgee));
    public ContractQuote Quote(string id)=>QuoteFor(id,Player.Id,State.CompletedRound/3);
    ContractQuote QuoteFor(string id,string clubId,double competing=0)=>Contracts.Estimate(Profile(id).Rider,Club(clubId).League,State.Year,competing,Profile(id).AcademyClubId==clubId);
    public static Career Create(World world,RosterRegistry registry,string name,string primary,string secondary,decimal budget,uint seed=2027)
    {
        if(name.Trim().Length<3||name.Trim().Length>42)throw new InvalidOperationException("Nazwa klubu: od 3 do 42 znaków.");
        if(budget<3_000_000)throw new InvalidOperationException("Za mały budżet startowy.");
        var s=new CareerState {OpeningCash=budget,Seed=seed};
        foreach(var reg in registry.Riders.Where(x=>2027-x.BirthYear>=16))
        {
            var rows=world.Observations.Where(x=>x.RiderId==reg.Id).ToArray();
            var basis=rows.Where(x=>x.Season==2026&&x.Starts>0).OrderByDescending(x=>x.Starts).FirstOrDefault()
                ??rows.Where(x=>x.Starts>0).OrderByDescending(x=>x.Starts).FirstOrDefault();
            var rating=world.Riders.Any(x=>x.Id==reg.Id)?Ratings.From(world,reg.Id):
                new Rider(reg.Id,reg.Name,reg.BirthYear,null,reg.Federation,2027-reg.BirthYear<=21?34:43,35,35);
            // Scenario eligibility is separate from the historical database. FMN is not a verified passport.
            rating=rating with {BirthYear=reg.BirthYear,Nationality=reg.ScenarioCountry,Federation=reg.Federation};
            s.Riders.Add(new(rating,basis is null?null:4.0*(basis.Points+basis.Bonuses)/basis.Starts,
                basis is null?"Brak startów 2025–26; oceny szacowane":$"{basis.Season} / {basis.League.ToUpperInvariant()} / {basis.Starts} startów",reg.RegisteredClub,reg.SourceUrl,reg.SourceDate,reg.EligibilityEvidence,reg.RegisteredClubId));
        }
        foreach(var c in world.Clubs.Where(x=>x.League2026 is not null).OrderBy(x=>x.League2026=="pgee"?0:x.League2026=="m2e"?1:2))
        {
            var league=c.League2026=="pgee"?League.Pgee:c.League2026=="m2e"?League.M2e:League.Klz;
            var kit=ClubVenues.Find(c.Id)?.Kit()??TeamKit.Away;
            s.Clubs.Add(new(c.Id,c.Name,league,c.Id.Contains("landshut")?"GER":c.Id.Contains("daugavpils")?"LAT":"POL",kit.Primary,kit.Secondary));
        }
        s.Clubs.Add(new("player",name.Trim(),League.Klz,"POL",primary,secondary));
        var career=new Career(s);
        career.InitializeReplacementSi(world);
        if(registry.Projection2027 is not null)
        {
            career.InitializeAcademyOrigins();career.ApplyRosterProjection(registry.Projection2027);
            career.DraftLowerLeague(League.M2e,true);s.RosterAllocation="shared-pool-v1";
        }
        else career.AssignHistoricalSquads();
        career.AddPlayerAcademy();
        career.SeedHistoricalExperience(world);
        s.Notices.Add(registry.Projection2027 is null?"Bazowe składy 2026, bez draftu Ekstraligi.":"Składy PGEE 2027 według zaakceptowanej prognozy PoBandzie; niewiadome rozstrzygnięto jako założenia gry. Statystyki pozostają historyczne, 2025–2026.");
        if(registry.Projection2027 is not null)s.Notices.Add("Wspólna pula poza zamkniętymi kadrami PGEE: M2E wybiera pierwsza, KLŻ buduje kadry równolegle z graczem. Budżety, selekcja i tempo zakupów są regułami gry 2026-10-20.");
        s.Notices.Add("Status krajowego to jawne założenie scenariusza na bazie FMN. Obywatelstwa nie są w pełni zweryfikowane.");
        return career;
    }
    void SignAi(CareerClub club,Rider rider)
    {State.Contracts.Add(new(rider.Id,club.Id,QuoteFor(rider.Id,club.Id),State.CompletedRound));EnsureEngines(rider.Id);}
    Rider[] SelectSeven(IEnumerable<Rider> candidates,CareerClub club,bool preferOwned=false)
    {
        var pool=candidates.OrderByDescending(x=>x.Ability+(preferOwned&&State.Contracts.Any(c=>c.ClubId==club.Id&&c.RiderId==x.Id)?1000:0)).ThenBy(x=>x.Id).ToList();var chosen=new List<Rider>();
        Rider Take(Func<Rider,bool> predicate)
        {var r=pool.FirstOrDefault(predicate)??throw new InvalidOperationException($"{club.Name}: brakuje zawodnika spełniającego wymogi składu. Uzupełnij juniorów, krajowych i U24.");pool.Remove(r);return r;}
        var juniors=new[]{Take(x=>x.Age(State.Year)<=21&&x.IsDomestic(club.Country)),Take(x=>x.Age(State.Year)<=21&&x.IsDomestic(club.Country))};
        chosen.Add(Take(x=>x.Age(State.Year)<=24));
        while(chosen.Count(x=>x.IsDomestic(club.Country))<2)chosen.Add(Take(x=>x.IsDomestic(club.Country)));
        while(chosen.Count<5)chosen.Add(Take(_=>true));
        return chosen.Concat(juniors).ToArray();
    }
    public Lineup LineupFor(string clubId,bool home,bool preferred=true)
    {
        if(clubId==State.PlayerClubId&&State.PlayerReplacementRiderId is {} zz)return ReplacementLineup(clubId,home,zz);
        var club=Club(clubId);var available=Squad(clubId).Select(x=>x.Rider).Where(x=>!IsInjured(x.Id)).ToArray();
        Rider[] chosen;
        if(clubId!=State.PlayerClubId&&preferred&&State.ProjectedLineups.TryGetValue(clubId,out var projected)&&projected.All(id=>available.Any(x=>x.Id==id)))
            chosen=projected.Select(id=>available.Single(x=>x.Id==id)).ToArray();
        else if(clubId==State.PlayerClubId&&preferred&&State.PreferredLineup.Count>=7)
        {
            chosen=State.PreferredLineup.Select(id=>available.FirstOrDefault(x=>x.Id==id)).Where(x=>x is not null).Cast<Rider>().ToArray();
            if(chosen.Length!=State.PreferredLineup.Count)chosen=SelectSeven(available,club);
        }
        else chosen=SelectSeven(available,club);
        if(chosen.Length==7)
        {var reserve=available.Where(x=>chosen.All(y=>y.Id!=x.Id)&&x.Age(State.Year)<=24).OrderByDescending(x=>x.Ability).FirstOrDefault();if(reserve is not null)chosen=[..chosen,reserve];}
        var result=new Lineup(club.League,State.Year,home,club.Country,chosen.Select((r,i)=>new LineupEntry((home?9:1)+i,r)).ToArray());
        var issues=Rules2026.Validate(result);if(issues.Count>0)throw new InvalidOperationException(string.Join(" ",issues.Select(x=>x.Message)));
        return result;
    }
    public string? SuggestedPurchase()
    {
        var seven=SelectSeven(Squad(State.PlayerClubId).Concat(FreeAgents.Where(x=>Quote(x.Rider.Id).Signing<=AvailableBudget-900_000)).Where(x=>!IsInjured(x.Rider.Id)).Select(x=>x.Rider),Player,true);
        return seven.FirstOrDefault(x=>State.Contracts.All(c=>c.RiderId!=x.Id))?.Id;
    }
    public void SetLineup(string[] ids)
    {
        if(State.ActiveFixtureId is not null)throw new InvalidOperationException("Skład zgłoszony do meczu jest już zamknięty.");
        if(ids.Any(id=>!Squad(State.PlayerClubId).Any(x=>x.Rider.Id==id)))throw new InvalidOperationException("Zawodnik spoza kadry.");
        if(ids.Any(id=>IsInjured(id)&&id!=State.PlayerReplacementRiderId))throw new InvalidOperationException("Kontuzjowanego zawodnika można zgłosić wyłącznie z wcześniej wybranym statusem ZZ.");
        if(State.PlayerReplacementRiderId is {} zz&&ids.Contains(zz)&&Array.IndexOf(ids,zz)>4)throw new InvalidOperationException("Zawodnik ZZ musi być zgłoszony pod numerem seniorskim 1–5 / 9–13.");
        var lineup=new Lineup(Player.League,State.Year,true,Player.Country,ids.Select((id,i)=>new LineupEntry(i+9,Profile(id).Rider)).ToArray());
        var issues=Rules2026.Validate(lineup);if(issues.Count>0)throw new InvalidOperationException(string.Join(" ",issues.Select(x=>x.Message)));
        State.PreferredLineup=ids.ToList();
        if(!ids.Contains(State.PlayerReplacementRiderId))State.PlayerReplacementRiderId=null;
    }
    public TransferNews Buy(string id)
    {
        if(!WindowOpen)throw new InvalidOperationException("Rynek jest zamknięty. Okna po 3., 6. i 9. kolejce.");
        if(!TransferMarket.Any(x=>x.Rider.Id==id))throw new InvalidOperationException("Zawodnik jest poza rynkiem: własna kadra albo zamknięty skład PGEE.");
        if(FreeAgents.Count()<2)throw new InvalidOperationException("Pula nie wystarcza na zakup i odpowiedź konkurencji.");
        if(Squad(State.PlayerClubId).Count()>=12)throw new InvalidOperationException("Limit kadry w tej wersji: 12 zawodników.");
        var q=Quote(id);
        if(AvailableBudget<q.Signing+200_000||Cash<q.Signing/4)throw new InvalidOperationException("Za mało środków po uwzględnieniu zobowiązań i rezerwy 200 tys. zł.");
        var previous=State.Contracts.FirstOrDefault(x=>x.RiderId==id);
        Rider[] replacements=[];
        if(previous is not null)
        {
            if(IsInjured(id))throw new InvalidOperationException("Transfer kontuzjowanego jest niedostępny w tej wersji.");
            var club=Club(previous.ClubId);
            replacements=SelectSeven(Squad(club.Id).Where(x=>x.Rider.Id!=id&&!IsInjured(x.Rider.Id)).Concat(FreeAgents.Where(x=>!IsInjured(x.Rider.Id))).Select(x=>x.Rider),club,true)
                .Where(r=>State.Contracts.All(c=>c.RiderId!=r.Id)).ToArray();
            if(FreeAgents.Count()<replacements.Length+1)throw new InvalidOperationException("Klub nie znalazł zastępstwa i nie zgadza się na transfer.");
            State.Contracts.Remove(previous);
            foreach(var replacement in replacements)SignAi(club,replacement);
            State.Notices.Add("Transfer za zgodą klubu i po zabezpieczeniu zastępstwa: "+Profile(id).Rider.Name+" z "+club.Name+". Reguła rynku gry; bez osobnego odstępnego.");
        }
        State.Contracts.Add(new(id,State.PlayerClubId,q,State.CompletedRound));
        EnsureEngines(id);
        Expense("sign-"+id,"Podpis: "+Profile(id).Rider.Name,q.Signing,q.Signing/4,q.Evidence);
        State.News.Add(new(State.CompletedRound,id,State.PlayerClubId,true));
        if(State.Year==2028&&!State.Started)return FirstLeaguePicks(id);
        // One AI purchase per player purchase; clubs can add depth beyond their initial eight.
        var buyers=State.Clubs.Where(x=>x.Id!=State.PlayerClubId&&x.League!=League.Pgee&&
            (State.Started||x.League==League.Klz)).OrderBy(x=>Squad(x.Id).Count()).ThenBy(x=>x.Id).ToArray();
        var buyer=buyers[0];var target=DraftCandidate(buyer)??FreeAgents.OrderByDescending(x=>x.Rider.Ability).First().Rider;
        SignAi(buyer,target);var news=new TransferNews(State.CompletedRound,target.Id,buyer.Id,false);State.News.Add(news);return news;
    }
    public void StartSeason()
    {
        if(State.Started)return;
        _=LineupFor(State.PlayerClubId,true);
        if(AvailableBudget<800_000)throw new InvalidOperationException("Zostaw minimum 800 tys. zł na punktowe i organizację sezonu.");
        if(State.Year==2028)DraftLowerLeague(League.M2e,true);
        if(State.RosterAllocation=="shared-pool-v1")DraftLowerLeague(League.Klz,true);
        State.Fixtures=CreateFixtures(State.Clubs);State.Started=true;
        Expense("staff-season","Sztab, toromistrz i administracja / sezon (szacunek)",420_000,105_000);
    }
    public void Expense(string id,string description,decimal cost,decimal? paid=null,string evidence="estymacja gry 2026-10-20")
    {
        if(State.Expenses.Any(x=>x.Id==id))return;
        if(cost<0)throw new InvalidOperationException("Ujemny koszt.");
        decimal payment=Math.Min(paid??cost,Math.Max(0,Cash));
        State.Expenses.Add(new(id,description,cost,payment,evidence));
    }
    public void Pay(string id,decimal amount)
    {
        int i=State.Expenses.FindIndex(x=>x.Id==id);if(i<0)throw new InvalidOperationException("Brak zobowiązania.");
        var e=State.Expenses[i];if(amount<=0||amount>Cash||amount>e.Cost-e.Paid)throw new InvalidOperationException("Brak gotówki lub nieprawidłowa rata.");
        State.Expenses[i]=e with {Paid=e.Paid+amount};
    }
    public decimal ForecastSeason=>State.Contracts.Where(x=>x.ClubId==State.PlayerClubId).Sum(x=>x.Quote.Forecast(x.Quote.Amateur?40:90,8))+1_000_000;
}
