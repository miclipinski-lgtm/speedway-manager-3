namespace Speedway.Core;

public sealed partial class Career
{
    public int RegularRounds=>State.Fixtures.Where(x=>x.Stage=="Liga").Select(x=>x.Round).DefaultIfEmpty(0).Max();
    public int LastRound=>State.Fixtures.Select(x=>x.Round).DefaultIfEmpty(0).Max();
    public bool SeasonFinished=>State.Started&&State.CompletedRound>=RegularRounds+4&&Enum.GetValues<League>().Where(l=>State.Clubs.Count(c=>c.League==l)>=6).All(l=>PlayoffPairs(l).Any(p=>p.Stage=="Finał"&&p.WinnerId is not null));
    public CareerFixture? NextPlayerFixture=>State.Fixtures.FirstOrDefault(x=>x.Round==State.CompletedRound+1&&(x.HomeId==State.PlayerClubId||x.AwayId==State.PlayerClubId)&&State.Matches.All(m=>m.FixtureId!=x.Id));
    public static List<CareerFixture> CreateFixtures(IEnumerable<CareerClub> clubs)
    {
        var result=new List<CareerFixture>();
        foreach(var league in Enum.GetValues<League>())
        {
            var ids=clubs.Where(x=>x.League==league).OrderBy(x=>x.Id=="player"?0:1).Select(x=>x.Id).ToList();if(ids.Count%2!=0)ids.Add("");int n=ids.Count;
            for(int r=0;r<n-1;r++)
            {
                for(int i=0;i<n/2;i++)
                {
                    string a=ids[i],b=ids[n-1-i];if(a==""||b=="")continue;
                    if((r+i)%2!=0)(a,b)=(b,a);
                    result.Add(new($"{league}-{r+1}-{i}",r+1,league,a,b));
                    result.Add(new($"{league}-{r+n}-{i}",r+n,league,b,a));
                }
                string last=ids[^1];ids.RemoveAt(n-1);ids.Insert(1,last);
            }
        }
        return result.OrderBy(x=>x.Round).ThenBy(x=>x.League).ToList();
    }
    public MatchSession BeginMatch()
    {
        EnsurePostseasonSchedule();PrepareAiContenders();
        if(!State.Started)throw new InvalidOperationException("Najpierw zakończ kreator składu.");
        if(State.ActiveMatch is not null)
        {var resumed=MatchSession.Restore(State.ActiveMatch);var f=State.Fixtures.Single(x=>x.Id==State.ActiveFixtureId);resumed.AiHome=f.HomeId!=Player.Id;resumed.AiAway=f.AwayId!=Player.Id;resumed.ManageAiTeams();return resumed;}
        var fixture=NextPlayerFixture??throw new InvalidOperationException("W tej rundzie nie masz meczu. Rozegraj pozostałe spotkania kolejki.");
        var match=CreateMatch(fixture);State.LastWindowClosedRound=State.CompletedRound;State.ActiveFixtureId=fixture.Id;State.ActiveMatch=match.Snapshot();return match;
    }
    MatchSession CreateMatch(CareerFixture fixture)
    {
        uint seed=State.Seed+(uint)(State.Fixtures.IndexOf(fixture)+1)*1009;
        var track=fixture.HomeId==Player.Id?HomeTrackState():ClubVenues.Track(fixture.HomeId,State.Seed);
        if(fixture.HomeId!=Player.Id)track.ResetMeetingMoisture(.38,ClubVenues.Find(fixture.HomeId)?.DampPatches??false);
        track.SeedRuts(seed);
        var home=TrackLineup(FixtureLineup(fixture.HomeId,true,fixture),fixture.HomeId,track);
        var away=TrackLineup(FixtureLineup(fixture.AwayId,false,fixture),fixture.HomeId,track);
        if(fixture.HomeId==Player.Id&&!State.MatchAudiences.ContainsKey(fixture.Id))State.MatchAudiences[fixture.Id]=RevenueForecast();
        var match=new MatchSession(PrepareEquipment(fixture,home),PrepareEquipment(fixture,away),seed,track);
        match.AiHome=fixture.HomeId!=Player.Id;match.AiAway=fixture.AwayId!=Player.Id;
        DeclareFixtureReplacements(match,fixture);match.ManageAiTeams();return match;
    }
    public void Checkpoint(MatchSession match)
    {
        if(State.ActiveFixtureId is null)throw new InvalidOperationException("Brak aktywnego meczu.");
        SettleEquipment(State.Fixtures.Single(x=>x.Id==State.ActiveFixtureId),match);
        SettleTrackVisits(State.Fixtures.Single(x=>x.Id==State.ActiveFixtureId),match);
        ApplyHostMaintenance(State.Fixtures.Single(x=>x.Id==State.ActiveFixtureId),match);
        if(match.Race is not {Complete:false})State.ActiveMatch=match.Snapshot();
        SettlePlayerHeats(State.Fixtures.Single(x=>x.Id==State.ActiveFixtureId),match);
    }
    public void PrepareDuringMatch(MatchSession match,TrackWork work,TrackZone zone)
    {
        if(State.ActiveFixtureId is null||State.Fixtures.Single(x=>x.Id==State.ActiveFixtureId).HomeId!=State.PlayerClubId)throw new InvalidOperationException("Tor przygotowuje gospodarz.");
        if(work is not(TrackWork.Water or TrackWork.Level))throw new InvalidOperationException("Bronowanie, ubijanie, dosypka i trening dostępne tylko między meczami.");
        if(!new[]{4,7,10,13}.Contains(match.Results.Count)||match.Race is {Complete:false})throw new InvalidOperationException("Polewanie i równanie: po 4., 7., 10. i 13. biegu.");
        decimal cost=TrackState.Cost(work,zone);if(Cash<cost)throw new InvalidOperationException("Brak gotówki na prace.");
        match.Prepare(work,zone);Expense("work-"+Guid.NewGuid().ToString("N"),"Przerwa po "+match.Results.Count+". biegu: "+work+" / "+zone,cost);Checkpoint(match);
    }
    void ApplyHostMaintenance(CareerFixture fixture,MatchSession match)
    {
        match.EnsureSeriesMaintenance();
        if(fixture.HomeId!=Player.Id)return;
        foreach(var work in match.TrackWorks.Where(x=>x.Mandatory&&x.AfterHeat<=match.Results.Count))
            if(State.Expenses.All(x=>x.Id!=$"mandatory-{fixture.Id}-{work.AfterHeat}"))
                Expense($"mandatory-{fixture.Id}-{work.AfterHeat}-{work.Work}",$"Obowiązkowa konserwacja po {work.AfterHeat}. biegu: {(work.Work==TrackWork.Level?"równanie":"polewanie")} całego toru / szacunek",TrackState.Cost(work.Work));
    }
    public TrackState HomeTrackState()
    {
        var track=State.HomeTrack is {} saved?TrackState.Restore(saved):ClubVenues.Track(Player.Id,State.Seed);
        string key=State.Fixtures.FirstOrDefault(f=>f.HomeId==Player.Id&&State.Matches.All(m=>m.FixtureId!=f.Id))?.Id??"preseason";
        if(State.ActiveFixtureId is null)
        {
            State.PrematchMoisture=Math.Clamp(State.PrematchMoisture,.18,TrackState.MaxPrematchMoisture);
            if(State.HomePreparedFor!=key){track.ResetMeetingMoisture(State.PrematchMoisture);State.HomePreparedFor=key;}
            else track.LimitPrematchMoisture(false);
            State.HomeTrack=track.Snapshot();
        }
        return track;
    }
    public void SetPrematchMoisture(double target,MatchSession? match=null)
    {
        if(!double.IsFinite(target)||target is <.18 or >TrackState.MaxPrematchMoisture)throw new InvalidOperationException("Wybierz przygotowanie w zakresie 18–50%.");
        if(State.ActiveFixtureId is {} id)
        {
            var f=State.Fixtures.Single(x=>x.Id==id);
            if(match is null||f.HomeId!=Player.Id||match.Results.Count>0||match.Race is not null)throw new InvalidOperationException("Przygotowanie tylko na swoim stadionie, przed pierwszym startem.");
            match.Track.ResetMeetingMoisture(target);State.HomeTrack=match.Track.Snapshot();State.HomePreparedFor=f.Id;
            foreach(var lineup in new[]{match.Home,match.Away})
            {var adjusted=TrackLineup(lineup,f.HomeId,match.Track);Array.Copy(adjusted.Entries,lineup.Entries,lineup.Entries.Length);}
        }
        else
        {var track=HomeTrackState();track.ResetMeetingMoisture(target);State.HomeTrack=track.Snapshot();}
        State.PrematchMoisture=target;
    }
    public void PrepareBetweenMatches(TrackWork work,TrackZone zone)
    {
        if(State.ActiveFixtureId is not null)throw new InvalidOperationException("Mecz jest w toku. Te prace wykonuj między spotkaniami.");
        decimal cost=work==TrackWork.Train?TeamTrainingCost:TrackState.Cost(work,zone);if(Cash<cost)throw new InvalidOperationException("Brak gotówki na prace.");
        if(work==TrackWork.Train)CheckTeamTraining();
        var track=HomeTrackState();track.Prepare(work,zone);track.LimitPrematchMoisture();State.HomeTrack=track.Snapshot();
        if(work==TrackWork.Train)
        {DevelopTeam();foreach(var gain in State.TrainingSessions[^1].Gains)LearnTrack(gain.RiderId,Player.Id,track,8);}
        foreach(var rider in Squad(Player.Id))State.HomeFamiliarity[rider.Rider.Id]=TrackKnowledge(rider.Rider.Id,Player.Id,track);
        State.HomeTraining=State.HomeFamiliarity.Values.DefaultIfEmpty(0).Average();
        Expense("track-"+Guid.NewGuid().ToString("N"),"Między meczami: "+work+" / "+zone,cost);
    }
    void SettlePlayerHeats(CareerFixture fixture,MatchSession match)
    {
        bool home=fixture.HomeId==State.PlayerClubId;var lineup=home?match.Home:match.Away;
        foreach(var result in match.Results)
        {
            var finished=result.Finishes.Where(x=>x.Status=="finished").OrderBy(x=>x.Place).ToArray();
            foreach(var f in result.Finishes.Where(x=>(x.Number>=9)==home))
            {
                int index=Array.IndexOf(finished,f);int bonus=index>0&&f.Points>0&&(finished[index-1].Number>=9)==home?1:0;
                var q=Contract(f.RiderId).Quote;
                Expense($"pts-{fixture.Id}-{result.Number}-{f.Number}",$"{fixture.Round}. kolejka / bieg {result.Number}: {lineup.At(f.Number).Name} {f.Points}+{bonus}",q.PerStart+(f.Points+bonus)*q.PerPoint);
            }
        }
    }
    public void FinishPlayerMatch(MatchSession match)
    {
        if(!match.Finished)throw new InvalidOperationException("Rozegraj wszystkie 15 biegów.");
        var fixture=State.Fixtures.Single(x=>x.Id==State.ActiveFixtureId);Checkpoint(match);Record(fixture,match);
        bool home=fixture.HomeId==State.PlayerClubId;
        if(home)
        {
            State.HomeTrack=match.Snapshot().Track;
            SettleHomeRevenue(fixture,match);
            Expense("stadium-"+fixture.Id,"Stadion, media, ochrona i medycy / szacunek",48_000);
            Expense("trackcrew-"+fixture.Id,"Obsługa toru i sędziowanie / szacunek",12_000);
        }
        else Expense("travel-"+fixture.Id,"Transport i pobyt drużyny / szacunek",18_000);
        State.ActiveFixtureId=null;State.ActiveMatch=null;State.PlayerReplacementRiderId=null;
        if(home){State.HomePreparedFor=null;State.PrematchMoisture=.42;}
    }
    void Record(CareerFixture fixture,MatchSession match)
    {
        if(State.Matches.Any(x=>x.FixtureId==fixture.Id))return;
        State.Matches.Add(new(fixture.Id,match.Home,match.Away,match.Results.ToArray(),match.Changes.ToArray(),match.Seed,match.Snapshot().Nominated,match.SimulationVersion,match.Replacements.ToArray()));
        SettleInjuries(fixture,match);
    }
    public void CompleteRound(Action<int,int>? progress=null)
    {
        EnsurePostseasonSchedule();
        if(!State.Started||SeasonFinished)throw new InvalidOperationException("Nie ma kolejnej rundy tego sezonu.");
        int round=State.CompletedRound+1;
        if(State.ActiveFixtureId is not null||State.Fixtures.Any(x=>x.Round==round&&(x.HomeId==State.PlayerClubId||x.AwayId==State.PlayerClubId)&&State.Matches.All(m=>m.FixtureId!=x.Id)))
            throw new InvalidOperationException("Najpierw zakończ swój mecz.");
        var pending=State.Fixtures.Where(x=>x.Round==round&&State.Matches.All(m=>m.FixtureId!=x.Id)).ToArray();int done=0;
        foreach(var f in pending)
        {
            EnsureAiCoverage(Club(f.HomeId));EnsureAiCoverage(Club(f.AwayId));
            var m=CreateMatch(f);while(!m.Finished){m.SkipHeat();SettleEquipment(f,m);SettleTrackVisits(f,m);ApplyHostMaintenance(f,m);}Record(f,m);progress?.Invoke(++done,pending.Length);
        }
        State.CompletedRound=round;
        LateFirstLeagueSignings();
        State.Incomes.Add(new("sponsor-"+round,"Transza sponsora zależna od wyników / szacunek",RevenueForecast().RoundSponsor));
        foreach(var e in State.Expenses.Where(x=>x.Cost>x.Paid).ToArray())
        {
            decimal installment=e.Id.StartsWith("sign-")?e.Cost/4:e.Id=="staff-season"?105_000:e.Cost-e.Paid;
            if(e.Id.StartsWith("sign-")&&round is not (1 or 5 or 9)&&round<=9)continue;
            if(e.Id=="staff-season"&&round is not (4 or 8 or 12))continue;
            decimal amount=Math.Min(Math.Min(installment,e.Cost-e.Paid),Math.Max(0,Cash));if(amount>0)Pay(e.Id,amount);
        }
        if(round==RegularRounds)MakePlayoffs();
        if(round==RegularRounds+2)MakeFinals();
        if(SeasonFinished)SettleSeasonLoans();
        PrepareAiContenders();
    }
    void EnsureAiCoverage(CareerClub club)
    {
        if(club.Id==State.PlayerClubId)return;
        try{_=LineupFor(club.Id,true);return;}catch(InvalidOperationException){}
        // Injury replacement rule of this game scenario, separately announced rather than claimed as official.
        var candidates=Squad(club.Id).Select(x=>x.Rider).Where(x=>!IsInjured(x.Id)).Concat(FreeAgents.Where(x=>!IsInjured(x.Rider.Id)).Select(x=>x.Rider));
        Rider[] seven;
        try{seven=SelectSeven(candidates,club);}
        catch(InvalidOperationException)
        {
            // Small foreign academies can run out of domestic juniors; keep the prototype season playable.
            for(int i=0;i<4;i++){var r=AcademyRider(club,State.Riders.Count(x=>x.AcademyClubId==club.Id));SignAi(club,r);}
            State.Notices.Add("Uzupełnienie szkółki AI fikcyjnymi juniorami po urazach: "+club.Name+" (reguła gry).");
            seven=SelectSeven(Squad(club.Id).Select(x=>x.Rider).Where(x=>!IsInjured(x.Id)).Concat(FreeAgents.Where(x=>!IsInjured(x.Rider.Id)).Select(x=>x.Rider)),club);
        }
        foreach(var rider in seven.Where(x=>State.Contracts.All(c=>c.RiderId!=x.Id)))
        {SignAi(club,rider);State.News.Add(new(State.CompletedRound,rider.Id,club.Id,false));State.Notices.Add("Awaryjny kontrakt AI z powodu braków zdrowotnych: "+rider.Name+" → "+club.Name+" (reguła gry).");}
    }
    public Standing[] Table(League league)
    {
        var fixtures=State.Fixtures.Where(x=>x.League==league&&x.Stage=="Liga").ToArray();
        var results=fixtures.Select(f=>(F:f,M:State.Matches.FirstOrDefault(m=>m.FixtureId==f.Id))).Where(x=>x.M is not null).ToArray();
        var rows=new List<Standing>();
        foreach(var club in State.Clubs.Where(x=>x.League==league))
        {
            int wins=0,draws=0,losses=0,bonus=0,scored=0,against=0;
            foreach(var (f,m) in results.Where(x=>x.F.HomeId==club.Id||x.F.AwayId==club.Id))
            {
                int a=m!.Heats.Sum(x=>f.HomeId==club.Id?x.Home:x.Away),b=m.Heats.Sum(x=>f.HomeId==club.Id?x.Away:x.Home);
                scored+=a;against+=b;if(a>b)wins++;else if(a==b)draws++;else losses++;
            }
            foreach(var opponent in State.Clubs.Where(x=>x.League==league&&x.Id!=club.Id))
            {
                var pair=results.Where(x=>(x.F.HomeId==club.Id&&x.F.AwayId==opponent.Id)||(x.F.AwayId==club.Id&&x.F.HomeId==opponent.Id)).ToArray();
                if(pair.Length==2&&pair.Sum(x=>x.M!.Heats.Sum(h=>x.F.HomeId==club.Id?h.Home-h.Away:h.Away-h.Home))>0)bonus++;
            }
            rows.Add(new(club.Id,wins+draws+losses,wins,draws,losses,bonus,wins*2+draws+bonus,scored,against));
        }
        // Mini table between tied teams, then overall points difference and scored points.
        int Mini(Standing row,bool difference)
        {
            var tied=rows.Where(x=>x.Points==row.Points).Select(x=>x.ClubId).ToHashSet();
            return results.Where(x=>(x.F.HomeId==row.ClubId&&tied.Contains(x.F.AwayId))||(x.F.AwayId==row.ClubId&&tied.Contains(x.F.HomeId))).Sum(x=>
            {int d=x.M!.Heats.Sum(h=>x.F.HomeId==row.ClubId?h.Home-h.Away:h.Away-h.Home);return difference?d:d>0?2:d==0?1:0;});
        }
        return rows.OrderByDescending(x=>x.Points).ThenByDescending(x=>Mini(x,false)).ThenByDescending(x=>Mini(x,true)).ThenByDescending(x=>x.For-x.Against).ThenByDescending(x=>x.For).ThenBy(x=>x.ClubId).ToArray();
    }
    void AddTie(League league,int round,string a,string b,string stage,string tie)
    {
        if(State.Fixtures.Any(f=>f.TieId==tie))return;
        var order=Table(league);if(Array.FindIndex(order,x=>x.ClubId==a)>Array.FindIndex(order,x=>x.ClubId==b))(a,b)=(b,a);
        State.Fixtures.Add(new(tie+"-1",round,league,b,a,stage,tie));State.Fixtures.Add(new(tie+"-2",round+1,league,a,b,stage,tie));
    }
    void MakePlayoffs()
    {
        bool added=false;
        foreach(var l in Enum.GetValues<League>())
        {var t=Table(l);if(t.Length<6||State.Fixtures.Any(f=>f.League==l&&f.Stage=="Liga"&&State.Matches.All(m=>m.FixtureId!=f.Id))||State.Fixtures.Any(f=>f.TieId==l+"-semi1"))continue;AddTie(l,RegularRounds+1,t[0].ClubId,t[3].ClubId,"Półfinał",l+"-semi1");AddTie(l,RegularRounds+1,t[1].ClubId,t[2].ClubId,"Półfinał",l+"-semi2");added=true;}
        if(added)State.Notices.Add("Play-off: 1–4 i 2–3 po ostatniej kolejce, niżej sklasyfikowany klub rozpoczyna u siebie; półfinały i finał w dwumeczu. PGEE/M2E zachowują uproszczony wariant gry bez play-down i baraży.");
    }
    string Winner(string tie)
    {
        var fixture=State.Fixtures.FirstOrDefault(f=>f.TieId==tie)??throw new InvalidOperationException("Dwumecz nie został zaplanowany.");
        return PlayoffPairs(fixture.League).Single(p=>p.Id==tie).WinnerId??throw new InvalidOperationException("Najpierw rozegraj oba mecze dwumeczu.");
    }
    void MakeFinals()
    {foreach(var l in Enum.GetValues<League>()){var semis=PlayoffPairs(l).Where(p=>p.Stage=="Półfinał").ToArray();if(semis.Length==2&&semis.All(p=>p.WinnerId is not null))AddTie(l,RegularRounds+3,semis[0].WinnerId!,semis[1].WinnerId!,"Finał",l+"-final");}}
    public string Champion(League league)=>PlayoffPairs(league).FirstOrDefault(p=>p.Stage=="Finał")?.WinnerId is {} id?Club(id).Name:"—";
    public RiderSeasonStats Stats(string id,League? league=null,bool regularOnly=false)
    {
        int matches=0,starts=0,points=0,bonus=0,wins=0,hp=0,hs=0,ap=0,ass=0,manual=0;var last=new List<string>();
        var fixtures=State.Fixtures.ToDictionary(f=>f.Id);
        foreach(var m in State.Matches.Where(m=>fixtures.TryGetValue(m.FixtureId,out var f)&&(!league.HasValue||f.League==league)&&(!regularOnly||f.Stage=="Liga")).OrderBy(m=>fixtures[m.FixtureId].Round))
        {
            int mp=0,mb=0,ms=0;
            foreach(var h in m.Heats)
            {
                var finish=h.Finishes.SingleOrDefault(x=>x.RiderId==id&&x.Status!="medical_withdrawal");if(finish is null)continue;
                bool home=finish.Number>=9;var ordered=h.Finishes.Where(x=>x.Status=="finished").OrderBy(x=>x.Place).ToArray();int i=Array.IndexOf(ordered,finish);
                int b=i>0&&finish.Points>0&&(ordered[i-1].Number>=9)==home?1:0;
                starts++;ms++;points+=finish.Points;mp+=finish.Points;bonus+=b;mb+=b;if(finish.Points==3)wins++;if(finish.ManualSeconds>0)manual++;
                if(home){hp+=finish.Points+b;hs++;}else{ap+=finish.Points+b;ass++;}
            }
            if(ms>0){matches++;last.Add($"{mp}+{mb}");}
        }
        return new(id,matches,starts,points,bonus,wins,starts>0?(points+bonus)/(double)starts:0,hs>0?hp/(double)hs:0,ass>0?ap/(double)ass:0,string.Join(" · ",last.TakeLast(5)),hs,ass,manual);
    }
}
