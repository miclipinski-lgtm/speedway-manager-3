using Speedway.Core;
using System.Text.Json;
namespace Speedway.Checks;
public static class SeasonUpgradeChecks
{
    public static int Quick(string root)
    {int failed=0;Run(root,(n,a)=>{try{a();Console.WriteLine("OK "+n);}catch(Exception e){failed++;Console.Error.WriteLine("FAIL "+n+": "+e);}},(v,m)=>{if(!v)throw new Exception(m);});return failed;}
    public static void Run(string root,Action<string,Action> check,Action<bool,string> assert)
    {
        check("Pożyczka sezonowa: budżet, zapis i spłata na koniec sezonu",()=>
        {
            foreach(decimal amount in new[]{100_000m,1_000_000m})
            {
                var club=new CareerClub("player","Test",League.Klz,"POL","aaaaaa","bbbbbb");
                var c=new Career(new CareerState{OpeningCash=1000,CompletedRound=3,Started=true,Clubs=[club]});
                c.BorrowForSeason(amount);
                c=new Career(JsonSerializer.Deserialize<CareerState>(JsonSerializer.Serialize(c.State,World.Json),World.Json)!);
                assert(c.AvailableBudget==1000+amount && c.LoanBalance==amount*1.10m,"Budżet lub saldo długu");
                c.CompleteRound();
                decimal remaining=1000+c.State.Incomes.Sum(i=>i.Amount)-amount*.10m;
                assert(c.SeasonFinished && c.Cash==Math.Max(0,remaining) && c.LoanBalance==Math.Max(0,-remaining),"Rozliczenie po finale");
            }
        });
        var world=World.Load(Path.Combine(root,"data/world.json"));var registry=RosterRegistry.Load(Path.Combine(root,"data/rosters-2026.json"));
        var initial=Career.Create(world,registry,"Test play-off","5421a0","ffd247",8_000_000);
        for(int i=0;i<8;i++){var id=initial.SuggestedPurchase();if(id is null)break;initial.Buy(id);}initial.StartSeason();
        Career Copy()=>new(JsonSerializer.Deserialize<CareerState>(JsonSerializer.Serialize(initial.State,World.Json),World.Json)!);
        void Fake(Career c,CareerFixture f,int home=4,int away=2)
        {c.State.Matches.Add(new(f.Id,c.LineupFor(f.HomeId,true),c.LineupFor(f.AwayId,false),Enumerable.Range(1,15).Select(h=>new HeatResult(h,home,away,[])).ToArray(),[],2027,null));}
        check("Program: RT i ZZ między zwykłymi biegami, bez przenoszenia wyników na koniec",()=>
        {
            var teams=DemoTeams.Create();var m=new MatchSession(teams.Home,teams.Away);
            foreach(var (heat,kind,points) in new[]{(1,(ReserveKind?)null,2),(3,ReserveKind.Replacing,3),(5,ReserveKind.Tactical,1),(7,(ReserveKind?)null,0)})
            {if(kind is {} k)m.Changes.Add(new(heat,11,9,k));m.Results.Add(new(heat,points,0,[new(9,teams.Home.At(9).Id,1,points,false,0,60)]));}
            var cells=m.RiderCard(9).Where(c=>c.Text!="").ToArray();
            assert(cells.Select(c=>c.Heat).SequenceEqual(cells.Select(c=>c.Heat).Order()),"Niechronologiczna karta");
            assert(cells.Where(c=>c.Text!="-").Select(c=>c.Text).SequenceEqual(new[]{"2","3","1","0"}),"Rezerwy na końcu");
            assert(cells.First(c=>c.Kind==ReserveKind.Replacing).Heat==3&&cells.First(c=>c.Kind==ReserveKind.Tactical).Heat==5,"Utrata rodzaju zmiany");
        });
        check("Liga: wszyscy zawodnicy, bonusy, rozdzielenie lig i wycofanie medyczne",()=>
        {
            var c=Copy();var f=c.State.Fixtures.First(f=>f.HomeId=="player");var h=c.LineupFor(f.HomeId,true);var a=c.LineupFor(f.AwayId,false);var r=h.Entries[0].Rider;
            c.State.Matches.Add(new(f.Id,h,a,[new(1,5,1,[new(9,r.Id,2,2,false,0,61),new(10,h.At(10).Id,1,3,false,0,60),new(14,h.At(14).Id,0,0,true,0,null,"medical_withdrawal")])],[],1,null));
            var other=c.State.Fixtures.First(f=>f.League==League.M2e);c.State.Matches.Add(new(other.Id,h,a,[new(1,3,0,[new(9,r.Id,1,3,false,0,60)])],[],1,null));
            var rows=c.LeagueStatistics(League.Klz);var row=rows.Single(x=>x.RiderId==r.Id);
            assert(row.Stats.Starts==1&&row.Stats.Points==2&&row.Stats.Bonuses==1&&row.Stats.Average==3,"Błędna średnia lub mieszanie lig");
            assert(c.Stats(r.Id).Starts==2&&c.Stats(r.Id,League.M2e).Points==3,"Brak filtra ligi");
            assert(rows.Any(x=>x.Stats.Starts==0)&&rows.Single(x=>x.RiderId==h.At(14).Id).Stats.Starts==0,"Znikają zawodnicy bez startów / medyczny naliczony");
            assert(row.Stats.HomeStarts==1&&row.Stats.AwayStarts==0,"Błędny mianownik dom/wyjazd");
        });
        check("Play-off: dopiero po ostatniej kolejce, 1–4/2–3, rewanż u wyższego",()=>
        {
            var c=Copy();foreach(var f in c.State.Fixtures.ToArray())Fake(c,f);
            c.State.CompletedRound=13;c.EnsurePostseasonSchedule();assert(c.PlayoffPairs(League.Klz).Length==0,"Przedwczesna faza finałowa");
            c.State.CompletedRound=14;c.EnsurePostseasonSchedule();var top=c.Table(League.Klz);var pairs=c.PlayoffPairs(League.Klz);
            assert(pairs.Length==2&&pairs[0].HigherId==top[0].ClubId&&pairs[0].LowerId==top[3].ClubId&&pairs[1].HigherId==top[1].ClubId&&pairs[1].LowerId==top[2].ClubId,"Złe pary");
            assert(pairs.All(p=>p.FirstRound==15&&p.SecondRound==16&&p.WinnerId is null),"Błędne terminy / fikcyjny zwycięzca");
            var first=c.State.Fixtures.Single(f=>f.TieId==pairs[0].Id&&f.Round==15);assert(first.HomeId==pairs[0].LowerId,"Zła kolejność gospodarzy");
            int count=c.State.Fixtures.Count;c.EnsurePostseasonSchedule();var restored=new Career(JsonSerializer.Deserialize<CareerState>(JsonSerializer.Serialize(c.State,World.Json),World.Json)!);
            assert(restored.State.Fixtures.Count==count,"Wczytanie dubluje drabinkę");
        });
        check("Play-off: remis dwumeczu, finał dopiero po rewanżach, bez zmiany tabeli ligi",()=>
        {
            var c=Copy();foreach(var f in c.State.Fixtures.ToArray())Fake(c,f);c.State.CompletedRound=14;c.EnsurePostseasonSchedule();string table=JsonSerializer.Serialize(c.Table(League.Klz),World.Json);
            foreach(var f in c.State.Fixtures.Where(f=>f.Stage=="Półfinał"&&f.Round==15).ToArray())Fake(c,f);c.State.CompletedRound=15;c.EnsurePostseasonSchedule();
            assert(c.PlayoffPairs(League.Klz).All(p=>p.WinnerId is null)&&c.State.Fixtures.All(f=>f.Stage!="Finał"),"Finał po jednym spotkaniu");
            foreach(var f in c.State.Fixtures.Where(f=>f.Stage=="Półfinał"&&f.Round==16).ToArray())Fake(c,f);c.State.CompletedRound=16;c.EnsurePostseasonSchedule();
            assert(c.PlayoffPairs(League.Klz).Where(p=>p.Stage=="Półfinał").All(p=>p.WinnerId==p.HigherId),"Remis nie premiuje wyższego miejsca");
            assert(c.State.Fixtures.Count(f=>f.Stage=="Finał")==6&&JsonSerializer.Serialize(c.Table(League.Klz),World.Json)==table,"Finał lub tabela niepoprawna");
            foreach(var f in c.State.Fixtures.Where(f=>f.Stage=="Finał").ToArray())Fake(c,f);c.State.CompletedRound=18;
            assert(c.SeasonFinished&&c.Champion(League.Klz)!="—","Nie zamknięto sezonu");
        });
        check("Przygotowania AI: jawny budżet, legalne kadry, bez zmiany gracza i PGEE, bez duplikacji",()=>
        {
            var c=Copy();foreach(var f in c.State.Fixtures.Where(f=>f.Round<=9).ToArray())Fake(c,f);c.State.CompletedRound=9;
            decimal cash=c.Cash;string own=JsonSerializer.Serialize(c.Squad("player"),World.Json);string elite=JsonSerializer.Serialize(c.State.Contracts.Where(x=>c.Club(x.ClubId).League==League.Pgee),World.Json);
            c.PrepareAiContenders();assert(c.State.AiInvestments.Count>0&&c.Cash==cash&&JsonSerializer.Serialize(c.Squad("player"),World.Json)==own,"Wzmocnienie zmieniło klub gracza");
            assert(JsonSerializer.Serialize(c.State.Contracts.Where(x=>c.Club(x.ClubId).League==League.Pgee),World.Json)==elite,"Naruszono PGEE");
            foreach(var g in c.State.AiInvestments.GroupBy(i=>i.ClubId)){assert(g.Sum(i=>i.Cost)<=300_000&&g.All(i=>i.Paid<=i.Cost),"Przekroczony budżet AI");assert(Rules2026.Validate(c.LineupFor(g.Key,true)).Count==0,"Nielegalny skład po wzmocnieniu");}
            string prepared=JsonSerializer.Serialize(c.State,World.Json);c.PrepareAiContenders();assert(JsonSerializer.Serialize(c.State,World.Json)==prepared,"Podwójne przygotowanie");
        });
        check("Migracja 0.12: wyniki i finanse zachowane; brakujące półfinały dopisane jednokrotnie",()=>
        {
            var c=Copy();foreach(var f in c.State.Fixtures.ToArray())Fake(c,f);c.State.CompletedRound=14;c.State.SimulationVersion="0.12-weather-telemetry";
            string results=JsonSerializer.Serialize(c.State.Matches,World.Json);decimal cash=c.Cash;string path=Path.Combine(root,"work/check-upgrade-013.json");CareerFiles.Save(c.State,path);var restored=new Career(CareerFiles.Load(path));
            assert(restored.Cash==cash&&JsonSerializer.Serialize(restored.State.Matches,World.Json)==results&&restored.PlayoffPairs(League.Klz).Length==2,"Migracja wyzerowała karierę");
        });
    }
}
