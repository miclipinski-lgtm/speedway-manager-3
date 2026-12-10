using Speedway.Core;
using System.Text.Json;

namespace Speedway.Checks;

public static class DevelopmentChecks
{
    public static void Run(Career source,string root,Action<string,Action> check,Action<bool,string> assert)
    {
        Career Copy(){var c=new Career(JsonSerializer.Deserialize<CareerState>(JsonSerializer.Serialize(source.State,World.Json),World.Json)!);c.State.InjuredUntilRound.Clear();c.State.RiderInjuries.Clear();return c;}
        bool Rejected(Action action){try{action();return false;}catch(InvalidOperationException){return true;}}
        check("Płatny rozwój, limity sesji, brak zmiany statystyk historycznych",()=>
        {
            var c=Copy();var p=c.Squad("player").First();string id=p.Rider.Id;decimal cash=c.Cash,cost=c.Costs;double? ksm=p.HistoricalKsm;
            c.TrainRider(id,TrainingKind.Starts);var after=c.Profile(id);
            assert(c.Cash==cash-6000&&c.Costs==cost+6000,"Nierozliczony trening");
            assert(after.Rider.StartSkill>p.Rider.StartSkill&&after.Rider.Ability>p.Rider.Ability&&after.HistoricalKsm==ksm,"Trening nie rozwija / zmienia historię");
            int count=c.State.TrainingSessions.Count;cash=c.Cash;
            assert(Rejected(()=>c.TrainRider(id,TrainingKind.Distance))&&c.State.TrainingSessions.Count==count&&c.Cash==cash,"Drugi trening w tej samej kolejce");
            c.PrepareBetweenMatches(TrackWork.Train,TrackZone.All);c.PrepareBetweenMatches(TrackWork.Train,TrackZone.Inside);
            assert(c.Cash==cash-24_000&&c.Development(id).Start>0&&c.State.HomeFamiliarity[id]>.3,"Trening grupowy / cena");
            cash=c.Cash;assert(Rejected(()=>c.PrepareBetweenMatches(TrackWork.Train,TrackZone.All))&&c.Cash==cash,"Brak limitu treningu grupowego");
            c.State.CompletedRound++;c.TrainRider(id,TrainingKind.General);assert(c.State.TrainingSessions.Count==count+3,"Limit nie odnowił się po kolejce");
            c.BeginMatch();assert(Rejected(()=>c.TrainRider(id,TrainingKind.Starts))&&Rejected(()=>c.BuyEngine(id)),"Rozwój lub zakupy w meczu");
        });
        check("Brak pieniędzy i uraz blokują trening bez pobrania kosztu",()=>
        {
            var c=Copy();string id=c.Squad("player").First().Rider.Id;c.State.InjuredUntilRound[id]=c.State.CompletedRound+2;decimal cash=c.Cash;
            assert(Rejected(()=>c.TrainRider(id,TrainingKind.General))&&c.Cash==cash,"Trenuje kontuzjowany");
            c.State.InjuredUntilRound.Clear();c.State.OpeningCash-=c.Cash;int count=c.State.TrainingSessions.Count;
            assert(Rejected(()=>c.TrainRider(id,TrainingKind.General))&&Rejected(()=>c.PrepareBetweenMatches(TrackWork.Train,TrackZone.All)),"Darmowy trening");
            assert(c.State.TrainingSessions.Count==count&&c.Cash==0,"Nieudana sesja zmienia stan");
        });
        check("Cztery losowane silniki, zakup 30 tys., wybór i zapis sprzętu",()=>
        {
            var c=Copy();assert(c.State.Contracts.All(x=>c.EnginesFor(x.RiderId).Count()==4),"Nie ma czterech silników na kontrakt");
            var own=c.Squad("player").First();string id=own.Rider.Id;var engines=c.EnginesFor(id).ToArray();
            assert(engines.Select(x=>x.Power).Distinct().Count()==4,"Identyczne silniki");
            var all=c.State.Contracts.Select(x=>(R:c.Profile(x.RiderId).Rider,E:c.EnginesFor(x.RiderId).ToArray())).ToArray();
            assert(all.OrderByDescending(x=>x.R.Ability).Take(15).Average(x=>x.E.Average(e=>e.Power))>all.OrderBy(x=>x.R.Ability).Take(15).Average(x=>x.E.Average(e=>e.Power)),"Lepsi nie przygotowują lepszego sprzętu");
            decimal cash=c.Cash;var bought=c.BuyEngine(id);assert(c.Cash==cash-30_000&&bought.Condition==100&&c.EnginesFor(id).Count()==5,"Zakup silnika");
            c.SelectEngine(id,bought.Id);assert(c.RaceEngine(id)?.Id==bought.Id,"Ręczny wybór");
            string path=Path.Combine(root,"work/check-engines.json");CareerFiles.Save(c.State,path);var restored=new Career(CareerFiles.Load(path));
            assert(JsonSerializer.Serialize(c.State.Engines,World.Json)==JsonSerializer.Serialize(restored.State.Engines,World.Json)&&restored.RaceEngine(id)?.Id==bought.Id,"Sprzęt zmienia się po wczytaniu");
        });
        check("Zużycie tylko za faktyczny start; oglądanie i pomijanie dają ten sam bieg",()=>
        {
            var c=Copy();var match=c.BeginMatch();var mirror=Copy();var second=mirror.BeginMatch();
            var gate=match.Preview(1).First(x=>(x.Number>=9)==(c.State.Fixtures.Single(f=>f.Id==c.State.ActiveFixtureId).HomeId=="player"));int reserve=gate.Number>=9?16:8;
            match.Substitute(gate.Number,reserve,ReserveKind.Ordinary);second.Substitute(gate.Number,reserve,ReserveKind.Ordinary);
            match.SkipHeat();c.Checkpoint(match);int uses=c.State.EngineUses.Count;string unused=(gate.Number>=9?match.Home:match.Away).At(gate.Number).Id;
            assert(!c.State.EngineUses.Any(x=>x.FixtureId==c.State.ActiveFixtureId&&x.RiderId==unused),"Zużycie u zastąpionego zawodnika");
            c.Checkpoint(match);assert(c.State.EngineUses.Count==uses,"Dublowanie zużycia");
            second.StartHeat();int limit=0;while(!second.Race!.Complete){if(second.Race.NeedsRestart)second.Race.Restart();second.Race.Step();if(++limit>60000)throw new Exception("Limit biegu");}second.Collect();mirror.Checkpoint(second);
            assert(JsonSerializer.Serialize(match.Results,World.Json)==JsonSerializer.Serialize(second.Results,World.Json),"Oglądanie / pomijanie różnią się");
            assert(JsonSerializer.Serialize(c.State.Engines,World.Json)==JsonSerializer.Serialize(mirror.State.Engines,World.Json),"Inne zużycie po oglądaniu");
            assert(c.State.EngineUses.Count(x=>x.FixtureId==c.State.ActiveFixtureId)==match.Results.Sum(x=>x.Finishes.Length),"Start bez rozliczenia silnika");
            assert(c.State.Engines.Where(x=>x.Starts>0).All(x=>x.Condition<100),"Silnik się nie zużywa");
            assert(Rejected(()=>c.SelectEngine(unused,null)),"Zmiana silnika w biegu");
        });
        check("Wyniki podnoszą frekwencję i sponsoring; stali kibice pozostają po porażkach",()=>
        {
            var wins=Copy();var losses=Copy();wins.State.Matches.Clear();losses.State.Matches.Clear();
            foreach(var f in wins.State.Fixtures.Where(x=>x.HomeId=="player"||x.AwayId=="player").Take(5))
            {
                var home=wins.LineupFor(f.HomeId,true);var away=wins.LineupFor(f.AwayId,false);bool own=f.HomeId=="player";
                wins.State.Matches.Add(new(f.Id,home,away,[new(1,own?5:1,own?1:5,[])],[],2027,null));
                losses.State.Matches.Add(new(f.Id,home,away,[new(1,own?1:5,own?5:1,[])],[],2027,null));
            }
            var a=wins.RevenueForecast();var b=losses.RevenueForecast();
            assert(a.Attendance>b.Attendance&&b.Loyal==1000&&b.Attendance>=b.Loyal,"Frekwencja niezależna od wyników / brak stałych");
            assert(a.MatchSponsor>b.MatchSponsor&&a.RoundSponsor>b.RoundSponsor&&a.Tickets>b.Tickets,"Wpływy niezależne od wyników");
            var c=Copy();c.State.Matches.Clear();c.State.Incomes.Clear();c.State.MatchAudiences.Clear();var fhome=c.State.Fixtures.First(x=>x.HomeId=="player");c.State.CompletedRound=fhome.Round-1;c.State.ActiveMatch=null;c.State.ActiveFixtureId=null;
            var match=c.BeginMatch();var quote=c.State.MatchAudiences[fhome.Id];
            for(int i=1;i<=15;i++)match.Results.Add(new(i,4,2,[]));c.FinishPlayerMatch(match);
            assert(c.State.Incomes.Single(x=>x.Id=="tickets-"+fhome.Id).Amount==quote.Tickets,"Wynik zmienił widownię ustaloną przed meczem");
            assert(c.State.Incomes.Single(x=>x.Id=="matchsponsor-"+fhome.Id).Amount==quote.MatchSponsor+10_000,"Brak premii sponsora");
        });
        check("Karta zawodnika: 0 - - 0, oddzielna RT, siódme pole na ZZ",()=>
        {
            var teams=DemoTeams.Create();var m=new MatchSession(teams.Home,teams.Away);
            var heats=Enumerable.Range(1,13).Where(h=>m.Preview(h).Any(x=>x.OriginalNumber==9)).Take(4).ToArray();assert(heats.Length==4,"Brak tabelowych startów");
            for(int i=0;i<4;i++)
            {
                int n=i is 1 or 2?16:9;if(n==16)m.Changes.Add(new(heats[i],9,16,ReserveKind.Ordinary));
                m.Results.Add(new(heats[i],0,0,[new(n,teams.Home.At(n).Id,4,0,false,0,60)]));
            }
            assert(m.RiderCard(9).Take(4).Select(x=>x.Text).SequenceEqual(new[]{"0","-","-","0"}),"Błędna karta zastąpionego zawodnika");
            int rt=Enumerable.Range(1,13).First(h=>!heats.Contains(h)&&m.Preview(h).All(x=>x.OriginalNumber!=9));var target=m.Preview(rt).First(x=>x.OriginalNumber>=9);
            m.Changes.Add(new(rt,target.OriginalNumber,9,ReserveKind.Tactical));m.Results.Add(new(rt,3,0,[new(9,teams.Home.At(9).Id,1,3,false,0,59)]));
            var cells=m.RiderCard(9);assert(cells.Length==7&&cells.Single(c=>c.Kind==ReserveKind.Tactical).Text=="3"&&cells.Where(c=>c.Text!="").Select(c=>c.Heat).SequenceEqual(cells.Where(c=>c.Text!="").Select(c=>c.Heat).Order()),"Rezerwa poza chronologią karty");
        });
    }
}
