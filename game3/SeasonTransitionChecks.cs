using Godot;
using Speedway.Core;
namespace Speedway.Game;

public partial class Main
{
    // Load an independent career and finish outstanding fixtures with synthetic results to exercise the boundary.
    void CheckSeasonTransition(string file)
    {
        var saved=CareerFiles.Load(file);
        if(saved.Year==2028)
        {
            decimal before=saved.OpeningCash+saved.Loans.Sum(l=>l.Principal-l.Paid)+saved.Incomes.Sum(i=>i.Amount)-saved.Expenses.Sum(e=>e.Paid);
            bool alreadyPaid=saved.Incomes.Any(i=>i.Id=="cardhorizon-2028");
            var migrated=new Career(saved);
            if(!migrated.Player.Name.StartsWith("CardHorizon ") ||
               migrated.Cash!=before+(alreadyPaid?0:1_200_000) ||
               (!saved.Matches.Any() && saved.RiderInjuries.Count!=0))
                throw new Exception("Migracja kariery Krzyżaków 2028");
            decimal after=migrated.Cash;
            var restored=new Career(saved);
            if(restored.Cash!=after || saved.Incomes.Count(i=>i.Id=="cardhorizon-2028")!=1)
                throw new Exception("Powtórna wypłata sponsora");
            GD.Print("CARDHORIZON_SAVE_OK "+restored.Player.Name+" balance="+after);
            return;
        }
        var old=new Career(saved);
        for(int i=0;i<22&&!old.SeasonFinished;i++)
        {
            old.EnsurePostseasonSchedule();
            foreach(var f in old.State.Fixtures.Where(f=>f.Round==old.State.CompletedRound+1 && old.State.Matches.All(m=>m.FixtureId!=f.Id))){
                var sample=old.State.Matches.First();
                old.State.Matches.Add(sample with {FixtureId=f.Id,Heats=[new(1,4,2,[])]});
            }
            old.State.CompletedRound++;
        }
        var c=old.Open2028Market();
        if(c.State.RiderInjuries.Count!=0)throw new Exception("Kontuzje po przerwie zimowej");
        if(c.State.Clubs.Where(t=>t.League==League.M2e).Any(t=>c.Squad(t.Id).Count()!=3) || c.LoanBalance!=old.LoanBalance)
            throw new Exception("Retencja lub saldo pożyczek");
        var temp=System.IO.Path.Combine(System.IO.Path.GetTempPath(),Guid.NewGuid()+".json");
        try{CareerFiles.Save(c.State,temp);c=new Career(CareerFiles.Load(temp));}finally{System.IO.File.Delete(temp);}
        c.BorrowForSeason(3_000_000);
        for(int i=0;i<9 && c.SuggestedPurchase() is {} id;i++)c.Buy(id);
        c.StartSeason();
        if(c.State.EliteMarketDepartures.Count(id=>c.Club(c.Contract(id).ClubId).League==League.M2e)<7)
            throw new Exception("Wymiana między ligami");
        foreach(var club in c.State.Clubs)_=c.LineupFor(club.Id,true);
        var match=c.BeginMatch();match.StartHeat();var race=match.Race!;
        var rider=race.Bikes.First();
        race.Step(rider.Starter.Rider.Id,new(1,0,true));
        if(!race.NeedsRestart||!rider.Excluded)throw new Exception("Taśma");
        match.RestartHeat();rider=race.Bikes.First(b=>!b.Excluded);
        while(race.SequenceTime<race.TapeReleaseAt+.5){race.Step(rider.Starter.Rider.Id,new(1,0));if(race.NeedsRestart)match.RestartHeat();}
        if(rider.Distance!=0)throw new Exception("Start na sam gaz");
        for(int i=0;i<60;i++)race.Step(rider.Starter.Rider.Id,new(1,0,i==0));
        if(rider.Distance<=0)throw new Exception("Sprzęgło");
        var arenaView=new TrackView{Session=match,HomeKit=ClubVenues.Kit(c.Player)};
        AddChild(arenaView);
        if(arenaView.TerrainTriangles<=0||arenaView.AirModules<=0)throw new Exception("Arena I ligi");
        arenaView.QueueFree();
        bool aiEarly=false;
        for(uint seed=1;seed<=250&&!aiEarly;seed++){
            var aiRace=new RaceSimulation(new(),race.Bikes.Select(b=>b.Starter).ToArray(),seed){ClutchStart=true};
            while(aiRace.StartPhase!=StartPhase.Racing&&!aiRace.NeedsRestart)aiRace.Step();
            aiEarly=aiRace.NeedsRestart&&aiRace.Bikes.Any(b=>b.Excluded);
        }
        if(!aiEarly)throw new Exception("Brak falstartów AI");
        GD.Print("SEASON_2028_OK squads, debt, save/load, transfer market, fixtures, tape, clutch");
    }
}
