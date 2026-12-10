using Speedway.Core;
using System.Text.Json;
namespace Speedway.Checks;
public static class ManagerChecks
{
    public static void Run(string root,Action<string,Action> check,Action<bool,string> assert)
    {
        var world=World.Load(Path.Combine(root,"data/world.json"));var registry=RosterRegistry.Load(Path.Combine(root,"data/rosters-2026.json"));Career? c=null;
        check("Wspólna pula: tylko PGEE zamknięta, M2E wybiera przed KLŻ",()=>
        {
            c=Career.Create(world,registry,"Testowe Wilki","5421a0","ffd247",5_000_000);
            assert(c.State.Riders.Count(x=>!x.Rider.Generated)==326,"Brak pełnej puli 500cc i uzupełnienia 2026");assert(c.State.Clubs.Count==24,"Brak klubów");
            assert(world.Observations.Where(x=>x.Season==2026).All(x=>c.State.Riders.Any(r=>r.Rider.Id==x.RiderId)),"Brak zawodnika z dosłanych tabel 2026");
            foreach(var club in c.State.Clubs.Where(x=>x.League!=League.Klz))assert(Rules2026.Validate(c.LineupFor(club.Id,true)).Count==0,club.Name);
            assert(c.State.RosterAllocation=="shared-pool-v1"&&c.State.Clubs.Where(x=>x.League==League.Klz&&x.Id!="player").All(x=>!c.Squad(x.Id).Any()),"KLŻ dostała gotowe historyczne kadry");
            assert(c.State.Contracts.Select(x=>x.RiderId).Distinct().Count()==c.State.Contracts.Count,"Podwójny właściciel");assert(c.FreeAgents.Count()>=100,"Za mała lista transferowa");
            assert(c.Contract("artiom-laguta").ClubId=="sparta-wroclaw","Łaguta opuścił Spartę");assert(!c.FreeAgents.Any(x=>x.Rider.Id=="artiom-laguta"),"Łaguta na liście transferowej");assert(world.Riders.All(x=>x.Nationality is null),"Scenariusz zmienił historyczne tożsamości");
            assert(c.Squad("player").Count(x=>x.AcademyClubId=="player")==2,"Brak własnych juniorów");
            var locked=registry.Projection2027!.Clubs.SelectMany(x=>x.Primary.Concat(x.Reserves)).ToHashSet();
            assert(c.State.Contracts.Where(x=>c.Club(x.ClubId).League==League.Pgee).Select(x=>x.RiderId).ToHashSet().SetEquals(locked),"PGEE wykluczyła dodatkowych zawodników spoza przyjętych kadr");
            foreach(var p in c.Squad("player")){var q=c.Contract(p.Rider.Id).Quote;assert(q.PerStart==500&&q.PerPoint==0&&q.Signing==0,"Zły kontrakt wychowanka");}
        });
        if(c is null)return;
        check("Prognoza 2027: dokładne siódemki, awans Bydgoszczy i legalność juniorów",()=>
        {
            var projection=registry.Projection2027??throw new Exception("Brak prognozy");
            assert(c.State.RosterScenario==projection.Id&&projection.Clubs.Length==8,"Nieaktywny scenariusz 2027");
            foreach(var club in projection.Clubs)
            {var lineup=c.LineupFor(club.ClubId,true);assert(lineup.Entries.Take(7).Select(x=>x.Rider.Id).SequenceEqual(club.Primary),"Nieprawidłowy podstawowy skład "+club.ClubId);assert(Rules2026.Validate(lineup).Count==0,"Niedozwolony skład "+club.ClubId);}
            assert(c.Club("polonia-bydgoszcz").League==League.Pgee&&c.Club("wlokniarz-czestochowa").League==League.M2e,"Obsada lig");
            assert(Enum.GetValues<League>().All(l=>c.State.Clubs.Count(x=>x.League==l)==8),"Zaburzona liczba klubów");
            assert(c.Contract("mathias-pollestad").ClubId=="ks-torun"&&c.Contract("fredrik-lindgren").ClubId=="gkm-grudziadz","Niewykonane prognozowane transfery");
            assert(c.Contract("max-fricke").ClubId=="polonia-bydgoszcz"&&c.Contract("ryan-douglas").ClubId=="polonia-bydgoszcz","Brak liderów Bydgoszczy");
            assert(c.Contract("kacper-mania").ClubId=="unia-leszno"&&c.Contract("janusz-kolodziej").ClubId=="unia-leszno","Nieprawidłowy wariant Unii");
            assert(c.Contract("mikkel-andersen").ClubId=="sparta-wroclaw"&&!c.FreeAgents.Any(x=>x.Rider.Id=="mikkel-andersen"),"Zgubiony rezerwowy Andersena");
            assert(c.Profile("mateusz-cierniak").Rider.Age(2027)==25&&c.LineupFor("motor-lublin",false).Entries.Take(5).Any(x=>x.Rider.Id=="sven-cerjak"),"Błędny U24 Motoru");
            assert(c.Profile("pawel-sitek").AcademyClubId=="ostrovia"&&!c.Contract("pawel-sitek").Quote.Amateur,"Transferowany junior dostał kontrakt wychowanka Sparty");
            assert(projection.SourceDate=="2026-08-02"&&projection.SourceSha256.Length==64&&projection.SourceKind=="user_supplied_secondary_projection","Brak pochodzenia i statusu prognozy");
        });
        check("Zapis zachowuje scenariusz i nie przerabia poprzedniej kariery 2026",()=>
        {
            string path=Path.Combine(root,"work/check-projection.json");CareerFiles.Save(c.State,path);var restored=new Career(CareerFiles.Load(path));
            assert(restored.State.RosterScenario==c.State.RosterScenario&&restored.State.RosterProjection?.SourceSha256==registry.Projection2027?.SourceSha256,"Zgubione pochodzenie");
            assert(restored.LineupFor("sparta-wroclaw",false).Entries.Take(7).Select(x=>x.Rider.Id).SequenceEqual(registry.Projection2027!.Clubs.Single(x=>x.ClubId=="sparta-wroclaw").Primary),"Zgubiona siódemka po wczytaniu");
            var legacy=Career.Create(world,registry with {Projection2027=null},"Starszy klub","5421a0","ffd247",5_000_000);CareerFiles.Save(legacy.State,path);var old=CareerFiles.Load(path);
            assert(old.RosterScenario=="2026-baseline"&&old.RosterProjection is null&&old.Clubs.Single(x=>x.Id=="polonia-bydgoszcz").League==League.M2e,"Przepisano istniejącą karierę");
        });
        check("Zakup uruchamia jeden zakup AI, zachowuje raty i buduje legalny skład",()=>
        {
            for(int i=0;i<8;i++)
            {
                string? id=c.SuggestedPurchase();if(id is null)break;int before=c.FreeAgents.Count(),news=c.State.News.Count;var q=c.Quote(id);decimal cash=c.Cash,liability=c.Liabilities;
                c.Buy(id);assert(c.FreeAgents.Count()==before-2,"Nie zniknęło dwóch zawodników");assert(c.State.News.Count==news+2,"Brak ruchu konkurencji");
                assert(c.Cash==cash-q.Signing/4&&c.Liabilities==liability+q.Signing*3/4,"Błędne raty / gotówka / zobowiązania");assert(c.Club(c.State.News[^1].ClubId).League!=League.Pgee,"Ekstraliga uczestniczy w drafcie");
            }
            assert(Rules2026.Validate(c.LineupFor("player",true)).Count==0,"Brak legalnej siódemki");
            var reserve=c.FreeAgents.Where(x=>x.Rider.Age(2027)<=21&&x.Rider.IsDomestic("POL")).OrderByDescending(x=>x.Rider.Ability).First();c.Buy(reserve.Rider.Id);
            c.StartSeason();assert(c.State.Fixtures.Count==168,"Nieprawidłowy terminarz trzech lig");assert(!c.WindowOpen,"Okno otwarte przed kolejką 1");
            foreach(var club in c.State.Clubs)assert(Rules2026.Validate(c.LineupFor(club.Id,true)).Count==0,"Niepełny draft: "+club.Name);
            assert(c.State.Contracts.Select(x=>x.RiderId).Distinct().Count()==c.State.Contracts.Count,"Podwójny właściciel po drafcie");
            double Mean(League l)=>c.State.Clubs.Where(x=>x.League==l).Average(x=>c.LineupFor(x.Id,true).Entries.Take(5).Average(e=>e.Rider.Ability));
            assert(Mean(League.M2e)>Mean(League.Klz),"M2E nie dostała mocniejszej kadry niż KLŻ");
            Console.WriteLine($"DRAFT M2E {Mean(League.M2e):0.0} KLZ {Mean(League.Klz):0.0} PLAYER {c.LineupFor("player",true).Entries.Take(5).Average(x=>x.Rider.Ability):0.0}");
        });
        check("Terminarz: każdy rywal dwa razy, po siedem meczów u siebie",()=>
        {
            foreach(var club in c.State.Clubs)
            {var f=c.State.Fixtures.Where(x=>x.HomeId==club.Id||x.AwayId==club.Id).ToArray();assert(f.Length==14&&f.Count(x=>x.HomeId==club.Id)==7,"Dom/wyjazd "+club.Name);assert(f.GroupBy(x=>x.Round).All(g=>g.Count()==1),"Podwójny mecz");}
        });
        check("Wczytanie między biegami odtwarza wynik i nie dubluje punktowego",()=>
        {
            var match=c.BeginMatch();match.SkipHeat();c.Checkpoint(match);decimal costs=c.Costs;c.Checkpoint(match);assert(c.Costs==costs,"Podwójne punktowe");
            string path=Path.Combine(root,"work/check-career.json");CareerFiles.Save(c.State,path);var resumed=new Career(CareerFiles.Load(path));var second=resumed.BeginMatch();match.SkipHeat();second.SkipHeat();
            assert(JsonSerializer.Serialize(match.Results,World.Json)==JsonSerializer.Serialize(second.Results,World.Json),"Inny wynik po wczytaniu");assert(match.Track.AverageMoisture==second.Track.AverageMoisture,"Utrata stanu toru");
            c.Checkpoint(match);while(!match.Finished){match.SkipHeat();c.Checkpoint(match);}c.FinishPlayerMatch(match);
            var stats=c.Squad("player").Select(x=>c.Stats(x.Rider.Id)).ToArray();var f=c.State.Fixtures.Single(x=>x.Id==c.State.Matches[0].FixtureId);bool home=f.HomeId=="player";
            assert(stats.Sum(x=>x.Points)==match.Results.Sum(x=>home?x.Home:x.Away),"Statystyki różnią się od wyniku");assert(stats.Sum(x=>x.Starts)==match.Results.Sum(x=>x.Finishes.Count(f=>(f.Number>=9)==home&&f.Status!="medical_withdrawal")),"Starty różnią się od programu");
        });
        check("Zmiany: zwykła rezerwa, zakaz podwójnego startu i przedwczesnej RT",()=>
        {
            var teams=DemoTeams.Create();var m=new MatchSession(teams.Home,teams.Away);m.Substitute(9,16,ReserveKind.Ordinary);assert(m.Preview(1).Any(x=>x.OriginalNumber==9&&x.Number==16),"Brak zmiany");
            bool rejected=false;try{m.Substitute(11,16,ReserveKind.Ordinary);}catch(InvalidOperationException){rejected=true;}assert(rejected,"Podwójny start");m.SkipHeat();m.Substitute(14,16,ReserveKind.Ordinary);m.SkipHeat();assert(m.Results[1].Finishes.Any(x=>x.Number==16),"Junior rezerwowy nie pojechał");
            rejected=false;try{new MatchSession(teams.Home,teams.Away).Substitute(9,12,ReserveKind.Tactical);}catch(InvalidOperationException){rejected=true;}assert(rejected,"RT przed III biegiem");
        });
        check("Okna po 3/6/9 i rozliczenie trzech pełnych kolejek",()=>
        {
            for(int round=1;round<=3;round++)
            {
                if(round>1){var m=c.BeginMatch();while(!m.Finished){m.SkipHeat();c.Checkpoint(m);}c.FinishPlayerMatch(m);}c.CompleteRound();assert(c.State.CompletedRound==round,"Błędna runda");assert(c.WindowOpen==(round==3),"Błędne okno");
            }
            assert(c.State.Matches.Count==36,"Brak innych lig");assert(c.Table(League.Klz).All(x=>x.Matches==3),"Brak meczów w tabeli");assert(c.State.Incomes.Count>=3,"Brak przychodów");
            int heats=c.State.Matches.Sum(x=>x.Heats.Length),incidents=c.State.Matches.Sum(x=>x.Heats.Sum(h=>h.Incidents?.Length??0));
            Console.WriteLine($"INCIDENTS {incidents}/{heats}");assert(incidents<heats*.08,"Wypadki zabijają normalną rywalizację");
            var id=c.FreeAgents.First(x=>x.Rider.Age(2027)<=21).Rider.Id;int before=c.State.Contracts.Count;c.Buy(id);assert(c.State.Contracts.Count==before+2,"Brak transferu w oknie");
            var copy=new Career(JsonSerializer.Deserialize<CareerState>(JsonSerializer.Serialize(c.State,World.Json),World.Json)!);foreach(int round in Enumerable.Range(0,14)){copy.State.CompletedRound=round;assert(copy.WindowOpen==(round is 3 or 6 or 9),"Okno poza 3/6/9");}
        });
        check("Wychowanek kosztuje za start, transferowany junior za podpis i punkty",()=>
        {
            var match=c.State.Matches.First(x=>c.State.Fixtures.Any(f=>f.Id==x.FixtureId&&(f.HomeId=="player"||f.AwayId=="player")));
            var home=c.State.Fixtures.Single(x=>x.Id==match.FixtureId).HomeId=="player";
            foreach(var f in match.Heats.SelectMany(h=>h.Finishes.Select(f=>(H:h,F:f))).Where(x=>(x.F.Number>=9)==home))
            {
                var q=c.Contract(f.F.RiderId).Quote;
                if(q.PerStart==500)assert(c.State.Expenses.Single(e=>e.Id==$"pts-{match.FixtureId}-{f.H.Number}-{f.F.Number}").Cost==500,"Wychowanek rozliczony za punkty");
            }
            var transfer=c.FreeAgents.First(x=>x.Rider.Age(2027)<=21);var quote=c.Quote(transfer.Rider.Id);assert(quote.Signing>0&&quote.PerPoint>0&&quote.PerStart==0,"Tani junior z zewnątrz");
        });
        check("Prace torowe: między meczami i wyłącznie po 4/7/10/13",()=>
        {
            var copy=new Career(JsonSerializer.Deserialize<CareerState>(JsonSerializer.Serialize(c.State,World.Json),World.Json)!);
            copy.PrepareBetweenMatches(TrackWork.Harrow,TrackZone.Outside);copy.PrepareBetweenMatches(TrackWork.Compact,TrackZone.Middle);copy.PrepareBetweenMatches(TrackWork.Material,TrackZone.Inside);
            // Isolate the work scheduler from race physics; a checkpoint represents four completed heats.
            var fixture=copy.State.Fixtures.First(x=>x.HomeId=="player");copy.State.ActiveFixtureId=fixture.Id;
            var m=new MatchSession(copy.LineupFor("player",true),copy.LineupFor(fixture.AwayId,false));
            bool rejected=false;try{copy.PrepareDuringMatch(m,TrackWork.Water,TrackZone.All);}catch(InvalidOperationException){rejected=true;}assert(rejected,"Polewanie przed pierwszym biegiem w panelu meczu");
            rejected=false;try{copy.PrepareBetweenMatches(TrackWork.Harrow,TrackZone.All);}catch(InvalidOperationException){rejected=true;}assert(rejected,"Bronowanie w trakcie meczu");
            for(int i=1;i<=4;i++)m.Results.Add(new(i,3,3,[]));
            copy.PrepareDuringMatch(m,TrackWork.Water,TrackZone.Outside);copy.PrepareDuringMatch(m,TrackWork.Level,TrackZone.All);
            rejected=false;try{copy.PrepareDuringMatch(m,TrackWork.Material,TrackZone.All);}catch(InvalidOperationException){rejected=true;}assert(rejected,"Dosypka w przerwie meczu");
            m.Results.Add(new(5,3,3,[]));rejected=false;try{copy.PrepareDuringMatch(m,TrackWork.Level,TrackZone.All);}catch(InvalidOperationException){rejected=true;}assert(rejected,"Równanie po piątym biegu");
        });
        check("Pełny terminarz do finału, bonusy i zamknięcie sezonu",()=>
        {
            var copy=new Career(JsonSerializer.Deserialize<CareerState>(JsonSerializer.Serialize(c.State,World.Json),World.Json)!);
            copy.State.Matches.Clear();copy.State.CompletedRound=0;copy.State.ActiveMatch=null;copy.State.ActiveFixtureId=null;copy.State.InjuredUntilRound.Clear();copy.State.RiderInjuries.Clear();
            copy.State.Fixtures=Career.CreateFixtures(copy.State.Clubs);
            for(int round=1;round<=18;round++)
            {
                foreach(var fixture in copy.State.Fixtures.Where(x=>x.Round==round).ToArray())
                {
                    var lineupHome=copy.LineupFor(fixture.HomeId,true);var lineupAway=copy.LineupFor(fixture.AwayId,false);
                    var heats=Enumerable.Range(1,15).Select(i=>new HeatResult(i,4,2,[])).ToArray();
                    copy.State.Matches.Add(new(fixture.Id,lineupHome,lineupAway,heats,[],2027,null));
                }
                copy.CompleteRound();assert(copy.State.CompletedRound==round,"Nie można zakończyć rundy "+round);
                if(round==14){assert(copy.Table(League.Klz).All(x=>x.Matches==14),"Niepełna runda zasadnicza");assert(copy.Table(League.Klz).All(x=>x.Bonus==0),"Bonus za remis w dwumeczu");assert(copy.State.Fixtures.Count(x=>x.Stage=="Półfinał")==12,"Brak półfinałów");}
                if(round==16)assert(copy.State.Fixtures.Count(x=>x.Stage=="Finał")==6,"Brak finałów");
            }
            assert(copy.SeasonFinished&&copy.Champion(League.Klz)!="—","Nie rozstrzygnięto sezonu");
        });
        DevelopmentChecks.Run(c,root,check,assert);
    }
}
